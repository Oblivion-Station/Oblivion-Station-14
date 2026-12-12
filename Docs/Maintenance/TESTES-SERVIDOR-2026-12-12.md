# Testes de servidor, carga e conteúdo (2026-12-12)

Rodada de testes feita depois do sync da PR #13, com a master em `46e59449d0`.
Objetivo: subir o servidor de verdade, procurar crash, erro de lógica e lag,
forçar o servidor ao máximo e testar as adições recentes, principalmente o jogo
de cartas.

## Ambiente

| Item | Valor |
|---|---|
| Máquina | VM GCP `e2-standard-8` SPOT (8 vCPU, 32 GB), us-central1-a, 50 GB pd-balanced |
| Custo | VM SPOT com `max-run-duration` de 2h e auto-delete; apagada ao fim dos testes |
| Build | `dotnet build SpaceStation14.slnx -c Release` (SDK do `global.json`), 145 s, 0 erros |
| Servidor | `Content.Server` Release, `game.lobbyenabled=false`, `game.auto_pause_empty=false` |
| Medição | TPS real por `curtick` em janela de tempo; `entities count`; RSS e CPU do processo; `dotnet-trace` (perfil `dotnet-sampled-thread-time`) |

Os testes de integração e a build oficial continuam no GitHub Actions; a VM foi
usada só para rodar o servidor sob carga.

## Achados do build

| Achado | Situação |
|---|---|
| `Native/OperativeHidden` precisa de `make`, `gcc` e `nasm`; sem eles a build falha. O README não cita | documentar no README (pendente) |
| Buildar só `Content.Server` não basta: os módulos (`Content.Goobstation.Server` etc.) não são referências de projeto e o servidor falha com "Missing required assemblies". É preciso buildar a solução inteira | documentado aqui |
| NU1903: `System.Text.Json` 10.0.0 com advisories GHSA-mr7c-36pq-2g89 e GHSA-jhxf-6qff-p2jg | pendente (ver `DEPENDENCY-POLICY.md`) |
| `libwhiskey_operativo_oculto.so` carrega com ABI 1 | ok |

## Smoke test (10 min, mapa Reach)

- `Ready`, 0 exceções, 0 `FATL`.
- 1 `[ERRO] loc:` com **23 chaves Fluent duplicadas** entre o Blood Cult do
  Trauma e o do WhiteDream. A correção e a checagem de CI estão na **PR #19**;
  até ela ser integrada, as duplicatas continuam na master.
- 15 `WARN`: 13 PRAGMA de migração SQLite, 1 rebuild de `admin_notes`, 1
  "Cannot keep up" no boot. Nenhum é bug.
- RSS ocioso: cerca de 2,5 GB.

## Teste de carga

Armadilha encontrada: sem jogadores o servidor pausa sozinho
(`game.auto_pause_empty=true`) e o tick fica parado em 1, e as métricas
Prometheus ficam todas em 0. Para testar carga sem cliente é preciso
`--cvar game.auto_pause_empty=false`.

| Cenário | TPS (alvo 30) | Entidades | CPU | RSS |
|---|---|---|---|---|
| Rodada ociosa | 29,9 | 121 mil | 111% | 4,5 GB |
| +500 mobs com IA (carpa, macaco, rei rato, pirata esqueleto) | 21,7 | 134 mil | 216% | 5,6 GB |
| +1000 mobs com IA | 12,1 | 147 mil | 128% | 5,8 GB |
| +1500 mobs com IA | **5,5** | 159 mil | 169% | 6,5 GB |
| 1000 baralhos de cartas (rodada nova) | 29,9 | 118 mil | 127% | 5,5 GB |
| ~~30 explosões `explosion 400 2 40`~~ | **inválido**, ver nota | | | |
| ~~Plasma no grid inteiro + ignição~~ | **inválido**, ver nota | | | |
| +30 mil itens parados (rodada com Lavalândia) | sem resposta no console | n/d | **799%** | 7,1 GB |

Leitura:

- **Mobs com IA são o limite real.** Cerca de 500 mobs extras já derrubam o TPS
  abaixo de 22, e 1500 deixam o jogo injogável. Cada mob traz em média 25
  entidades e cerca de 1 MB de RAM. Numa rodada normal isso não acontece, mas
  eventos de spawn em massa (carpas, ratos, xenos) devem ter teto.
- **Cartas aguentaram bem.** Nenhum lag mensurável com 1000 baralhos.
- **Explosões e atmos não foram testados (correção posterior).** O teste usou
  `explosion 400 2 40`, sem coordenadas. Sem `x y`, o comando tenta usar a
  posição do jogador que o executou; no console do servidor não há jogador, então
  ele responde "cmd-explosion-need-coords-explicit" e não explode nada
  (`ExplosionCommand.cs:98-103`). Com `explosion <intensidade> <slope> <max> <x> <y> <mapId>`
  ele roda normalmente do console. As explosões e a ignição nunca aconteceram. O `fillgas` espera um `NetEntity`, e
  foi usado o `EntityUid` impresso em "Adding grid"; o plasma provavelmente não
  foi adicionado. Os 30 TPS dessas linhas são só o servidor ocioso. Refazer passando
  coordenadas e `mapId` explícitos.
- **Posição dos spawns.** O `spawn <proto> <id>` também lê um `NetEntity`
  (`Robust.Shared/Console/Commands/SpawnCommand.cs:35`), então os mobs e itens
  nasceram perto da entidade com aquele número, não necessariamente na estação.
  Os números de carga valem (as entidades existiram e a IA rodou, o TPS caiu),
  mas o local não é garantido.
- **30 mil itens:** o servidor parou de responder, com os 8 núcleos ocupados. O
  trace mostrou que o custo **não vinha dos itens**, e sim do gerador de bioma
  (ver a próxima seção).

### Gargalo: `BiomeSystem.BuildMarkerChunks` (Lavalândia)

Trace de 20 s durante o travamento (`dotnet-sampled-thread-time`):

| Método | Inclusivo |
|---|---|
| `BiomeSystem.BuildMarkerChunks` (lambda do `Parallel.ForEach`) | 28,2% |
| `SharedBiomeSystem.TryGetEntity` | 20,6% (8,6% exclusivo) |
| `FastNoiseLite.GenFractalFBm` / `SingleCellular` | cerca de 9% |
| `EntitySystemManager.TickUpdate` (o resto do jogo) | 2,6% |

`BiomeSystem.Update` (thread principal) chama `LoadChunks` →
`BuildMarkerChunks`, que faz `Parallel.ForEach` em todos os núcleos e bloqueia
o tick até terminar. Na mesma rodada o log mostra 55 "Generating dungeon" (as
ruínas da Lavalândia).

**Pista aberta (resolvida na seção seguinte):** no `Update` (`Content.Server/Parallax/BiomeSystem.cs`, linhas
339 a 378) só sessões de jogador e suas `ViewSubscriptions` adicionam chunks de
marcador, e no teste não havia jogador conectado. Mas há outro caminho:
`OnFTLStarted` (linhas 251 a 261) chama `Preload` (linhas 300 a 315), que marca
chunks de marcador numa área de 64x64 em volta do destino de qualquer FTL para
um mapa com bioma, **sem checar jogadores**. Uma nave ou ruína indo para a
Lavalândia já basta. Isso não prova que foi um FTL que causou o travamento,
mas mostra que a Lavalândia não precisa estar visível; é o primeiro caminho a
investigar. Caminhos de correção
possíveis, depois de achar a causa:

1. limitar quantos chunks de marcador são construídos por tick (orçamento);
2. não bloquear o tick esperando o `Parallel.ForEach`;
3. cachear o resultado de `TryGetEntity` por chunk.

### Travamento do bioma: causa confirmada (segunda VM)

Segunda rodada numa VM igual, com log temporário em `BiomeSystem` e
`DungeonJob` (nunca commitado) e tempo por sistema via Prometheus
(`robust_entity_systems_update_usage`, que funciona com
`game.auto_pause_empty=false`).

**Causa:** com a Lavalândia habilitada (`lavaland.enabled`, padrão `true`), no
início de **toda rodada** `LavalandSystem.SetupLavalandPlanet`
(`LavalandSystem.Planet.cs:91`) chama `BiomeSystem.Preload` com a área inteira
do planeta, `(-512, -512, 512, 512)`. O próximo `BiomeSystem.Update` constrói
de uma vez **981 chunks de marcador** (13 400 marcadores pendentes) num
`Parallel.ForEach`, e a thread principal fica parada esperando:

| Rodada | Tick do `BiomeSystem` | Jogadores |
|---|---|---|
| boot | **22,8 s** | 0 |
| `restartroundnow` | **17,0 s** | 0 |

Nesse tick o servidor fica congelado: TPS 0,3 na janela de 2 s e
`BiomeSystem` = 8 485 ms/s. Depois volta a 30 TPS. Na VM de 8 vCPUs isso
equivale a cerca de 0,16 s de CPU por chunk; num servidor com menos núcleos o
congelamento é proporcionalmente maior.

O código é **idêntico ao upstream Trauma** (`git diff upstream/master` vazio
nesses arquivos), então todo servidor Trauma com a Lavalândia habilitada tem o
mesmo congelamento no início da rodada. Com `lavaland.enabled=false`,
`SetupLavalandPlanet` retorna antes do `Preload` e não há congelamento.

**O que não era:** os 30 mil itens. Spawnados em lotes, esperando o console
esvaziar (o teste anterior media com 30 mil comandos na fila, por isso "TPS ?"),
o servidor ficou em 23 TPS. O custo era a física de 30 mil itens empilhados no
mesmo ponto (`PhysicsSystem` = 700 ms/s), não o bioma. Só acontece num spawn
artificial.

**Outros custos observados com o servidor parado:**
- `DungeonSystem`: 180 a 420 ms/s nos primeiros 1 a 2 minutos da rodada
  (geração das ruínas da Lavalândia e do terminal de chegada), depois zero.
- `PhysicsSystem`: 140 a 200 ms/s, o maior custo contínuo.
- `OnFTLStarted` → `Preload` do "Terminal de chegada" com área 64x64 a cada
  FTL: barato, não aparece no perfil.

**Correções possíveis** (o pré-carregamento existe "para evitar que entidades do
bioma fiquem por cima do resto", segundo o comentário no código):

1. Pré-carregar só onde precisa (em volta das ruínas e pontos de pouso) e deixar
   o resto carregar sob demanda, como em qualquer planeta. É o maior ganho, mas
   precisa confirmar se o motivo do comentário continua valendo.
2. Espalhar o pré-carregamento em fatias ao longo de vários ticks. Sozinho não
   basta: com cerca de 0,16 s de CPU por chunk, mesmo um chunk por tick já
   derruba o TPS durante uns 2 minutos.
3. Reduzir o custo por chunk (`GetMarkerNodes` → `TryGetEntity` com ruído por
   tile). Exige perfil mais fino.

Como o código vem do upstream, o ideal é levar a correção para o Trauma também.

### Memória entre rodadas e jogadores conectados (terceira rodada de VMs)

Duas VMs SPOT: servidor `e2-standard-8` e clientes headless `e2-standard-16`,
para os clientes não disputarem CPU com o servidor.

**Memória: sem vazamento.** Dez `restartroundnow` seguidos sem spawnar nada;
depois de cada um, `gcf` (GC completo) e `mem`:

| Rodada | RSS | Heap gerenciado após GC completo |
|---|---|---|
| 0 (boot) | 4,5 GB | 2,9 GB |
| 1 | 6,7 GB | 2,8 GB |
| 5 | 7,3 GB | 3,2 GB |
| 10 | 6,9 GB | 2,9 GB |

O heap fica entre 2,8 e 3,2 GB e não cresce; o RSS sobe de 4,5 para 6 a 7 GB
na primeira rodada e para ali. É memória que o .NET reserva e não devolve ao
sistema, não vazamento. Planeje cerca de 7 a 8 GB de RAM para o servidor.

**Jogadores: 26 clientes headless conectados e parados, TPS 30 estável.**

| Jogadores | TPS | CPU do servidor | `GameState` (PVS e envio de estado) |
|---|---|---|---|
| 0 | 30,0 | 90 a 110% | 7 a 8 ms/s |
| 14 | 30,0 | 120 a 130% | 50 a 70 ms/s |
| 24 a 26 | 30,0 | 140 a 180% | 70 a 95 ms/s |

O custo de rede cresce cerca de 3 a 3,5 ms/s por jogador parado; com 60
jogadores daria uns 200 ms/s, ainda dentro do orçamento. Jogadores se movendo
e interagindo custam mais; isso não foi medido. O limite do teste foi a VM dos
clientes (cada cliente headless usa cerca de 1,8 GB), não o servidor.

**Achado de configuração:** por padrão o servidor aceita só 8 conexões
simultâneas por IP (`net.max_ip_connections`) e 3 conexões rápidas por minuto
(`net.max_rapid_connections`), com bloqueio de 5 minutos. É proteção correta
para produção, mas atrapalha eventos com muitos jogadores atrás do mesmo IP
(lan house, universidade) e testes de carga.

Para este teste os dois limites foram subidos **só no servidor de teste**, pelo
console, depois do boot: `cvar net.max_ip_connections 500` e
`cvar net.max_rapid_connections 500`. Os 26 clientes rodavam numa única VM (um
IP), lançados com 5 s de intervalo, cada um com diretório de dados próprio:

```bash
cd bin/Content.Client
HOME=/opt/bothome/$n XDG_DATA_HOME=/opt/bothome/$n/data \
  dotnet Content.Client.dll --headless --connect \
  --connect-address <ip-interno-do-servidor>:1212 --username bot$n
```

O servidor subiu com `--cvar auth.mode=2` (sem autenticação) e
`--cvar game.soft_max_players=200`. Não use essas configurações em produção.

Erros do servidor em toda a rodada (10 restarts e 26 jogadores): só a chave
Fluent duplicada `verb-categories-blood-cult`, corrigida na PR #19.

### Até o crash

Mobs com IA em lotes de 2000, sem limite, até o servidor cair:

| Mobs extras | RSS | Memória livre na VM |
|---|---|---|
| 2 000 | 8,8 GB | 22,4 GB |
| 10 000 | 14,4 GB | 16,8 GB |
| 20 000 | 27,3 GB | 4,0 GB |
| 28 000 | 29,7 GB | 1,5 GB |
| ~30 000 | **morto pelo OOM killer** | |

- O processo morreu por **falta de memória** (`Out of memory: Killed process
  (dotnet) anon-rss:31757456kB`). Não houve exceção .NET, `FATL` nem corrupção
  antes disso. As últimas linhas do log são o servidor salvando 13 500 admin
  logs normalmente.
- Entre 22 mil e 26 mil mobs o RSS ficou estável (o GC segurou), e depois
  estourou.
- Custo de memória: cerca de 1 MB por mob com IA. Um servidor com 16 GB
  aguenta uns 10 mil mobs extras antes de faltar RAM, mas o TPS já é
  injogável muito antes disso (1500 mobs).
- **Conclusão:** o servidor não tem crash lógico sob carga. O limite prático é
  CPU (IA dos mobs) muito antes da memória.

## Jogo de cartas (PR #10)

Revisão do código portado do RMC-14 e testes novos.

**Vazamento de informação (correção na PR #20, ainda não integrada).** `CardOrder` do baralho,
`Cards` da mão e `Suit`/`Rank` da carta eram `AutoNetworkedField`: todo cliente
no PVS recebia a ordem inteira do baralho e as cartas escondidas, e o cliente só
escondia na hora de desenhar. Agora o baralho manda só a contagem, e carta e mão
usam estado por sessão (`SessionSpecific`). Assim o valor real só vai para quem
já poderia vê-lo.

**Testes novos** em `Content.IntegrationTests/Tests/_Oblivion/PlayingCardTest.cs`
(PR #20; o arquivo só existe na master depois da integração dela). Invariante central: nenhuma jogada cria, duplica ou perde carta.

| Teste | O que cobre |
|---|---|
| `DeckStartsWithAllFiftyTwoUniqueCards` | baralho novo tem as 52 cartas, sem repetição |
| `ClientNeverReceivesHiddenCards` | cliente não recebe ordem do baralho nem mão virada; recebe ao virar para cima na própria mão |
| `DrawingFromDeckMovesExactlyOneCard` | compra tira exatamente uma carta, virada para baixo |
| `DrawingUntilEmptyNeverGoesNegative` | 60 compras num baralho de 52 |
| `DrawVerbsSplitTheDeckWithoutLosingCards` | comprar 5, metade, tudo e comprar de baralho vazio |
| `CombiningCardsAndReturningThemToTheDeck` | duas cartas viram mão; mão volta ao baralho |
| `DrawingFromHandDownToTheLastCard` | última carta da mão vira carta solta |
| `HandMenuIgnoresStaleOrInvalidPicks` | BUI com índice inválido, negativo ou carta esperada errada |
| `FullDeckRefusesExtraCards` | baralho cheio recusa carta |

Carga: 1000 baralhos numa rodada não mudaram o TPS (29,9).

Pontos menores, ainda abertos:

- embaralhar roda previsto no cliente com ordem aleatória (só visual, o
  servidor corrige);
- juntar uma carta virada para baixo numa mão virada para cima revela a carta.
  Pode ser intencional; confirmar com o design.

## Conteúdo duplicado trazido pela PR #13 (sync do Trauma)

Varredura dos 1731 arquivos adicionados pelo squash `678e56b118`:

| Duplicata | Tamanho | Impacto |
|---|---|---|
| **Blood Cult em duas implementações completas**: `Content.*/WhiteDream` (já na Oblivion) e `Content.Trauma.*/BloodCult` (veio do Trauma) | 80 classes com o mesmo nome, 143 texturas e 14 áudios byte-idênticos (`Textures/_Trauma/BloodCult` = `Textures/WhiteDream/BloodCult`) | dois presets (`BloodCult` e `WhiteDreamBloodCult`) |
| **Alias `bloodcult` nos dois presets** | 1 | `forcepreset bloodcult` é ambíguo; os dois têm o título `blood-cult-title` |
| 23 chaves Fluent iguais entre os dois Blood Cults | 23 | textos trocados entre os cultos. Correção na **PR #19** (pendente) |
| `Repulse` (Component/System) em `WhiteDream` e `Content.Trauma.Shared/Repulse` | 2 classes | parte do Blood Cult; o do WhiteDream é registrado como `WhiteDreamRepulse`, sem conflito |
| Áudio do Cosmic Cult (`Audio/Cosmic` = `Audio/_DV/CosmicCult`) | 10 arquivos | duplicado no próprio upstream Trauma, não é nosso |
| Texturas `_Trauma/Structures` iguais a `Structures/Doors` e `Storage` | cerca de 30 arquivos | cópias do upstream, só tamanho de repositório |

As colisões em arquivos `.Trauma.cs` (por exemplo `DoAfterComponent.Trauma.cs`)
são classes `partial` no padrão do Trauma, não duplicatas.

**Decisão pendente:** manter os dois Blood Cults ou escolher um. O do Trauma é o
que recebe manutenção do upstream; o do WhiteDream é o que estava no vote
(`showInVote: true`). Remover um tira cerca de 80 classes e 160 assets
duplicados.

## Correções abertas por esta rodada

| PR | Conteúdo |
|---|---|
| #19 | chaves Fluent duplicadas dos Blood Cults + checagem `Locale keys` na CI |
| #20 | vazamento de informação no jogo de cartas + testes de integração |
| #22 | `MegafaunaFieldSystem` buscava entidades em grid sendo apagado (erro no fim de rodada; flake nos testes de integração, achado pela CI da #20) |

Nenhuma delas estava integrada quando este relatório foi escrito.

## Como repetir

Servidor (Release, sem lobby e sem auto-pausa, senão o tick para sem jogadores):

```bash
cd bin/Content.Server   # saída da build feita na raiz do repositório
dotnet Content.Server.dll --cvar game.lobbyenabled=false \
  --cvar game.auto_pause_empty=false --cvar net.port=1212
```

Comandos digitados no console do servidor. `<grid>` precisa ser o **`NetEntity`**
do grid da estação, não o `EntityUid` do log "Adding grid": `spawn` e `fillgas`
leem o argumento como `NetEntity`, e os dois números não coincidem. Confira com
um admin conectado (por exemplo, com o VV no grid) antes de usar.

| Cenário | Comandos |
|---|---|
| TPS | `curtick` duas vezes com intervalo medido; TPS = diferença de ticks / segundos |
| Entidades | `entities count` |
| Mobs com IA (degraus de 500) | 125 vezes cada: `spawn MobCarp <grid>`, `spawn MobMonkey <grid>`, `spawn MobRatKing <grid>`, `spawn MobSkeletonPirate <grid>`; 20 s de espera e 20 s de medição |
| Baralhos | `restartroundnow`, depois 1000 vezes `spawn RMCPlayingCardDeck <grid>` |
| Explosões | `explosion 400 2 40 <x> <y> <mapId>`, com x, y dentro do grid; sem coordenadas o comando falha no console do servidor |
| Plasma e ignição | `fillgas <grid-NetEntity> Plasma 50`, conferir que o gás entrou (atmos debug ou analisador), depois ignição com `explosion 300 2 30 <x> <y> <mapId>` |
| 30 mil itens | `restartroundnow`, depois 30 000 `spawn` alternando `RMCPlayingCardDeck`, `Crowbar`, `Wrench`, `FoodBanana` em lotes de 1000 |
| Até o crash | lotes de 2000 mobs (mesma mistura de 4 protótipos) até o processo morrer |
| Perfil de CPU | `dotnet-trace collect -p <pid> --profile dotnet-sampled-thread-time --duration 00:00:00:20`, depois `dotnet-trace report <arquivo> topN -n 30 [--inclusive]` |

Os comandos foram enviados com `tmux send-keys`/`paste-buffer` para a sessão do
servidor. Use sempre VM SPOT com `--max-run-duration` e
`--instance-termination-action=DELETE`.

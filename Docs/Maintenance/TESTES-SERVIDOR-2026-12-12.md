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
  Trauma e o do WhiteDream. Corrigido na **PR #19** (ver abaixo).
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
| 30 explosões `explosion 400 2 40` | 30,0 | 119 mil | 92% | 5,6 GB |
| Plasma no grid inteiro + ignição | 30,0 | 119 mil | 90% | 5,6 GB |
| +30 mil itens parados (rodada com Lavalândia) | sem resposta no console | n/d | **799%** | 7,1 GB |

Leitura:

- **Mobs com IA são o limite real.** Cerca de 500 mobs extras já derrubam o TPS
  abaixo de 22, e 1500 deixam o jogo injogável. Cada mob traz em média 25
  entidades e cerca de 1 MB de RAM. Numa rodada normal isso não acontece, mas
  eventos de spawn em massa (carpas, ratos, xenos) devem ter teto.
- **Cartas, explosões e atmos aguentaram bem.** Nenhum lag mensurável.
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

**Pista aberta:** pelo código (`Content.Server/Parallax/BiomeSystem.cs`, linhas
339 a 378), só sessões de jogador e suas `ViewSubscriptions` adicionam chunks de
marcador, e no teste não havia jogador conectado. Algo está registrando a
Lavalândia como visível; investigar antes de otimizar. Caminhos de correção
possíveis, depois de achar a causa:

1. limitar quantos chunks de marcador são construídos por tick (orçamento);
2. não bloquear o tick esperando o `Parallel.ForEach`;
3. cachear o resultado de `TryGetEntity` por chunk.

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

**Vazamento de informação (corrigido na PR #20).** `CardOrder` do baralho,
`Cards` da mão e `Suit`/`Rank` da carta eram `AutoNetworkedField`: todo cliente
no PVS recebia a ordem inteira do baralho e as cartas escondidas, e o cliente só
escondia na hora de desenhar. Agora o baralho manda só a contagem, e carta e mão
usam estado por sessão (`SessionSpecific`). Assim o valor real só vai para quem
já poderia vê-lo.

**Testes novos** em `Content.IntegrationTests/Tests/_Oblivion/PlayingCardTest.cs`
(PR #20). Invariante central: nenhuma jogada cria, duplica ou perde carta.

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
| 23 chaves Fluent iguais entre os dois Blood Cults | 23 | textos trocados entre os cultos. **Corrigido na PR #19** |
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

## Como repetir

Scripts usados (fora do repositório): build e servidor via startup-script da
VM; carga via `tmux` + console do servidor (`spawn <proto> <grid>`,
`explosion`, `fillgas`, `restartroundnow`, `forcemap`), medição com `curtick`,
`entities count` e `dotnet-trace collect --profile dotnet-sampled-thread-time`.
Use sempre VM SPOT com `--max-run-duration` e `--instance-termination-action=DELETE`.

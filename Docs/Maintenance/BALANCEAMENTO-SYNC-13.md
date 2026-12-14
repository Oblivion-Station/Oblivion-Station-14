# Balanceamento do conteúdo da sincronização #13

Auditoria do que a sincronização com o Trauma (#13, `5d8ad0ff6a` → `f702894791`, 1085 commits) trouxe de balanceamento, feita em 13/12/2026. O changelog do Trauma nesse intervalo tem 614 entradas: 295 ajustes, 95 adições, 47 remoções e 177 correções.

## Critério

O critério segue a Whiskey, que é de onde a Oblivion vem:

1. **Decisão da Whiskey não volta calada.** Quando a Whiskey mudou algo do Trauma, a sincronização não pode desfazer a mudança sem ninguém perceber. Exemplo: as facções que atacavam insurgentes, em `ff0166968d`.
2. **Valor do upstream fica, a não ser que exista motivo medido.** A Whiskey só mudou número do upstream com medição em jogo ("Medido em jogo: humano 20, Shadekin 54") ou por decisão da administração.
3. **Toda vantagem tem custo, e todo contra-jogo é acessível.** Veio do porte do Shadekin.
4. **O servidor é LRP e tem população baixa.** Limite de jogadores e mecânica que depende de freio social precisam ser vistos com isso em mente. Foi o caso do mínimo do culto em `3edbb2712a`.

## Resultado

### 1. Decisões da Whiskey: nenhuma foi desfeita

| Decisão da Whiskey | Estado depois do #13 | Como foi conferido |
|---|---|---|
| Fauna não ataca insurgente (`ff0166968d`) | Mantida. O Trauma foi na mesma direção ("Most animals no longer attack insurgents") | `InsurgentFactionTest` verde |
| Traço de estação Blecaute desligado (`e756dcd3f3`) | Mantida. O Trauma também removeu o traço | diff de `Stations/Traits/negative.yml` |
| Culto da WhiteDream: votação e mínimo de 30 (`3edbb2712a`, `a84381bccb`) | Mantida. Só o id mudou para `WhiteDreamBloodCult` por causa da colisão (PR #19) | diff de `WhiteDream/game_presets.yml` |
| Operativo Oculto | Mantido. As diferenças são de compatibilidade de teste e de `save: false` | diff de `_Whiskey/Antags/OperativeHidden` |
| Shadekin: asfixia, sangramento e radiação retirados por decisão da administração | Mantida | diff de `_StarLight/Damage/modifier_sets.yml` |

O método foi o diff `whiskey/master..origin/master`, procurando linha removida com marca `Whiskey` e arquivos tocados por commit de balanceamento da Whiskey.

### 2. Espécies: três fora da convenção do Trauma (corrigido nesta PR)

No Trauma, o conjunto de resistência de toda espécie tem `ignoreArmorPierceFlags: All`. Assim, munição perfurante reduz armadura, mas não apaga a resistência nem a fraqueza da espécie. Humano, mariposa, réptil, slime, vox, vulpcanina, diona e IPC seguem isso. Três espécies portadas de outros forks não seguiam:

| Espécie | Origem | Efeito antes da correção |
|---|---|---|
| Decapoid | Imp | Munição AP apagava os 20% de resistência a corte e perfuração |
| Kodepiia | Impstation | Munição AP apagava os 30% a mais de corte |
| Shadekin | Starlight, via Whiskey | Munição AP apagava os 25% a mais de choque e a resistência celular |

As três ganharam o campo, e `SpeciesBalanceConventionTest` passa a reprovar espécie jogável nova que vier sem ele. O Protogen (#25) já entra com o campo.

### 3. Interação de merge que precisa de medição: fogo

Três mudanças de lugares diferentes se encontraram no mesmo sistema:

| Origem | Mudança |
|---|---|
| Whiskey, porte dos incêndios de piso (`5b1baa4792`) | Dano de calor por temperatura da base: 1,0 → **0,3** por segundo, com limite em 325 K |
| Upstream SS14 #45205, via Trauma | Limite de calor da base: 325 → **316,15 K**. Mariposa: 320 → 314,15. Réptil: 400 → 321,15 |
| Upstream SS14 #45205, via Trauma | Energia por pilha de fogo: o cvar do Trauma, de 1500 J, sai, e entra a constante de **37500 J** |

As contas para um humano (capacidade térmica = calor específico 300 × massa ≈ 71 kg ≈ 21 300 J/K):

- antes do #13: 1500 J por pilha por segundo, ou seja, **+0,07 K/s** por pilha;
- depois do #13: 37500 J por pilha por segundo, ou seja, **+1,76 K/s** por pilha, **25 vezes mais**;
- com 5 pilhas, o corpo sai de 310 K e passa do limite de 316,15 K em menos de 1 segundo.

Na prática, o dano de temperatura de quem pega fogo, que antes do #13 quase não existia, agora soma ao dano direto do `Flammable`. O 0,3 da Whiskey foi calibrado contra o aquecimento antigo. **Nada foi mudado aqui**: pelo critério 2, número de upstream só muda com medição. Proposta de medição: no servidor de teste, colocar um humano com 1, 3 e 5 pilhas e cronometrar até o SoftCrit, com e sem extintor, nas duas versões (`origin/master` e `whiskey/master`). Se o fogo tiver ficado letal demais, os ajustes possíveis são, nesta ordem: devolver o limite para 325 K (valor da Whiskey) ou baixar a constante com uma marca `Oblivion`.

### 4. Limites de população: decisão da administração

O Trauma subiu limites e mudou pesos. Estes são os mínimos efetivos, já com os Partials do Trauma aplicados, das regras que o Secret sorteia:

| Preset | Peso no Secret | Mínimo de jogadores |
|---|---|---|
| Survival | 0,02 | nenhum (só eventos: meteoros, tráfego, variações) |
| Traitor | 0,15 | 5 |
| Heretics | 0,15 | 15 |
| Spies | 0,10 | 15 ("Spy is locked behind higher pop, 15p") |
| Insurgency | não está no Secret | 15 |
| Nukeops | 0,10 | 20 |
| Changeling, Vampires, Shadowlings, Zombie, Xenomorphs, Honkops | variados | 20 |
| Wizard | 0,05 | 25 |
| Revolutionary | 0,10 | **30** (era 20) |
| BloodCult (Trauma) | 0,10 | 30 |
| Xenoborgs | 0,06 | 30 |
| CosmicCult | 0,05 | 35 |
| WhiteDreamBloodCult (Whiskey) | só por votação | 30 |

Os mínimos são comparados com a **contagem efetiva de jogadores**, não com os prontos. Desde o #13, quem está no servidor e não deu pronto conta como meio jogador ("Unreadied players count as half a player"): efetivos = prontos + (não prontos ÷ 2), com divisão inteira (`ReadyPlayerCountEffective`, em `Content.Server/GameTicking/ServerGameTicker.Trauma.cs`). O Secret usa esse número para sortear, e a checagem do início da rodada usa o mesmo. Exemplo: 14 prontos e 2 não prontos dão 15 efetivos, então Heretics e Spies já podem sair com 14 pessoas prontas.

Em jogadores efetivos: abaixo de 5, o Secret só consegue rodar Survival; de 5 a 14, Traitor ou Survival (pesos 0,15 e 0,02, ou seja, Traitor em cerca de 88% das rodadas); de 15 a 19, entram Heretics e Spies. O servidor da Oblivion não aparece na lista pública do hub, então não há dado de população para decidir. **Isto fica com a administração**, no mesmo formato da decisão do culto na Whiskey: com a população típica em mãos, baixar os mínimos de Revolutionary e Nukeops ou mexer nos pesos.

### 5. Outras mudanças do Trauma com efeito num servidor LRP

Também ficam com a administração, porque são escolha de estilo e não defeito:

| Mudança do Trauma | Por que olhar |
|---|---|
| Segurança e comando com +50% de chance de virar antagonista | Num LRP, segurança traidora é mais difícil de ler como jogo e mais fácil de ler como grief |
| Disabler removido dos armários da segurança | A segurança perde a arma não letal de distância que pegava no armário |
| Traidor progressivo (progtot): 100 TC, com o progtot custando 50 | Os objetivos de reputação pedem rodadas longas |
| Culto de sangue do Trauma "pode rolar naturalmente" | Já está com o Felipe (PR #21): são dois cultos de sangue |
| Blob não sai mais no começo da rodada, só no meio | Neutro |
| Toda estação tem reator | Engenharia passa a ter mais o que fazer, e também mais risco |

### 6. Protogen

A espécie nova foi balanceada com o mesmo critério. Os detalhes estão nas PRs #26 (sistema) e #25 (conteúdo).

## Como repetir

```bash
# changelog do Trauma no intervalo do #13
git show 5d8ad0ff6a58:Resources/Changelog/TraumaChangelog.yml > old.yml
git show f702894791:Resources/Changelog/TraumaChangelog.yml > new.yml
# (comparar as entradas por id)

# decisões da Whiskey removidas pela sincronização
git diff whiskey/master origin/master -- Resources/Prototypes Content.* | grep -E '^-.*[Ww]hiskey'

# commits de balanceamento da Whiskey em cima do Trauma
git log --no-merges 5d8ad0ff6a58..whiskey/master -- Resources/Prototypes
```

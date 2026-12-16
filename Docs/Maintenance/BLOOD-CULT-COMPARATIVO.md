# Inventário comparativo: Blood Cult (WhiteDream × Trauma)

> Documento de apoio à decisão sobre qual implementação manter. Contagens recalculadas na PR #19 com escopo Server+Shared+Client e extração de tipos que trata `record struct X`. Nenhum arquivo de jogo foi removido. A seção 8 registra **todas** as correções feitas após as revisões do CodeRabbit.

## 1. Resumo executivo

O sync da PR #13 trouxe uma implementação completa do Blood Cult do Trauma para um fork que já tinha a do WhiteDream. Elas são **paralelas, não complementares**: classes com o mesmo nome em namespaces diferentes e dois gamerules/presets independentes (`BloodCult` e `WhiteDreamBloodCult`).

**Sobre assets:** apenas uma parte é byte-idêntica. Há 165 hashes de textura e 14 hashes de áudio idênticos entre os lados; o restante difere. Em particular, `blood_cult_greeting.ogg` existe nos dois lados com hashes SHA-256 diferentes (`5dc994587799a36a…` no WhiteDream, `cbad9a707555d157…` no Trauma). **Não afirme que todos os áudios são idênticos.**

| Aspecto | WhiteDream | Trauma |
|---|---:|---:|
| Arquivos C# (Server + Shared + Client) | 116 (76 + 29 + 11) | 100 (79 + 10 + 11) |
| Tipos distintos extraídos | 162 | 136 |
| Tipos em ambos | 80 | 80 |
| Tipos exclusivos | 82 | 56 |
| Protótipos (IDs distintos) | 123 | 115 |
| Arquivos de textura | 222 | 203 |
| Arquivos de áudio | 19 | 15 |
| Arquivos `.ftl` (en-US, nas pastas do culto) | 12 | 15 |

### Conjuntos de tipos — interseção, união e diferença

| Operação | Cardinalidade |
|---|---:|
| \(WD ∩ Trauma\) — mesmos nomes, namespaces diferentes | 80 |
| \(WD ∖ Trauma\) — exclusivos do WhiteDream | 82 |
| \(Trauma ∖ WD\) — exclusivos do Trauma | 56 |
| \(WD ∪ Trauma\) | 218 |
| Conferência: 80 + 82 + 56 = 218 = \|união\| | OK |

> A contagem anterior (162 × 127, ∩ 80, diferenças 82/47, união 209) estava errada: a regex capturava a palavra-chave `struct` de `record struct CultAssignedEvent` como se fosse um tipo e perdia o tipo real. Agora `record struct X` é extraído como `X`, e a pseudopalavra `struct` não entra na lista.

### Conjuntos de IDs de protótipo

- \(WD ∩ Trauma\) = **vazio** (123 e 115 IDs, interseção 0); \(WD ∪ Trauma\) = 238 IDs.
- A interseção zero significa apenas que os **IDs** foram desambiguados na PR #13. Não significa que as funcionalidades sejam distintas: `WhiteDreamActionBloodCultTeleport` (`WhiteDream/Entities/Actions/cultists.yml`) e `ActionBloodCultTeleport` (`_Trauma/BloodCult/Actions/spells.yml`) são IDs diferentes para a mesma magia Teleport de runa.
- Esses totais são o **limite superior do inventário**, não uma estimativa de trabalho de portabilidade.

## 2. Código C#

### Tipos em ambos os lados (80)

`ApocalypseRuneDoAfter`, `ApocalypseRuneVisuals`, `BloodBoilProjectileComponent`, `BloodBoilProjectileSystem`, `BloodCultEmpoweredComponent`, `BloodCultEmpoweredSystem`, `BloodCultLeaderComponent`, `BloodCultRuleComponent`, `BloodCultRuleSystem`, `BloodCultShacklesEvent`, `BloodCultSpellsSystem`, `BloodCultTeleportEvent`, `BloodCultTeleportSpellSystem`, `BloodCultTwistedConstructionEvent`, `BloodCultistComponent`, `BloodRitesAuraComponent`, `BloodRitesExtractDoAfterEvent`, `BloodRitesMessage`, `BloodRitesSystem`, `BloodRitesUiKey`, `BloodSpearRecalledEvent`, `ConstructComponent`, `ConstructShellComponent`, `ConstructShellSystem`, `ConstructSystem`, `ConstructVisualsState`, `CultItemComponent`, `CultItemSystem`, `CultRuneApocalypseComponent`, `CultRuneApocalypseSystem`, `CultRuneBloodBoilComponent`, `CultRuneBloodBoilSystem`, `CultRuneEmpowerComponent`, `CultRuneEmpowerSystem`, `CultRuneOfferingComponent`, `CultRuneOfferingSystem`, `CultRuneRendingComponent`, `CultRuneRendingSystem`, `CultRuneReviveComponent`, `CultRuneReviveSystem`, `CultRuneSummonComponent`, `CultRuneSummonSystem`, `CultRuneTeleportComponent`, `CultRuneTeleportSystem`, `CultStage`, `CultWinCondition`, `GenericCultVisuals`, `KillTargetCultComponent`, `KillTargetCultSystem`, `NameSelectedMessage`, `NameSelectorBUI`, `NameSelectorUiKey`, `PentagramComponent`, `PentagramKey`, `PylonComponent`, `PylonSystem`, `PylonVisuals`, `RendingRuneDoAfter`, `RendingRuneVisuals`, `RuneDrawerBUI`, `RuneDrawerBuiKey`, `RuneDrawerComponent`, `RuneDrawerSelectedMessage`, `RuneEraseDoAfterEvent`, `RunedDoorComponent`, `RunedDoorSystem`, `ShuttleCurseComponent`, `ShuttleCurseSystem`, `SoulShardComponent`, `SoulShardSystem`, `SoulShardVisualState`, `SummonEquipmentEvent`, `TeleportActionDoAfterEvent`, `TimedFactoryComponent`, `TimedFactorySystem`, `TwistedConstructionDoAfterEvent`, `TwistedConstructionSystem`, `TwistedConstructionTargetComponent`, `VeilShifterComponent`, `VeilShifterSystem`

> Mesmo nome, namespaces diferentes. É por aqui que vem a confusão de `Loc.GetString`: o código de um lado e a chave do outro têm a mesma string. Inclui `RuneDrawerComponent`, `PentagramComponent`, `PylonComponent`, `PylonSystem`, `ShuttleCurseComponent`, `SoulShardComponent` e `TimedFactoryComponent`.

### Tipos exclusivos do WhiteDream (82)

`AfterRunePlaced`, `AlignPylonConstruction`, `BaseCultSpellComponent`, `BeforeRepulseEvent`, `BloodBeamChargeDoAfterEvent`, `BloodBeamComponent`, `BloodBeamProjectileComponent`, `BloodBeamSystem`, `BloodCultBarrierComponent`, `BloodCultBarrierSystem`, `BloodCultChatSystem`, `BloodCultCommuneBoundUserInterface`, `BloodCultCommuneBuiState`, `BloodCultCommuneEvent`, `BloodCultCommuneSendMessage`, `BloodCultCommuneSystem`, `BloodCultCommuneUiKey`, `BloodCultCommuneWindow`, `BloodCultConstructionComponent`, `BloodCultConstructionMenuBoundUserInterface`, `BloodCultConstructionSelectedMessage`, `BloodCultConstructionSystem`, `BloodCultConstructionUiKey`, `BloodCultDamage`, `BloodCultEldritchPulseEvent`, `BloodCultEmpEvent`, `BloodCultEyesExamineSystem`, `BloodCultFinalReckoningDoAfterEvent`, `BloodCultFinalReckoningEvent`, `BloodCultLeaderSpellsSystem`, `BloodCultMarkComponent`, `BloodCultMarkTargetEvent`, `BloodCultNarsieSummoned`, `BloodCultPhasedComponent`, `BloodCultRemoveSpellsEvent`, `BloodCultRiftComponent`, `BloodCultRiftSetupSystem`, `BloodCultRiftSystem`, `BloodCultSelectSpellsEvent`, `BloodCultShacklesDoAfterEvent`, `BloodCultSpellsHolderComponent`, `BloodCultStudyVeilEvent`, `BloodCultStunEvent`, `BloodCultVisualLayers`, `BloodCultistSystem`, `BloodGazeChargeDoAfterEvent`, `BloodRiteChantComponent`, `BloodRitesDrainDoAfterEvent`, `BloodRitesUi`, `BloodRitesUiState`, `BloodSpearComponent`, `BloodSpearSystem`, `ConstructActionsSystem`, `CreateSpeellDoAfterEvent`, `CultPlaceTileEntityEvent`, `CultPowerPoolPrototype`, `CultRuneBarrierComponent`, `CultRuneBarrierSystem`, `CultRuneBaseComponent`, `CultRuneBaseSystem`, `DrawRuneDoAfter`, `FinalSummoningRuneComponent`, `PhaseShiftEvent`, `PylonVisualizerSystem`, `RendingRunePlacementMarkerComponent`, `RendingSite`, `RepulseComponent`, `RepulseOnTouchComponent`, `RepulseSystem`, `ReviveRuneChargesProviderComponent`, `RuneDrawerMenuState`, `RuneDrawerSystem`, `RuneSelectorPrototype`, `SharedBloodCultConstructionSystem`, `ShuttleCurseProviderComponent`, `SummonNarsieObjectiveComponent`, `SummonNarsieObjectiveSystem`, `TryInvokeCultRuneEvent`, `VoidTorchComponent`, `VoidTorchSystem`, `WhetstoneComponent`, `WhetstoneSystem`

### Tipos exclusivos do Trauma (56)

`ActivePylonComponent`, `ArtificerHealComponent`, `ArtificerHealSystem`, `BloodCultCombatMarkComponent`, `BloodCultCombatMarkKey`, `BloodCultCombatMarkOverlaySystem`, `BloodCultDeconvertComponent`, `BloodCultDeconvertSystem`, `BloodCultDispelComponent`, `BloodCultDispelSystem`, `BloodCultExamineComponent`, `BloodCultExamineSystem`, `BloodCultMemberComponent`, `BloodCultNarsieSummonedEvent`, `BloodCultSacrificedEvent`, `BloodCultSpellsComponent`, `BloodCultSystem`, `BloodCultTargetComponent`, `BloodCultTransmutedEvent`, `BloodOrbComponent`, `BloodOrbSystem`, `BloodRitesBUI`, `BloodRitesDrainEvent`, `BloodRitesItemCreatedEvent`, `BloodRunePrototype`, `ClientBloodCultSystem`, `ClientCultRuneApocalypseSystem`, `ClientCultRuneReviveSystem`, `ClientShuttleCurseSystem`, `ClientSoulShardSystem`, `CreateSpellDoAfterEvent`, `CultAssignedEvent`, `CultEffectRuneComponent`, `CultEffectRuneSystem`, `CultNetworkingSystem`, `CultRuneComponent`, `CultRuneDrawingComponent`, `CultRuneSystem`, `CultSpellComponent`, `CultSpellSelectedMessage`, `CultSpellsBUI`, `CultSpellsUiKey`, `CultTargetAssignedEvent`, `CultTeleportActionComponent`, `DrawRuneDoAfterEvent`, `NameSelectorWindow`, `NarSieObjectiveComponent`, `NarSieObjectiveSystem`, `PurgeStomachHolywaterEvent`, `RuneInvokeEvent`, `RunePlacedEvent`, `ServerBloodCultSystem`, `ServerCultRuneApocalypseSystem`, `ServerCultRuneReviveSystem`, `ServerShuttleCurseSystem`, `ServerSoulShardSystem`

## 3. Protótipos e presets

123 IDs no WhiteDream, 115 no Trauma, interseção zero. Exemplos:

- **WhiteDream:** `ActionBloodCultCommune`, `ActionPhaseShift`, `BloodBeamAura`, `BloodCultRift`, `CultRuneBase`, `CultRuneFinalSummoning`.
- **Trauma:** `ActionWraithJaunt`, `ActionBloodCultBloodRites`, `ActionBloodCultEmp`, `ActionBloodCultShadowShackles`, `BaseBloodCult`, `BaseMindRoleBloodCult`.

Presets e alias `bloodcult` (fonte versionada): `Resources/Prototypes/WhiteDream/game_presets.yml` (`id: WhiteDreamBloodCult`, `- bloodcult`) e `Resources/Prototypes/_Trauma/BloodCult/game_presets.yml` (`id: BloodCult`, `- bloodcult`).

> Não há fonte versionada para a lista de presets exibida pelo servidor em runtime; este documento não afirma nada sobre essa lista.

## 4. Assets

Comparação por SHA-256 do **conteúdo** dos arquivos:

| Tipo | Hashes idênticos | Arquivos sem contraparte byte-idêntica (WD) | Arquivos sem contraparte byte-idêntica (Trauma) |
|---|---:|---:|---:|
| Texturas (`.png`/`.json`) | 165 | 49 | 30 |
| Áudios (`.ogg`) | 14 | 5 | 1 |

`blood_cult_greeting.ogg` aparece na coluna dos dois lados porque os hashes diferem — é o mesmo **nome**, conteúdo diferente. Os outros áudios exclusivos do WhiteDream são `dimensional_rend.ogg`, `resonator_blast.ogg`, `tear_of_veil.ogg` e `wand_teleport.ogg`.

## 5. “Phase Shift” existe nos dois lados

- WhiteDream: `ActionPhaseShift` em `Resources/Prototypes/WhiteDream/Entities/Actions/cultists.yml:454-471` usa `!type:PhaseShiftEvent`, cooldown 30 e `SpeakOnAction` (`cult-spell-chant-phase-shift`).
- Trauma: `ActionWraithJaunt` em `Resources/Prototypes/_Trauma/BloodCult/Actions/constructs.yml:123-139` tem `name: Phase Shift`, usa `!type:PolymorphSpellEvent` com `protoId: WraithJaunt` e cooldown 41.

> Manter o Trauma **não elimina a capacidade** de atravessar paredes com esse nome; muda a implementação.

## 6. Como decidir

**Manter Trauma** — prós: é o upstream, alinhado com a política de sync da PR #18 e com a escolha implícita da PR #19 (chaves sem prefixo ficaram com ele); menos conflitos nos próximos syncs. Contras: perde `commune`, `eldritch pulse`, rift, blood beam, a versão `PhaseShiftEvent` e os áudios sem contraparte idêntica.

**Manter WhiteDream** — prós: é o culto que já estava na Oblivion antes do sync; preserva as features exclusivas. Contras: os 56 tipos e 115 protótipos do Trauma viram código a manter contra upstream; o prefixo `wd-` vira contrato permanente; cada sync do Trauma traz de volta os arquivos removidos.

**Fundir** — manter uma base e portar as exclusivas da outra. Os números 82/56 tipos, 49/30 texturas, 5/1 áudios e 123/115 protótipos são **limites superiores do inventário**, não contagem de trabalho: IDs diferentes podem representar a mesma funcionalidade (ex.: teleport de runa). A estimativa real exige agrupar por feature antes de decidir.

## 7. Riscos observados

- `Resources/Locale/en-US/_Trauma/set-selector-menu.ftl` é um **diretório**, não arquivo; contém `selectable-sets.ftl`.
- `blood-cult-deconverted-message-self` e `blood-cult-deconverted-message-others` são usadas em `Content.Trauma.Shared/BloodCult/Deconvert/BloodCultDeconvertSystem.cs` e não têm definição pt-BR.
- Existe um terceiro diretório `Resources/Textures/_Whiskey/BloodCult`.

## 8. Correções aplicadas após as revisões do CodeRabbit

### 8.1 Rodada 1 — review `pullrequestreview-6343736396` (head `87266b0`)

| # | Achado | Evidência | Correção |
|---|---|---|---|
| 1 | `RuneDrawerComponent` e `PentagramComponent` listadas como exclusivas do Trauma | Definidas em `Content.Shared/WhiteDream/BloodCult/` **e** `Content.Trauma.Shared/BloodCult/`; a lista dizia 76 mas tinha 69 entradas | Varredura ampliada para Server+Shared+Client; passaram a constar na interseção |
| 2 | `CultRuneBase` atribuído ao Trauma | Definição em `WhiteDream/Entities/Objects/Runes/cult.yml:2`; regex de ID inconsistente | Regex única `^\s*(-\s*)?id:`; exemplo corrigido |
| 3 | Referência a `Docs/obliviontestes.md`, não versionado | Arquivo existe só no worktree local | Trocado por fonte versionada (ver rodada 2) |
| 4 | “Phase Shift” descrita como perdida | Trauma tem `ActionWraithJaunt` com `name: Phase Shift` | Seção 5 descreve as duas implementações |
| 5 | Checker não lia YAML sem aspas | `issuers.yml:3` e `alerts.yml:5` | `YAML_SCALAR` aceita plain, aspas simples e duplas |
| 6 | Checker descartava prefixo dinâmico sem `wd-` | `Content.Trauma.Server/.../BloodCultRuleSystem.cs:125` | `dynamic_prefix()` inclui `blood-cult-condition-` |
| 7 | Checker aceitava qualquer chave com o prefixo | Remover só `-win` de ambos passava | `expected_dynamic_keys()` valida cada sufixo |

### 8.2 Rodada 2 — re-revisão no head `7e5c897` (4 apontamentos, incluindo 2 reabertos)

| # | Achado do CodeRabbit | Confirmação | Correção neste documento |
|---|---|---|---|
| 8 | `struct` é palavra-chave, não tipo: `record struct CultAssignedEvent` foi mal extraído (`BloodCultSystem.cs:251`); thread reaberta | Confirmado. A regex antiga capturava `struct` e perdia `CultAssignedEvent` | Extração passou a usar `record\s+(class\|struct)\|class\|struct\|...`. Novos totais: 162 × 136, ∩ 80, exclusivas 82/56, união 218 |
| 9 | Referência a `Docs/obliviontestes.md` ainda não verificável na revisão `87266b0`; mind roles não são presets | Confirmado. O CodeRabbit apontou `game_presets.yml` dos dois lados | Seção 3 cita os dois `game_presets.yml` e remove qualquer afirmação sobre a lista em runtime |
| 10 | `blood_cult_greeting.ogg` tem hashes diferentes; dizer que os áudios são byte-idênticos engana | Confirmado: `5dc994…` (WD) × `cbad9a…` (Trauma) | Resumo e seção 4 deixam claro que só **parte** dos assets é idêntica e explicam a coluna “sem contraparte byte-idêntica” |
| 11 | 123/115 IDs distintos não provam que todos precisam ser portados; teleport tem IDs diferentes mas mesma função | Confirmado: `WhiteDreamActionBloodCultTeleport` e `ActionBloodCultTeleport` existem | Seção 3 e 6 passam a chamar os totais de **limite superior do inventário**, com o exemplo do teleport |

> O comentário ancorado na linha 50 (id `4923977448`) veio sem texto e foi tratado em conjunto com o achado 10, que aponta a mesma tabela de assets.

### 8.3 Verificação automatizada

| Cenário | Resultado |
|---|---|
| Estado atual do repositório | `python3 Tools/check_ftl_duplicates.py` → exit 0 |
| YAML `name: wd-objective-issuer-blood-cult` sem aspas, chave removida de ambos | exit 1, aponta o `.yml` |
| `blood-cult-condition-win` removida só do pt-BR | exit 1 (`Chave dinamica ausente em pt-BR`) |
| `wd-blood-cult-condition-win` removida de ambos | exit 1 (ausente nos dois idiomas) |

### 8.4 CI no head `7e5c897`

O job **Locale keys** passou ([run 49457169786](https://github.com/Oblivion-Station/Oblivion-Station-14/actions/runs/49457169786/job/152244983624)). Os jobs `Build & Test Debug` e `test-gamerules` falharam no run 49457169843, mas **não são atribuíveis a estas mudanças**: o commit anterior `87266b0` teve ambos verdes, e este commit altera apenas `Tools/check_ftl_duplicates.py` e este documento (.py/.md), sem tocar em código C#, prototypes ou locale. Recomenda-se re-executar esses dois jobs antes de mesclar.


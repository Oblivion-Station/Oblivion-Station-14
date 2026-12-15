# Inventário comparativo: Blood Cult (WhiteDream × Trauma)

> Documento de apoio à decisão sobre qual implementação manter. Contagens recalculadas com escopo e regex consistentes na PR #19. Nenhum arquivo de jogo foi removido. A seção 8 registra os erros encontrados pelo CodeRabbit e as correções aplicadas.

## 1. Resumo executivo

O sync da PR #13 trouxe uma implementação completa do Blood Cult do Trauma para um fork que já tinha a do WhiteDream. Elas são **paralelas, não complementares**: classes com o mesmo nome em namespaces diferentes, texturas e áudios byte-idênticos, e dois gamerules/presets independentes (`BloodCult` e `WhiteDreamBloodCult`).

| Aspecto | WhiteDream | Trauma |
|---|---:|---:|
| Arquivos C# (Server + Shared + Client) | 116 (76 + 29 + 11) | 100 (79 + 10 + 11) |
| Classes distintas | 162 | 127 |
| Classes em ambos | 80 | 80 |
| Classes exclusivas | 82 | 47 |
| Protótipos (IDs) | 123 | 115 |
| Arquivos de textura | 222 | 203 |
| Arquivos de áudio | 19 | 15 |
| Arquivos `.ftl` (en-US, nas pastas do culto) | 12 | 15 |

### Conjuntos de classes — interseção, união e diferença

| Operação | Cardinalidade |
|---|---:|
| \(WD ∩ Trauma\) — mesmos nomes, namespaces diferentes | 80 |
| \(WD ∖ Trauma\) — exclusivas do WhiteDream | 82 |
| \(Trauma ∖ WD\) — exclusivas do Trauma | 47 |
| \(WD ∪ Trauma\) | 209 |
| Conferência: \|interseção\| + \|WD∖T\| + \|T∖WD\| = 80+82+47 = 209 = \|união\| 209 | OK |

### Conjuntos de IDs de protótipo

- \(WD ∩ Trauma\) = **vazio** (123 e 115 IDs, interseção 0).
- \(WD ∖ Trauma\) = 123 IDs; \(Trauma ∖ WD\) = 115 IDs; \(WD ∪ Trauma\) = 238 IDs.
- A interseção zero é real: a desambiguação da PR #13 renomeou os IDs de um dos lados. **Atenção:** o inventário anterior listava `CultRuneBase` como Trauma; sua definição está em `Resources/Prototypes/WhiteDream/Entities/Objects/Runes/cult.yml:2`.

## 2. Código C#

### Classes em ambos os lados (80)

`ApocalypseRuneDoAfter`, `ApocalypseRuneVisuals`, `BloodBoilProjectileComponent`, `BloodBoilProjectileSystem`, `BloodCultEmpoweredComponent`, `BloodCultEmpoweredSystem`, `BloodCultLeaderComponent`, `BloodCultRuleComponent`, `BloodCultRuleSystem`, `BloodCultShacklesEvent`, `BloodCultSpellsSystem`, `BloodCultTeleportEvent`, `BloodCultTeleportSpellSystem`, `BloodCultTwistedConstructionEvent`, `BloodCultistComponent`, `BloodRitesAuraComponent`, `BloodRitesExtractDoAfterEvent`, `BloodRitesMessage`, `BloodRitesSystem`, `BloodRitesUiKey`, `BloodSpearRecalledEvent`, `ConstructComponent`, `ConstructShellComponent`, `ConstructShellSystem`, `ConstructSystem`, `ConstructVisualsState`, `CultItemComponent`, `CultItemSystem`, `CultRuneApocalypseComponent`, `CultRuneApocalypseSystem`, `CultRuneBloodBoilComponent`, `CultRuneBloodBoilSystem`, `CultRuneEmpowerComponent`, `CultRuneEmpowerSystem`, `CultRuneOfferingComponent`, `CultRuneOfferingSystem`, `CultRuneRendingComponent`, `CultRuneRendingSystem`, `CultRuneReviveComponent`, `CultRuneReviveSystem`, `CultRuneSummonComponent`, `CultRuneSummonSystem`, `CultRuneTeleportComponent`, `CultRuneTeleportSystem`, `CultStage`, `CultWinCondition`, `GenericCultVisuals`, `KillTargetCultComponent`, `KillTargetCultSystem`, `NameSelectedMessage`, `NameSelectorBUI`, `NameSelectorUiKey`, `PentagramComponent`, `PentagramKey`, `PylonComponent`, `PylonSystem`, `PylonVisuals`, `RendingRuneDoAfter`, `RendingRuneVisuals`, `RuneDrawerBUI`, `RuneDrawerBuiKey`, `RuneDrawerComponent`, `RuneDrawerSelectedMessage`, `RuneEraseDoAfterEvent`, `RunedDoorComponent`, `RunedDoorSystem`, `ShuttleCurseComponent`, `ShuttleCurseSystem`, `SoulShardComponent`, `SoulShardSystem`, `SoulShardVisualState`, `SummonEquipmentEvent`, `TeleportActionDoAfterEvent`, `TimedFactoryComponent`, `TimedFactorySystem`, `TwistedConstructionDoAfterEvent`, `TwistedConstructionSystem`, `TwistedConstructionTargetComponent`, `VeilShifterComponent`, `VeilShifterSystem`

> Mesmo nome, namespaces diferentes. É por aqui que vem a confusão de `Loc.GetString`: o código de um lado e a chave do outro têm a mesma string. Inclui `RuneDrawerComponent`, `PentagramComponent`, `PylonComponent`, `PylonSystem`, `ShuttleCurseComponent`, `SoulShardComponent` e `TimedFactoryComponent` — antes classificadas como exclusivas do Trauma.

### Classes exclusivas do WhiteDream (82)

`AfterRunePlaced`, `AlignPylonConstruction`, `BaseCultSpellComponent`, `BeforeRepulseEvent`, `BloodBeamChargeDoAfterEvent`, `BloodBeamComponent`, `BloodBeamProjectileComponent`, `BloodBeamSystem`, `BloodCultBarrierComponent`, `BloodCultBarrierSystem`, `BloodCultChatSystem`, `BloodCultCommuneBoundUserInterface`, `BloodCultCommuneBuiState`, `BloodCultCommuneEvent`, `BloodCultCommuneSendMessage`, `BloodCultCommuneSystem`, `BloodCultCommuneUiKey`, `BloodCultCommuneWindow`, `BloodCultConstructionComponent`, `BloodCultConstructionMenuBoundUserInterface`, `BloodCultConstructionSelectedMessage`, `BloodCultConstructionSystem`, `BloodCultConstructionUiKey`, `BloodCultDamage`, `BloodCultEldritchPulseEvent`, `BloodCultEmpEvent`, `BloodCultEyesExamineSystem`, `BloodCultFinalReckoningDoAfterEvent`, `BloodCultFinalReckoningEvent`, `BloodCultLeaderSpellsSystem`, `BloodCultMarkComponent`, `BloodCultMarkTargetEvent`, `BloodCultNarsieSummoned`, `BloodCultPhasedComponent`, `BloodCultRemoveSpellsEvent`, `BloodCultRiftComponent`, `BloodCultRiftSetupSystem`, `BloodCultRiftSystem`, `BloodCultSelectSpellsEvent`, `BloodCultShacklesDoAfterEvent`, `BloodCultSpellsHolderComponent`, `BloodCultStudyVeilEvent`, `BloodCultStunEvent`, `BloodCultVisualLayers`, `BloodCultistSystem`, `BloodGazeChargeDoAfterEvent`, `BloodRiteChantComponent`, `BloodRitesDrainDoAfterEvent`, `BloodRitesUi`, `BloodRitesUiState`, `BloodSpearComponent`, `BloodSpearSystem`, `ConstructActionsSystem`, `CreateSpeellDoAfterEvent`, `CultPlaceTileEntityEvent`, `CultPowerPoolPrototype`, `CultRuneBarrierComponent`, `CultRuneBarrierSystem`, `CultRuneBaseComponent`, `CultRuneBaseSystem`, `DrawRuneDoAfter`, `FinalSummoningRuneComponent`, `PhaseShiftEvent`, `PylonVisualizerSystem`, `RendingRunePlacementMarkerComponent`, `RendingSite`, `RepulseComponent`, `RepulseOnTouchComponent`, `RepulseSystem`, `ReviveRuneChargesProviderComponent`, `RuneDrawerMenuState`, `RuneDrawerSystem`, `RuneSelectorPrototype`, `SharedBloodCultConstructionSystem`, `ShuttleCurseProviderComponent`, `SummonNarsieObjectiveComponent`, `SummonNarsieObjectiveSystem`, `TryInvokeCultRuneEvent`, `VoidTorchComponent`, `VoidTorchSystem`, `WhetstoneComponent`, `WhetstoneSystem`

### Classes exclusivas do Trauma (47)

`ActivePylonComponent`, `ArtificerHealComponent`, `ArtificerHealSystem`, `BloodCultCombatMarkComponent`, `BloodCultCombatMarkKey`, `BloodCultCombatMarkOverlaySystem`, `BloodCultDeconvertComponent`, `BloodCultDeconvertSystem`, `BloodCultDispelComponent`, `BloodCultDispelSystem`, `BloodCultExamineComponent`, `BloodCultExamineSystem`, `BloodCultMemberComponent`, `BloodCultSpellsComponent`, `BloodCultSystem`, `BloodCultTargetComponent`, `BloodOrbComponent`, `BloodOrbSystem`, `BloodRitesBUI`, `BloodRunePrototype`, `ClientBloodCultSystem`, `ClientCultRuneApocalypseSystem`, `ClientCultRuneReviveSystem`, `ClientShuttleCurseSystem`, `ClientSoulShardSystem`, `CreateSpellDoAfterEvent`, `CultEffectRuneComponent`, `CultEffectRuneSystem`, `CultNetworkingSystem`, `CultRuneComponent`, `CultRuneDrawingComponent`, `CultRuneSystem`, `CultSpellComponent`, `CultSpellSelectedMessage`, `CultSpellsBUI`, `CultSpellsUiKey`, `CultTeleportActionComponent`, `DrawRuneDoAfterEvent`, `NameSelectorWindow`, `NarSieObjectiveComponent`, `NarSieObjectiveSystem`, `ServerBloodCultSystem`, `ServerCultRuneApocalypseSystem`, `ServerCultRuneReviveSystem`, `ServerShuttleCurseSystem`, `ServerSoulShardSystem`, `struct`

## 3. Protótipos

123 IDs no WhiteDream, 115 no Trauma, interseção zero. Exemplos:

- **WhiteDream:** `ActionBloodCultCommune`, `ActionPhaseShift`, `BloodBeamAura`, `BloodCultRift`, `CultRuneBase`, `CultRuneFinalSummoning`.
- **Trauma:** `ActionWraithJaunt`, `ActionBloodCultBloodRites`, `ActionBloodCultEmp`, `ActionBloodCultShadowShackles`, `BaseBloodCult`, `BaseMindRoleBloodCult`.

Os presets/rules ficam em `Resources/Prototypes/WhiteDream/Roles/Antags/blood-cultist.yml` (`WhiteDreamBloodCult`, `WhiteDreamBloodCultist`) e `Resources/Prototypes/_Trauma/BloodCult/Roles/Antags/mind_roles.yml` (`BloodCult`).

## 4. Assets

Comparação por SHA-256 do conteúdo dos arquivos:

| Tipo | Hashes idênticos | Exclusivos WhiteDream | Exclusivos Trauma |
|---|---:|---:|---:|
| Texturas (`.png`/`.json`) | 165 | 49 | 30 |
| Áudios (`.ogg`) | 14 | 5 | 1 |

Áudios exclusivos do WhiteDream: `blood_cult_greeting.ogg`, `dimensional_rend.ogg`, `resonator_blast.ogg`, `tear_of_veil.ogg`, `wand_teleport.ogg`.

## 5. “Phase Shift” existe nos dois lados

- WhiteDream: `ActionPhaseShift` em `Resources/Prototypes/WhiteDream/Entities/Actions/cultists.yml:454-471` usa `!type:PhaseShiftEvent`, cooldown 30 e `SpeakOnAction` (`cult-spell-chant-phase-shift`).
- Trauma: `ActionWraithJaunt` em `Resources/Prototypes/_Trauma/BloodCult/Actions/constructs.yml:123-139` tem `name: Phase Shift`, usa `!type:PolymorphSpellEvent` com `protoId: WraithJaunt` e cooldown 41.

> Manter o Trauma **não elimina a capacidade** de atravessar paredes com esse nome; muda a implementação.

## 6. Como decidir

**Manter Trauma** — prós: é o upstream, alinhado com a política de sync da PR #18 e com a escolha implícita da PR #19 (chaves sem prefixo ficaram com ele); menos conflitos nos próximos syncs. Contras: perde `commune`, `eldritch pulse`, rift, blood beam, 5 áudios exclusivos e a versão `PhaseShiftEvent` da habilidade.

**Manter WhiteDream** — prós: é o culto que já estava na Oblivion antes do sync; preserva as features exclusivas. Contras: as 47 classes e 115 protótipos do Trauma viram código a manter contra upstream; o prefixo `wd-` vira contrato permanente; cada sync do Trauma traz de volta os arquivos removidos.

**Fundir** — manter uma base e portar as exclusivas da outra. Custo estimado: 82 classes do WhiteDream ou 47 do Trauma, mais 49/30 texturas e 5/1 áudios exclusivos, mais 123/115 protótipos de cada lado.

## 7. Riscos observados

- `Resources/Locale/en-US/_Trauma/set-selector-menu.ftl` é um **diretório**, não arquivo; contém `selectable-sets.ftl`.
- `blood-cult-deconverted-message-self` e `blood-cult-deconverted-message-others` são usadas em `Content.Trauma.Shared/BloodCult/Deconvert/BloodCultDeconvertSystem.cs` e não têm definição pt-BR.
- Existe um terceiro diretório `Resources/Textures/_Whiskey/BloodCult`.

## 8. Correções aplicadas aos achados do CodeRabbit

O review em `pullrequestreview-6343736396` apontou 7 problemas. Todos foram confirmados e corrigidos:

| # | Achado | Evidência | Correção |
|---|---|---|---|
| 1 | `RuneDrawerComponent` e `PentagramComponent` listadas como exclusivas do Trauma | Definidas em `Content.Shared/WhiteDream/BloodCult/` **e** `Content.Trauma.Shared/BloodCult/`; a lista dizia 76 mas tinha 69 entradas | Varredura ampliada para Server+Shared+Client; tornadas parte da interseção; totais recalculados |
| 2 | `CultRuneBase` atribuído ao Trauma | Definição em `WhiteDream/Entities/Objects/Runes/cult.yml:2`; regex de ID inconsistente entre os lados fez o ID aparecer nas duas listas | Regex única `^\s*(-\s*)?id:`; `CultRuneBase` removido do exemplo do Trauma |
| 3 | Referência a `Docs/obliviontestes.md`, arquivo nãoversionado | Arquivo existe só no worktree local, não no commit analisado | Trocada pelos dois `.yml` de mind role que definem os presets |
| 4 | “Phase Shift” descrita como perdida | Trauma define `ActionWraithJaunt` com `name: Phase Shift` | Seção 5 descreve as duas implementações e a diferença |
| 5 | Checker não lia referências YAML sem aspas | `issuers.yml:3` e `alerts.yml:5` usam `name:/description:` sem aspas | `YAML_SCALAR` aceita valores plain e aspas simples/duplas; teste negativo confirma |
| 6 | Checker descartava prefixo dinâmico sem `wd-` | `Content.Trauma.Server/BloodCult/Gamerule/BloodCultRuleSystem.cs:125` constrói `blood-cult-condition-{...}` | `dynamic_prefix()` inclui prefixos cujas chaves concretas estão em `DISPUTED_KEYS` |
| 7 | Checker aceitava qualquer chave com o prefixo | Remover só `wd-blood-cult-condition-win` de ambos passava no check | `expected_dynamic_keys()` valida cada sufixo conhecido individualmente |

### Verificação dos testes negativos

| Cenário | Resultado |
|---|---|
| Estado atual do repositório | exit 0 — `Nenhuma chave Fluent duplicada ou orfa.` |
| `name: wd-objective-issuer-blood-cult` sem aspas, chave removida de ambos | exit 1 — ausente em en-US e pt-BR (detectado no `.yml`) |
| `blood-cult-condition-win` removida só do pt-BR | exit 1 — `Chave dinamica ausente em pt-BR` |
| `wd-blood-cult-condition-win` removida de ambos | exit 1 — ausente nos dois idiomas |


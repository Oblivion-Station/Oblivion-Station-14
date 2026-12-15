# Inventário comparativo: Blood Cult (WhiteDream × Trauma)

> Documento de apoio à decisão sobre qual implementação manter. Gerado a partir do head da PR #19. Nenhum arquivo de jogo foi removido.

## 1. Resumo executivo

O sync da PR #13 trouxe uma implementação completa do Blood Cult do Trauma para um fork que já tinha a do WhiteDream. Elas são **paralelas, não complementares**: classes com os mesmos nomes em namespaces diferentes, 165 texturas e 14 áudios byte-idênticos, e dois gamerules/presets independentes (`BloodCult` e `WhiteDreamBloodCult`).

| Aspecto | WhiteDream | Trauma |
|---|---:|---:|
| Arquivos C# na pasta do culto | 76 | 89 (79 Shared + 10 Server) |
| Classes distintas extraídas | 81 | 116 |
| Classes com nome igual no outro lado | 36 | 36 |
| Protótipos (IDs) | 115 | 115 |
| Arquivos de textura | 222 | 203 |
| Arquivos de áudio | 19 | 15 |
| Arquivos `.ftl` (en-US) | 12 | 15 |

## 2. Código C#

### Classes exclusivas do WhiteDream (37)

`AfterRunePlaced`, `BaseCultSpellComponent`, `BloodBeamComponent`, `BloodBeamProjectileComponent`, `BloodBeamSystem`, `BloodCultBarrierComponent`, `BloodCultBarrierSystem`, `BloodCultChatSystem`, `BloodCultCommuneSystem`, `BloodCultEyesExamineSystem`, `BloodCultLeaderSpellsSystem`, `BloodCultNarsieSummoned`, `BloodCultPhasedComponent`, `BloodCultRiftComponent`, `BloodCultRiftSetupSystem`, `BloodCultRiftSystem`, `BloodCultSpellsHolderComponent`, `BloodRiteChantComponent`, `BloodSpearComponent`, `BloodSpearSystem`, `ConstructActionsSystem`, `CultRuneBarrierComponent`, `CultRuneBarrierSystem`, `CultRuneBaseComponent`, `CultRuneBaseSystem`, `FinalSummoningRuneComponent`, `RendingRunePlacementMarkerComponent`, `RendingSite`, `ReviveRuneChargesProviderComponent`, `RuneDrawerSystem`, `ShuttleCurseProviderComponent`, `SummonNarsieObjectiveComponent`, `SummonNarsieObjectiveSystem`, `TryInvokeCultRuneEvent`, `VoidTorchSystem`, `WhetstoneComponent`, `WhetstoneSystem`.

### Classes exclusivas do Trauma (76)

`ActivePylonComponent`, `ApocalypseRuneDoAfter`, `ApocalypseRuneVisuals`, `ArtificerHealComponent`, `ArtificerHealSystem`, `BloodCultCombatMarkComponent`, `BloodCultCombatMarkKey`, `BloodCultDeconvertComponent`, `BloodCultDeconvertSystem`, `BloodCultDispelComponent`, `BloodCultDispelSystem`, `BloodCultExamineComponent`, `BloodCultExamineSystem`, `BloodCultLeaderComponent`, `BloodCultMemberComponent`, `BloodCultShacklesEvent`, `BloodCultSpellsComponent`, `BloodCultSystem`, `BloodCultTargetComponent`, `BloodCultTeleportEvent`, `BloodCultTwistedConstructionEvent`, `BloodCultistComponent`, `BloodOrbComponent`, `BloodOrbSystem`, `BloodRitesExtractDoAfterEvent`, `BloodRitesMessage`, `BloodRitesUiKey`, `BloodRunePrototype`, `BloodSpearRecalledEvent`, `ConstructComponent`, `ConstructVisualsState`, `CreateSpellDoAfterEvent`, `CultEffectRuneComponent`, `CultEffectRuneSystem`, `CultItemComponent`, `CultItemSystem`, `CultNetworkingSystem`, `CultRuneComponent`, `CultRuneDrawingComponent`, `CultRuneSystem`, `CultSpellComponent`, `CultSpellSelectedMessage`, `CultSpellsUiKey`, `CultTeleportActionComponent`, `DrawRuneDoAfterEvent`, `GenericCultVisuals`, `NameSelectedMessage`, `NameSelectorUiKey`, `NarSieObjectiveComponent`, `NarSieObjectiveSystem`, `PentagramComponent`, `PentagramKey`, `PylonComponent`, `PylonVisuals`, `RendingRuneDoAfter`, `RendingRuneVisuals`, `RuneDrawerBuiKey`, `RuneDrawerComponent`, `RuneDrawerSelectedMessage`, `RuneEraseDoAfterEvent`, `RunedDoorComponent`, `RunedDoorSystem`, `ServerBloodCultSystem`, `ServerCultRuneApocalypseSystem`, `ServerCultRuneReviveSystem`, `ServerShuttleCurseSystem`, `ServerSoulShardSystem`, `SoulShardVisualState`, `struct`.

### Classes com o mesmo nome nos dois lados (40)

`BloodBoilProjectileComponent`, `BloodBoilProjectileSystem`, `BloodCultEmpoweredComponent`, `BloodCultEmpoweredSystem`, `BloodCultRuleComponent`, `BloodCultRuleSystem`, `BloodCultSpellsSystem`, `BloodCultTeleportSpellSystem`, `BloodRitesAuraComponent`, `BloodRitesSystem`, `ConstructShellComponent`, `ConstructShellSystem`, `ConstructSystem`, `CultRuneApocalypseComponent`, `CultRuneApocalypseSystem`, `CultRuneBloodBoilComponent`, `CultRuneBloodBoilSystem`, `CultRuneEmpowerComponent`, `CultRuneEmpowerSystem`, `CultRuneOfferingComponent`, `CultRuneOfferingSystem`, `CultRuneRendingComponent`, `CultRuneRendingSystem`, `CultRuneReviveComponent`, `CultRuneReviveSystem`, `CultRuneSummonComponent`, `CultRuneSummonSystem`, `CultRuneTeleportComponent`, `CultRuneTeleportSystem`, `CultStage`, `CultWinCondition`, `KillTargetCultComponent`, `KillTargetCultSystem`, `PylonSystem`, `ShuttleCurseComponent`, `ShuttleCurseSystem`, `SoulShardComponent`, `SoulShardSystem`, `TimedFactoryComponent`, `TimedFactorySystem`.

> Mesmo nome, namespaces diferentes. É por aqui que vem a confusão de `Loc.GetString`: o código de um lado e a chave do outro têm a mesma string.

## 3. Protótipos

115 IDs em cada lado, **interseção zero** (a desambiguação da PR #13 renomeou tudo). Exemplos representativos:

- **WhiteDream:** `ActionBloodCultCommune`, `ActionBloodCultEldritchPulse`, `ActionBloodCultFinalReckoning`, `ActionPhaseShift`, `BloodBeamAura`, `BloodCultPowers`, `BloodCultRift`, `CrossbowBloodCult`, `CultRuneBase`, `CultRuneFinalSummoning`.
- **Trauma:** `ActionArtificerGreaterConjuration`, `ActionBloodCultBloodRites`, `ActionBloodCultEmp`, `ActionBloodCultShadowShackles`, `ActionWraithJaunt`, `BaseBloodCult`, `BaseBloodCultRule`, `BaseMindRoleBloodCult`, `CultRuneBase`.

## 4. Assets

Comparação por SHA-256 do conteúdo dos arquivos:

| Tipo | Idênticos | Exclusivos WhiteDream | Exclusivos Trauma |
|---|---:|---:|---:|
| Texturas (`.png`/`.json`) | 165 hashes | 49 arquivos | 30 arquivos |
| Áudios (`.ogg`) | 14 hashes | 5 | 1 |

Áudios exclusivos do WhiteDream: `blood_cult_greeting.ogg`, `dimensional_rend.ogg`, `resonator_blast.ogg`, `tear_of_veil.ogg`, `wand_teleport.ogg`. Texturas exclusivas incluem `eldritch_pulse`, `gauntlet_echo`, `lesser_construct`, `commune` e variações de `cult_hud`.

## 5. Gamerules e presets

- WhiteDream: `WhiteDreamBloodCult` (rule), `WhiteDreamBloodCultist` (mind role), objective issuer `WhiteDreamBloodCult`.
- Trauma: `BloodCult` (rule/preset), `BaseMindRoleBloodCult`, objective issuer sem prefixo.
- Ambos aparecem na lista de presets do servidor (`Docs/obliviontestes.md:439`) e ambos têm o alias `bloodcult`.

## 6. Como decidir

**Manter Trauma** — prós: é o upstream, alinhado com a política de sync da PR #18 e com a escolha implícita da PR #19 (chaves sem prefixo ficaram com ele); menos conflitos nos próximos syncs. Contras: perde `commune`, `phase shift`, `eldritch pulse`, rift, blood beam e 5 áudios exclusivos.

**Manter WhiteDream** — prós: é o culto que já estava na Oblivion antes do sync; preserva as features exclusivas acima. Contras: as 76 classes do Trauma viram código a manter contra upstream; o prefixo `wd-` vira contrato permanente; cada sync do Trauma traz de volta os arquivos removidos.

**Fundir** — manter uma base e portar as exclusivas da outra. Custo estimado: 37 classes do WhiteDream ou 76 do Trauma, mais 49/30 texturas e 5/1 áudios exclusivos, mais 115 protótipos de cada lado.

## 7. Riscos observados durante o mapeamento

- `Resources/Locale/en-US/_Trauma/set-selector-menu.ftl` é um **diretório**, não arquivo; contém `selectable-sets.ftl`. O carregador de locale pode não encontrar esse `.ftl` se não varrer recursivamente. Fora do escopo da PR #19, mas vale corrigir.
- As chaves `blood-cult-deconverted-message-self` e `blood-cult-deconverted-message-others` são usadas em `Content.Trauma.Shared/BloodCult/Deconvert/BloodCultDeconvertSystem.cs` e não têm definição pt-BR (o novo checker não as acusa porque não são namespace em disputa).
- Há um terceiro diretório `Resources/Textures/_Whiskey/BloodCult` além dos dois mapeados aqui.

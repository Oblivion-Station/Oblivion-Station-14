# Diário de manutenção

## 2026-12-09

- Clone completo de `Axelthebat/Oblivion-Station-14` em `/home/axel/projects/Oblivion-Station-14` (75.000 arquivos, ~3,2 GB, HDD).
- Token de acesso usado apenas em header temporário; nada persistido em `.git/config` (verificado: 0 ocorrências).
- Remotes `whiskey` e `upstream` adicionados ao clone.
- Fase 1 (reconhecimento) executada: ver `RECON-REPORT.md`.
- Comparações medidas via API do GitHub: idêntico ao Whiskey/master; 1073 commits atrás do Trauma (422 à frente; merge base `5d8ad0ff6a58`).
- CI verificada: Actions habilitado, 20 workflows com YAML válido, **0 execuções** até agora.
- Licenças: `LICENSES/` presente (AGPL-3.0-or-later, MIT); **`LICENSE` raiz ausente**.
- Documentação de manutenção inicial criada em `Docs/Maintenance/`.
- Criado `.coderabbit.yaml` com schema V3 (perfil assertive, auto review em PRs contra `master`, yamllint/actionlint/markdownlint). O app CodeRabbit ainda precisa ser instalado no repositório pelo usuário, e o acesso ao V3 habilitado na conta.

### Pendências imediatas

- Configurar CodeRabbit v3 (`.coderabbit.yaml`) e instalar o app no GitHub (ação do usuário).
- Primeira execução controlada da CI (requer push autorizado).
- Fase 2: auditoria de issues/PRs do Whiskey.

## 2026-12-09 - Fase 2 iniciada

- Inventário completo do Whiskey via API: **3 issues**, **130 PRs** (97 mergeadas, 33 fechadas sem merge, 0 abertas).
- As 97 PRs mergeadas já estão todas no histórico local (verificado por ancestralidade: `git merge-base --is-ancestor <merge_commit_sha> master` = 0 para todas).
- `PULL-REQUESTS-AUDIT.md` e `ISSUES-AUDIT.md` preenchidos com o inventário.
- Dados brutos: `/home/axel/.local/share/oblivion-station/whiskey/` (issues-all.json, pulls-all.json, closed-details.json).
- PRs prioritárias para análise: #50 (jogo de cartas), #106 (CodeRabbit), #53 (build), #100 (engine), #49 (engine client/server).
- Issue com correção imediata: #116 (7 arquivos temporários de tradução no master - ainda presentes).

## 2026-12-09 - Análise das PRs prioritárias (#50, #53, #106)

- **#53** (fix de analisador): já incorporada ao master atual - o teste usa `ProtoId<T>`; descartada.
- **#106** (CodeRabbit do Whiskey): regras úteis (pt-BR, tom, path_filters de forks herdados); adaptar subconjunto para o schema V3 em PR `ci/coderabbit-rules`.
- **#50** (jogo de cartas do RMC-14): 76 arquivos, 0 sistemas de cartas no Oblivion atual; não importar diretamente - Fase 6 vem do X3R0TH com auditoria de licença.
- Segunda revisão do CodeRabbit na PR #2 concluída: 3 achados documentais no total, todos tratados (verificação de ancestralidade com `merge-base --is-ancestor`; etapa de triagem; comparação com Oblivion no checklist).

## 2026-12-10

- PRs abertas a partir do trabalho de 2026-12-09: #2 (auditoria Whiskey), #5 (agregador CI em draft), #6 (ImageSharp — decisão: manter 3.1.12 com supressões documentadas, sem licença Six Labors), #7 (LICENSE raiz), #8 (rebranding), #9 (correções herdadas), #10 (jogo de cartas RMC-14), #11 (plano de sync com Trauma).
- PR #9 absorveu a #6 (merge da branch na branch de trabalho) para quebrar a dependência circular de compilação.
- Diagnóstico do `test-main`: job único cancelado pelo runner após ~10 min em todas as tentativas. Fatiado em `test-main-core`/`-fork`/`-whiskey` (PR #9) — os shards completam com sumário e artifacts.
- Correções herdadas validadas por shard: BloodCultRift (guardião vazava), ESInsiderCodenames (80 strings ausentes), ESPhantomMaterialized (guarda em terminação), DWAINE (mídia inicial marcada), PVS do CorpseProcedure (`RunTicksSync`), SlowOnDamage/Mercury/Surgery (totais de dano pós-conversão), ESTileFire (coin-flip de threshold), trophy slots declarados no YAML, DWAINE `Computer.board`, WhiskeyEuforico vs SpaceDrugs, `heatCapacity` do tile fire, perfis detached do OperativeHidden.
- Fase 6 auditada e importada em branch própria (PR #10): código MIT (RMC-14), texturas/áudios CC-BY-SA-3.0 (CM-SS13) com atribuições preservadas. Ver `CARD-GAME-INTEGRATION.md`.
- Fase 7 medida (PR #11): 1.079 commits atrás do Trauma, 85 conflitos estimados via `merge-tree`. Execução condicionada à master saudável pós-PR #9. Ver `UPSTREAM-SYNC.md`.
- Convenções registradas pelo mantenedor: sempre PR; merge com CI verde + CodeRabbit limpo; sem automações agendadas (watcher em background por branch); hora de referência = Cloudflare, não a do servidor; sem subagents; sem build local.

### Pendências imediatas

- PR #9 verde → merge; depois master nas branches #2/#5/#7/#8/#10/#11 e revalidação.
- Encerrar a PR #6 como absorvida após o merge da #9.
- Executar a Fase 7 (merge com Trauma) na branch dedicada.
- Decidir os workflows herdados (`publish.yml` agendado) e gerar arte nova de banner/avatar quando houver assets.

## 2026-12-11

- Decisão do mantenedor: conteúdo novo próprio vai em pastas `_Oblivion`. O conteúdo existente em `_Whiskey` não é movido (evita churn e preserva a rastreabilidade com o Whiskey); ajustes nele continuam em `_Whiskey`. Atualizados `CONTRIBUTING.pt-BR.md`, `REGULAMENTO-MAINTAINERS.md` e `REBRANDING-AUDIT.md`.

## 2026-12-12

- PR #16 (CI, publicação e governança) mergeada. As correções da segunda rodada do CodeRabbit foram aplicadas também na branch do sync, para as duas continuarem iguais.
- PR #13 (sync com Trauma até `f702894791`, engine `62d7c07f`) mergeada por squash em `678e56b118`, depois de atualizada com a master da #16. O único conflito foi de linhas em branco em `Tools/publish_multi_request.py`.
- PR #15 (sync fatiado) fechada como substituída pela #13; PR #17 (pasta `_Oblivion`) mergeada.
- Medido após o squash: o merge-base com o Trauma continua `5d8ad0ff6a58` e um merge direto daria 25 conflitos, embora o delta real desde `f702894791` seja de 4 commits em 3 arquivos. Decisão do mantenedor: os próximos syncs aplicam o delta desde o último SHA integrado, sem mudar o ruleset; procedimento em `UPSTREAM-SYNC.md`.
- `ROADMAP.md` atualizado: fases 4 a 7 concluídas; fases 2 e 3 parciais (triagem de 15 PRs do Whiskey e auditoria de licenças de assets pendentes) (auditoria de licenças de assets pendente); fase 8 em andamento.

## 2026-12-12 - Testes de servidor, carga e conteúdo duplicado

- Servidor buildado e testado numa VM GCP SPOT temporária (apagada no fim). Relatório completo em `TESTES-SERVIDOR-2026-12-12.md`.
- Smoke test limpo, exceto 23 chaves Fluent duplicadas entre os dois Blood Cults. Correção e checagem `Locale keys` na PR #19, ainda não integrada.
- Carga: mobs com IA são o limite (1500 extras levam o TPS a 5,5); cartas sem lag; explosões e atmos não chegaram a ser testados (o `explosion` foi chamado sem coordenadas, e no console do servidor isso falha sem explodir nada). Crash só por OOM com cerca de 30 mil mobs, sem exceção .NET.
- Travamento confirmado numa segunda VM: com a Lavalândia habilitada, no início de toda rodada ela pré-carrega o planeta inteiro (981 chunks de marcador) e o servidor congela 17 a 23 s num único tick. Código idêntico ao upstream Trauma; correção pendente.
- Jogo de cartas: vazamento das cartas escondidas para os clientes e testes de integração na PR #20, ainda não integrada.
- Erro do `MegafaunaFieldSystem` em grid sendo apagado (flake de teste): PR #22.
- PR #13 trouxe uma segunda implementação inteira do Blood Cult (cerca de 80 classes e 160 assets duplicados, alias `bloodcult` em dois presets). Decisão de qual manter pendente.

# Roadmap de manutenção

Atualizado: 2026-12-12

Ordem de execução conforme a missão (seção 14). Marcar como concluído somente com evidência.

| Fase | Descrição | Estado |
|---|---|---|
| 1 | Reconhecimento (ambiente, repo, git, branches/remotes, estrutura, workflows, licenças, CI) | ✅ concluída (2026-12-09), ver `RECON-REPORT.md` |
| 2 | Auditoria de origem (Whiskey issues/PRs, Trauma, X3R0TH) | 🔄 parcial: inventário Whiskey (PR #2), temporários de tradução removidos (PR #3) e X3R0TH auditado na Fase 6; falta triar 15 PRs do Whiskey marcadas "a avaliar" e decidir as 2 de prioridade BAIXA pendentes, #132 e #102 (`PULL-REQUESTS-AUDIT.md`) |
| 3 | Licenças e rebranding | 🔄 parcial: LICENSE raiz (PR #7) e rebranding (PR #8) mergeados; falta a auditoria de licenças de assets, NuGet e QuietToolbox (checklist em `LICENSE-AUDIT.md`) |
| 4 | Infraestrutura de CI (Actions + CodeRabbit v3) | ✅ concluída: agregador em draft (PR #5), ImageSharp com supressões (PR #6), sharding do `test-main` (PR #9), CI, publicação e governança (PR #16) |
| 5 | Correções herdadas (bugs, segurança, backports) | ✅ concluída: PR #9 |
| 6 | Jogo de cartas (X3R0TH) | ✅ concluída: PR #10 |
| 7 | Sincronização com Trauma | ✅ concluída: pré-adaptação da API do engine (PR #12) e sync até `f702894791` com engine `62d7c07f` (PR #13, squash `678e56b118`, 2026-12-12) |
| 8 | Estabilização final | 🔄 em andamento: pendências abaixo |

## Pendências da Fase 8

1. **Triagem das PRs do Whiskey** (Fase 2): 15 PRs marcadas "a avaliar" em `PULL-REQUESTS-AUDIT.md`, com prioridade, comparação com o Oblivion e o Trauma, e backport ou descarte justificado. Inclui as 2 de prioridade BAIXA ainda pendentes, #132 (regulamento) e #102 (documentação da pressão mental): avaliar ou registrar o adiamento explícito.
2. **Homologação dos pacotes.** Documentar como os pacotes de `pacotes-<SHA>` chegam ao servidor e ao launcher de homologação (thread aberta do CodeRabbit na PR #16, `DEVELOPMENT.md`).
3. **Tradução PT-BR do Corporate Law** (SpaceLaw, SLCrimeList, SLRightsCharter), registrada na PR #13. As issues do GitHub estão desabilitadas, então a pendência fica aqui.
4. **Auditoria de licenças** (Fase 3): assets, NuGet e QuietToolbox; atualizar `LICENSE-AUDIT.md`, que ainda descreve a LICENSE raiz como ausente.
5. **Ambiente de publicação:** `oblivion-production` com `PUBLISH_CDN_URL`, `PUBLISH_FORK_ID` e `PUBLISH_TOKEN` (ver `DEVELOPMENT.md`).

## Próximas funcionalidades (pedidas pelo mantenedor em 2026-12-12)

1. **Tutorial para jogadores novos.** Hoje só existe o Guidebook (`Resources/ServerInfo/Guidebook`). Falta definir o formato: rodada guiada num mapa próprio, dicas contextuais na primeira rodada ou páginas novas no Guidebook. Conteúdo novo vai em `_Oblivion`.
2. **Mais idiomas.** Situação atual: en-US e pt-BR completos (cerca de 2 300 arquivos `.ftl` cada), ru-RU com 3 arquivos. O en-US é o canônico; cada idioma novo precisa acompanhar os syncs do Trauma.
3. **Chinês (zh-CN).** Além da tradução, precisa de fonte com glifos CJK. A **Noto Sans SC já está no repositório** (`Resources/Fonts/NotoSans/NotoSansSC-*.ttf`) e na `StyleBase` antiga, mas faltava na `NotoFontFamilyStack` nova, então o chinês sairia em branco nessas telas. A PR #23 inclui a fonte nessa pilha; falta conferir na tela os outros caminhos (chat, balões de fala, overlays com `VectorFont` próprio).

## Histórico de PRs

| PR | Tema | Resultado |
|---|---|---|
| #1 | Reconhecimento, rastreadores e CodeRabbit v3 | mergeada 2026-12-09 |
| #2 | Auditoria de issues/PRs do Whiskey | mergeada 2026-12-10 |
| #3 | Remoção de temporários de tradução (Whiskey #116) | mergeada 2026-12-09 |
| #4 | Teste de disparo de workflows | fechada (diagnóstico) |
| #5 | Agregador de CI em PR draft | mergeada 2026-12-10 |
| #6 | ImageSharp 3.1.12 + supressões | mergeada 2026-12-10 |
| #7 | LICENSE raiz | mergeada 2026-12-10 |
| #8 | Auditoria de rebranding | mergeada 2026-12-10 |
| #9 | Correções de testes herdados + sharding | mergeada 2026-12-10 |
| #10 | Jogo de cartas RMC-14 | mergeada 2026-12-10 |
| #11 | Plano de sync com Trauma | mergeada 2026-12-10 |
| #12 | Migração de `ReAnchorEvent` para `AnchorStateChangedEvent` | mergeada 2026-12-10 |
| #13 | Sync com Trauma (`f702894791`) | mergeada 2026-12-12 (squash) |
| #14 | Bump isolado do submodule | fechada: o bump foi junto na #13 |
| #15 | Sync fatiado em partes | fechada: substituída pela #13 |
| #16 | CI, publicação e governança | mergeada 2026-12-12 |
| #17 | Pasta `_Oblivion` para conteúdo novo | mergeada 2026-12-12 |

## Convenções operacionais registradas

- Sync com o Trauma: aplicar o delta desde o último SHA integrado, nunca `git merge upstream/master` (decisão de 2026-12-12, ver `UPSTREAM-SYNC.md`).

- Toda mudança vai como PR; merge com CI verde e CodeRabbit sem apontamentos pendentes. Exceção registrada: a PR #13 entrou sem revisão do CodeRabbit, que pula diffs desse tamanho.
- A `master` exige 1 aprovação independente e histórico linear (merge por squash ou rebase).
- Sem build local (missão, seção 3): validação é a CI remota.
- Sem automações agendadas: acompanhamento via watcher em background (`/home/axel/.local/share/oblivion-station/watch-pr.sh`).
- Hora de referência: Cloudflare (`time.cloudflare.com`), não a do servidor.

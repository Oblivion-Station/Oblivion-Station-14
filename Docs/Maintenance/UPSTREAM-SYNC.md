# Sincronização com upstream

Atualizado: 2026-12-12

## Remotes configurados

- `origin` → Oblivion-Station/Oblivion-Station-14
- `whiskey` → Whiskey-Station/Whiskey-Station-14
- `upstream` → Trauma-Station/Trauma-Station

## Último sync (PR #13, 2026-12-12)

| Item | Valor |
|---|---|
| Revisão do Trauma integrada | `f702894791` (upstream/master em 2026-12-11) |
| Engine (`RobustToolbox`) | `62d7c07fa6` (QuietToolbox), o mesmo gitlink da revisão integrada |
| Base da Oblivion | `973eb6026c` |
| Merge na `master` | `678e56b118`, por squash |
| Pré-adaptação da API do engine | PR #12 (`ReAnchorEvent` → `AnchorStateChangedEvent`) |

A PR #13 também trouxe o trabalho da PR #16 e correções pós-revisão (ids do `WhiskeyChangelog` renumerados para 2000–2004, remoção de um `AGENTS.md` malicioso vindo do upstream, SPDX restaurados em `publish_multi_request.py`). O CodeRabbit não revisou a PR por causa do tamanho (6.461 arquivos); a exceção está registrada na própria PR. A alternativa fatiada (PR #15) foi fechada.

### Ancestralidade perdida no squash

A `master` exige histórico linear, então a #13 entrou por squash e o git não sabe que a revisão `f702894791` já está integrada. Medido em 2026-12-12:

- `git merge-base origin/master upstream/master` continua `5d8ad0ff6a58`, e o git conta 1.089 commits atrás.
- `git merge-tree origin/master upstream/master` acusa **25 conflitos**, quase todos de mudanças que já foram integradas.
- O delta real é pequeno: de `f702894791` até `upstream/master` (`d50a12c77c`) são **4 commits em 3 arquivos**, e `git diff f702894791 upstream/master` aplica sem conflito.

Por isso o próximo sync deve partir de `f702894791`, não do merge-base que o git calcula.

### Política de sync (decisão do mantenedor, 2026-12-12)

Os syncs aplicam o **delta desde o último SHA integrado**, em PR comum com squash. O ruleset da `master` não muda.

1. Fixar a nova revisão do Trauma (`<nova>`) e ler o último SHA integrado na tabela "Último sync" (`<último>`).
2. Conferir se o gitlink de `RobustToolbox` mudou entre `<último>` e `<nova>`. Se mudou, fazer antes a pré-adaptação da API do engine, como na PR #12.
3. Dimensionar antes de aplicar: `git diff --binary <último> <nova> | git apply --3way --check` mostra o que não aplica limpo. Não usar `git merge-tree` com `upstream/master` para isso, porque ele parte do merge-base anterior ao squash e conta conflitos que já foram resolvidos.
4. Na branch `maintenance/upstream-sync-YYYYMM`, a partir da `master`, aplicar `git diff --binary <último> <nova> | git apply --3way` e resolver os conflitos marcados. O `--binary` é necessário para imagens e áudios; o delta inclui o gitlink do submodule.
5. Conferir se o delta entrou inteiro: comparar `git diff --name-status <último> <nova>` com `git status --short`. Todo arquivo do delta precisa aparecer alterado, ou ter o motivo registrado na PR. O `git apply` não marca conflito quando o upstream apaga um arquivo que o fork modificou, e pode deixar parte do delta sem aplicar.
6. Se o `git apply` falhar ou a conferência não fechar, descartar a tentativa na branch de sync e aplicar commit a commit: `git cherry-pick -x -m 1 --empty=drop <último>..<nova>`. Assim cada conflito, inclusive modificação contra remoção, aparece no commit de origem. O `-m 1` só é usado nos merge commits do intervalo.
7. Abrir a PR registrando `<último>`, `<nova>` e o pin do engine. Depois do merge, atualizar a tabela "Último sync" com `<nova>`.

Não usar `git merge upstream/master` nem o merge-base calculado pelo git: eles reaplicam o histórico que já entrou.

## Medição anterior ao sync (2026-12-09, histórico)

| Comparação | Resultado |
|---|---|
| Oblivion/master vs Whiskey/master | idêntico em conteúdo (master = `c7a8d5ded8`, merge da PR #3) |
| Oblivion/master vs Trauma/master | divergido: **1.079 commits atrás**, 426 à frente |
| Merge base com Trauma | `5d8ad0ff6a58` |
| Submodule RobustToolbox | nosso `1ac60955d7` × Trauma `62d7c07fa6` (QuietToolbox) |

## Escopo do incoming no sync da PR #13 (histórico, 2026-12-09)

- 6.297 arquivos alterados (379.845 inserções, 531.137 deleções): Resources 3.566, Content.Shared 532, Content.Trauma.Shared 524, Content.Server 434, Content.Client 296, demais namespaces 945.
- Por extensão: `.cs` 2.485, `.png` 1.629, `.yml` 1.384, `.json` 231, `.xaml` 175, `.ftl` 173, `.ogg` 112.
- Apenas **201 arquivos** foram alterados dos dois lados desde o merge-base.

## Estimativa de conflitos do sync da PR #13 (histórico)

`git merge-tree --write-tree origin/master upstream/master` (2026-12-09): **85 arquivos em conflito** — ou seja, o merge automático resolve ~93% dos arquivos tocados dos dois lados.

| Área | Conflitos |
|---|---:|
| Resources (24 `.yml`, 19 `.xml` de guidebook, 4 `.ftl`) | 47 |
| Content.Server / Content.Shared / Content.Client (C# core) | 21 |
| Content.Trauma.*, Goobstation, Lavaland | 10 |
| `.github/workflows` (labeler-conflict, labeler-size, publish, update-credits) | 4 |
| `Content.Packaging` | 1 |
| README.md, submodule RobustToolbox | 2 |

Lista completa em `/home/axel/.local/share/oblivion-station/upstream-merge-conflicts.txt` (ambiente local).

O plano de execução fatiado que constava aqui (PRs #11 e #12) foi executado na PR #13; o texto completo continua no histórico do git.

## Mecanismo futuro de sincronização

- Sync periódico via PR (`maintenance/upstream-sync-YYYYMM`), nunca merge automático.
- Antes de cada sync: fixar a revisão do upstream, medir o delta a partir do último SHA integrado (tabela acima), comparar a API do engine entre os pins e dimensionar os conflitos com `git apply --3way --check` do delta (política acima).
- Preservar: proveniência (marcadores/SPDX), rebranding de produto, correções herdadas das PRs #6/#9.

## Pendências

- [x] Fetch do Trauma e medição ahead/behind.
- [x] Estimativa de conflitos via `merge-tree`.
- [x] Executar o merge na branch dedicada (PR #13, 2026-12-12).
- [x] Decidir a política de sync após squash: aplicar o delta desde o último SHA integrado (2026-12-12).
- [ ] Definir cadência de sync. O `DEVELOPMENT.md` sugere revisar o upstream a cada duas semanas.

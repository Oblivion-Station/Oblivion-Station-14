# Operação da manutenção

## Responsabilidades

- **Zequin (`Felipealmeidaz`)** responde pela arquitetura, revisão técnica, CI de código e integração com upstream.
- **Axel (`Axelthebat`)** responde pela infraestrutura, publicação, servidores e recuperação. Engine, publicação e controles do GitHub exigem coordenação entre os dois.
- **Akio** começa com reproduções, testes NUnit e correções C# localizadas, acompanhadas em revisão. O escopo cresce conforme a experiência.

Use `fix/`, `feature/`, `maintenance/` e `docs/` para branches. Preserve o padrão de commits do repositório, como `fix(deps): corrigir restore`. A triagem usa `prioridade:P0` para incidente ativo, `P1` para bloqueio de release ou regressão relevante, `P2` para manutenção planejada e `P3` para melhorias. Use as labels `area:` para localizar o responsável e `tipo:` para distinguir bug, funcionalidade, documentação, refatoração e upstream. Um quadro pode acompanhar Triagem, Pronto, Em andamento, Em revisão e Concluído.

## Sincronização com a Trauma

Revise o upstream a cada duas semanas e antecipe a revisão quando houver correção relevante. Registre o último SHA integrado, o SHA alvo e os gitlinks do conteúdo e da engine. Aplique o delta entre os dois SHAs, como descrito em `UPSTREAM-SYNC.md`, e liste as resoluções que afetam comportamento. Mantenha engine, solução e dependências acopladas na mesma entrega compilável. Acompanhe caminhos locais alterados, incluindo economia, Dwaine, Operativo Oculto, cartas, mapas, traduções e changelog.

A referência para integração é o resultado no mesmo SHA de DebugOpt, Release, linter, testes unitários, integração, mapas e packaging. Como a `master` exige histórico linear, o sync entra por squash e o git não registra a ancestralidade com a Trauma: o último SHA integrado fica registrado em `UPSTREAM-SYNC.md`. Mudança de engine pede conexão real pelo launcher antes da produção.

## Publicação

Execute o workflow **Publish** por acionamento manual. Com a opção de publicação desmarcada, ele gera os pacotes e registra o SHA de conteúdo, a versão da engine, os SHAs de servidor e cliente e os hashes dos ZIPs.

Axel prepara o ambiente `oblivion-production` e configura `PUBLISH_CDN_URL`, `PUBLISH_FORK_ID` e o segredo `PUBLISH_TOKEN` após autorização. Para homologar, baixe o artefato `pacotes-<SHA>` da execução (fica 7 dias), com os ZIPs de cliente e servidor, `build-versions.txt` e `SHA256SUMS`. Confira os pacotes com `sha256sum -c SHA256SUMS` e confirme em `build-versions.txt` que o SHA de conteúdo e a versão da engine são os esperados. Teste os pacotes em homologação, com o launcher oficial e cache limpo. Confira download, conexão, entrada em uma rodada, reconexão e retorno à última versão suportada. Publique somente o SHA de conteúdo aprovado em homologação: se a `master` avançar depois do teste, gere e homologue os pacotes do novo SHA antes de marcar a publicação — o workflow publica o que construir, não o artefato testado. Antes de reverter um servidor com migração de banco, valide a estratégia de recuperação do banco. Com publicação marcada, o workflow envia os pacotes ao destino configurado somente a partir de `master`.

## Proteção da branch

A configuração proposta mantém PR, proteção contra exclusão e force-push e resolução de conversas. Exige uma aprovação independente e revisão renovada após mudanças materiais. Valide os checks `Build & Test Debug`, `YAML Linter`, `YAML map schema validator`, `Conflict markers` e `Changelog` em um PR antes de configurá-los como obrigatórios. O packaging permanece exigência de revisão para alterações de conteúdo, engine e publicação. Habilite a revisão por CODEOWNERS após validar os responsáveis. Combine a política de merge para syncs antes de alterar o histórico linear ou a restrição de atualização.

Registre falhas recorrentes da CI com o teste, link, responsável e prazo. Registre decisões arquiteturais em notas curtas com contexto, decisão e efeitos sobre compatibilidade e operação.

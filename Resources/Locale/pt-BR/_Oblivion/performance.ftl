# SPDX-License-Identifier: AGPL-3.0-or-later

cmd-perfmonitor-desc = Abre o monitor de desempenho do servidor.
cmd-perfmonitor-help = Uso: perfmonitor

perf-monitor-title = Desempenho do servidor
perf-monitor-copy = Copiar como texto
perf-monitor-waiting = Coletando as primeiras medidas...
perf-monitor-ticks = Ticks por segundo: {$tps} de {$target}
perf-monitor-systems-total = Sistemas: {$ms} ms por tick ({$percent}% do orçamento de {$budget} ms)
perf-monitor-counts = Entidades: {$entities} | corpos acordados: {$awake} | NPCs ativos: {$npcs} | jogadores: {$players}
perf-monitor-memory = Memória gerenciada: {$mb} MB | GC desde a última leitura: gen0 {$gen0}, gen1 {$gen1}, gen2 {$gen2}
perf-monitor-systems-header = Sistemas mais caros (ms por tick, % do orçamento):
perf-monitor-maps-header = Entidades por mapa:
perf-monitor-prototypes-header = Protótipos com mais entidades:

perf-monitor-minutes = Minutos:
perf-monitor-record = Gravar
perf-monitor-stop = Parar e gerar relatório
perf-monitor-recording = Gravando {$elapsed} de {$total}
perf-monitor-no-report = Nenhum relatório ainda.
perf-monitor-copy-report = Copiar relatório
perf-monitor-save-report = Salvar relatório
perf-monitor-report-ready = Relatório pronto: {$file}
perf-monitor-report-saved = Salvo na pasta de dados do cliente: {$path}

cmd-perfreport-desc = Grava o desempenho do servidor por alguns minutos e salva um relatório.
cmd-perfreport-help = Uso: perfreport start [minutos] | perfreport stop | perfreport list
cmd-perfreport-bad-minutes = Os minutos precisam ser um número inteiro.
cmd-perfreport-minutes-hint = minutos (1 a 120, padrão 15)
cmd-perfreport-started = Gravando por {$minutes} minutos. O relatório é salvo no fim ou com "perfreport stop".
cmd-perfreport-already = Já existe uma gravação em andamento.
cmd-perfreport-saved = Relatório salvo na pasta de dados do servidor: {$path}
cmd-perfreport-not-recording = Nenhuma gravação em andamento.
cmd-perfreport-none = Nenhum relatório salvo ainda.

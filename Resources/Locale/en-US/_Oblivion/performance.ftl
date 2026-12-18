# SPDX-License-Identifier: AGPL-3.0-or-later

cmd-perfmonitor-desc = Opens the server performance monitor.
cmd-perfmonitor-help = Usage: perfmonitor

perf-monitor-title = Server performance
perf-monitor-copy = Copy as text
perf-monitor-waiting = Collecting the first measurements...
perf-monitor-ticks = Ticks per second: {$tps} of {$target}
perf-monitor-systems-total = Systems: {$ms} ms per tick ({$percent}% of the {$budget} ms budget)
perf-monitor-counts = Entities: {$entities} | awake bodies: {$awake} | active NPCs: {$npcs} | players: {$players}
perf-monitor-memory = Managed memory: {$mb} MB | GC since last reading: gen0 {$gen0}, gen1 {$gen1}, gen2 {$gen2}
perf-monitor-systems-header = Most expensive systems (ms per tick, % of budget):
perf-monitor-maps-header = Entities per map:
perf-monitor-prototypes-header = Prototypes with the most entities:

perf-monitor-minutes = Minutes:
perf-monitor-record = Record
perf-monitor-stop = Stop and generate report
perf-monitor-recording = Recording {$elapsed} of {$total}
perf-monitor-no-report = No report yet.
perf-monitor-copy-report = Copy report
perf-monitor-save-report = Save report
perf-monitor-report-ready = Report ready: {$file}
perf-monitor-report-saved = Saved to the client data folder: {$path}

cmd-perfreport-desc = Records server performance for a few minutes and saves a report.
cmd-perfreport-help = Usage: perfreport start [minutes] | perfreport stop | perfreport list
cmd-perfreport-bad-minutes = Minutes must be a whole number.
cmd-perfreport-minutes-hint = minutes (1 to 120, default 15)
cmd-perfreport-started = Recording for {$minutes} minutes. The report is saved when it ends or with "perfreport stop".
cmd-perfreport-already = A recording is already running.
cmd-perfreport-saved = Report saved to the server data folder: {$path}
cmd-perfreport-not-recording = No recording is running.
cmd-perfreport-none = No reports saved yet.

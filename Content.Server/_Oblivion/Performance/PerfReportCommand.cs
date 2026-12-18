// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Server.Administration;
using Content.Shared.Administration;
using Robust.Shared.Console;

namespace Content.Server._Oblivion.Performance;

/// <summary>
/// Controla a gravação de relatórios de desempenho pelo console: start, stop e list.
/// Funciona também no console do servidor, sem jogador.
/// </summary>
[AdminCommand(AdminFlags.Debug)]
public sealed partial class PerfReportCommand : LocalizedEntityCommands
{
    [Dependency] private PerfMonitorSystem _monitor = default!;

    public override string Command => "perfreport";

    public override void Execute(IConsoleShell shell, string argStr, string[] args)
    {
        switch (args.Length > 0 ? args[0] : string.Empty)
        {
            case "start":
                var minutes = 15;
                if (args.Length > 1 && !int.TryParse(args[1], out minutes))
                {
                    shell.WriteError(Loc.GetString("cmd-perfreport-bad-minutes"));
                    return;
                }

                minutes = Math.Clamp(minutes, 1, PerfMonitorSystem.MaxRecordingMinutes);
                var who = shell.Player?.Name ?? "console";
                if (_monitor.StartRecording(minutes, who))
                    shell.WriteLine(Loc.GetString("cmd-perfreport-started", ("minutes", minutes)));
                else
                    shell.WriteError(Loc.GetString("cmd-perfreport-already"));
                return;

            case "stop":
                if (_monitor.StopRecording() is { } path)
                    shell.WriteLine(Loc.GetString("cmd-perfreport-saved", ("path", path.ToString())));
                else
                    shell.WriteError(Loc.GetString("cmd-perfreport-not-recording"));
                return;

            case "list":
                var reports = _monitor.ListReports();
                if (reports.Count == 0)
                {
                    shell.WriteLine(Loc.GetString("cmd-perfreport-none"));
                    return;
                }

                foreach (var report in reports)
                {
                    shell.WriteLine((PerfMonitorSystem.ReportsDir / report).ToString());
                }

                return;

            default:
                shell.WriteLine(Help);
                return;
        }
    }

    public override CompletionResult GetCompletion(IConsoleShell shell, string[] args)
    {
        if (args.Length == 1)
            return CompletionResult.FromOptions(new[] { "start", "stop", "list" });

        if (args.Length == 2 && args[0] == "start")
            return CompletionResult.FromHint(Loc.GetString("cmd-perfreport-minutes-hint"));

        return CompletionResult.Empty;
    }
}

// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Numerics;
using System.Text;
using Content.Client.Eui;
using Content.Shared._Oblivion.Performance;
using Content.Shared.Eui;
using JetBrains.Annotations;
using Robust.Client.UserInterface;
using Robust.Client.UserInterface.Controls;
using Robust.Client.UserInterface.CustomControls;
using Robust.Shared.ContentPack;
using Robust.Shared.Utility;

namespace Content.Client._Oblivion.Performance;

/// <summary>
/// Monitor de desempenho do servidor (comandos perfmonitor e perfreport). Mostra os números que o
/// servidor manda a cada 2 segundos, controla a gravação e recebe o relatório no fim.
/// </summary>
[UsedImplicitly]
public sealed partial class OblivionPerfMonitorEui : BaseEui
{
    [Dependency] private IClipboardManager _clipboard = default!;
    [Dependency] private IResourceManager _res = default!;

    private static readonly ResPath ReportsDir = new("/perf-reports");

    private readonly DefaultWindow _window;
    private readonly Label _text;
    private readonly Label _recordingStatus;
    private readonly LineEdit _minutes;
    private readonly Button _record;
    private readonly Button _stop;
    private readonly Label _reportStatus;
    private readonly Button _copyReport;
    private readonly Button _saveReport;

    private string _lastLive = string.Empty;
    private string? _reportName;
    private string? _reportText;

    public OblivionPerfMonitorEui()
    {
        IoCManager.InjectDependencies(this);

        _window = new DefaultWindow
        {
            Title = Loc.GetString("perf-monitor-title"),
            MinSize = new Vector2(620, 680),
        };

        // Linha da gravação.
        _minutes = new LineEdit { Text = "15", MinWidth = 50 };
        _record = new Button { Text = Loc.GetString("perf-monitor-record") };
        _stop = new Button { Text = Loc.GetString("perf-monitor-stop"), Disabled = true };
        _recordingStatus = new Label();

        _record.OnPressed += _ =>
        {
            if (int.TryParse(_minutes.Text, out var minutes) && minutes > 0)
                SendMessage(new PerfMonitorEuiMsg.StartRecording(minutes));
        };
        _stop.OnPressed += _ => SendMessage(new PerfMonitorEuiMsg.StopRecording());

        var recordRow = new BoxContainer
        {
            Orientation = BoxContainer.LayoutOrientation.Horizontal,
            SeparationOverride = 6,
        };
        recordRow.AddChild(new Label { Text = Loc.GetString("perf-monitor-minutes") });
        recordRow.AddChild(_minutes);
        recordRow.AddChild(_record);
        recordRow.AddChild(_stop);
        recordRow.AddChild(_recordingStatus);

        // Linha do relatório recebido.
        _reportStatus = new Label { Text = Loc.GetString("perf-monitor-no-report") };
        _copyReport = new Button { Text = Loc.GetString("perf-monitor-copy-report"), Disabled = true };
        _saveReport = new Button { Text = Loc.GetString("perf-monitor-save-report"), Disabled = true };
        _copyReport.OnPressed += _ =>
        {
            if (_reportText != null)
                _clipboard.SetText(_reportText);
        };
        _saveReport.OnPressed += _ => SaveReport();

        var reportRow = new BoxContainer
        {
            Orientation = BoxContainer.LayoutOrientation.Horizontal,
            SeparationOverride = 6,
        };
        reportRow.AddChild(_copyReport);
        reportRow.AddChild(_saveReport);
        reportRow.AddChild(_reportStatus);

        // Números ao vivo.
        var copyLive = new Button { Text = Loc.GetString("perf-monitor-copy") };
        copyLive.OnPressed += _ => _clipboard.SetText(_lastLive);
        _text = new Label { Text = Loc.GetString("perf-monitor-waiting") };

        var root = new BoxContainer
        {
            Orientation = BoxContainer.LayoutOrientation.Vertical,
            SeparationOverride = 6,
        };
        root.AddChild(recordRow);
        root.AddChild(reportRow);
        root.AddChild(copyLive);
        root.AddChild(new ScrollContainer
        {
            VerticalExpand = true,
            HScrollEnabled = false,
            Children = { _text },
        });

        _window.Contents.AddChild(root);
        _window.OnClose += () => SendMessage(new CloseEuiMessage());
    }

    public override void Opened()
    {
        _window.OpenCentered();
    }

    public override void Closed()
    {
        _window.Close();
    }

    public override void HandleState(EuiStateBase state)
    {
        if (state is not PerfMonitorEuiState s)
            return;

        _record.Disabled = s.Recording;
        _stop.Disabled = !s.Recording;
        _recordingStatus.Text = s.Recording
            ? Loc.GetString("perf-monitor-recording",
                ("elapsed", Clock(s.RecordingElapsedSeconds)),
                ("total", Clock(s.RecordingDurationSeconds)))
            : string.Empty;

        _lastLive = BuildLive(s);
        _text.Text = _lastLive;
    }

    public override void HandleMessage(EuiMessageBase msg)
    {
        base.HandleMessage(msg);

        if (msg is not PerfMonitorEuiMsg.Report report)
            return;

        _reportName = report.FileName;
        _reportText = report.Text;
        _copyReport.Disabled = false;
        _saveReport.Disabled = false;
        _reportStatus.Text = Loc.GetString("perf-monitor-report-ready", ("file", report.FileName));
    }

    private void SaveReport()
    {
        if (_reportName == null || _reportText == null)
            return;

        var path = ReportsDir / _reportName;
        _res.UserData.CreateDir(ReportsDir);
        using (var writer = _res.UserData.OpenWriteText(path))
        {
            writer.Write(_reportText);
        }

        _reportStatus.Text = Loc.GetString("perf-monitor-report-saved", ("path", path.ToString()));
    }

    private static string Clock(float seconds)
    {
        var total = (int) seconds;
        return (total / 60).ToString("D2") + ":" + (total % 60).ToString("D2");
    }

    private static string BuildLive(PerfMonitorEuiState s)
    {
        if (s.TargetTickRate == 0)
            return Loc.GetString("perf-monitor-waiting");

        var sb = new StringBuilder();
        var budget = 1000.0 / s.TargetTickRate;

        sb.AppendLine(Loc.GetString("perf-monitor-ticks",
            ("tps", s.TicksPerSecond.ToString("F1")),
            ("target", s.TargetTickRate)));

        if (s.HasSystemTimings)
        {
            sb.AppendLine(Loc.GetString("perf-monitor-systems-total",
                ("ms", s.SystemsMsPerTick.ToString("F2")),
                ("percent", (s.SystemsMsPerTick / budget * 100).ToString("F0")),
                ("budget", budget.ToString("F1"))));
        }

        sb.AppendLine(Loc.GetString("perf-monitor-counts",
            ("entities", s.Entities),
            ("awake", s.AwakeBodies),
            ("npcs", s.ActiveNpcs),
            ("players", s.Players)));

        sb.AppendLine(Loc.GetString("perf-monitor-memory",
            ("mb", (s.ManagedMemoryBytes / (1024.0 * 1024.0)).ToString("F0")),
            ("gen0", s.Gen0Collections),
            ("gen1", s.Gen1Collections),
            ("gen2", s.Gen2Collections)));

        sb.AppendLine();
        sb.AppendLine(Loc.GetString("perf-monitor-systems-header"));
        if (!s.HasSystemTimings)
        {
            sb.AppendLine(Loc.GetString("perf-monitor-waiting"));
        }
        else
        {
            foreach (var sys in s.Systems)
            {
                sb.AppendLine("  " + sys.MsPerTick.ToString("F3").PadLeft(8) + " ms  "
                    + (sys.MsPerTick / budget * 100).ToString("F1").PadLeft(5) + "%  " + sys.Name);
            }
        }

        sb.AppendLine();
        sb.AppendLine(Loc.GetString("perf-monitor-maps-header"));
        foreach (var map in s.Maps)
        {
            sb.AppendLine("  " + map.Count.ToString().PadLeft(7) + "  " + map.Name);
        }

        sb.AppendLine();
        sb.AppendLine(Loc.GetString("perf-monitor-prototypes-header"));
        foreach (var proto in s.Prototypes)
        {
            sb.AppendLine("  " + proto.Count.ToString().PadLeft(7) + "  " + proto.Name);
        }

        return sb.ToString();
    }
}

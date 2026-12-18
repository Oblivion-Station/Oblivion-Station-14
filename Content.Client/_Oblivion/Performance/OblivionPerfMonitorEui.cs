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

namespace Content.Client._Oblivion.Performance;

/// <summary>
/// Monitor de desempenho do servidor (comando perfmonitor). Mostra os números que o servidor
/// manda a cada 2 segundos e copia tudo como texto para colar numa issue ou PR.
/// </summary>
[UsedImplicitly]
public sealed partial class OblivionPerfMonitorEui : BaseEui
{
    [Dependency] private IClipboardManager _clipboard = default!;

    private readonly DefaultWindow _window;
    private readonly Label _text;
    private string _lastReport = string.Empty;

    public OblivionPerfMonitorEui()
    {
        IoCManager.InjectDependencies(this);

        _window = new DefaultWindow
        {
            Title = Loc.GetString("perf-monitor-title"),
            MinSize = new Vector2(560, 640),
        };

        var copy = new Button { Text = Loc.GetString("perf-monitor-copy") };
        copy.OnPressed += _ => _clipboard.SetText(_lastReport);

        _text = new Label { Text = Loc.GetString("perf-monitor-waiting") };

        var root = new BoxContainer
        {
            Orientation = BoxContainer.LayoutOrientation.Vertical,
            SeparationOverride = 6,
        };
        root.AddChild(copy);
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

        _lastReport = BuildReport(s);
        _text.Text = _lastReport;
    }

    private static string BuildReport(PerfMonitorEuiState s)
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

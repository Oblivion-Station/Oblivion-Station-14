// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Server.EUI;
using Content.Shared.Eui;

namespace Content.Server._Oblivion.Performance;

/// <summary>
/// Janela do monitor de desempenho. O cliente tem uma classe com o mesmo nome.
/// </summary>
public sealed class OblivionPerfMonitorEui : BaseEui
{
    private readonly PerfMonitorSystem _monitor;

    public OblivionPerfMonitorEui()
    {
        _monitor = IoCManager.Resolve<IEntitySystemManager>().GetEntitySystem<PerfMonitorSystem>();
    }

    public override void Opened()
    {
        base.Opened();
        _monitor.Register(this);
        StateDirty();
    }

    public override void Closed()
    {
        base.Closed();
        _monitor.Unregister(this);
    }

    public override EuiStateBase GetNewState()
    {
        return _monitor.LastState;
    }
}

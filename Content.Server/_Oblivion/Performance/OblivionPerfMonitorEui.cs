// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Server.Administration.Managers;
using Content.Server.EUI;
using Content.Shared._Oblivion.Performance;
using Content.Shared.Administration;
using Content.Shared.Eui;

namespace Content.Server._Oblivion.Performance;

/// <summary>
/// Janela do monitor de desempenho. O cliente tem uma classe com o mesmo nome.
/// </summary>
public sealed class OblivionPerfMonitorEui : BaseEui
{
    private readonly PerfMonitorSystem _monitor;
    private readonly IAdminManager _admin;

    public OblivionPerfMonitorEui()
    {
        _monitor = IoCManager.Resolve<IEntitySystemManager>().GetEntitySystem<PerfMonitorSystem>();
        _admin = IoCManager.Resolve<IAdminManager>();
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

    public override void HandleMessage(EuiMessageBase msg)
    {
        base.HandleMessage(msg);

        // Mesma permissão do comando: o admin pode ter perdido a flag com a janela aberta.
        if (!_admin.HasAdminFlag(Player, AdminFlags.Debug))
            return;

        switch (msg)
        {
            case PerfMonitorEuiMsg.StartRecording start:
                _monitor.StartRecording(start.Minutes, Player.Name);
                break;
            case PerfMonitorEuiMsg.StopRecording:
                _monitor.StopRecording();
                break;
        }
    }

    public void SendReport(string fileName, string text)
    {
        SendMessage(new PerfMonitorEuiMsg.Report(fileName, text));
    }
}

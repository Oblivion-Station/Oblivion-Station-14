// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Numerics;
using Content.Server.NPC.HTN;
using Content.Server.NPC.Systems;
using Content.Shared._Oblivion.CCVar;
using Content.Shared.Damage.Systems;
using Content.Shared.Mind.Components;
using Content.Shared.Mobs.Systems;
using Content.Shared.NPC;
using Robust.Shared.Configuration;
using Robust.Shared.Map;
using Robust.Shared.Player;
using Robust.Shared.Timing;

namespace Content.Server._Oblivion.NPC;

/// <summary>
/// Põe para dormir os NPCs sem nenhum jogador por perto e acorda quando alguém chega.
/// </summary>
/// <remarks>
/// O <see cref="NPCSystem"/> acorda todo NPC ao ser criado e só o faz dormir quando
/// morre ou é controlado por um jogador. Um mob sozinho num canto vazio do mapa (ou
/// em outro mapa, como a Lavalândia) planeja e anda todo tick sem ninguém ver.
/// Aqui "jogador" é qualquer entidade com sessão: vivo, fantasma ou admin observando.
/// Só roda no servidor e não muda nada no protocolo, então o cliente oficial não é afetado.
/// </remarks>
public sealed partial class NPCProximitySleepSystem : EntitySystem
{
    [Dependency] private IConfigurationManager _cfg = default!;
    [Dependency] private IGameTiming _timing = default!;
    [Dependency] private MobStateSystem _mobState = default!;
    [Dependency] private NPCSystem _npc = default!;
    [Dependency] private SharedTransformSystem _transform = default!;

    /// <summary>
    /// Quanto tempo um NPC atacado fica acordado mesmo com o atacante longe.
    /// </summary>
    public static readonly TimeSpan DamageGrace = TimeSpan.FromSeconds(15);

    private bool _enabled;
    private bool _wakeAllPending;
    private float _wakeRange;
    private float _sleepRange;
    private TimeSpan _interval;
    private TimeSpan _nextCheck;

    private readonly Dictionary<MapId, List<Vector2>> _players = new();
    private readonly Stack<List<Vector2>> _listPool = new();

    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<NPCProximitySleepComponent, DamageChangedEvent>(OnDamageChanged);

        Subs.CVar(_cfg, OblivionNpcCVars.ProximitySleepEnabled, OnEnabledChanged, true);
        Subs.CVar(_cfg, OblivionNpcCVars.ProximityWakeRange, v => _wakeRange = v, true);
        Subs.CVar(_cfg, OblivionNpcCVars.ProximitySleepRange, v => _sleepRange = v, true);
        Subs.CVar(_cfg, OblivionNpcCVars.ProximityCheckInterval,
            v => _interval = TimeSpan.FromSeconds(Math.Max(v, 0f)), true);
    }

    private void OnEnabledChanged(bool enabled)
    {
        // O callback pode vir de fora da thread do jogo: acorda todos no próximo Update.
        _enabled = enabled;
        if (!enabled)
            _wakeAllPending = true;
    }

    private void OnDamageChanged(Entity<NPCProximitySleepComponent> ent, ref DamageChangedEvent args)
    {
        // Dano ambiente (vácuo, lava, fome) não tem origem e não deve acordar ninguém.
        if (!args.DamageIncreased || args.Origin == null)
            return;

        ent.Comp.AwakeUntil = _timing.CurTime + DamageGrace;

        if (ent.Comp.Sleeping)
            TryWake(ent);
    }

    public override void Update(float frameTime)
    {
        base.Update(frameTime);

        if (!_enabled)
        {
            if (_wakeAllPending)
            {
                _wakeAllPending = false;
                WakeAll();
            }

            return;
        }

        var now = _timing.CurTime;
        if (now < _nextCheck)
            return;

        _nextCheck = now + _interval;

        CollectPlayers();

        var wakeSq = _wakeRange * _wakeRange;
        var sleepRange = Math.Max(_sleepRange, _wakeRange);
        var sleepSq = sleepRange * sleepRange;

        var query = EntityQueryEnumerator<HTNComponent, TransformComponent>();
        while (query.MoveNext(out var uid, out var htn, out var xform))
        {
            // Controlado por jogador: o NPCSystem já cuida dele.
            if (HasComp<ActorComponent>(uid))
                continue;

            TryComp<NPCProximitySleepComponent>(uid, out var sleep);

            if (HasComp<ActiveNPCComponent>(uid))
            {
                // Outro sistema acordou o NPC enquanto ele dormia por nossa causa.
                if (sleep is { Sleeping: true })
                    sleep.Sleeping = false;

                if (sleep != null && now < sleep.AwakeUntil)
                    continue;

                if (AnyPlayerWithin(xform, sleepSq))
                    continue;

                _npc.SleepNPC(uid, htn);
                CancelPlanning(htn);
                sleep ??= EnsureComp<NPCProximitySleepComponent>(uid);
                sleep.Sleeping = true;
                continue;
            }

            // Dormindo por outro motivo: não é nosso.
            if (sleep is not { Sleeping: true })
                continue;

            if (AnyPlayerWithin(xform, wakeSq))
                TryWake((uid, sleep), htn);
        }
    }

    /// <summary>
    /// Acorda um NPC que este sistema pôs para dormir, se ele ainda puder agir sozinho.
    /// </summary>
    private void TryWake(Entity<NPCProximitySleepComponent> ent, HTNComponent? htn = null)
    {
        ent.Comp.Sleeping = false;

        // Morreu ou ganhou uma mente enquanto dormia: o NPCSystem decide.
        if (TerminatingOrDeleted(ent) || _mobState.IsIncapacitated(ent))
            return;

        if (TryComp<MindContainerComponent>(ent, out var mind) && mind.HasMind)
            return;

        _npc.WakeNPC(ent, htn);
    }

    /// <summary>
    /// O SleepNPC do upstream não cancela o planejamento em andamento: o job continua na
    /// fila do HTNSystem gastando CPU para um NPC que não vai usar o plano. Medido numa VM:
    /// 1000 NPCs adormecidos de uma vez deixaram o NPCSystem em ~100 ms/s sem nenhum ativo.
    /// Mesmo cancelamento que o HTNSystem faz ao desligar o HTN.
    /// </summary>
    private static void CancelPlanning(HTNComponent htn)
    {
        htn.PlanningToken?.Cancel();
        htn.PlanningToken = null;
        htn.PlanningJob = null;
    }

    private void WakeAll()
    {
        var query = EntityQueryEnumerator<NPCProximitySleepComponent>();
        while (query.MoveNext(out var uid, out var sleep))
        {
            if (sleep.Sleeping)
                TryWake((uid, sleep));
        }
    }

    private void CollectPlayers()
    {
        foreach (var list in _players.Values)
        {
            list.Clear();
            _listPool.Push(list);
        }

        _players.Clear();

        var query = EntityQueryEnumerator<ActorComponent, TransformComponent>();
        while (query.MoveNext(out var uid, out _, out var xform))
        {
            if (xform.MapID == MapId.Nullspace)
                continue;

            if (!_players.TryGetValue(xform.MapID, out var list))
            {
                list = _listPool.Count > 0 ? _listPool.Pop() : new List<Vector2>();
                _players[xform.MapID] = list;
            }

            list.Add(_transform.GetWorldPosition(xform));
        }
    }

    private bool AnyPlayerWithin(TransformComponent xform, float rangeSq)
    {
        if (!_players.TryGetValue(xform.MapID, out var list))
            return false;

        var pos = _transform.GetWorldPosition(xform);
        foreach (var player in list)
        {
            if ((player - pos).LengthSquared() <= rangeSq)
                return true;
        }

        return false;
    }
}

// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Numerics;
using Content.IntegrationTests.Fixtures.Attributes;
using Content.IntegrationTests.Tests.Interaction;
using Content.Server._Oblivion.NPC;
using Content.Server.NPC.HTN;
using Content.Server.Damage.Systems;
using Content.Shared._Oblivion.CCVar;
using Content.Shared.Damage;
using Content.Shared.Damage.Prototypes;
using Content.Shared.Damage.Systems;
using Content.Shared.Mobs;
using Content.Shared.Mobs.Systems;
using Content.Shared.NPC;
using Robust.Shared.GameObjects;
using Robust.Shared.Map;
using Robust.Shared.Prototypes;

namespace Content.IntegrationTests.Tests._Oblivion;

/// <summary>
/// NPCs dormem sem jogador por perto e acordam quando alguém chega ou os ataca.
/// </summary>
[TestOf(typeof(NPCProximitySleepSystem))]
public sealed class NPCProximitySleepTest : InteractionTest
{
    private static readonly EntProtoId Rato = "MobMouse";
    private static readonly ProtoId<DamageTypePrototype> Blunt = "Blunt";

    private const float Perto = 2f;
    private const float Longe = 20f;

    private Vector2 _origem;

    public override async Task DoSetup()
    {
        await base.DoSetup();

        await OverrideCVar(Side.Server, OblivionNpcCVars.ProximityWakeRange, 5f);
        await OverrideCVar(Side.Server, OblivionNpcCVars.ProximitySleepRange, 8f);
        await OverrideCVar(Side.Server, OblivionNpcCVars.ProximityCheckInterval, 0f);
        await OverrideCVar(Side.Server, OblivionNpcCVars.ProximitySleepEnabled, true);

        await Server.WaitPost(() => _origem = Transform.GetWorldPosition(SPlayer));
    }

    private async Task<EntityUid> SpawnRato(float distancia, bool imortal = true)
    {
        var uid = EntityUid.Invalid;
        await Server.WaitPost(() =>
        {
            uid = SEntMan.SpawnEntity(Rato, new MapCoordinates(_origem + new Vector2(distancia, 0f), MapId));
            if (imortal)
                SEntMan.System<GodmodeSystem>().EnableGodmode(uid);
        });
        return uid;
    }

    private bool Acordado(EntityUid uid) => SEntMan.HasComponent<ActiveNPCComponent>(uid);

    private bool DormindoPorDistancia(EntityUid uid)
    {
        return SEntMan.TryGetComponent<NPCProximitySleepComponent>(uid, out var comp) && comp.Sleeping;
    }

    [Test]
    public async Task DormeLongeEAcordaQuandoJogadorChega()
    {
        var perto = await SpawnRato(Perto);
        var longe = await SpawnRato(Longe);
        var morto = await SpawnRato(Longe + 1f);
        await RunTicks(5);

        Assert.Multiple(() =>
        {
            Assert.That(Acordado(perto), "NPC perto do jogador não pode dormir.");
            Assert.That(Acordado(longe), Is.False, "NPC longe do jogador deveria dormir.");
            Assert.That(DormindoPorDistancia(longe), "O sono deveria ser marcado como nosso.");
            Assert.That(SEntMan.GetComponent<HTNComponent>(longe).PlanningJob, Is.Null,
                "Planejamento em andamento deveria ser cancelado ao dormir.");
        });

        await Server.WaitPost(() => SEntMan.System<MobStateSystem>().ChangeMobState(morto, MobState.Dead));

        // Jogador vai até o NPC que estava longe.
        await Server.WaitPost(() =>
            Transform.SetWorldPosition(SPlayer, _origem + new Vector2(Longe, 0f)));
        await RunTicks(5);

        Assert.Multiple(() =>
        {
            Assert.That(Acordado(longe), "NPC deveria acordar com o jogador perto.");
            Assert.That(DormindoPorDistancia(longe), Is.False);
            Assert.That(Acordado(perto), Is.False, "NPC que ficou para trás deveria dormir.");
            Assert.That(Acordado(morto), Is.False, "NPC morto não pode ser acordado.");
        });
    }

    [Test]
    public async Task DanoDeAlguemAcordaDanoAmbienteNao()
    {
        var rato = await SpawnRato(Longe, imortal: false);
        await RunTicks(5);
        Assert.That(DormindoPorDistancia(rato));

        var golpe = new DamageSpecifier(ProtoMan.Index(Blunt), 1);
        var dano = SEntMan.System<DamageableSystem>();

        await Server.WaitPost(() => dano.ChangeDamage(rato, golpe));
        await RunTicks(1);
        Assert.That(Acordado(rato), Is.False, "Dano sem origem não deveria acordar o NPC.");

        await Server.WaitPost(() => dano.ChangeDamage(rato, golpe, origin: SPlayer));
        await RunTicks(5);
        Assert.Multiple(() =>
        {
            Assert.That(Acordado(rato), "Dano de alguém deveria acordar o NPC.");
            Assert.That(DormindoPorDistancia(rato), Is.False);
        });
    }

    [Test]
    public async Task DesligarACVarAcordaTodos()
    {
        var rato = await SpawnRato(Longe);
        await RunTicks(5);
        Assert.That(Acordado(rato), Is.False);

        await OverrideCVar(Side.Server, OblivionNpcCVars.ProximitySleepEnabled, false);
        await RunTicks(2);

        Assert.Multiple(() =>
        {
            Assert.That(Acordado(rato), "Desligar a cvar deveria acordar quem dormia por distância.");
            Assert.That(DormindoPorDistancia(rato), Is.False);
        });
    }
}

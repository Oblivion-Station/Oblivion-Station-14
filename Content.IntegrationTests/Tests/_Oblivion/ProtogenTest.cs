// SPDX-FileCopyrightText: 2026 Oblivion Station Contributors
// SPDX-License-Identifier: AGPL-3.0-or-later

#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using Content.IntegrationTests.Fixtures;
using Content.Medical.Common.Targeting;
using Content.Shared._Oblivion.Damage;
using Content.Shared.Chat;
using Content.Shared.Chat.Prototypes;
using Content.Shared.Damage;
using Content.Shared.Damage.Prototypes;
using Content.Shared.Damage.Systems;
using Content.Shared.Emp;
using Content.Server.Gravity;
using Content.Shared.FixedPoint;
using Content.Shared.Gravity;
using Content.Shared.Movement.Components;
using Content.Shared.Movement.Systems;
using Content.Shared.Stunnable;
using Content.Shared.Traits;
using Robust.Shared.GameObjects;
using Robust.Shared.Prototypes;

namespace Content.IntegrationTests.Tests._Oblivion;

/// <summary>
/// Protogen: as mecânicas que definem a espécie (EMP, cura pela metade, voz de máquina)
/// e a regra de balanceamento dos frames, de que nenhum é só vantagem.
/// </summary>
[TestFixture]
public sealed class ProtogenTest : GameTest
{
    private const string Mob = "MobProtogen";
    private static readonly ProtoId<DamageTypePrototype> Blunt = "Blunt";
    private static readonly ProtoId<DamageTypePrototype> Shock = "Shock";
    private static readonly ProtoId<EmotePrototype> Beep = "Beep";
    private static readonly ProtoId<TraitCategoryPrototype> CategoriaFrame = "ProtogenFrame";

    [Test]
    public async Task EmpDerrubaMachucaEDeixaLento()
    {
        var mapa = await Pair.CreateTestMap();
        EntityUid protogen = default, humano = default;
        float corridaAntes = 0;

        await Server.WaitPost(() =>
        {
            // Sem gravidade ninguém cai: o KnockDownAttemptEvent é cancelado para quem flutua.
            var gravidade = Server.EntMan.EnsureComponent<GravityComponent>(mapa.Grid);
            Server.System<GravitySystem>().EnableGravity(mapa.Grid, gravidade);

            protogen = Server.EntMan.SpawnAtPosition(Mob, mapa.GridCoords);
            humano = Server.EntMan.SpawnAtPosition("MobHuman", mapa.GridCoords);
            Server.System<MovementSpeedModifierSystem>().RefreshMovementSpeedModifiers(protogen);
        });
        await Pair.RunTicksSync(2);

        await Server.WaitPost(() =>
        {
            corridaAntes = Server.EntMan.GetComponent<MovementSpeedModifierComponent>(protogen).SprintSpeedModifier;
            Server.System<SharedEmpSystem>().EmpPulse(mapa.GridCoords, 2f, 100f, TimeSpan.FromSeconds(10));
        });
        await Pair.RunTicksSync(5);

        await Server.WaitAssertion(() =>
        {
            var dano = Server.System<DamageableSystem>();
            Assert.That(Server.EntMan.HasComponent<KnockedDownComponent>(protogen), "EMP deve derrubar o Protogen");
            Assert.That(dano.GetTotalDamage(protogen), Is.GreaterThan(FixedPoint2.Zero), "EMP deve dar choque");
            Assert.That(Server.EntMan.GetComponent<MovementSpeedModifierComponent>(protogen).SprintSpeedModifier,
                Is.LessThan(corridaAntes), "EMP deve deixar lento");

            // O humano do lado não sente nada: a fraqueza é da espécie.
            Assert.That(Server.EntMan.HasComponent<KnockedDownComponent>(humano), Is.False);
            // Só o choque: o mapa de teste é vácuo e o humano sufoca um pouco nesses ticks.
            Assert.That(dano.GetAllDamage(humano).DamageDict.GetValueOrDefault(Shock), Is.EqualTo(FixedPoint2.Zero));
        });
    }

    [Test]
    public async Task CuraRendeMetade()
    {
        var mapa = await Pair.CreateTestMap();
        EntityUid protogen = default, humano = default;
        FixedPoint2 antesP = default, antesH = default;
        var damageable = Server.System<DamageableSystem>();

        await Server.WaitPost(() =>
        {
            protogen = Server.EntMan.SpawnAtPosition(Mob, mapa.GridCoords);
            humano = Server.EntMan.SpawnAtPosition("MobHuman", mapa.GridCoords);
            Assert.That(Server.EntMan.GetComponent<HealingModifierComponent>(protogen).Modifier, Is.EqualTo(0.5f));

            foreach (var alvo in new[] { protogen, humano })
            {
                // Ignora resistência para os dois partirem do mesmo dano (o Protogen leva +10% contundente).
                damageable.ChangeDamage(alvo, new DamageSpecifier(Server.ProtoMan.Index(Blunt), 40),
                    ignoreResistances: true, targetPart: TargetBodyPart.Chest, canMiss: false);
            }
            antesP = damageable.GetTotalDamage(protogen);
            antesH = damageable.GetTotalDamage(humano);
        });

        await Server.WaitPost(() =>
        {
            foreach (var alvo in new[] { protogen, humano })
            {
                damageable.ChangeDamage(alvo, new DamageSpecifier(Server.ProtoMan.Index(Blunt), -20),
                    targetPart: TargetBodyPart.Chest, canMiss: false);
            }
        });

        await Server.WaitAssertion(() =>
        {
            var curadoP = (antesP - damageable.GetTotalDamage(protogen)).Float();
            var curadoH = (antesH - damageable.GetTotalDamage(humano)).Float();
            Assert.That(curadoH, Is.GreaterThan(0f));
            Assert.That(curadoP / curadoH, Is.EqualTo(0.5f).Within(0.05f), $"Protogen={curadoP} humano={curadoH}");
        });
    }

    [Test]
    public async Task ChoqueDoiMais()
    {
        var mapa = await Pair.CreateTestMap();
        EntityUid protogen = default, humano = default;
        var damageable = Server.System<DamageableSystem>();

        await Server.WaitPost(() =>
        {
            protogen = Server.EntMan.SpawnAtPosition(Mob, mapa.GridCoords);
            humano = Server.EntMan.SpawnAtPosition("MobHuman", mapa.GridCoords);
            foreach (var alvo in new[] { protogen, humano })
            {
                damageable.ChangeDamage(alvo, new DamageSpecifier(Server.ProtoMan.Index(Shock), 20),
                    targetPart: TargetBodyPart.Chest, canMiss: false);
            }
        });

        await Server.WaitAssertion(() =>
        {
            var razao = damageable.GetTotalDamage(protogen).Float() / damageable.GetTotalDamage(humano).Float();
            Assert.That(razao, Is.EqualTo(1.25f).Within(0.05f));
        });
    }

    [Test]
    public async Task EmotesDeMaquinaSemPerderOsDeMao()
    {
        var mapa = await Pair.CreateTestMap();

        await Server.WaitAssertion(() =>
        {
            var protogen = Server.EntMan.SpawnAtPosition(Mob, mapa.GridCoords);
            var humano = Server.EntMan.SpawnAtPosition("MobHuman", mapa.GridCoords);
            var chat = Server.System<SharedChatSystem>();

            foreach (var id in new[] { "Beep", "Chime", "Buzz", "Buzz-Two", "Ping", "Clap", "Scream" })
            {
                var emote = Server.ProtoMan.Index<EmotePrototype>(id);
                Assert.That(chat.AllowedToUseEmote(protogen, emote), $"Protogen deveria poder usar {id}");
            }

            Assert.That(chat.AllowedToUseEmote(humano, Server.ProtoMan.Index(Beep)), Is.False,
                "a tag nova não pode vazar para outras espécies");
        });
    }

    /// <summary>
    /// Regra de balanceamento dos frames: todo frame tem pelo menos uma vantagem e uma
    /// desvantagem, só um pode ser escolhido, e só o Protogen os vê.
    /// </summary>
    [Test]
    public async Task TodoFrameTemCusto()
    {
        await Server.WaitAssertion(() =>
        {
            var categoria = Server.ProtoMan.Index(CategoriaFrame);
            Assert.That(categoria.MaxTraitPoints, Is.EqualTo(1));

            var frames = Server.ProtoMan.EnumeratePrototypes<TraitPrototype>()
                .Where(t => t.Category == CategoriaFrame)
                .ToList();
            Assert.That(frames, Has.Count.GreaterThanOrEqualTo(3));

            var factory = Server.EntMan.ComponentFactory;
            foreach (var trait in frames)
            {
                Assert.That(trait.Cost, Is.EqualTo(1), trait.ID);
                Assert.That(trait.IncludedSpecies.Select(s => s.Id), Is.EquivalentTo(new[] { "Protogen" }), trait.ID);

                var nome = factory.GetComponentName(typeof(IntrinsicModifiersComponent));
                Assert.That(trait.Components.TryGetValue(nome, out var reg), trait.ID);
                var comp = (IntrinsicModifiersComponent) reg!.Component;

                var valores = new List<float> { comp.WalkSpeedModifier, comp.SprintSpeedModifier };
                var coeficientes = comp.Damage?.Coefficients.Values.ToList() ?? new List<float>();

                var vantagem = comp.WalkSpeedModifier > 1f || comp.SprintSpeedModifier > 1f || coeficientes.Any(c => c < 1f);
                var custo = comp.WalkSpeedModifier < 1f || comp.SprintSpeedModifier < 1f || coeficientes.Any(c => c > 1f);
                Assert.That(vantagem, $"{trait.ID} não dá vantagem nenhuma");
                Assert.That(custo, $"{trait.ID} não custa nada");
                Assert.That(valores.Concat(coeficientes).All(v => v is >= 0.5f and <= 1.5f),
                    $"{trait.ID} tem valor fora de 0,5 a 1,5");
            }
        });
    }
}

// SPDX-FileCopyrightText: 2026 Oblivion Station Contributors
// SPDX-License-Identifier: AGPL-3.0-or-later

#nullable enable
using System.Collections.Generic;
using Content.IntegrationTests.Fixtures;
using Content.Shared.Damage;
using Content.Shared.Damage.Components;
using Content.Shared.Damage.Prototypes;
using Content.Shared.Humanoid.Prototypes;
using Robust.Shared.GameObjects;

namespace Content.IntegrationTests.Tests._Oblivion;

/// <summary>
/// Convenções de balanceamento do Trauma que espécie portada de outro fork precisa seguir.
/// Pegou Decapoid, Kodepiia e Shadekin na auditoria da sincronização #13.
/// </summary>
[TestFixture]
public sealed class SpeciesBalanceConventionTest : GameTest
{
    /// <summary>
    /// No Trauma, perfuração de armadura reduz armadura, não a espécie: todo conjunto de
    /// resistências de espécie tem ignoreArmorPierceFlags: All. Sem isso, munição perfurante
    /// apaga as resistências da espécie e também as fraquezas.
    /// </summary>
    [Test]
    public async Task ResistenciaDeEspecieIgnoraPerfuracao()
    {
        await Server.WaitAssertion(() =>
        {
            var faltando = new List<string>();
            foreach (var species in Server.ProtoMan.EnumeratePrototypes<SpeciesPrototype>())
            {
                if (!species.RoundStart)
                    continue;

                var mob = Server.ProtoMan.Index(species.Prototype);
                if (!mob.TryGetComponent<DamageableComponent>(out var damageable, Server.EntMan.ComponentFactory))
                    continue;

                if (damageable.DamageModifierSetId is not { } setId)
                    continue;

                var set = Server.ProtoMan.Index<DamageModifierSetPrototype>(setId);
                if (set.IgnoreArmorPierceFlags != (int) PartialArmorPierceFlags.All)
                    faltando.Add($"{species.ID} ({setId})");
            }

            Assert.That(faltando, Is.Empty,
                "conjunto de resistência de espécie sem ignoreArmorPierceFlags: All");
        });
    }
}

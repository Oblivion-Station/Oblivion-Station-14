// SPDX-FileCopyrightText: 2026 Oblivion Station Contributors
// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Shared.Body;
using Content.Shared.Damage;
using Content.Shared.Damage.Systems;
using Robust.Shared.Timing;

namespace Content.Shared._Oblivion.Damage;

public sealed class HealingModifierSystem : EntitySystem
{
    [Dependency] private readonly IGameTiming _timing = default!;

    private EntityQuery<HealingModifierComponent> _query;
    private EntityQuery<BodyComponent> _bodyQuery;

    public override void Initialize()
    {
        base.Initialize();

        _query = GetEntityQuery<HealingModifierComponent>();
        _bodyQuery = GetEntityQuery<BodyComponent>();

        SubscribeLocalEvent<HealingModifierComponent, BeforeDamageChangedEvent>(OnBeforeDamageChanged);
        SubscribeLocalEvent<HealingModifierComponent, DamageDealtEvent>(OnDamageDealt);
        SubscribeLocalEvent<OrganComponent, BeforeDamageChangedEvent>(OnPartBeforeDamageChanged);
    }

    // Cura mandada para o mob. Num corpo, o DamageableSystem divide o resultado entre as
    // partes logo em seguida, no mesmo ChangeDamage; reduzimos aqui e marcamos para as
    // partes não reduzirem de novo. A sobra de cura que uma parte não usa passa para a
    // próxima, então reduzir na parte, nesse caminho, devolveria a cura perdida.
    private void OnBeforeDamageChanged(Entity<HealingModifierComponent> ent, ref BeforeDamageChangedEvent args)
    {
        if (args.Cancelled || ent.Comp.Modifier == 1f)
            return;

        var scaled = Apply(args.Damage, ent.Comp.Modifier);
        if (ReferenceEquals(scaled, args.Damage))
            return;

        args.Damage = scaled;
        if (_bodyQuery.HasComp(ent))
        {
            ent.Comp.Routing = true;
            ent.Comp.RoutingTick = _timing.CurTick;
        }
    }

    private void OnDamageDealt(Entity<HealingModifierComponent> ent, ref DamageDealtEvent args)
    {
        ent.Comp.Routing = false;
    }

    // Cura que entra direto numa parte do corpo, sem passar pelo mob.
    private void OnPartBeforeDamageChanged(Entity<OrganComponent> ent, ref BeforeDamageChangedEvent args)
    {
        if (args.Cancelled || ent.Comp.Body is not { } body || !_query.TryComp(body, out var comp))
            return;

        if (comp.Modifier == 1f)
            return;

        if (comp.Routing && comp.RoutingTick == _timing.CurTick)
            return;

        args.Damage = Apply(args.Damage, comp.Modifier);
    }

    /// <summary>
    /// Devolve uma cópia com os valores negativos multiplicados; os positivos passam iguais.
    /// Sem cura no specifier, devolve o próprio objeto.
    /// </summary>
    public static DamageSpecifier Apply(DamageSpecifier damage, float modifier)
    {
        var anyHealing = false;
        foreach (var value in damage.DamageDict.Values)
        {
            if (value < 0)
            {
                anyHealing = true;
                break;
            }
        }

        if (!anyHealing)
            return damage;

        var result = new DamageSpecifier();
        result.CopyMetadata(damage);
        foreach (var (type, value) in damage.DamageDict)
        {
            result.DamageDict[type] = value < 0 ? value * modifier : value;
        }

        return result;
    }
}

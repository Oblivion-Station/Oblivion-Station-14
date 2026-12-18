// SPDX-FileCopyrightText: 2026 Oblivion Station Contributors
// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Shared.Damage;
using Content.Shared.Damage.Systems;
using Content.Shared.Movement.Systems;

namespace Content.Shared._Oblivion.Damage;

public sealed partial class IntrinsicModifiersSystem : EntitySystem
{
    [Dependency] private MovementSpeedModifierSystem _movement = default!;

    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<IntrinsicModifiersComponent, DamageModifyEvent>(OnDamageModify);
        SubscribeLocalEvent<IntrinsicModifiersComponent, RefreshMovementSpeedModifiersEvent>(OnRefreshSpeed);
        SubscribeLocalEvent<IntrinsicModifiersComponent, ComponentStartup>(OnStartup);
        SubscribeLocalEvent<IntrinsicModifiersComponent, ComponentShutdown>(OnShutdown);
    }

    // Em corpo com partes, o DamageModifyEvent chega no mob uma vez para cada parte atingida,
    // com o dano daquela parte; então o conjunto é aplicado uma vez só por pedaço de dano.
    private void OnDamageModify(Entity<IntrinsicModifiersComponent> ent, ref DamageModifyEvent args)
    {
        if (ent.Comp.Damage is not { } set)
            return;

        args.Damage = DamageSpecifier.ApplyModifierSet(args.Damage,
            DamageSpecifier.PenetrateArmor(set, args.Damage.ArmorPenetration));
    }

    private void OnRefreshSpeed(Entity<IntrinsicModifiersComponent> ent, ref RefreshMovementSpeedModifiersEvent args)
    {
        // No ComponentShutdown o componente ainda está na entidade; sem isto o refresh
        // de saída aplicaria o modificador de novo e a velocidade não voltaria.
        if (ent.Comp.LifeStage >= ComponentLifeStage.Stopping)
            return;

        args.ModifySpeed(ent.Comp.WalkSpeedModifier, ent.Comp.SprintSpeedModifier);
    }

    private void OnStartup(Entity<IntrinsicModifiersComponent> ent, ref ComponentStartup args)
    {
        _movement.RefreshMovementSpeedModifiers(ent.Owner);
    }

    private void OnShutdown(Entity<IntrinsicModifiersComponent> ent, ref ComponentShutdown args)
    {
        if (!TerminatingOrDeleted(ent))
            _movement.RefreshMovementSpeedModifiers(ent.Owner);
    }
}

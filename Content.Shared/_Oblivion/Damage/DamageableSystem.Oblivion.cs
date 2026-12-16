// SPDX-FileCopyrightText: 2026 Oblivion Station Contributors
// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Shared._Oblivion.Damage;

namespace Content.Shared.Damage.Systems;

public sealed partial class DamageableSystem
{
    [Dependency] private HealingModifierSystem _healingModifier = default!;
}

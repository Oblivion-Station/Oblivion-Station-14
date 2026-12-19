// SPDX-FileCopyrightText: 2026 Oblivion Station Contributors
// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Shared.Damage;
using Robust.Shared.GameStates;

namespace Content.Shared._Oblivion.Damage;

/// <summary>
/// Resistências e velocidade que fazem parte do corpo, somadas às da espécie.
/// Feito para traços que mudam o corpo (o frame do Protogen, por exemplo) sem
/// trocar o damageModifierSet da espécie e sem ocupar slot de roupa.
/// </summary>
[RegisterComponent, NetworkedComponent, AutoGenerateComponentState]
public sealed partial class IntrinsicModifiersComponent : Component
{
    /// <summary>
    /// Aplicado ao dano recebido, depois do damageModifierSet da espécie.
    /// Perfuração de armadura reduz este conjunto como reduz o da espécie.
    /// </summary>
    [DataField, AutoNetworkedField]
    public DamageModifierSet? Damage;

    [DataField, AutoNetworkedField]
    public float WalkSpeedModifier = 1f;

    [DataField, AutoNetworkedField]
    public float SprintSpeedModifier = 1f;
}

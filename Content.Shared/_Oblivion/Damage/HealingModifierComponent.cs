// SPDX-FileCopyrightText: 2026 Oblivion Station Contributors
// SPDX-License-Identifier: AGPL-3.0-or-later

using Robust.Shared.GameStates;

namespace Content.Shared._Oblivion.Damage;

/// <summary>
/// Multiplica toda cura que esta entidade recebe: química, tópica, solda, regeneração.
/// Dano não é afetado.
/// </summary>
/// <remarks>
/// Vai no mob. Em corpo com partes a cura chega por dois caminhos, e os dois são cobertos:
/// pelo mob, que depois divide entre as partes (ChangeDamage), e direto em cada parte
/// (HealEvenly, HealDistributed, usados pela solda e por vários químicos). Nesses dois a
/// quantia pedida é reduzida antes de cada parte limitar a cura ao dano que tem.
/// Inspirado no UniversalHealModifier de Far Horizons, que mexia no DamageableSystem;
/// aqui ele só escuta o BeforeDamageChangedEvent, que já existe.
/// </remarks>
[RegisterComponent, NetworkedComponent, AutoGenerateComponentState]
public sealed partial class HealingModifierComponent : Component
{
    /// <summary>
    /// Fator aplicado a cada valor negativo (cura). 0,5 cura pela metade.
    /// </summary>
    [DataField, AutoNetworkedField]
    public float Modifier = 1f;

    /// <summary>
    /// Ligado entre o BeforeDamageChangedEvent do mob e o DamageDealtEvent dele, enquanto
    /// a cura já reduzida é dividida entre as partes. Evita reduzir duas vezes.
    /// </summary>
    [ViewVariables]
    public bool Routing;

    /// <summary>
    /// Tick em que <see cref="Routing"/> foi ligado. Se o ChangeDamage do mob sair antes
    /// de dividir (cancelado por outro sistema), o flag não vale para o tick seguinte.
    /// </summary>
    [ViewVariables]
    public Robust.Shared.Timing.GameTick RoutingTick;

    /// <summary>
    /// Maior que zero enquanto um HealEvenly/HealDistributed do corpo reparte entre as
    /// partes uma cura já reduzida. Ligado e desligado em volta do laço, com finally.
    /// </summary>
    [ViewVariables]
    public int BodyHealDepth;
}

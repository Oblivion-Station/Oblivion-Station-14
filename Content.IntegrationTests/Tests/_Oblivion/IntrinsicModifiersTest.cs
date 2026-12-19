// SPDX-FileCopyrightText: 2026 Oblivion Station Contributors
// SPDX-License-Identifier: AGPL-3.0-or-later

#nullable enable
using Content.IntegrationTests.Fixtures;
using Content.Medical.Common.Targeting;
using Content.Shared._Oblivion.Damage;
using Content.Shared.Damage;
using Content.Shared.Damage.Prototypes;
using Content.Shared.Damage.Systems;
using Content.Shared.FixedPoint;
using Content.Shared.Movement.Components;
using Content.Shared.Movement.Systems;
using Robust.Shared.GameObjects;
using Robust.Shared.Prototypes;

namespace Content.IntegrationTests.Tests._Oblivion;

/// <summary>
/// HealingModifier e IntrinsicModifiers: o primeiro reduz só cura, o segundo soma
/// resistência e velocidade ao corpo. Os testes com MobHuman conferem que, no corpo
/// com partes, cada modificador é aplicado uma vez, e não uma vez por camada.
/// </summary>
[TestFixture]
public sealed class IntrinsicModifiersTest : GameTest
{
    private static readonly ProtoId<DamageTypePrototype> Blunt = "Blunt";

    [TestPrototypes]
    private const string Prototypes = @"
- type: entity
  id: OblivionTestHealHalf
  components:
  - type: Damageable
  - type: Injurable
    damageContainer: Biological
  - type: HealingModifier
    modifier: 0.5

- type: entity
  id: OblivionTestBluntHalf
  components:
  - type: Damageable
  - type: Injurable
    damageContainer: Biological
  - type: IntrinsicModifiers
    damage:
      coefficients:
        Blunt: 0.5
";

    private DamageSpecifier Dano(float quantidade)
        => new(Server.ProtoMan.Index(Blunt), FixedPoint2.New(quantidade));

    private FixedPoint2 Total(EntityUid uid)
        => Server.System<DamageableSystem>().GetTotalDamage(uid);

    [Test]
    public async Task CuraReduzidaDanoIgual()
    {
        var mapa = await Pair.CreateTestMap();
        EntityUid alvo = default;
        var damageable = Server.System<DamageableSystem>();

        await Server.WaitPost(() =>
        {
            alvo = Server.EntMan.SpawnAtPosition("OblivionTestHealHalf", mapa.GridCoords);
            damageable.ChangeDamage(alvo, Dano(20));
        });
        await Server.WaitAssertion(() =>
            Assert.That(Total(alvo), Is.EqualTo(FixedPoint2.New(20)), "dano não deve ser alterado"));

        await Server.WaitPost(() => damageable.ChangeDamage(alvo, Dano(-10)));
        await Server.WaitAssertion(() =>
            Assert.That(Total(alvo), Is.EqualTo(FixedPoint2.New(15)), "cura de 10 deve virar 5"));

        // Cura que ignora resistência (a maioria dos químicos) também passa pelo modificador.
        await Server.WaitPost(() => damageable.ChangeDamage(alvo, Dano(-10), ignoreResistances: true));
        await Server.WaitAssertion(() =>
            Assert.That(Total(alvo), Is.EqualTo(FixedPoint2.New(10))));
    }

    [Test]
    public async Task ResistenciaIntrinseca()
    {
        var mapa = await Pair.CreateTestMap();
        EntityUid alvo = default;
        var damageable = Server.System<DamageableSystem>();

        await Server.WaitPost(() =>
        {
            alvo = Server.EntMan.SpawnAtPosition("OblivionTestBluntHalf", mapa.GridCoords);
            damageable.ChangeDamage(alvo, Dano(20));
        });
        await Server.WaitAssertion(() => Assert.That(Total(alvo), Is.EqualTo(FixedPoint2.New(10))));

        // Como o damageModifierSet, não vale para dano que ignora resistências.
        await Server.WaitPost(() => damageable.ChangeDamage(alvo, Dano(20), ignoreResistances: true));
        await Server.WaitAssertion(() => Assert.That(Total(alvo), Is.EqualTo(FixedPoint2.New(30))));

        // Cura não é afetada por coeficiente de resistência.
        await Server.WaitPost(() => damageable.ChangeDamage(alvo, Dano(-10)));
        await Server.WaitAssertion(() => Assert.That(Total(alvo), Is.EqualTo(FixedPoint2.New(20))));
    }

    /// <summary>
    /// No corpo com partes o DamageModifyEvent chega no mob pela parte atingida.
    /// Se o conjunto fosse aplicado duas vezes, a razão seria 0,25 em vez de 0,5.
    /// </summary>
    [Test]
    public async Task ResistenciaIntrinsecaNoCorpoAplicaUmaVez()
    {
        var mapa = await Pair.CreateTestMap();
        EntityUid controle = default, teste = default;
        var damageable = Server.System<DamageableSystem>();

        await Server.WaitPost(() =>
        {
            controle = Server.EntMan.SpawnAtPosition("MobHuman", mapa.GridCoords);
            teste = Server.EntMan.SpawnAtPosition("MobHuman", mapa.GridCoords);
            var comp = Server.EntMan.AddComponent<IntrinsicModifiersComponent>(teste);
            comp.Damage = new DamageModifierSet { Coefficients = { ["Blunt"] = 0.5f } };

            foreach (var alvo in new[] { controle, teste })
            {
                damageable.ChangeDamage(alvo, Dano(40),
                    targetPart: TargetBodyPart.Chest, canMiss: false);
            }
        });

        await Server.WaitAssertion(() =>
        {
            var razao = Total(teste).Float() / Total(controle).Float();
            Assert.That(Total(controle).Float(), Is.GreaterThan(0f));
            Assert.That(razao, Is.EqualTo(0.5f).Within(0.05f),
                $"controle={Total(controle)} teste={Total(teste)}");
        });
    }

    /// <summary>
    /// Com o HealingModifier no mob, a cura chega pela metade pelos dois caminhos:
    /// mandada para o mob (dividida entre as partes) e direto nas partes (HealEvenly,
    /// que a solda e vários químicos usam). O dano chega inteiro.
    /// </summary>
    [TestCase(false)]
    [TestCase(true)]
    public async Task CuraReduzidaNoCorpo(bool healEvenly)
    {
        var mapa = await Pair.CreateTestMap();
        EntityUid controle = default, teste = default;
        var damageable = Server.System<DamageableSystem>();
        FixedPoint2 antesControle = default, antesTeste = default;

        await Server.WaitPost(() =>
        {
            controle = Server.EntMan.SpawnAtPosition("MobHuman", mapa.GridCoords);
            teste = Server.EntMan.SpawnAtPosition("MobHuman", mapa.GridCoords);
            Server.EntMan.AddComponent<HealingModifierComponent>(teste).Modifier = 0.5f;

            // Dano espalhado em várias partes, para a cura também precisar se espalhar.
            foreach (var alvo in new[] { controle, teste })
            {
                foreach (var parte in new[] { TargetBodyPart.Chest, TargetBodyPart.Head, TargetBodyPart.LeftArm })
                {
                    damageable.ChangeDamage(alvo, Dano(30), targetPart: parte, canMiss: false);
                }
            }

            antesControle = Total(controle);
            antesTeste = Total(teste);
        });

        await Server.WaitPost(() =>
        {
            foreach (var alvo in new[] { controle, teste })
            {
                if (healEvenly)
                    damageable.HealEvenly(alvo, FixedPoint2.New(-30));
                else
                    damageable.ChangeDamage(alvo, Dano(-20), targetPart: TargetBodyPart.Chest, canMiss: false);
            }
        });

        await Server.WaitAssertion(() =>
        {
            Assert.That(antesTeste.Float(), Is.EqualTo(antesControle.Float()).Within(0.5f),
                "o modificador de cura não pode mexer no dano");

            var curadoControle = (antesControle - Total(controle)).Float();
            var curadoTeste = (antesTeste - Total(teste)).Float();
            Assert.That(curadoControle, Is.GreaterThan(0f));
            Assert.That(curadoTeste / curadoControle, Is.EqualTo(0.5f).Within(0.05f),
                $"curado controle={curadoControle} teste={curadoTeste}");
        });
    }

    /// <summary>
    /// HealEvenly limita a cura ao dano de cada parte. A redução tem que vir antes desse
    /// limite: 4 de dano e um pedido de 10 viram 5, que cura tudo. Reduzir depois deixaria
    /// 2, depois 1, e um resto que nunca sai.
    /// </summary>
    [Test]
    public async Task CuraReduzidaNaoDeixaResto()
    {
        var mapa = await Pair.CreateTestMap();
        EntityUid teste = default;
        var damageable = Server.System<DamageableSystem>();

        await Server.WaitPost(() =>
        {
            teste = Server.EntMan.SpawnAtPosition("MobHuman", mapa.GridCoords);
            Server.EntMan.AddComponent<HealingModifierComponent>(teste).Modifier = 0.5f;
            damageable.ChangeDamage(teste, Dano(4), targetPart: TargetBodyPart.Chest, canMiss: false);
        });

        await Server.WaitPost(() => damageable.HealEvenly(teste, FixedPoint2.New(-10)));

        await Server.WaitAssertion(() =>
        {
            var blunt = damageable.GetAllDamage(teste).DamageDict.GetValueOrDefault(Blunt);
            Assert.That(blunt, Is.EqualTo(FixedPoint2.Zero), $"sobrou {blunt} de Blunt");
            Assert.That(Server.EntMan.GetComponent<HealingModifierComponent>(teste).BodyHealDepth, Is.Zero,
                "o escopo da cura no corpo tem que fechar");
        });
    }

    [Test]
    public void EscalaNuncaZeraCura()
    {
        Assert.That(HealingModifierSystem.Scale(-FixedPoint2.Epsilon, 0.5f), Is.EqualTo(-FixedPoint2.Epsilon));
        Assert.That(HealingModifierSystem.Scale(FixedPoint2.New(-10), 0.5f), Is.EqualTo(FixedPoint2.New(-5)));
        Assert.That(HealingModifierSystem.Scale(FixedPoint2.New(10), 0.5f), Is.EqualTo(FixedPoint2.New(10)));
        Assert.That(HealingModifierSystem.Scale(FixedPoint2.New(-10), 0f), Is.EqualTo(FixedPoint2.Zero));
    }

    [Test]
    public async Task VelocidadeEntraESai()
    {
        var mapa = await Pair.CreateTestMap();
        EntityUid alvo = default;
        float corridaBase = 0, caminhadaBase = 0;

        await Server.WaitPost(() =>
        {
            alvo = Server.EntMan.SpawnAtPosition("MobHuman", mapa.GridCoords);
            Server.System<MovementSpeedModifierSystem>().RefreshMovementSpeedModifiers(alvo);
        });
        await Pair.RunTicksSync(2);

        await Server.WaitPost(() =>
        {
            var mov = Server.EntMan.GetComponent<MovementSpeedModifierComponent>(alvo);
            corridaBase = mov.SprintSpeedModifier;
            caminhadaBase = mov.WalkSpeedModifier;

            var comp = new IntrinsicModifiersComponent
            {
                SprintSpeedModifier = 0.75f,
                WalkSpeedModifier = 0.85f,
            };
            Server.EntMan.AddComponent(alvo, comp);
        });
        await Pair.RunTicksSync(2);

        await Server.WaitAssertion(() =>
        {
            var mov = Server.EntMan.GetComponent<MovementSpeedModifierComponent>(alvo);
            Assert.That(mov.SprintSpeedModifier, Is.EqualTo(corridaBase * 0.75f).Within(0.001f));
            Assert.That(mov.WalkSpeedModifier, Is.EqualTo(caminhadaBase * 0.85f).Within(0.001f));
            Server.EntMan.RemoveComponent<IntrinsicModifiersComponent>(alvo);
        });
        await Pair.RunTicksSync(2);

        await Server.WaitAssertion(() =>
        {
            var mov = Server.EntMan.GetComponent<MovementSpeedModifierComponent>(alvo);
            Assert.That(mov.SprintSpeedModifier, Is.EqualTo(corridaBase).Within(0.001f));
            Assert.That(mov.WalkSpeedModifier, Is.EqualTo(caminhadaBase).Within(0.001f));
        });
    }
}

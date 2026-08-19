using NUnit.Framework;
using UnityEngine;

public sealed class FakeDamageableForTests : MonoBehaviour, IEnemyDamageable
{
    public bool IsAlive { get; private set; } = true;
    public int TotalDamage { get; private set; }

    public void TakeDamage(int damage)
    {
        TotalDamage += damage;
    }
}

public class CombatRegistryTests
{
    [Test]
    public void DamageAllEnemies_DamagesEachRegisteredEnemyOnce()
    {
        var firstObject = new GameObject("FirstEnemy");
        var secondObject = new GameObject("SecondEnemy");
        var first = firstObject.AddComponent<FakeDamageableForTests>();
        var second = secondObject.AddComponent<FakeDamageableForTests>();

        try
        {
            CombatRegistry.RegisterDamageable(first);
            CombatRegistry.RegisterDamageable(second);

            int damagedCount = CombatRegistry.DamageAllEnemies(25);

            Assert.That(damagedCount, Is.EqualTo(2));
            Assert.That(first.TotalDamage, Is.EqualTo(25));
            Assert.That(second.TotalDamage, Is.EqualTo(25));
        }
        finally
        {
            CombatRegistry.UnregisterDamageable(first);
            CombatRegistry.UnregisterDamageable(second);
            Object.DestroyImmediate(firstObject);
            Object.DestroyImmediate(secondObject);
        }
    }
}

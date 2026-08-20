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

    [Test]
    public void VisitPlayerProjectiles_UsesSnapshotWhenVisitorDisablesObjects()
    {
        var first = new GameObject("FirstPlayerBullet");
        var second = new GameObject("SecondPlayerBullet");
        int visited = 0;

        try
        {
            CombatRegistry.RegisterPlayerProjectile(first);
            CombatRegistry.RegisterPlayerProjectile(second);

            int count = CombatRegistry.VisitPlayerProjectiles(projectile =>
            {
                visited++;
                CombatRegistry.UnregisterPlayerProjectile(projectile);
            });

            Assert.That(count, Is.EqualTo(2));
            Assert.That(visited, Is.EqualTo(2));
            Assert.That(CombatRegistry.VisitPlayerProjectiles(_ => { }), Is.EqualTo(0));
        }
        finally
        {
            CombatRegistry.UnregisterPlayerProjectile(first);
            CombatRegistry.UnregisterPlayerProjectile(second);
            Object.DestroyImmediate(first);
            Object.DestroyImmediate(second);
        }
    }

    [Test]
    public void PlayerRegistration_OnlyOwnerCanClearCurrentPlayer()
    {
        var player = new GameObject("Player");
        var other = new GameObject("Other");

        try
        {
            CombatRegistry.RegisterPlayer(player);
            CombatRegistry.UnregisterPlayer(other);

            Assert.That(CombatRegistry.Player, Is.SameAs(player));

            CombatRegistry.UnregisterPlayer(player);
            Assert.That(CombatRegistry.Player, Is.Null);
        }
        finally
        {
            CombatRegistry.UnregisterPlayer(player);
            Object.DestroyImmediate(player);
            Object.DestroyImmediate(other);
        }
    }
}

using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 전투 중 자주 조회하는 적과 적 탄환을 등록해 두는 런타임 레지스트리입니다.
/// 폭탄처럼 전체 대상을 처리하는 기능이 매번 씬 전체를 검색하지 않도록 합니다.
/// </summary>
public static class CombatRegistry
{
    private static readonly HashSet<MonoBehaviour> Damageables = new HashSet<MonoBehaviour>();
    private static readonly HashSet<GameObject> EnemyProjectiles = new HashSet<GameObject>();
    private static readonly HashSet<GameObject> PlayerProjectiles = new HashSet<GameObject>();
    private static readonly List<MonoBehaviour> DamageableSnapshot = new List<MonoBehaviour>();
    private static readonly List<GameObject> ProjectileSnapshot = new List<GameObject>();
    private static readonly List<GameObject> PlayerProjectileSnapshot = new List<GameObject>();

    public static GameObject Player { get; private set; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void Reset()
    {
        Damageables.Clear();
        EnemyProjectiles.Clear();
        PlayerProjectiles.Clear();
        DamageableSnapshot.Clear();
        ProjectileSnapshot.Clear();
        PlayerProjectileSnapshot.Clear();
        Player = null;
    }

    public static void RegisterDamageable(MonoBehaviour component)
    {
        if (component is IEnemyDamageable)
        {
            Damageables.Add(component);
        }
    }

    public static void UnregisterDamageable(MonoBehaviour component)
    {
        if (component != null)
        {
            Damageables.Remove(component);
        }
    }

    public static void RegisterEnemyProjectile(GameObject projectile)
    {
        if (projectile != null)
        {
            EnemyProjectiles.Add(projectile);
        }
    }

    public static void UnregisterEnemyProjectile(GameObject projectile)
    {
        if (projectile != null)
        {
            EnemyProjectiles.Remove(projectile);
        }
    }

    public static void RegisterPlayerProjectile(GameObject projectile)
    {
        if (projectile != null)
        {
            PlayerProjectiles.Add(projectile);
        }
    }

    public static void UnregisterPlayerProjectile(GameObject projectile)
    {
        if (projectile != null)
        {
            PlayerProjectiles.Remove(projectile);
        }
    }

    public static void RegisterPlayer(GameObject player)
    {
        if (player != null)
        {
            Player = player;
        }
    }

    public static void UnregisterPlayer(GameObject player)
    {
        if (Player == player)
        {
            Player = null;
        }
    }

    public static int DamageAllEnemies(int damage, Action<Transform> beforeDamage = null)
    {
        if (damage <= 0)
        {
            return 0;
        }

        Damageables.RemoveWhere(component => component == null);
        DamageableSnapshot.Clear();
        DamageableSnapshot.AddRange(Damageables);
        int damagedCount = 0;

        foreach (MonoBehaviour component in DamageableSnapshot)
        {
            if (component == null)
            {
                continue;
            }

            var damageable = component as IEnemyDamageable;
            if (damageable == null || !damageable.IsAlive)
            {
                continue;
            }

            beforeDamage?.Invoke(component.transform);
            damageable.TakeDamage(damage);
            damagedCount++;
        }

        return damagedCount;
    }

    public static int VisitEnemyProjectiles(Action<GameObject> visitor)
    {
        if (visitor == null)
        {
            throw new ArgumentNullException(nameof(visitor));
        }

        EnemyProjectiles.RemoveWhere(projectile => projectile == null);
        ProjectileSnapshot.Clear();
        ProjectileSnapshot.AddRange(EnemyProjectiles);
        int visitedCount = 0;

        foreach (GameObject projectile in ProjectileSnapshot)
        {
            if (projectile == null)
            {
                continue;
            }

            visitor(projectile);
            visitedCount++;
        }

        return visitedCount;
    }

    public static int VisitPlayerProjectiles(Action<GameObject> visitor)
    {
        if (visitor == null)
        {
            throw new ArgumentNullException(nameof(visitor));
        }

        PlayerProjectiles.RemoveWhere(projectile => projectile == null);
        PlayerProjectileSnapshot.Clear();
        PlayerProjectileSnapshot.AddRange(PlayerProjectiles);
        int visitedCount = 0;

        foreach (GameObject projectile in PlayerProjectileSnapshot)
        {
            if (projectile == null)
            {
                continue;
            }

            visitor(projectile);
            visitedCount++;
        }

        return visitedCount;
    }
}

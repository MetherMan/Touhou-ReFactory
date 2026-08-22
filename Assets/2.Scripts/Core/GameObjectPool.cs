using System.Collections.Generic;
using UnityEngine;

public struct PooledObjectHandle
{
    public GameObject Instance { get; }
    public int SpawnVersion { get; }

    internal PooledObjectHandle(GameObject instance, int spawnVersion)
    {
        Instance = instance;
        SpawnVersion = spawnVersion;
    }

    public bool IsValid => GameObjectPool.IsSpawnVersionCurrent(Instance, SpawnVersion);

    public void Despawn()
    {
        if (IsValid)
        {
            GameObjectPool.Despawn(Instance);
        }
    }
}

/// <summary>
/// 수명이 짧은 투사체와 전투 이펙트를 프리팹별로 재사용하는 런타임 풀입니다.
/// 풀에 속하지 않은 오브젝트를 Despawn하면 기존 Destroy 동작으로 안전하게 폴백합니다.
/// </summary>
public static class GameObjectPool
{
    private const int DefaultCapacityPerPrefab = 256;

    private static readonly Dictionary<GameObject, Stack<PooledInstance>> Pools =
        new Dictionary<GameObject, Stack<PooledInstance>>();

    public static int SpawnRequests { get; private set; }
    public static int InstantiatedCount { get; private set; }
    public static int ReusedCount { get; private set; }
    public static int ReturnedCount { get; private set; }
    public static int DiscardedCount { get; private set; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        Pools.Clear();
        ResetStatistics();
    }

    public static GameObject Spawn(GameObject prefab, Vector3 position, Quaternion rotation)
    {
        if (prefab == null)
        {
            return null;
        }

        SpawnRequests++;
        if (!Pools.TryGetValue(prefab, out Stack<PooledInstance> pool))
        {
            pool = new Stack<PooledInstance>();
            Pools.Add(prefab, pool);
        }

        while (pool.Count > 0)
        {
            PooledInstance candidate = pool.Pop();
            if (candidate == null)
            {
                continue;
            }

            candidate.PrepareForSpawn(position, rotation);
            ReusedCount++;
            return candidate.gameObject;
        }

        GameObject instance = Object.Instantiate(prefab, position, rotation);
        PooledInstance marker = instance.GetComponent<PooledInstance>();
        if (marker == null)
        {
            marker = instance.AddComponent<PooledInstance>();
        }

        marker.Initialize(prefab);
        marker.PrepareForSpawn(position, rotation);
        InstantiatedCount++;
        return instance;
    }

    /// <summary>
    /// 전투 시작 전에 필요한 최소 비활성 수량을 준비해 첫 패턴의 생성 스파이크를 줄입니다.
    /// 같은 프리팹을 여러 발사기가 요청해도 이미 준비된 수량은 중복 생성하지 않습니다.
    /// </summary>
    public static void Prewarm(GameObject prefab, int count)
    {
        if (prefab == null || count <= 0)
        {
            return;
        }

        count = Mathf.Min(count, DefaultCapacityPerPrefab);
        if (!Pools.TryGetValue(prefab, out Stack<PooledInstance> pool))
        {
            pool = new Stack<PooledInstance>(count);
            Pools.Add(prefab, pool);
        }

        RemoveDestroyedEntries(pool);

        while (pool.Count < count)
        {
            GameObject instance = Object.Instantiate(prefab);
            PooledInstance marker = instance.GetComponent<PooledInstance>();
            if (marker == null)
            {
                marker = instance.AddComponent<PooledInstance>();
            }

            marker.Initialize(prefab);
            InstantiatedCount++;
            marker.PrepareForSpawn(instance.transform.position, instance.transform.rotation);
            ReturnNow(marker);
        }
    }

    public static void Despawn(GameObject instance)
    {
        Despawn(instance, 0f, false);
    }

    public static void Despawn(GameObject instance, float delay, bool resetAnimatorOnReuse = false)
    {
        if (instance == null)
        {
            return;
        }

        PooledInstance marker = instance.GetComponent<PooledInstance>();
        if (marker == null || marker.SourcePrefab == null)
        {
            Object.Destroy(instance, Mathf.Max(0f, delay));
            return;
        }

        marker.ReturnAfter(Mathf.Max(0f, delay), resetAnimatorOnReuse);
    }

    internal static void ReturnNow(PooledInstance marker)
    {
        if (marker == null || !marker.IsSpawned)
        {
            return;
        }

        GameObject prefab = marker.SourcePrefab;
        marker.PrepareForPool();
        marker.gameObject.SetActive(false);

        if (prefab == null)
        {
            Discard(marker.gameObject);
            return;
        }

        if (!Pools.TryGetValue(prefab, out Stack<PooledInstance> pool))
        {
            pool = new Stack<PooledInstance>();
            Pools.Add(prefab, pool);
        }

        RemoveDestroyedEntries(pool);

        if (pool.Count >= DefaultCapacityPerPrefab)
        {
            Discard(marker.gameObject);
            return;
        }

        pool.Push(marker);
        ReturnedCount++;
    }

    public static int GetSpawnVersion(GameObject instance)
    {
        if (instance == null || !instance.TryGetComponent(out PooledInstance marker))
        {
            return 0;
        }

        return marker.SpawnVersion;
    }

    public static PooledObjectHandle Capture(GameObject instance)
    {
        return new PooledObjectHandle(instance, GetSpawnVersion(instance));
    }

    public static bool IsSpawnVersionCurrent(GameObject instance, int spawnVersion)
    {
        if (instance == null || spawnVersion <= 0 || !instance.activeInHierarchy)
        {
            return false;
        }

        return instance.TryGetComponent(out PooledInstance marker) &&
               marker.IsSpawned &&
               marker.SpawnVersion == spawnVersion;
    }

    public static bool IsSpawnVersionCurrent(Component component, int spawnVersion)
    {
        if (component == null)
        {
            return false;
        }

        return IsSpawnVersionCurrent(component.gameObject, spawnVersion);
    }

    public static int GetInactiveCount(GameObject prefab)
    {
        if (prefab == null || !Pools.TryGetValue(prefab, out Stack<PooledInstance> pool))
        {
            return 0;
        }

        RemoveDestroyedEntries(pool);
        return pool.Count;
    }

    public static void ResetStatistics()
    {
        SpawnRequests = 0;
        InstantiatedCount = 0;
        ReusedCount = 0;
        ReturnedCount = 0;
        DiscardedCount = 0;
    }

    /// <summary>테스트와 명시적인 런타임 정리를 위해 비활성 인스턴스를 모두 제거합니다.</summary>
    public static void ClearInactive()
    {
        foreach (Stack<PooledInstance> pool in Pools.Values)
        {
            while (pool.Count > 0)
            {
                PooledInstance marker = pool.Pop();
                if (marker != null)
                {
                    DestroyObject(marker.gameObject);
                }
            }
        }

        Pools.Clear();
    }

    private static void Discard(GameObject instance)
    {
        DiscardedCount++;
        DestroyObject(instance);
    }

    private static void RemoveDestroyedEntries(Stack<PooledInstance> pool)
    {
        // 씬 언로드 시 비활성 풀 인스턴스는 함께 파괴됩니다. 같은 프리팹 에셋 키는
        // 유지될 수 있으므로 Unity의 fake-null 참조를 스택 위치와 관계없이 제거합니다.
        bool containsDestroyedEntry = false;
        foreach (PooledInstance marker in pool)
        {
            if (marker == null)
            {
                containsDestroyedEntry = true;
                break;
            }
        }

        if (!containsDestroyedEntry)
        {
            return;
        }

        PooledInstance[] entries = pool.ToArray();
        pool.Clear();
        for (int i = entries.Length - 1; i >= 0; i--)
        {
            if (entries[i] != null)
            {
                pool.Push(entries[i]);
            }
        }
    }

    private static void DestroyObject(GameObject instance)
    {
        if (Application.isPlaying)
        {
            Object.Destroy(instance);
        }
        else
        {
            Object.DestroyImmediate(instance);
        }
    }
}

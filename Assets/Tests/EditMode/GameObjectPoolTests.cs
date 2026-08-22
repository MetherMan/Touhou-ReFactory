using NUnit.Framework;
using UnityEngine;

public class GameObjectPoolTests
{
    private GameObject prefab;

    [SetUp]
    public void SetUp()
    {
        GameObjectPool.ClearInactive();
        GameObjectPool.ResetStatistics();
        prefab = new GameObject("PoolTestPrefab");
    }

    [TearDown]
    public void TearDown()
    {
        foreach (PooledInstance instance in Resources.FindObjectsOfTypeAll<PooledInstance>())
        {
            if (instance != null && instance.gameObject.scene.IsValid())
            {
                Object.DestroyImmediate(instance.gameObject);
            }
        }

        GameObjectPool.ClearInactive();
        if (prefab != null)
        {
            Object.DestroyImmediate(prefab);
        }
    }

    [Test]
    public void Spawn_AfterDespawn_ReusesSameInstance()
    {
        GameObject first = GameObjectPool.Spawn(prefab, Vector3.one, Quaternion.identity);
        GameObjectPool.Despawn(first);

        GameObject second = GameObjectPool.Spawn(prefab, Vector3.zero, Quaternion.identity);

        Assert.That(second, Is.SameAs(first));
        Assert.That(second.transform.position, Is.EqualTo(Vector3.zero));
        Assert.That(GameObjectPool.InstantiatedCount, Is.EqualTo(1));
        Assert.That(GameObjectPool.ReusedCount, Is.EqualTo(1));

        GameObjectPool.Despawn(second);
    }

    [Test]
    public void SpawnVersion_InvalidatesOldCoroutineLeaseAfterReuse()
    {
        GameObject instance = GameObjectPool.Spawn(prefab, Vector3.zero, Quaternion.identity);
        int firstVersion = GameObjectPool.GetSpawnVersion(instance);
        Transform component = instance.transform;

        GameObjectPool.Despawn(instance);
        GameObject reused = GameObjectPool.Spawn(prefab, Vector3.right, Quaternion.identity);
        int secondVersion = GameObjectPool.GetSpawnVersion(reused);

        Assert.That(GameObjectPool.IsSpawnVersionCurrent(component, firstVersion), Is.False);
        Assert.That(GameObjectPool.IsSpawnVersionCurrent(component, secondVersion), Is.True);
        Assert.That(secondVersion, Is.GreaterThan(firstVersion));

        GameObjectPool.Despawn(reused);
    }

    [Test]
    public void RepeatedSpawnAndDespawn_InstantiatesOnlyOnceAfterWarmup()
    {
        const int cycles = 100;

        for (int i = 0; i < cycles; i++)
        {
            GameObject instance = GameObjectPool.Spawn(prefab, new Vector3(i, 0f, 0f), Quaternion.identity);
            GameObjectPool.Despawn(instance);
        }

        Assert.That(GameObjectPool.SpawnRequests, Is.EqualTo(cycles));
        Assert.That(GameObjectPool.InstantiatedCount, Is.EqualTo(1));
        Assert.That(GameObjectPool.ReusedCount, Is.EqualTo(cycles - 1));
        Assert.That(GameObjectPool.GetInactiveCount(prefab), Is.EqualTo(1));
    }

    [Test]
    public void Prewarm_FirstGameplaySpawnDoesNotInstantiate()
    {
        GameObjectPool.Prewarm(prefab, 3);
        GameObjectPool.ResetStatistics();

        GameObject instance = GameObjectPool.Spawn(prefab, Vector3.zero, Quaternion.identity);

        Assert.That(GameObjectPool.InstantiatedCount, Is.Zero);
        Assert.That(GameObjectPool.ReusedCount, Is.EqualTo(1));
        Assert.That(GameObjectPool.GetInactiveCount(prefab), Is.EqualTo(2));

        GameObjectPool.Despawn(instance);
    }

    [Test]
    public void StaleHandle_CannotDespawnReusedInstance()
    {
        GameObject instance = GameObjectPool.Spawn(prefab, Vector3.zero, Quaternion.identity);
        PooledObjectHandle oldHandle = GameObjectPool.Capture(instance);
        GameObjectPool.Despawn(instance);

        GameObject reused = GameObjectPool.Spawn(prefab, Vector3.right, Quaternion.identity);
        oldHandle.Despawn();

        Assert.That(reused.activeSelf, Is.True);
        Assert.That(GameObjectPool.IsSpawnVersionCurrent(
            reused,
            GameObjectPool.GetSpawnVersion(reused)), Is.True);

        GameObjectPool.Despawn(reused);
    }

    [Test]
    public void Despawn_CalledTwice_ReturnsInstanceOnlyOnce()
    {
        GameObject instance = GameObjectPool.Spawn(prefab, Vector3.zero, Quaternion.identity);

        GameObjectPool.Despawn(instance);
        GameObjectPool.Despawn(instance);

        Assert.That(GameObjectPool.GetInactiveCount(prefab), Is.EqualTo(1));
        Assert.That(GameObjectPool.ReturnedCount, Is.EqualTo(1));
    }

    [Test]
    public void Spawn_AfterReuse_RestoresScaleAndPhysicsState()
    {
        prefab.transform.localScale = new Vector3(2f, 3f, 1f);
        Rigidbody2D prefabBody = prefab.AddComponent<Rigidbody2D>();
        prefabBody.bodyType = RigidbodyType2D.Kinematic;
        GameObject instance = GameObjectPool.Spawn(prefab, Vector3.zero, Quaternion.identity);
        Rigidbody2D instanceBody = instance.GetComponent<Rigidbody2D>();
        instance.transform.localScale = Vector3.one * 9f;
        instanceBody.velocity = new Vector2(4f, 5f);
        instanceBody.angularVelocity = 25f;

        GameObjectPool.Despawn(instance);
        GameObject reused = GameObjectPool.Spawn(prefab, Vector3.one, Quaternion.identity);
        Rigidbody2D reusedBody = reused.GetComponent<Rigidbody2D>();

        Assert.That(reused.transform.localScale, Is.EqualTo(new Vector3(2f, 3f, 1f)));
        Assert.That(reusedBody.velocity, Is.EqualTo(Vector2.zero));
        Assert.That(reusedBody.angularVelocity, Is.Zero);

        GameObjectPool.Despawn(reused);
    }

    [Test]
    public void LifecycleCallbacks_RunForInitialSpawnReturnAndReuse()
    {
        PoolLifecycleProbe prefabProbe = prefab.AddComponent<PoolLifecycleProbe>();
        GameObject instance = GameObjectPool.Spawn(prefab, Vector3.zero, Quaternion.identity);
        PoolLifecycleProbe instanceProbe = instance.GetComponent<PoolLifecycleProbe>();

        Assert.That(instanceProbe.SpawnCount, Is.EqualTo(1));
        GameObjectPool.Despawn(instance);
        Assert.That(instanceProbe.ReturnCount, Is.EqualTo(1));

        GameObject reused = GameObjectPool.Spawn(prefab, Vector3.zero, Quaternion.identity);
        Assert.That(reused, Is.SameAs(instance));
        Assert.That(instanceProbe.SpawnCount, Is.EqualTo(2));

        GameObjectPool.Despawn(reused);
        Assert.That(instanceProbe.ReturnCount, Is.EqualTo(2));
        Assert.That(prefabProbe.SpawnCount, Is.Zero);
    }

    [Test]
    public void Prewarm_ReplacesDestroyedEntryRegardlessOfStackPosition()
    {
        GameObject first = GameObjectPool.Spawn(prefab, Vector3.zero, Quaternion.identity);
        GameObject middle = GameObjectPool.Spawn(prefab, Vector3.zero, Quaternion.identity);
        GameObject last = GameObjectPool.Spawn(prefab, Vector3.zero, Quaternion.identity);
        GameObjectPool.Despawn(first);
        GameObjectPool.Despawn(middle);
        GameObjectPool.Despawn(last);
        Object.DestroyImmediate(middle);

        Assert.That(GameObjectPool.GetInactiveCount(prefab), Is.EqualTo(2));
        int instantiatedBefore = GameObjectPool.InstantiatedCount;
        GameObjectPool.Prewarm(prefab, 3);

        Assert.That(GameObjectPool.GetInactiveCount(prefab), Is.EqualTo(3));
        Assert.That(GameObjectPool.InstantiatedCount, Is.EqualTo(instantiatedBefore + 1));
    }
}

public sealed class PoolLifecycleProbe : MonoBehaviour, IPoolable
{
    public int SpawnCount { get; private set; }
    public int ReturnCount { get; private set; }

    public void OnSpawnedFromPool()
    {
        SpawnCount++;
    }

    public void OnReturnedToPool()
    {
        ReturnCount++;
    }
}

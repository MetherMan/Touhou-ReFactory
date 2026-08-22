using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 풀에서 생성한 인스턴스의 원본 프리팹과 대여 세대를 추적합니다.
/// 외부 코루틴은 세대 값을 확인해 반환 후 재사용된 탄환을 잘못 조작하지 않습니다.
/// </summary>
[DisallowMultipleComponent]
public sealed class PooledInstance : MonoBehaviour
{
    private GameObject sourcePrefab;
    private Coroutine delayedReturn;
    private bool isSpawned;
    private int spawnVersion;
    private bool resetAnimatorOnNextSpawn;
    private Vector3 initialLocalScale;
    private Rigidbody2D cachedRigidbody2D;
    private Rigidbody cachedRigidbody;
    private TrailRenderer[] cachedTrails;
    private IPoolable[] lifecycleCallbacks;

    public GameObject SourcePrefab => sourcePrefab;
    public bool IsSpawned => isSpawned;
    public int SpawnVersion => spawnVersion;

    internal void Initialize(GameObject prefab)
    {
        sourcePrefab = prefab;
        isSpawned = false;
        spawnVersion = 0;
        initialLocalScale = transform.localScale;
        CacheReusableState();
    }

    internal void PrepareForSpawn(Vector3 position, Quaternion rotation)
    {
        CancelDelayedReturn();
        transform.SetParent(null, true);
        transform.SetPositionAndRotation(position, rotation);
        transform.localScale = initialLocalScale;
        ResetTransientState();
        isSpawned = true;
        spawnVersion++;

        if (resetAnimatorOnNextSpawn && TryGetComponent(out Animator animator))
        {
            animator.Rebind();
            animator.Update(0f);
        }

        resetAnimatorOnNextSpawn = false;
        gameObject.SetActive(true);
        NotifySpawned();
    }

    internal void ReturnAfter(float delay, bool resetAnimator)
    {
        if (!isSpawned)
        {
            return;
        }

        resetAnimatorOnNextSpawn |= resetAnimator;
        CancelDelayedReturn();

        if (delay <= 0f)
        {
            GameObjectPool.ReturnNow(this);
            return;
        }

        delayedReturn = StartCoroutine(ReturnAfterDelay(delay));
    }

    internal void PrepareForPool()
    {
        CancelDelayedReturn();
        NotifyReturned();
        ResetTransientState();
        isSpawned = false;
    }

    private void CacheReusableState()
    {
        cachedRigidbody2D = GetComponent<Rigidbody2D>();
        cachedRigidbody = GetComponent<Rigidbody>();
        cachedTrails = GetComponentsInChildren<TrailRenderer>(true);

        MonoBehaviour[] behaviours = GetComponentsInChildren<MonoBehaviour>(true);
        var callbacks = new List<IPoolable>(behaviours.Length);
        for (int i = 0; i < behaviours.Length; i++)
        {
            if (behaviours[i] is IPoolable callback)
            {
                callbacks.Add(callback);
            }
        }

        lifecycleCallbacks = callbacks.ToArray();
    }

    private void ResetTransientState()
    {
        if (cachedRigidbody2D != null)
        {
            cachedRigidbody2D.velocity = Vector2.zero;
            cachedRigidbody2D.angularVelocity = 0f;
        }

        if (cachedRigidbody != null)
        {
            cachedRigidbody.velocity = Vector3.zero;
            cachedRigidbody.angularVelocity = Vector3.zero;
        }

        if (cachedTrails == null)
        {
            return;
        }

        for (int i = 0; i < cachedTrails.Length; i++)
        {
            if (cachedTrails[i] != null)
            {
                cachedTrails[i].Clear();
            }
        }
    }

    private void NotifySpawned()
    {
        if (lifecycleCallbacks == null)
        {
            return;
        }

        for (int i = 0; i < lifecycleCallbacks.Length; i++)
        {
            lifecycleCallbacks[i]?.OnSpawnedFromPool();
        }
    }

    private void NotifyReturned()
    {
        if (lifecycleCallbacks == null)
        {
            return;
        }

        for (int i = 0; i < lifecycleCallbacks.Length; i++)
        {
            lifecycleCallbacks[i]?.OnReturnedToPool();
        }
    }

    private IEnumerator ReturnAfterDelay(float delay)
    {
        yield return new WaitForSeconds(delay);
        delayedReturn = null;
        GameObjectPool.ReturnNow(this);
    }

    private void CancelDelayedReturn()
    {
        if (delayedReturn == null)
        {
            return;
        }

        StopCoroutine(delayedReturn);
        delayedReturn = null;
    }
}

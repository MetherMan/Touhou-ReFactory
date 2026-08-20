using System.Collections;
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

    public GameObject SourcePrefab => sourcePrefab;
    public bool IsSpawned => isSpawned;
    public int SpawnVersion => spawnVersion;

    internal void Initialize(GameObject prefab)
    {
        sourcePrefab = prefab;
        isSpawned = true;
        spawnVersion = 1;
    }

    internal void PrepareForSpawn(Vector3 position, Quaternion rotation)
    {
        CancelDelayedReturn();
        transform.SetPositionAndRotation(position, rotation);
        isSpawned = true;
        spawnVersion++;

        if (resetAnimatorOnNextSpawn && TryGetComponent(out Animator animator))
        {
            animator.Rebind();
            animator.Update(0f);
        }

        resetAnimatorOnNextSpawn = false;
        gameObject.SetActive(true);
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
        isSpawned = false;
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

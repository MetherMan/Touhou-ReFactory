using UnityEngine;

public class EnemyDeathDrop : MonoBehaviour
{
    [Header("드롭 아이템 프리팹")]
    [SerializeField] private GameObject powerUpPrefab;
    [SerializeField] private GameObject bigPowerUpPrefab;
    [SerializeField] private GameObject bombPrefab;

    [Header("드롭 확률 (%)")]
    [Range(0, 100)]
    [SerializeField] private float bigPowerUpChance = 10f;
    [Range(0, 100)]
    [SerializeField] private float bombChance = 2f;
    [SerializeField] private float offsetRange = 0.5f;

    private void Awake()
    {
        GameObjectPool.Prewarm(powerUpPrefab, 8);
        GameObjectPool.Prewarm(bigPowerUpPrefab, 2);
        GameObjectPool.Prewarm(bombPrefab, 2);
    }

    public void DropItems()
    {
        Spawn(powerUpPrefab);

        if (Random.value < bigPowerUpChance / 100f)
        {
            Spawn(bigPowerUpPrefab);
        }

        if (Random.value < bombChance / 100f)
        {
            Spawn(bombPrefab);
        }
    }

    private void Spawn(GameObject prefab)
    {
        if (prefab == null)
        {
            return;
        }

        Vector3 randomOffset = new Vector3(
            Random.Range(-offsetRange, offsetRange),
            Random.Range(-offsetRange, offsetRange),
            0f);

        GameObjectPool.Spawn(prefab, transform.position + randomOffset, Quaternion.identity);
    }

    private void OnValidate()
    {
        offsetRange = Mathf.Max(0f, offsetRange);
    }
}


using UnityEngine;
using UnityEngine.Serialization;

public class PlayerBullet : MonoBehaviour
{
    [Header("탄환 관련 설정")]
    [SerializeField] private float playerBulletSpeed = 10.0f;
    [SerializeField] private int damage = 1;

    [Header("이펙트 및 사운드")]
    [SerializeField] private GameObject hitEffectPrefab;
    [SerializeField] private AudioClip hitSound;
    [FormerlySerializedAs("ShootSound")]
    [SerializeField] private AudioClip shootSound;

    public AudioClip ShootSound => shootSound;

    private void OnEnable()
    {
        CombatRegistry.RegisterPlayerProjectile(gameObject);
    }

    private void OnDisable()
    {
        CombatRegistry.UnregisterPlayerProjectile(gameObject);
    }

    private void Update()
    {
        transform.Translate(Vector2.up * playerBulletSpeed * Time.deltaTime);
    }

    private void OnBecameInvisible()
    {
        GameObjectPool.Despawn(gameObject);
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (!collision.CompareTag(GameTags.Enemy))
        {
            return;
        }

        IEnemyDamageable damageable = collision.GetComponent<IEnemyDamageable>();
        if (damageable != null)
        {
            damageable.TakeDamage(damage);
        }

        if (hitEffectPrefab != null)
        {
            GameObjectPool.Spawn(hitEffectPrefab, transform.position, Quaternion.identity);
        }

        if (hitSound != null && SoundManager.Instance != null)
        {
            SoundManager.Instance.PlaySFX(hitSound);
        }

        GameObjectPool.Despawn(gameObject);
    }
}


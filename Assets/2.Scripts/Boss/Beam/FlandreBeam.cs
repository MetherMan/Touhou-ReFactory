using UnityEngine;

public class FlandreBeam : MonoBehaviour, IPoolable
{
    [SerializeField] public float lifetime = 1f;
    [SerializeField] private bool autoDestroy = true;

    [Header("플레이어 피격 이펙트 & 사운드")]
    [SerializeField] private GameObject hitEffectPrefab;
    [SerializeField] private AudioClip hitSound; 

    private Animator animator;
    private SpriteRenderer spriteRenderer;
    private Color defaultColor;
    private float defaultLifetime;
    private bool defaultAutoDestroy;
    private Coroutine autoReturnCoroutine;

    private void Awake()
    {
        transform.SetParent(null);
        if (!gameObject.CompareTag("EnemyBeam"))
        {
            gameObject.tag = "EnemyBeam";
        }

        animator = GetComponent<Animator>();
        spriteRenderer = GetComponent<SpriteRenderer>();
        defaultColor = spriteRenderer != null ? spriteRenderer.color : Color.white;
        defaultLifetime = lifetime;
        defaultAutoDestroy = autoDestroy;
    }

    private void OnEnable()
    {
        lifetime = defaultLifetime;
        autoDestroy = defaultAutoDestroy;

        if (spriteRenderer != null)
        {
            spriteRenderer.color = defaultColor;
        }

        if (animator != null)
        {
            animator.enabled = true;
            animator.Rebind();
            animator.Update(0f);
        }
    }

    public void OnSpawnedFromPool()
    {
        StopAutoReturn();
        autoReturnCoroutine = StartCoroutine(AutoReturnAfterSetup());
    }

    public void OnReturnedToPool()
    {
        StopAutoReturn();
    }

    private System.Collections.IEnumerator AutoReturnAfterSetup()
    {
        // 최초 Instantiate 때도 PooledInstance가 붙고 발사기가 설정을 마칠 시간을 보장합니다.
        yield return null;

        if (!autoDestroy)
        {
            autoReturnCoroutine = null;
            yield break;
        }

        if (animator != null)
        {
            AnimatorClipInfo[] clipInfo = animator.GetCurrentAnimatorClipInfo(0);
            if (clipInfo.Length > 0)
            {
                lifetime = clipInfo[0].clip.length;
            }
        }

        yield return new WaitForSeconds(Mathf.Max(0f, lifetime));
        autoReturnCoroutine = null;
        GameObjectPool.Despawn(gameObject);
    }

    public void SetLifetime(float time)
    {
        lifetime = time;
    }

    public void DisableAutoDestroy()
    {
        autoDestroy = false;
        StopAutoReturn();
    }

    private void OnDisable()
    {
        StopAutoReturn();
    }

    private void StopAutoReturn()
    {
        if (autoReturnCoroutine == null)
        {
            return;
        }

        StopCoroutine(autoReturnCoroutine);
        autoReturnCoroutine = null;
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.CompareTag("Player"))
        {
            PlayerHealth player = other.GetComponent<PlayerHealth>();
            if (player != null)
            {
                player.TakeDamage(1);
                if (hitEffectPrefab != null)
                {
                    GameObjectPool.Spawn(hitEffectPrefab, other.transform.position, Quaternion.identity);
                }


                if (hitSound != null && SoundManager.Instance != null)
                {
                    SoundManager.Instance.PlaySFX(hitSound);
                }
            }
        }
    }
}

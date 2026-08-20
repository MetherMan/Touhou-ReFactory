using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class PlayerShooting : MonoBehaviour
{
    [Header("총알 설정")]
    [SerializeField] private GameObject bulletPrefab;
    [SerializeField] private Transform firePoint;
    [SerializeField] private float fireRate = 0.2f;
    [SerializeField, Min(0)] private int bulletPrewarmCount = 48;

    [Header("총알 개수 설정")]
    [SerializeField] private float bulletSpacing = 0.5f;
    [SerializeField] private float diagonalSpreadAngle = 15f;

    [Header("폭탄 설정")]
    [SerializeField] private GameObject bombEffectPrefab;
    [SerializeField] private AudioClip bombSound;
    [SerializeField] private Vector3 bombOffset = new Vector3(0, 2f, 0);
    [SerializeField] private float bombDuration = 3f;
    [SerializeField] private int bombDamage = 50;

    [Header("폭탄 충돌 이펙트")]
    [SerializeField] private GameObject bombHitEffectPrefab;

    private readonly List<ShotSpawn> shotBuffer = new List<ShotSpawn>(7);

    private UIManager ui;
    private float fireTimer;
    private bool isUsingBomb;
    private GameObject activeBombEffect;
    private Coroutine bombCoroutine;

    private void Start()
    {
        ui = UIManager.Instance != null ? UIManager.Instance : FindObjectOfType<UIManager>();
        GameObjectPool.Prewarm(bulletPrefab, bulletPrewarmCount);
        GameObjectPool.Prewarm(bombEffectPrefab, 1);
        GameObjectPool.Prewarm(bombHitEffectPrefab, 8);

        if (bulletPrefab == null || firePoint == null)
        {
            Debug.LogError("[PlayerShooting] bulletPrefab과 firePoint를 설정해야 합니다.", this);
        }
    }

    private void Update()
    {
        HandleFireInput();
        HandleBombInput();
    }

    private void HandleFireInput()
    {
        if (!GameInput.Fire.IsPressed())
        {
            fireTimer = 0f;
            return;
        }

        fireTimer -= Time.deltaTime;
        if (fireTimer > 0f)
        {
            return;
        }

        FireByPowerLevel();
        fireTimer = Mathf.Max(0.01f, fireRate);
    }

    private void HandleBombInput()
    {
        if (GameInput.Bomb.WasPressedThisFrame() && !isUsingBomb)
        {
            UseBomb();
        }
    }

    private void FireByPowerLevel()
    {
        if (ui == null || bulletPrefab == null || firePoint == null)
        {
            return;
        }

        PlayerShotPattern.Build(
            ui.GetPower(),
            bulletSpacing,
            diagonalSpreadAngle,
            shotBuffer);

        if (bulletPrefab.TryGetComponent(out PlayerBullet bulletComponent) &&
            bulletComponent.ShootSound != null &&
            SoundManager.Instance != null)
        {
            SoundManager.Instance.PlaySFX(bulletComponent.ShootSound);
        }

        foreach (ShotSpawn shot in shotBuffer)
        {
            SpawnBullet(shot.XOffset, shot.AngleOffset);
        }
    }

    private void SpawnBullet(float xOffset, float angleOffset)
    {
        Vector3 spawnPosition = firePoint.position + new Vector3(xOffset, 0f, 0f);
        GameObjectPool.Spawn(
            bulletPrefab,
            spawnPosition,
            Quaternion.Euler(0f, 0f, angleOffset));
    }

    private void UseBomb()
    {
        if (ui == null || !ui.UseBomb())
        {
            return;
        }

        isUsingBomb = true;
        if (bombSound != null && SoundManager.Instance != null)
        {
            SoundManager.Instance.PlaySFX(bombSound);
        }

        if (bombEffectPrefab != null)
        {
            activeBombEffect = GameObjectPool.Spawn(
                bombEffectPrefab,
                transform.position + bombOffset,
                Quaternion.identity);
        }

        bombCoroutine = StartCoroutine(BombEffect(activeBombEffect));
    }

    private IEnumerator BombEffect(GameObject bombEffect)
    {
        yield return new WaitForSeconds(0.3f);

        CombatRegistry.DamageAllEnemies(bombDamage, enemyTransform =>
        {
            if (bombHitEffectPrefab != null)
            {
                GameObjectPool.Spawn(bombHitEffectPrefab, enemyTransform.position, Quaternion.identity);
            }
        });

        float elapsed = 0f;
        const float clearInterval = 0.1f;
        while (elapsed < bombDuration)
        {
            CombatRegistry.VisitEnemyProjectiles(DestroyEnemyProjectile);
            elapsed += clearInterval;
            yield return new WaitForSeconds(clearInterval);
        }

        DestroyBombEffect(bombEffect);
        activeBombEffect = null;
        bombCoroutine = null;
        isUsingBomb = false;
    }

    private static void DestroyEnemyProjectile(GameObject projectile)
    {
        CombatRegistry.UnregisterEnemyProjectile(projectile);

        Animator animator = projectile.GetComponent<Animator>();
        if (animator != null)
        {
            animator.SetTrigger("isBomb");
            GameObjectPool.Despawn(projectile, 0.3f, true);
        }
        else
        {
            GameObjectPool.Despawn(projectile);
        }
    }

    private static void DestroyBombEffect(GameObject bombEffect)
    {
        if (bombEffect == null)
        {
            return;
        }

        Animator bombAnimator = bombEffect.GetComponent<Animator>();
        if (bombAnimator != null)
        {
            bombAnimator.SetTrigger("isGone");
            GameObjectPool.Despawn(bombEffect, 0.3f, true);
        }
        else
        {
            GameObjectPool.Despawn(bombEffect);
        }
    }

    public void ClearAllProjectiles()
    {
        CombatRegistry.VisitPlayerProjectiles(DespawnPlayerProjectile);
        if (activeBombEffect != null)
        {
            GameObjectPool.Despawn(activeBombEffect);
            activeBombEffect = null;
        }

        StopBombCoroutine();
    }

    private static void DespawnPlayerProjectile(GameObject projectile)
    {
        GameObjectPool.Despawn(projectile);
    }

    private void StopBombCoroutine()
    {
        if (bombCoroutine != null)
        {
            StopCoroutine(bombCoroutine);
            bombCoroutine = null;
        }

        isUsingBomb = false;
    }

    private void OnDisable()
    {
        StopBombCoroutine();

        if (activeBombEffect != null)
        {
            GameObjectPool.Despawn(activeBombEffect);
            activeBombEffect = null;
        }
    }

    private void OnValidate()
    {
        fireRate = Mathf.Max(0.01f, fireRate);
        bulletSpacing = Mathf.Max(0f, bulletSpacing);
        bombDuration = Mathf.Max(0f, bombDuration);
        bombDamage = Mathf.Max(0, bombDamage);
    }
}

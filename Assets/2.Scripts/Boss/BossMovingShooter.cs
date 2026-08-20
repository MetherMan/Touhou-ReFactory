using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class BossMovingShooter : MonoBehaviour
{
    [Header("이동/발사 패턴 데이터 에셋")]
    [SerializeField] private BossMovingPatternAsset configuration;

    [Header("애니메이션")]
    [SerializeField] private Animator animator;
    [SerializeField] private string isMovingParameter = "isMoving";

    [Header("스프라이트 플립")]
    [SerializeField] private SpriteRenderer spriteRenderer;

    private Coroutine currentPatternCoroutine;

    private void Awake()
    {
        if (configuration == null)
        {
            return;
        }

        GameObjectPool.Prewarm(configuration.bulletPrefab, Mathf.Max(0, configuration.bulletsPerShot * 2));
        GameObjectPool.Prewarm(configuration.randomPatternData != null ? configuration.randomPatternData.bulletPrefab : null,
            configuration.randomPatternData != null ? Mathf.Max(0, configuration.randomPatternData.bulletsPerSet) : 0);

        if (configuration.moveShootSequence == null)
        {
            return;
        }

        foreach (MoveAndShootData entry in configuration.moveShootSequence)
        {
            if (entry != null && entry.patternData != null)
            {
                GameObjectPool.Prewarm(entry.patternData.bulletPrefab, Mathf.Max(0, entry.patternData.bulletsPerSet));
            }
        }
    }

    private void OnEnable()
    {
        if (spriteRenderer == null)
        {
            spriteRenderer = GetComponent<SpriteRenderer>();
        }
        StopAllPatternCoroutines();
        StartPattern();

        Debug.Log($"[BossMovingShooter] 패턴 시작 (랜덤 이동: {configuration != null && configuration.useRandomMovement})");
    }

    private void OnDisable()
    {
        Debug.Log("[BossMovingShooter] 패턴 정지");
        StopAllPatternCoroutines();

        if (animator != null)
        {
            animator.SetBool(isMovingParameter, false);
        }
    }
    private void StopAllPatternCoroutines()
    {
        if (currentPatternCoroutine != null)
        {
            StopCoroutine(currentPatternCoroutine);
            currentPatternCoroutine = null;
        }
    }

    public void StartPattern()
    {
        if (configuration == null)
        {
            Debug.LogError("[BossMovingShooter] configuration 에셋이 없습니다.", this);
            return;
        }

        if (configuration.useRandomMovement)
        {
            currentPatternCoroutine = StartCoroutine(RandomMoveAndShoot());
        }
        else
        {
            currentPatternCoroutine = StartCoroutine(SequentialMoveAndShoot());
        }
    }

    private IEnumerator SequentialMoveAndShoot()
    {
        if (configuration.moveShootSequence == null || configuration.moveShootSequence.Count == 0)
        {
            Debug.LogWarning("moveShootSequence가 비어 있습니다.");
            yield break;
        }

        int index = 0;

        while (enabled)
        {
            MoveAndShootData data = configuration.moveShootSequence[index];

            yield return StartCoroutine(MoveToPosition(data.targetPosition, data.moveSpeed, data.arrivalThreshold));

            for (int i = 0; i < data.shotsAtThisPosition; i++)
            {
                if (!enabled) yield break;

                if (data.patternData != null)
                {
                    yield return StartCoroutine(ShootPatternFromData(data.patternData));
                }
                else
                {
                    ShootCirclePattern();
                }

                yield return new WaitForSeconds(data.shotInterval);
            }

            index = (index + 1) % configuration.moveShootSequence.Count;

            if (!configuration.loopSequence && index == 0)
                break;
        }
    }

    private IEnumerator RandomMoveAndShoot()
    {
        while (enabled)
        {
            Vector2 randomPos = new Vector2(
                Random.Range(configuration.moveAreaMin.x, configuration.moveAreaMax.x),
                Random.Range(configuration.moveAreaMin.y, configuration.moveAreaMax.y)
            );

            yield return StartCoroutine(MoveToPosition(randomPos, 3f, 0.1f));

            for (int i = 0; i < configuration.randomShotsPerPosition; i++)
            {
                if (!enabled) yield break;

                if (configuration.randomPatternData != null)
                {
                    yield return StartCoroutine(ShootPatternFromData(configuration.randomPatternData));
                }
                else
                {
                    ShootCirclePattern();
                }

                yield return new WaitForSeconds(configuration.randomShotInterval);
            }
        }
    }

    private IEnumerator MoveToPosition(Vector2 target, float speed, float threshold)
    {
        if (spriteRenderer != null)
        {
            if (target.x < transform.position.x)
            {
                spriteRenderer.flipX = true;
            }
            else if (target.x > transform.position.x)
            {
                spriteRenderer.flipX = false;
            }
        }

        if (animator != null)
        {
            animator.SetBool(isMovingParameter, true);
        }

        while (enabled && Vector2.Distance(transform.position, target) > threshold) 
        {
            transform.position = Vector2.MoveTowards(transform.position, target, speed * Time.deltaTime);
            yield return null;
        }

        if (enabled)
        {
            transform.position = target;
        }

        if (animator != null)
        {
            animator.SetBool(isMovingParameter, false);
        }

        yield return new WaitForSeconds(0.5f);
    }

    private void ShootCirclePattern()
    {
        float angleStep = 360f / configuration.bulletsPerShot;

        for (int i = 0; i < configuration.bulletsPerShot; i++)
        {
            float angle = i * angleStep;
            float rad = angle * Mathf.Deg2Rad;
            Vector2 dir = new Vector2(Mathf.Cos(rad), Mathf.Sin(rad)).normalized;

            Vector2 spawnPos = (Vector2)transform.position + dir * configuration.spawnOffset;
            Quaternion rotation = Quaternion.Euler(0f, 0f, angle - 90f);

            GameObject bulletObj = GameObjectPool.Spawn(configuration.bulletPrefab, spawnPos, rotation);
            if (bulletObj == null)
            {
                continue;
            }
            FairyBullet bullet = bulletObj.GetComponent<FairyBullet>();

            if (bullet != null)
            {
                bullet.Freeze();
                StartCoroutine(DelayedLaunch(bullet, GameObjectPool.GetSpawnVersion(bulletObj), dir, configuration.bulletSpeed, configuration.freezeTime));
            }
        }
    }

    private IEnumerator ShootPatternFromData(PatternDataManager data)
    {
        float baseAngle = 90f;

        if (data.fireSound != null)
        {
            SoundManager.Instance.PlaySFX(data.fireSound);
        }

        for (int set = 0; set < data.setsToShoot; set++)
        {
            if (!enabled) yield break; 

            float angleStep = 360f / data.bulletsPerSet;

            for (int i = 0; i < data.bulletsPerSet; i++)
            {
                float angle = baseAngle + i * angleStep;
                Vector2 dir = new Vector2(Mathf.Cos(angle * Mathf.Deg2Rad), Mathf.Sin(angle * Mathf.Deg2Rad));
                Vector2 spawnPos = (Vector2)transform.position + dir * data.spawnOffset;
                Quaternion rotation = Quaternion.Euler(0f, 0f, angle - 90f);

                GameObject bulletObj = GameObjectPool.Spawn(data.bulletPrefab, spawnPos, rotation);
                if (bulletObj == null)
                {
                    continue;
                }
                FairyBullet bullet = bulletObj.GetComponent<FairyBullet>();

                if (bullet != null)
                {
                    bullet.Freeze();
                    StartCoroutine(DelayedLaunchWithControl(bullet, GameObjectPool.GetSpawnVersion(bulletObj), dir, set, data));
                }
            }

            baseAngle -= data.rotationStep;
            yield return new WaitForSeconds(data.shootInterval);
        }
    }

    private IEnumerator DelayedLaunch(FairyBullet bullet, int spawnVersion, Vector2 dir, float speed, float delay)
    {
        yield return new WaitForSeconds(delay);

        if (GameObjectPool.IsSpawnVersionCurrent(bullet, spawnVersion))
        {
            bullet.Launch(dir, speed);
        }
    }

    private IEnumerator DelayedLaunchWithControl(FairyBullet bullet, int spawnVersion, Vector2 dir, int setNumber, PatternDataManager data)
    {
        yield return new WaitForSeconds(data.freezeTime);

        if (!GameObjectPool.IsSpawnVersionCurrent(bullet, spawnVersion)) yield break;

        float currentInitialSpeed = data.initialSpeed + setNumber * data.speedIncreasePerSet;
        float currentBurstSpeed = data.burstSpeed + setNumber * data.speedIncreasePerSet;
        float currentFinalSpeed = data.finalSpeed + setNumber * data.speedIncreasePerSet;

        bullet.Launch(dir, currentInitialSpeed);
        float t = 0f;
        while (t < data.accelerationTime && GameObjectPool.IsSpawnVersionCurrent(bullet, spawnVersion))
        {
            float speed = Mathf.Lerp(currentInitialSpeed, currentBurstSpeed, t / data.accelerationTime);
            bullet.SetSpeed(speed);
            t += Time.deltaTime;
            yield return null;
        }

        if (!GameObjectPool.IsSpawnVersionCurrent(bullet, spawnVersion)) yield break;
        bullet.SetSpeed(currentBurstSpeed);
        yield return new WaitForSeconds(data.burstDuration);

        if (!GameObjectPool.IsSpawnVersionCurrent(bullet, spawnVersion)) yield break;
        t = 0f;
        while (t < data.decelerationTime && GameObjectPool.IsSpawnVersionCurrent(bullet, spawnVersion))
        {
            float speed = Mathf.Lerp(currentBurstSpeed, currentFinalSpeed, t / data.decelerationTime);
            bullet.SetSpeed(speed);
            t += Time.deltaTime;
            yield return null;
        }

        if (GameObjectPool.IsSpawnVersionCurrent(bullet, spawnVersion))
        {
            bullet.SetSpeed(currentFinalSpeed);
        }
    }

    private void OnDrawGizmosSelected()
    {
        if (configuration == null)
        {
            return;
        }

        if (configuration.useRandomMovement)
        {
            Gizmos.color = Color.cyan;
            Vector3 center = (configuration.moveAreaMin + configuration.moveAreaMax) / 2f;
            Vector3 size = new Vector3(configuration.moveAreaMax.x - configuration.moveAreaMin.x, configuration.moveAreaMax.y - configuration.moveAreaMin.y, 0);
            Gizmos.DrawWireCube(center, size);
        }

        if (!configuration.useRandomMovement && configuration.moveShootSequence != null && configuration.moveShootSequence.Count > 0)
        {
            Gizmos.color = Color.yellow;
            for (int i = 0; i < configuration.moveShootSequence.Count; i++)
            {
                Vector3 pos = configuration.moveShootSequence[i].targetPosition;
                Gizmos.DrawWireSphere(pos, 0.5f);
                if (i < configuration.moveShootSequence.Count - 1)
                {
                    Gizmos.DrawLine(pos, configuration.moveShootSequence[i + 1].targetPosition);
                }
                else if (configuration.loopSequence && configuration.moveShootSequence.Count > 1)
                {
                    Gizmos.DrawLine(pos, configuration.moveShootSequence[0].targetPosition);
                }
            }
        }
    }

    [ContextMenu("패턴 바로 시작")]
    public void DebugStartPattern()
    {
        StartPattern();
    }
}

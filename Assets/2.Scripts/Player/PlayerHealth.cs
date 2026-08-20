using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

[RequireComponent(typeof(Collider2D), typeof(SpriteRenderer), typeof(PlayerController))]
public class PlayerHealth : MonoBehaviour
{
    public event Action<int> LivesChanged;

    [Header("사운드 관련")]
    [SerializeField] private AudioClip hitSound;
    [SerializeField] private AudioClip deathSound;
    [SerializeField] private AudioClip respawnSound;
    [SerializeField] private AudioClip gameOverBGM;

    [Header("플레이어 목숨/리스폰 설정")]
    [SerializeField] private int lives = 3;
    [SerializeField] private float respawnDelay = 0.3f;
    [SerializeField] private Vector3 respawnPos = new Vector3(-2.5f, -4.0f, 0);
    [SerializeField] private float moveUpTime = 0.5f;
    [SerializeField] private float invincibleTime = 1f;

    [Header("게임오버 설정")]
    [SerializeField] private string gameOverSceneName = GameSceneNames.GameOver;
    [SerializeField] private float gameOverDelay = 2f;
    [SerializeField] private float bgmFadeTime = 1f;

    private bool isRespawning;
    private bool isDead;
    private Collider2D playerCollider;
    private SpriteRenderer spriteRenderer;
    private PlayerController controller;
    private PlayerShooting shooting;

    public bool IsRespawning => isRespawning;
    public bool IsDead => isDead;

    private void Awake()
    {
        playerCollider = GetComponent<Collider2D>();
        controller = GetComponent<PlayerController>();
        spriteRenderer = GetComponent<SpriteRenderer>();
        shooting = GetComponent<PlayerShooting>();
        lives = Mathf.Max(1, lives);
    }

    private void OnEnable()
    {
        CombatRegistry.RegisterPlayer(gameObject);
    }

    private void OnDisable()
    {
        CombatRegistry.UnregisterPlayer(gameObject);
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (isRespawning || isDead || !collision.CompareTag(GameTags.EnemyBullet))
        {
            return;
        }

        PlaySfx(hitSound);

        FairyBullet bullet = collision.GetComponent<FairyBullet>();
        if (bullet != null && bullet.HitEffectPrefab != null)
        {
            GameObjectPool.Spawn(bullet.HitEffectPrefab, collision.transform.position, Quaternion.identity);
        }

        Die();
        GameObjectPool.Despawn(collision.gameObject);
    }

    /// <summary>
    /// 현재 게임 규칙은 피해량과 무관하게 한 번 피격되면 목숨 하나를 잃습니다.
    /// </summary>
    public void TakeDamage(int damage)
    {
        if (damage <= 0 || isRespawning || isDead)
        {
            return;
        }

        PlaySfx(hitSound);
        Die();
    }

    private void Die()
    {
        lives = Mathf.Max(0, lives - 1);
        LivesChanged?.Invoke(lives);
        PlaySfx(deathSound);

        if (shooting != null)
        {
            shooting.ClearAllProjectiles();
        }

        if (lives == 0)
        {
            isDead = true;
            StartCoroutine(GameOver());
            return;
        }

        StartCoroutine(Respawn());
    }

    private IEnumerator Respawn()
    {
        isRespawning = true;
        playerCollider.enabled = false;
        SetPlayerInput(false);
        spriteRenderer.enabled = false;
        transform.position = respawnPos;
        yield return new WaitForSeconds(respawnDelay);

        PlaySfx(respawnSound);
        StartCoroutine(Blink(invincibleTime + moveUpTime));

        float elapsed = 0f;
        Vector3 startPos = transform.position;
        Vector3 targetPos = startPos + new Vector3(0, 1.5f, 0);

        SetPlayerInput(true);
        while (elapsed < moveUpTime)
        {
            float t = moveUpTime <= 0f ? 1f : elapsed / moveUpTime;
            float smoothT = 1f - (1f - t) * (1f - t);
            transform.position = Vector3.Lerp(startPos, targetPos, smoothT);
            elapsed += Time.deltaTime;
            yield return null;
        }

        transform.position = targetPos;
        yield return new WaitForSeconds(invincibleTime);

        playerCollider.enabled = true;
        isRespawning = false;
    }

    private IEnumerator Blink(float duration)
    {
        float elapsed = 0f;
        const float blinkInterval = 0.1f;

        while (elapsed < duration)
        {
            spriteRenderer.enabled = !spriteRenderer.enabled;
            yield return new WaitForSeconds(blinkInterval);
            elapsed += blinkInterval;
        }

        spriteRenderer.enabled = true;
    }

    private IEnumerator GameOver()
    {
        playerCollider.enabled = false;
        SetPlayerInput(false);
        gameObject.layer = LayerMask.NameToLayer("Ignore Raycast");

        if (UIManager.Instance != null)
        {
            UIManager.Instance.SaveFinalScore();
        }

        if (BGMManager.Instance != null)
        {
            if (gameOverBGM != null)
            {
                BGMManager.Instance.PlayBossBGM(gameOverBGM, bgmFadeTime);
            }
            else
            {
                BGMManager.Instance.StopBGM(bgmFadeTime);
            }
        }

        float elapsed = 0f;
        Color originalColor = spriteRenderer.color;
        while (elapsed < 1f)
        {
            elapsed += Time.deltaTime;
            float alpha = Mathf.Lerp(1f, 0f, Mathf.Clamp01(elapsed));
            spriteRenderer.color = new Color(originalColor.r, originalColor.g, originalColor.b, alpha);
            yield return null;
        }

        yield return new WaitForSeconds(gameOverDelay);

        if (Application.CanStreamedLevelBeLoaded(gameOverSceneName))
        {
            SceneManager.LoadScene(gameOverSceneName);
        }
        else
        {
            Debug.LogError($"[PlayerHealth] 빌드 설정에서 씬을 찾을 수 없습니다: {gameOverSceneName}");
        }
    }

    private void SetPlayerInput(bool enabled)
    {
        controller.enabled = enabled;

        if (shooting != null)
        {
            shooting.enabled = enabled;
        }
    }

    public int GetLives()
    {
        return lives;
    }

    public void AddLife(int amount = 1)
    {
        lives = Mathf.Max(0, lives + amount);
        LivesChanged?.Invoke(lives);
    }

    private static void PlaySfx(AudioClip clip)
    {
        if (clip != null && SoundManager.Instance != null)
        {
            SoundManager.Instance.PlaySFX(clip);
        }
    }
}

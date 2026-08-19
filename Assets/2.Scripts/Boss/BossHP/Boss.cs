using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

public class Boss : MonoBehaviour, IEnemyDamageable
{
    [SerializeField] private int maxHP = 300;

    [Header("보스 사망 설정")]
    [SerializeField] private string gameClearSceneName = GameSceneNames.GameClear;
    [SerializeField] private AudioClip deathSound;
    [SerializeField] private float deathDelay = 2f;

    private int currentHP;
    private BossPhaseManager phaseManager;
    private PlayerHealth playerHealth;
    private bool isIntroControlled;
    private bool isDead;

    public int CurrentHP => currentHP;
    public int MaxHP => maxHP;
    public bool IsAlive => !isDead;

    private void Awake()
    {
        maxHP = Mathf.Max(1, maxHP);
        currentHP = maxHP;
        isIntroControlled = GetComponent<BossIntroController>() != null;
        phaseManager = GetComponent<BossPhaseManager>();
        playerHealth = FindObjectOfType<PlayerHealth>();
    }

    private void OnEnable()
    {
        CombatRegistry.RegisterDamageable(this);
    }

    private void Start()
    {
        if (!isIntroControlled && phaseManager != null)
        {
            phaseManager.Initialize();
        }

        if (BossHPBar.Instance != null)
        {
            BossHPBar.Instance.ShowHPBar(true);
            BossHPBar.Instance.UpdateHP(currentHP, maxHP);
        }
    }

    private void OnDisable()
    {
        CombatRegistry.UnregisterDamageable(this);
    }

    public void TakeDamage(int damage)
    {
        if (isDead || damage <= 0)
        {
            return;
        }

        // 리스폰 무적 시간에는 보스 체력도 줄지 않도록 판정을 피해 계산보다 먼저 합니다.
        if (playerHealth != null && playerHealth.IsRespawning)
        {
            return;
        }

        currentHP = Mathf.Max(0, currentHP - damage);
        if (BossHPBar.Instance != null)
        {
            BossHPBar.Instance.UpdateHP(currentHP, maxHP);
        }

        if (phaseManager != null)
        {
            phaseManager.CheckPhaseTransition();
        }

        if (currentHP == 0)
        {
            Die();
        }
    }

    private void Die()
    {
        if (isDead)
        {
            return;
        }

        isDead = true;
        if (BossHPBar.Instance != null)
        {
            BossHPBar.Instance.ShowHPBar(false);
        }

        if (deathSound != null && SoundManager.Instance != null)
        {
            SoundManager.Instance.PlaySFX(deathSound);
        }

        if (BGMManager.Instance != null)
        {
            BGMManager.Instance.StopBGM(deathDelay * 0.8f);
        }

        StartCoroutine(LoadGameClearScene());
    }

    private IEnumerator LoadGameClearScene()
    {
        yield return new WaitForSeconds(deathDelay);

        if (Application.CanStreamedLevelBeLoaded(gameClearSceneName))
        {
            SceneManager.LoadScene(gameClearSceneName);
        }
        else
        {
            Debug.LogError($"[Boss] 빌드 설정에서 씬을 찾을 수 없습니다: {gameClearSceneName}");
        }
    }
}

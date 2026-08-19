using TMPro;
using UnityEngine;

public class UIManager : MonoBehaviour
{
    public static UIManager Instance { get; private set; }

    [Header("UI 텍스트")]
    [SerializeField] private TextMeshProUGUI scoreText;
    [SerializeField] private TextMeshProUGUI powerText;
    [SerializeField] private TextMeshProUGUI bombText;
    [SerializeField] private TextMeshProUGUI lifeText;

    [Header("기본 설정값")]
    [SerializeField] private int startBomb = 3;
    [SerializeField] private float autoScorePerSecond = 1500f;
    [SerializeField] private int enemyKillScore = 5000;

    private float displayedScore;
    private float realScore;
    private int power;
    private int bomb;
    private PlayerHealth playerHealth;

    public static int FinalScore { get; private set; }

    private void Awake()
    {
        Instance = this;
    }

    private void Start()
    {
        bomb = Mathf.Max(0, startBomb);
        power = 0;
        realScore = 0f;
        displayedScore = 0f;
        playerHealth = FindObjectOfType<PlayerHealth>();

        if (playerHealth != null)
        {
            playerHealth.LivesChanged += HandleLivesChanged;
        }

        UpdateUIInstant();
    }

    private void Update()
    {
        realScore += autoScorePerSecond * Time.deltaTime;
        displayedScore = Mathf.Lerp(displayedScore, realScore, Time.deltaTime * 10f);
        UpdateScoreText();
    }

    private void UpdateUIInstant()
    {
        UpdateScoreText();
        UpdatePowerText();
        UpdateBombText();
        UpdateLife();
    }

    private void UpdateScoreText()
    {
        if (scoreText != null)
        {
            scoreText.text = $"Score: {Mathf.RoundToInt(displayedScore):N0}";
        }
    }

    private void UpdatePowerText()
    {
        if (powerText != null)
        {
            powerText.text = $"Power: {power}";
        }
    }

    private void UpdateBombText()
    {
        if (bombText != null)
        {
            bombText.text = $"Bomb: {bomb}";
        }
    }

    private void UpdateLife()
    {
        if (playerHealth != null)
        {
            HandleLivesChanged(playerHealth.GetLives());
        }
    }

    private void HandleLivesChanged(int remainingLives)
    {
        if (lifeText != null)
        {
            lifeText.text = $"Life: {remainingLives}";
        }
    }

    public void AddScore(int amount)
    {
        realScore += Mathf.Max(0, amount);
    }

    public void AddEnemyKillScore()
    {
        AddScore(enemyKillScore);
    }

    public void AddPower(int amount)
    {
        power = Mathf.Clamp(power + amount, 0, 400);
        UpdatePowerText();
    }

    public bool UseBomb()
    {
        if (bomb <= 0)
        {
            return false;
        }

        bomb--;
        UpdateBombText();
        return true;
    }

    public void AddBomb(int amount)
    {
        bomb = Mathf.Clamp(bomb + amount, 0, 9);
        UpdateBombText();
    }

    public int GetPower()
    {
        return power;
    }

    public void SaveFinalScore()
    {
        FinalScore = Mathf.RoundToInt(realScore);
    }

    private void OnDestroy()
    {
        if (playerHealth != null)
        {
            playerHealth.LivesChanged -= HandleLivesChanged;
        }

        if (Instance == this)
        {
            Instance = null;
        }
    }
}

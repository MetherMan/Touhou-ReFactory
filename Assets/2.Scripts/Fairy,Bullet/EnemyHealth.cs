using UnityEngine;

public class EnemyHealth : MonoBehaviour, IEnemyDamageable
{
    [Header("적 체력 설정")]
    [SerializeField] private int maxHP = 3;

    private int currentHP;
    private bool isDead;
    private EnemyDeathDrop deathDrop;

    public bool IsAlive => !isDead;

    private void Awake()
    {
        maxHP = Mathf.Max(1, maxHP);
        currentHP = maxHP;
        deathDrop = GetComponent<EnemyDeathDrop>();
    }

    private void OnEnable()
    {
        CombatRegistry.RegisterDamageable(this);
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

        currentHP = Mathf.Max(0, currentHP - damage);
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
        if (deathDrop != null)
        {
            deathDrop.DropItems();
        }

        if (UIManager.Instance != null)
        {
            UIManager.Instance.AddEnemyKillScore();
        }

        Destroy(gameObject);
    }
}

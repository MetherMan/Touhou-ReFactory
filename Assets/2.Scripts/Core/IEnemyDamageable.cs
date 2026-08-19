public interface IEnemyDamageable
{
    bool IsAlive { get; }

    void TakeDamage(int damage);
}

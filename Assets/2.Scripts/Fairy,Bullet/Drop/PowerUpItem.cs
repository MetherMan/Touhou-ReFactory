using UnityEngine;

public class PowerUpItem : MonoBehaviour
{
    [Header("파워 증가 설정")]
    [SerializeField] private int powerAmount = 1;

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (!collision.CompareTag(GameTags.Player))
        {
            return;
        }

        if (UIManager.Instance != null)
        {
            UIManager.Instance.AddPower(powerAmount);
        }

        GameObjectPool.Despawn(gameObject);
    }
}

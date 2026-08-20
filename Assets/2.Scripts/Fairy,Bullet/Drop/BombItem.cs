using UnityEngine;

public class BombItem : MonoBehaviour
{
    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (collision.CompareTag(GameTags.Player))
        {
            UIManager ui = UIManager.Instance;
            if (ui != null)
            {
                ui.AddBomb(1);
            }
            GameObjectPool.Despawn(gameObject);
        }
    }
}

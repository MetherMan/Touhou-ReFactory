using UnityEngine;

public class FairyBullet : MonoBehaviour
{
    [SerializeField] private GameObject hitEffectPrefab;
    [SerializeField] private float speed = 2.5f;

    private Vector2 moveDirection;
    private float rotationSpeed;
    private bool isActive = true;
    private Camera mainCamera;
    private float defaultSpeed;

    public GameObject HitEffectPrefab => hitEffectPrefab;

    private void Awake()
    {
        mainCamera = Camera.main;
        defaultSpeed = speed;
    }

    private void OnEnable()
    {
        moveDirection = Vector2.zero;
        rotationSpeed = 0f;
        speed = defaultSpeed;
        isActive = true;
        CombatRegistry.RegisterEnemyProjectile(gameObject);
    }

    private void OnDisable()
    {
        CombatRegistry.UnregisterEnemyProjectile(gameObject);
    }

    public void SetDirection(Vector2 direction)
    {
        moveDirection = direction.normalized;
    }

    public void SetSpeed(float newSpeed)
    {
        speed = newSpeed;
    }

    public void SetRotation(float newRotationSpeed)
    {
        rotationSpeed = newRotationSpeed;
    }

    public void Freeze()
    {
        isActive = false;
    }

    public void Launch(Vector2 direction, float launchSpeed)
    {
        moveDirection = direction.normalized;
        speed = launchSpeed;
        isActive = true;
    }

    private void Update()
    {
        if (!isActive)
        {
            return;
        }

        if (!Mathf.Approximately(rotationSpeed, 0f))
        {
            moveDirection = Rotate2D(moveDirection, rotationSpeed * Time.deltaTime);
            float currentAngle = Mathf.Atan2(moveDirection.y, moveDirection.x) * Mathf.Rad2Deg;
            transform.rotation = Quaternion.Euler(0f, 0f, currentAngle - 90f);
        }

        transform.position += (Vector3)(moveDirection * speed * Time.deltaTime);
        DestroyWhenOutsideViewport();
    }

    private void DestroyWhenOutsideViewport()
    {
        if (mainCamera == null)
        {
            return;
        }

        Vector3 viewPosition = mainCamera.WorldToViewportPoint(transform.position);
        if (viewPosition.x < 0f || viewPosition.x > 1f ||
            viewPosition.y < 0f || viewPosition.y > 1f)
        {
            GameObjectPool.Despawn(gameObject);
        }
    }

    private static Vector2 Rotate2D(Vector2 vector, float degrees)
    {
        float radians = degrees * Mathf.Deg2Rad;
        float cos = Mathf.Cos(radians);
        float sin = Mathf.Sin(radians);

        return new Vector2(
            vector.x * cos - vector.y * sin,
            vector.x * sin + vector.y * cos);
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (collision.CompareTag(GameTags.PlayerBullet))
        {
            GameObjectPool.Despawn(gameObject);
        }
    }
}


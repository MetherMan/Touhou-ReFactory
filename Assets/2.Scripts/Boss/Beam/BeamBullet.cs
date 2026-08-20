using UnityEngine;

public class BeamBullet : MonoBehaviour
{
    [SerializeField] private GameObject hitEffectPrefab;
    [SerializeField] public float speed = 5f;

    private Vector2 moveDirection;
    private bool isMoving;
    private bool useAcceleration;
    private float startSpeed;
    private float finalSpeed;
    private float accelerationDuration;
    private float elapsed;
    private BulletAccelerationCurve accelerationCurve = BulletAccelerationCurve.Linear;
    private Camera mainCamera;

    private void Awake()
    {
        mainCamera = Camera.main;
    }

    private void OnEnable()
    {
        moveDirection = Vector2.zero;
        isMoving = false;
        useAcceleration = false;
        elapsed = 0f;
        CombatRegistry.RegisterEnemyProjectile(gameObject);
    }

    private void OnDisable()
    {
        CombatRegistry.UnregisterEnemyProjectile(gameObject);
    }

    public void SetStraightMovement(Vector2 direction, float moveSpeed)
    {
        moveDirection = direction.normalized;
        speed = moveSpeed;
        isMoving = true;
        useAcceleration = false;
        SetRotation(direction);
    }

    public void SetAcceleratedMovement(
        Vector2 direction,
        float initialSpeed,
        float targetSpeed,
        float duration,
        BulletAccelerationCurve curve)
    {
        moveDirection = direction.normalized;
        startSpeed = initialSpeed;
        finalSpeed = targetSpeed;
        accelerationDuration = Mathf.Max(0.01f, duration);
        accelerationCurve = curve;
        elapsed = 0f;
        isMoving = true;
        useAcceleration = true;
        SetRotation(direction);
    }

    private void Update()
    {
        if (!isMoving)
        {
            return;
        }

        float currentSpeed = CalculateCurrentSpeed();
        transform.position += (Vector3)(moveDirection * currentSpeed * Time.deltaTime);
        DestroyWhenOutsideViewport();
    }

    private float CalculateCurrentSpeed()
    {
        if (!useAcceleration)
        {
            return speed;
        }

        elapsed += Time.deltaTime;
        float progress = Mathf.Clamp01(elapsed / accelerationDuration);
        float curvedProgress = ApplyCurve(progress, accelerationCurve);
        return Mathf.Lerp(startSpeed, finalSpeed, curvedProgress);
    }

    private void SetRotation(Vector2 direction)
    {
        float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
        transform.rotation = Quaternion.Euler(0f, 0f, angle - 90f);
    }

    private void DestroyWhenOutsideViewport()
    {
        if (mainCamera == null)
        {
            return;
        }

        Vector3 viewPosition = mainCamera.WorldToViewportPoint(transform.position);
        if (viewPosition.x < -0.2f || viewPosition.x > 1.2f ||
            viewPosition.y < -0.2f || viewPosition.y > 1.2f)
        {
            GameObjectPool.Despawn(gameObject);
        }
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (collision.CompareTag(GameTags.PlayerBullet))
        {
            if (hitEffectPrefab != null)
            {
                GameObjectPool.Spawn(hitEffectPrefab, transform.position, Quaternion.identity);
            }

            GameObjectPool.Despawn(gameObject);
            return;
        }

        if (collision.CompareTag(GameTags.Player))
        {
            GameObjectPool.Despawn(gameObject);
        }
    }

    private static float ApplyCurve(float progress, BulletAccelerationCurve curveType)
    {
        switch (curveType)
        {
            case BulletAccelerationCurve.EaseIn:
                return progress * progress;
            case BulletAccelerationCurve.EaseOut:
                return 1f - (1f - progress) * (1f - progress);
            case BulletAccelerationCurve.EaseInOut:
                return progress < 0.5f
                    ? 2f * progress * progress
                    : 1f - Mathf.Pow(-2f * progress + 2f, 2f) / 2f;
            default:
                return progress;
        }
    }
}

public enum BulletAccelerationCurve
{
    Linear,
    EaseIn,
    EaseOut,
    EaseInOut
}


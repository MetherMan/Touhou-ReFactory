using System.Collections;
using UnityEngine;

public class BulletEffect : MonoBehaviour
{
    private Animator animator;
    private SpriteRenderer spriteRenderer;

    private void Awake()
    {
        animator = GetComponent<Animator>();
        spriteRenderer = GetComponent<SpriteRenderer>();
    }

    private void OnEnable()
    {
        if (spriteRenderer != null)
        {
            spriteRenderer.enabled = true;
        }

        if (animator != null)
        {
            animator.Rebind();
            animator.Update(0f);
        }

        StartCoroutine(DestroyAfterAnimation());
    }

    private void OnDisable()
    {
        StopAllCoroutines();
    }

    private IEnumerator DestroyAfterAnimation()
    {
        yield return null;

        float clipLength = 1f;

        if (animator != null)
        {
            AnimatorClipInfo[] clips = animator.GetCurrentAnimatorClipInfo(0);
            if (clips.Length > 0)
            {
                clipLength = clips[0].clip.length;
            }
        }

        yield return new WaitForSeconds(clipLength);
        if (spriteRenderer != null)
        {
            spriteRenderer.enabled = false;
        }

        GameObjectPool.Despawn(gameObject);
    }
}

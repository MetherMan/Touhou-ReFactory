using UnityEngine;
using UnityEngine.UI;

public class BossHPBar : MonoBehaviour
{
    public static BossHPBar Instance { get; private set; }

    [SerializeField] private Slider hpSlider;
    [SerializeField] private CanvasGroup canvasGroup;

    private void Awake()
    {
        Instance = this;
        ShowHPBar(false);
    }

    public void ShowHPBar(bool show)
    {
        if (canvasGroup == null)
        {
            return;
        }

        canvasGroup.alpha = show ? 1f : 0f;
        canvasGroup.blocksRaycasts = show;
        canvasGroup.interactable = show;
    }

    public void UpdateHP(int current, int max)
    {
        if (hpSlider == null)
        {
            return;
        }

        hpSlider.value = max <= 0 ? 0f : Mathf.Clamp01((float)current / max);
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
        }
    }
}


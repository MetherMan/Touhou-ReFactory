using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>Button에 붙여 액션 하나의 키를 대화형으로 교체하는 재사용 UI 컴포넌트.</summary>
[RequireComponent(typeof(Button))]
public sealed class KeyRebindButton : MonoBehaviour
{
    [SerializeField] private string actionPath = "Gameplay/Fire";
    [SerializeField, Min(0)] private int bindingIndex;
    [SerializeField] private TextMeshProUGUI bindingLabel;
    [SerializeField] private string waitingText = "키 입력 대기... (Esc 취소)";

    private Button button;
    private InputActionRebindingExtensions.RebindingOperation operation;

    private void Awake()
    {
        button = GetComponent<Button>();
        button.onClick.AddListener(StartRebind);
        RefreshLabel();
    }

    private void OnDestroy()
    {
        if (button != null)
        {
            button.onClick.RemoveListener(StartRebind);
        }

        operation?.Cancel();
        operation?.Dispose();
        operation = null;
    }

    public void StartRebind()
    {
        if (operation != null)
        {
            return;
        }

        if (bindingLabel != null)
        {
            bindingLabel.text = waitingText;
        }

        button.interactable = false;
        operation = GameInput.BeginInteractiveRebind(
            actionPath,
            bindingIndex,
            _ => FinishRebind(),
            FinishRebind);
    }

    public void ResetAllBindings()
    {
        GameInput.ResetAllBindingOverrides();
        RefreshLabel();
    }

    public void RefreshLabel()
    {
        if (bindingLabel != null)
        {
            bindingLabel.text = GameInput.GetBindingDisplayString(actionPath, bindingIndex);
        }
    }

    private void FinishRebind()
    {
        operation = null;
        button.interactable = true;
        RefreshLabel();
    }
}

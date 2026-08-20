using System;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// 프로젝트의 Input System 액션을 한 곳에서 제공하고 사용자 리바인딩을 영속화한다.
/// 씬마다 PlayerInput을 중복 생성하지 않도록 Resources의 원본 에셋을 런타임 복제해 사용한다.
/// </summary>
public static class GameInput
{
    private const string AssetResourcePath = "Input/GameControls";
    private const string BindingOverridesKey = "input.bindingOverrides.v1";

    private static InputActionAsset runtimeAsset;

    public static InputAction Move => GetAction("Gameplay/Move");
    public static InputAction Fire => GetAction("Gameplay/Fire");
    public static InputAction Bomb => GetAction("Gameplay/Bomb");
    public static InputAction Navigate => GetAction("UI/Navigate");
    public static InputAction Submit => GetAction("UI/Submit");
    public static InputAction Cancel => GetAction("UI/Cancel");
    public static InputAction Retry => GetAction("UI/Retry");
    public static InputAction DialogueAdvance => GetAction("Dialogue/Advance");
    public static InputAction DialogueSkip => GetAction("Dialogue/Skip");

    public static InputActionAsset Asset
    {
        get
        {
            EnsureInitialized();
            return runtimeAsset;
        }
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        if (runtimeAsset != null)
        {
            runtimeAsset.Disable();
            if (Application.isPlaying)
            {
                UnityEngine.Object.Destroy(runtimeAsset);
            }
            else
            {
                UnityEngine.Object.DestroyImmediate(runtimeAsset);
            }
        }

        runtimeAsset = null;
    }

    public static string GetBindingDisplayString(string actionPath, int bindingIndex)
    {
        InputAction action = GetAction(actionPath);
        return bindingIndex >= 0 && bindingIndex < action.bindings.Count
            ? action.GetBindingDisplayString(bindingIndex)
            : string.Empty;
    }

    public static InputActionRebindingExtensions.RebindingOperation BeginInteractiveRebind(
        string actionPath,
        int bindingIndex,
        Action<string> onComplete = null,
        Action onCancel = null)
    {
        InputAction action = GetAction(actionPath);
        if (bindingIndex < 0 || bindingIndex >= action.bindings.Count)
        {
            throw new ArgumentOutOfRangeException(nameof(bindingIndex));
        }

        action.Disable();
        InputActionRebindingExtensions.RebindingOperation operation = null;
        operation = action.PerformInteractiveRebinding(bindingIndex)
            .WithCancelingThrough("<Keyboard>/escape")
            .OnCancel(completedOperation =>
            {
                completedOperation.Dispose();
                action.Enable();
                onCancel?.Invoke();
            })
            .OnComplete(completedOperation =>
            {
                completedOperation.Dispose();
                action.Enable();
                SaveBindingOverrides();
                onComplete?.Invoke(action.GetBindingDisplayString(bindingIndex));
            });
        operation.Start();
        return operation;
    }

    public static void ResetAllBindingOverrides()
    {
        Asset.RemoveAllBindingOverrides();
        PlayerPrefs.DeleteKey(BindingOverridesKey);
        PlayerPrefs.Save();
    }

    public static void SaveBindingOverrides()
    {
        PlayerPrefs.SetString(BindingOverridesKey, Asset.SaveBindingOverridesAsJson());
        PlayerPrefs.Save();
    }

    private static InputAction GetAction(string actionPath)
    {
        InputAction action = Asset.FindAction(actionPath, true);
        return action;
    }

    private static void EnsureInitialized()
    {
        if (runtimeAsset != null)
        {
            return;
        }

        InputActionAsset source = Resources.Load<InputActionAsset>(AssetResourcePath);
        if (source == null)
        {
            throw new InvalidOperationException(
                $"InputActionAsset을 찾을 수 없습니다: Resources/{AssetResourcePath}.inputactions");
        }

        runtimeAsset = UnityEngine.Object.Instantiate(source);
        string overridesJson = PlayerPrefs.GetString(BindingOverridesKey, string.Empty);
        if (!string.IsNullOrEmpty(overridesJson))
        {
            runtimeAsset.LoadBindingOverridesFromJson(overridesJson);
        }

        runtimeAsset.Enable();
    }
}

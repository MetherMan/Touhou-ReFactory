using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>MainMenu에서 실제로 사용할 수 있는 Input System 키 설정 화면.</summary>
public sealed class InputRebindOverlay : MonoBehaviour
{
    private readonly struct RebindEntry
    {
        public RebindEntry(string label, string actionPath, int bindingIndex)
        {
            Label = label;
            ActionPath = actionPath;
            BindingIndex = bindingIndex;
        }

        public string Label { get; }
        public string ActionPath { get; }
        public int BindingIndex { get; }
    }

    private static readonly RebindEntry[] Entries =
    {
        new RebindEntry("Move Up", "Gameplay/Move", 6),
        new RebindEntry("Move Down", "Gameplay/Move", 7),
        new RebindEntry("Move Left", "Gameplay/Move", 8),
        new RebindEntry("Move Right", "Gameplay/Move", 9),
        new RebindEntry("Fire", "Gameplay/Fire", 0),
        new RebindEntry("Bomb", "Gameplay/Bomb", 0),
        new RebindEntry("Menu Submit", "UI/Submit", 0),
        new RebindEntry("Retry", "UI/Retry", 0),
        new RebindEntry("Dialogue Advance", "Dialogue/Advance", 0),
        new RebindEntry("Dialogue Skip", "Dialogue/Skip", 0)
    };

    private Rect windowRect = new Rect(40f, 40f, 440f, 470f);
    private InputActionRebindingExtensions.RebindingOperation operation;
    private int waitingEntry = -1;

    public bool IsOpen { get; private set; }

    private void Update()
    {
        if (operation == null && Keyboard.current?.f1Key.wasPressedThisFrame == true)
        {
            IsOpen = !IsOpen;
        }
    }

    private void OnGUI()
    {
        if (GUI.Button(new Rect(20f, Screen.height - 52f, 180f, 32f), "Key Settings (F1)"))
        {
            IsOpen = !IsOpen;
        }

        if (IsOpen)
        {
            windowRect = GUI.Window(GetInstanceID(), windowRect, DrawWindow, "Input System Rebinding");
        }
    }

    private void DrawWindow(int windowId)
    {
        GUI.Label(new Rect(20f, 28f, 400f, 24f), "Select a binding, then press a key. Esc cancels.");

        for (int i = 0; i < Entries.Length; i++)
        {
            RebindEntry entry = Entries[i];
            float y = 58f + i * 34f;
            GUI.Label(new Rect(20f, y, 180f, 28f), entry.Label);

            string text = waitingEntry == i
                ? "Waiting for input..."
                : GameInput.GetBindingDisplayString(entry.ActionPath, entry.BindingIndex);
            GUI.enabled = operation == null;
            if (GUI.Button(new Rect(205f, y, 210f, 28f), text))
            {
                StartRebind(i);
            }
            GUI.enabled = true;
        }

        if (GUI.Button(new Rect(20f, 408f, 190f, 32f), "Reset All Bindings"))
        {
            GameInput.ResetAllBindingOverrides();
        }

        GUI.enabled = operation == null;
        if (GUI.Button(new Rect(225f, 408f, 190f, 32f), "Close"))
        {
            IsOpen = false;
        }
        GUI.enabled = true;
        GUI.DragWindow(new Rect(0f, 0f, 440f, 24f));
    }

    private void StartRebind(int entryIndex)
    {
        RebindEntry entry = Entries[entryIndex];
        waitingEntry = entryIndex;
        operation = GameInput.BeginInteractiveRebind(
            entry.ActionPath,
            entry.BindingIndex,
            _ => FinishRebind(),
            FinishRebind);
    }

    private void FinishRebind()
    {
        operation = null;
        waitingEntry = -1;
    }

    private void OnDestroy()
    {
        if (operation != null)
        {
            operation.Cancel();
            operation = null;
        }
    }
}

using System.Collections.Generic;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

// Button prompts shown next to "Talk", "Open", "Next", "Skip"...
public enum PromptAction { Confirm, Cancel, Menu, Skip }

[System.Serializable]
public class ButtonIcon
{
    [Tooltip("Keyboard: the Input System key name (A, Space, Enter, Escape, Digit1, UpArrow...). Gamepad: any label.")]
    public string key;
    public Sprite normal;
    [Tooltip("Pushed-down look, used for the little blink.")]
    public Sprite pressed;
}

// Icons from the "Controllers and Keyboard" pack. Keyboard icons follow Settings > Keybinds;
// gamepad icons switch between Xbox (A/B) and PlayStation (Cross/Circle) automatically.
public class InputIconSet : ScriptableObject
{
    public List<ButtonIcon> keyboard = new List<ButtonIcon>();
    [Header("Xbox / generic gamepad")]
    public ButtonIcon xboxConfirm;
    public ButtonIcon xboxCancel;
    public ButtonIcon xboxMenu;
    [Header("PlayStation")]
    public ButtonIcon psConfirm;
    public ButtonIcon psCancel;
    public ButtonIcon psMenu;

    public ButtonIcon Keyboard(string keyName)
    {
        if (string.IsNullOrEmpty(keyName)) return null;
        if (keyName.StartsWith("Left") || keyName.StartsWith("Right"))
        {
            string trimmed = keyName.Replace("Left", "").Replace("Right", "");
            if (trimmed == "Shift" || trimmed == "Ctrl" || trimmed == "Alt") keyName = trimmed;
        }
        if (keyName == "NumpadEnter") keyName = "Enter";
        foreach (ButtonIcon b in keyboard)
            if (b != null && b.key == keyName) return b;
        return null;
    }

    // Icon for an action on the device the player is using. fallback = text to show when there is no icon.
    public Sprite Get(PromptAction action, bool pressed, out string fallback)
    {
        fallback = "";
        ButtonIcon icon;
        if (GameInput.UsingGamepad)
        {
            bool ps = GameInput.IsPlayStation;
            switch (action)
            {
                case PromptAction.Confirm: icon = ps ? psConfirm : xboxConfirm; break;
                case PromptAction.Menu: icon = ps ? psMenu : xboxMenu; break;
                default: icon = ps ? psCancel : xboxCancel; break;
            }
        }
        else
        {
            string key = "Escape";
#if ENABLE_INPUT_SYSTEM
            switch (action)
            {
                case PromptAction.Confirm: key = GameInput.GetKey(GameAction.Confirm).ToString(); break;
                case PromptAction.Cancel: key = GameInput.GetKey(GameAction.Cancel).ToString(); break;
                case PromptAction.Menu: key = GameInput.GetKey(GameAction.Menu).ToString(); break;
                default: key = "Escape"; break;
            }
#endif
            icon = Keyboard(key);
            if (icon == null) fallback = key;
        }
        if (icon == null) return null;
        return pressed && icon.pressed != null ? icon.pressed : icon.normal;
    }
}

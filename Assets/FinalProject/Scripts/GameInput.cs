using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
#endif

// Actions the player can rebind in Settings > Keybinds.
public enum GameAction { MoveUp, MoveDown, MoveLeft, MoveRight, Confirm, Cancel, Menu, Quest, Sprint }

// Keyboard bindings for the whole game, saved in PlayerPrefs.
// Arrow keys, Enter, Esc, the mouse and a gamepad ALWAYS work as well,
// so a bad rebind can never lock the player out of the menus.
public static class GameInput
{
    public static readonly string[] ActionNames = { "Move Up", "Move Down", "Move Left", "Move Right", "Confirm", "Cancel / Back", "Field Menu", "Quest Log", "Sprint (hold)" };
    static readonly string[] Defaults = { "W", "S", "A", "D", "Space", "Backspace", "M", "Tab", "LeftShift" };
    const int BindVersion = 2; // 2: Tab became Quest Log, Field Menu moved to M

    // Raised when a binding changes (menus refresh, the UI input is rebuilt).
    public static event System.Action Changed;

    public static int Count => Defaults.Length;

#if ENABLE_INPUT_SYSTEM
    static Key[] keys;

    static void Load()
    {
        if (keys != null) return;
        keys = new Key[Defaults.Length];
        for (int i = 0; i < keys.Length; i++)
        {
            string saved = PlayerPrefs.GetString("bind." + (GameAction)i, Defaults[i]);
            Key k;
            if (!System.Enum.TryParse(saved, out k) || k == Key.None) System.Enum.TryParse(Defaults[i], out k);
            keys[i] = k;
        }

        // Older saves had the Field Menu on Tab; Tab now shows the quest log.
        if (PlayerPrefs.GetInt("bind.version", 1) < BindVersion)
        {
            int menu = (int)GameAction.Menu, quest = (int)GameAction.Quest;
            if (keys[menu] == Key.Tab) System.Enum.TryParse(Defaults[menu], out keys[menu]);
            for (int j = 0; j < keys.Length; j++)
            {
                if (j == quest || keys[j] != keys[quest]) continue;
                Key d; System.Enum.TryParse(Defaults[j], out d);
                keys[j] = System.Array.IndexOf(keys, d) < 0 ? d : Key.None;
            }
            Save();
        }
    }

    static void Save()
    {
        for (int i = 0; i < keys.Length; i++) PlayerPrefs.SetString("bind." + (GameAction)i, keys[i].ToString());
        PlayerPrefs.SetInt("bind.version", BindVersion);
        PlayerPrefs.Save();
    }

    public static Key GetKey(GameAction a)
    {
        Load();
        return keys[(int)a];
    }

    // Binds a key. If another action already uses it, the two actions swap keys.
    public static void SetKey(GameAction a, Key key)
    {
        Load();
        int i = (int)a;
        for (int j = 0; j < keys.Length; j++)
            if (j != i && keys[j] == key) keys[j] = keys[i];
        keys[i] = key;
        Save();
        if (Changed != null) Changed();
    }

    static KeyControl Control(Key k)
    {
        Keyboard kb = Keyboard.current;
        if (kb == null || k == Key.None) return null;
        try { return kb[k]; } catch { return null; }
    }

    public static string KeyName(GameAction a)
    {
        Key k = GetKey(a);
        KeyControl c = Control(k);
        string n = c != null && !string.IsNullOrEmpty(c.displayName) ? c.displayName : k.ToString();
        return n.Length == 1 ? n.ToUpperInvariant() : n;
    }

    // Input System control path, e.g. "<Keyboard>/w".
    public static string Path(GameAction a)
    {
        Key k = GetKey(a);
        KeyControl c = Control(k);
        string name = c != null ? c.name : char.ToLowerInvariant(k.ToString()[0]) + k.ToString().Substring(1);
        return "<Keyboard>/" + name;
    }

    public static bool Held(GameAction a)
    {
        KeyControl c = Control(GetKey(a));
        return c != null && c.isPressed;
    }

    public static bool Pressed(GameAction a)
    {
        KeyControl c = Control(GetKey(a));
        return c != null && c.wasPressedThisFrame;
    }

    // Field movement: rebindable keys + arrow keys + left stick / d-pad.
    public static Vector2 Move()
    {
        Vector2 v = Vector2.zero;
        Keyboard k = Keyboard.current;
        if (k != null)
        {
            if (Held(GameAction.MoveLeft) || k.leftArrowKey.isPressed) v.x -= 1f;
            if (Held(GameAction.MoveRight) || k.rightArrowKey.isPressed) v.x += 1f;
            if (Held(GameAction.MoveDown) || k.downArrowKey.isPressed) v.y -= 1f;
            if (Held(GameAction.MoveUp) || k.upArrowKey.isPressed) v.y += 1f;
        }
        Gamepad g = Gamepad.current;
        if (g != null)
        {
            Vector2 stick = g.leftStick.ReadValue();
            if (stick.sqrMagnitude > 0.04f) v = stick;
            Vector2 pad = g.dpad.ReadValue();
            if (pad.sqrMagnitude > 0.01f) v = pad;
        }
        return Vector2.ClampMagnitude(v, 1f);
    }

    // Opens the field menu: the Field Menu key, Esc, or gamepad Start.
    public static bool OpenMenuPressed()
    {
        Keyboard k = Keyboard.current;
        Gamepad g = Gamepad.current;
        return Pressed(GameAction.Menu) || (k != null && k.escapeKey.wasPressedThisFrame) || (g != null && g.startButton.wasPressedThisFrame);
    }

    // Closes the whole field menu from anywhere: the Field Menu key or gamepad Start (Esc goes back one step).
    public static bool CloseMenuPressed()
    {
        Gamepad g = Gamepad.current;
        return Pressed(GameAction.Menu) || (g != null && g.startButton.wasPressedThisFrame);
    }

    // Hold to run on the field: the Sprint key, or gamepad B (Circle) / either trigger.
    public static bool SprintHeld()
    {
        Gamepad g = Gamepad.current;
        return Held(GameAction.Sprint) ||
               (g != null && (g.buttonEast.isPressed || g.leftTrigger.ReadValue() > 0.5f || g.rightTrigger.ReadValue() > 0.5f));
    }

    // Controller shortcuts on the field: Y (Triangle) = Party, X (Square) = Items.
    public static bool PartyShortcutPressed()
    {
        Gamepad g = Gamepad.current;
        return g != null && g.buttonNorth.wasPressedThisFrame;
    }

    public static bool ItemsShortcutPressed()
    {
        Gamepad g = Gamepad.current;
        return g != null && g.buttonWest.wasPressedThisFrame;
    }

    // Show / hide the quest tracker: the Quest Log key or gamepad Select (View / Share).
    public static bool QuestPressed()
    {
        Gamepad g = Gamepad.current;
        return Pressed(GameAction.Quest) || (g != null && g.selectButton.wasPressedThisFrame);
    }

    // Talk / open / advance dialogue: the Confirm key, Enter, or gamepad A (Cross).
    public static bool ConfirmPressed()
    {
        Keyboard k = Keyboard.current;
        Gamepad g = Gamepad.current;
        return Pressed(GameAction.Confirm) || (k != null && (k.enterKey.wasPressedThisFrame || k.numpadEnterKey.wasPressedThisFrame)) ||
               (g != null && g.buttonSouth.wasPressedThisFrame);
    }

    // Skip a cutscene: hold Esc / the Cancel key, or gamepad Start / B.
    public static bool SkipHeld()
    {
        Keyboard k = Keyboard.current;
        Gamepad g = Gamepad.current;
        return Held(GameAction.Cancel) || (k != null && k.escapeKey.isPressed) || (g != null && (g.startButton.isPressed || g.buttonEast.isPressed));
    }

    // ---------- Which device is the player using? (for button icons) ----------
    static int lastDeviceFrame = -1;
    static bool usingGamepad;

    public static bool UsingGamepad
    {
        get { UpdateDevice(); return usingGamepad; }
    }

    // True when the active gamepad is a PlayStation controller (show Cross / Circle icons).
    public static bool IsPlayStation
    {
        get
        {
            Gamepad g = Gamepad.current;
            if (g == null) return false;
            string n = g.GetType().Name;
            return n.Contains("DualShock") || n.Contains("DualSense");
        }
    }

    static void UpdateDevice()
    {
        if (lastDeviceFrame == Time.frameCount) return;
        lastDeviceFrame = Time.frameCount;
        Gamepad g = Gamepad.current;
        if (g != null && g.wasUpdatedThisFrame)
        {
            if (g.leftStick.ReadValue().sqrMagnitude > 0.1f || g.dpad.ReadValue().sqrMagnitude > 0.1f ||
                g.buttonSouth.isPressed || g.buttonEast.isPressed || g.buttonNorth.isPressed || g.buttonWest.isPressed ||
                g.startButton.isPressed || g.selectButton.isPressed)
                usingGamepad = true;
        }
        Keyboard k = Keyboard.current;
        if (k != null && k.anyKey.isPressed) usingGamepad = false;
        Mouse m = Mouse.current;
        if (m != null && (m.leftButton.isPressed || m.delta.ReadValue().sqrMagnitude > 4f)) usingGamepad = false;
    }
#else
    // Old Input Manager fallback: fixed keys, no rebinding.
    static readonly KeyCode[] Fixed = { KeyCode.W, KeyCode.S, KeyCode.A, KeyCode.D, KeyCode.Space, KeyCode.Backspace, KeyCode.M, KeyCode.Tab, KeyCode.LeftShift };
    public static string KeyName(GameAction a) => Fixed[(int)a].ToString();
    public static string Path(GameAction a) => "";
    public static Vector2 Move() => Vector2.ClampMagnitude(new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical")), 1f);
    public static bool OpenMenuPressed() => Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.M);
    public static bool CloseMenuPressed() => Input.GetKeyDown(KeyCode.M);
    public static bool QuestPressed() => Input.GetKeyDown(KeyCode.Tab);
    public static bool SprintHeld() => Input.GetKey(KeyCode.LeftShift);
    public static bool PartyShortcutPressed() => false;
    public static bool ItemsShortcutPressed() => false;
    public static bool ConfirmPressed() => Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return);
    public static bool SkipHeld() => Input.GetKey(KeyCode.Escape);
    public static bool UsingGamepad => false;
    public static bool IsPlayStation => false;
#endif

    public static void ResetDefaults()
    {
        for (int i = 0; i < Defaults.Length; i++) PlayerPrefs.DeleteKey("bind." + (GameAction)i);
        PlayerPrefs.SetInt("bind.version", BindVersion);
#if ENABLE_INPUT_SYSTEM
        keys = null;
        Load();
#endif
        if (Changed != null) Changed();
    }

    public static string MoveKeysName()
    {
        return $"{KeyName(GameAction.MoveUp)} {KeyName(GameAction.MoveLeft)} {KeyName(GameAction.MoveDown)} {KeyName(GameAction.MoveRight)}";
    }

    // Text for the little controls bar on the field.
    public static string FieldHint()
    {
        if (UsingGamepad)
            return IsPlayStation
                ? "Move: Stick / D-pad    Run: Hold Circle    Talk: Cross    Quest: Share    Party: Triangle    Items: Square    Menu: Options"
                : "Move: Stick / D-pad    Run: Hold B    Talk: A    Quest: View    Party: Y    Items: X    Menu: Start";
        return $"Move: {MoveKeysName()} / Arrows    Run: {KeyName(GameAction.Sprint)}    Talk: {KeyName(GameAction.Confirm)}    Quest: {KeyName(GameAction.Quest)}    Menu: {KeyName(GameAction.Menu)} / Esc";
    }
}

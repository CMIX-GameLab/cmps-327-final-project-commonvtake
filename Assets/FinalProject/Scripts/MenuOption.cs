using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// One selectable line in a menu (Attack, Fire, Potion, a target name, New Game, a save slot...).
// Hovering selects it (moves the hand cursor), clicking / Enter confirms it,
// Escape goes back. Grayed-out options can still be hovered to read their description.
// Left/Right adjust a value when an adjust action is set (settings sliders).
[RequireComponent(typeof(Button))]
public class MenuOption : MonoBehaviour, IPointerEnterHandler, ISelectHandler, ICancelHandler, IMoveHandler
{
    public Button button;
    public Text label;
    [Tooltip("Optional right-aligned text (MP cost, item count, HP, setting value).")]
    public Text rightLabel;

    System.Action onClick;
    System.Action onSelected;
    System.Action onCancel;
    System.Action<int> onAdjust;
    BattleUI ui;
    bool initialized;
    bool enabledOption = true;

    public bool IsEnabledOption => enabledOption;

    void Awake()
    {
        Init();
    }

    void Init()
    {
        if (initialized) return;
        initialized = true;
        if (button == null) button = GetComponent<Button>();
        if (label == null) label = GetComponentInChildren<Text>(true);
        ui = GetComponentInParent<BattleUI>(true);
        button.onClick.AddListener(() =>
        {
            if (!enabledOption) { GameAudio.Play(a => a.menuError != null ? a.menuError : a.menuCancel); return; }
            GameAudio.Play(a => a.menuConfirm);
            if (onClick != null) onClick();
        });
    }

    public void Setup(string text, string right, bool usable, System.Action click, System.Action selected)
    {
        Init();
        gameObject.SetActive(true);
        onClick = click;
        onSelected = selected;
        onCancel = null;
        onAdjust = null;
        enabledOption = usable;

        Color normal = ui != null ? ui.textColor : Color.white;
        Color grayed = ui != null ? ui.disabledColor : new Color(0.55f, 0.55f, 0.6f);
        if (label != null) { label.text = text; label.color = usable ? normal : grayed; }
        if (rightLabel != null) { rightLabel.text = right; rightLabel.color = usable ? normal : grayed; }
    }

    // Optional extras for menus outside battle: what Escape does, and Left/Right value changes.
    public void SetExtras(System.Action cancel, System.Action<int> adjust = null)
    {
        onCancel = cancel;
        onAdjust = adjust;
    }

    public void SetRightText(string right)
    {
        if (rightLabel != null) rightLabel.text = right;
    }

    public void Hide()
    {
        Init();
        onClick = null;
        onSelected = null;
        onCancel = null;
        onAdjust = null;
        gameObject.SetActive(false);
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (EventSystem.current != null && EventSystem.current.currentSelectedGameObject != gameObject)
            EventSystem.current.SetSelectedGameObject(gameObject);
    }

    public void OnSelect(BaseEventData eventData)
    {
        GameAudio.Play(a => a.menuMove, 0.6f);
        if (onSelected != null) onSelected();
    }

    public void OnCancel(BaseEventData eventData)
    {
        GameAudio.Play(a => a.menuCancel);
        if (onCancel != null) onCancel();
        else if (ui != null) ui.Cancel();
    }

    public void OnMove(AxisEventData eventData)
    {
        if (onAdjust == null) return;
        if (eventData.moveDir == MoveDirection.Left) { onAdjust(-1); GameAudio.Play(a => a.menuMove, 0.6f); }
        else if (eventData.moveDir == MoveDirection.Right) { onAdjust(1); GameAudio.Play(a => a.menuMove, 0.6f); }
    }
}

using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// One selectable line in a menu (Attack, Fire, Potion, a target name...).
// Hovering selects it (moves the hand cursor), clicking / Enter confirms it,
// Escape goes back. Grayed-out options can still be hovered to read their description.
[RequireComponent(typeof(Button))]
public class MenuOption : MonoBehaviour, IPointerEnterHandler, ISelectHandler, ICancelHandler
{
    public Button button;
    public Text label;
    [Tooltip("Optional right-aligned text (MP cost, item count, HP).")]
    public Text rightLabel;

    System.Action onClick;
    System.Action onSelected;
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
            if (!enabledOption) { GameAudio.Play(a => a.menuCancel); return; }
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
        enabledOption = usable;

        Color normal = ui != null ? ui.textColor : Color.white;
        Color grayed = ui != null ? ui.disabledColor : Color.gray;
        if (label != null) { label.text = text; label.color = usable ? normal : grayed; }
        if (rightLabel != null) { rightLabel.text = right; rightLabel.color = usable ? normal : grayed; }
    }

    public void Hide()
    {
        Init();
        onClick = null;
        onSelected = null;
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
        if (ui != null) ui.Cancel();
    }
}

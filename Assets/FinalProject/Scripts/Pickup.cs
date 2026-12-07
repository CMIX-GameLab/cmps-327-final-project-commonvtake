using UnityEngine;

// A coffin, urn or relic you can search. Gives an item from the Party Roster and/or sets a story flag
// (e.g. "has_iron_key"), then switches to its opened look. Remembered in saves.
public class Pickup : Interactable
{
    [Tooltip("Unique id so it stays opened after battles and in saves.")]
    public string pickupId = "pickup";
    public PartyRoster roster;
    [Tooltip("Index in the Party Roster's items (-1 = no item).")]
    public int itemIndex = -1;
    public int amount = 1;
    [Tooltip("Story flag set when taken (e.g. has_iron_key).")]
    public string giveFlag;
    [Tooltip("Name used in the message, e.g. \"the Iron Key\". Leave blank to use the item's name.")]
    public string displayName;
    [Tooltip("Optional: only searchable once this flag is set.")]
    public string requiresFlag;
    [Tooltip("Optional: only searchable once this field enemy (its Enemy Id) has been defeated.")]
    public string requiresDefeated;
    public DialogueLine[] notYetLines;

    [Header("Look")]
    public SpriteRenderer spriteRenderer;
    public Sprite openedSprite;
    [Tooltip("Hide the whole object once taken (for things you pick up).")]
    public bool hideWhenTaken;
    public GameObject[] hideOnTaken;
    [TextArea] public string foundText = "";

    string Flag => "taken_" + pickupId;
    public bool Taken => GameSession.HasFlag(Flag);
    public override bool CanInteract => base.CanInteract && !Taken;

    void Reset() { verb = "Search"; }

    void Start()
    {
        if (Taken) ApplyTaken();
    }

    public override void Interact(PlayerController player)
    {
        if (Taken) return;
        if ((!string.IsNullOrEmpty(requiresFlag) && !GameSession.HasFlag(requiresFlag)) ||
            (!string.IsNullOrEmpty(requiresDefeated) && !GameSession.IsDefeated(requiresDefeated)))
        {
            DialogueBox.Show(notYetLines);
            return;
        }
        GameSession.SetFlag(Flag);
        string what = displayName;
        if (itemIndex >= 0 && roster != null && itemIndex < roster.items.Count)
        {
            roster.EnsureSession();
            GameSession.itemCounts[itemIndex] += amount;
            if (string.IsNullOrEmpty(what)) what = roster.items[itemIndex].itemName + (amount > 1 ? " x" + amount : "");
        }
        GameAudio.Play(a => a.save != null ? a.save : a.itemUse);
        ApplyTaken();
        string msg = string.IsNullOrEmpty(foundText) ? $"Found {what}!" : foundText;
        DialogueBox.Say("", msg, () =>
        {
            if (!string.IsNullOrEmpty(giveFlag)) QuestLog.SetFlag(giveFlag);
        });
    }

    void ApplyTaken()
    {
        if (spriteRenderer != null && openedSprite != null) spriteRenderer.sprite = openedSprite;
        if (hideOnTaken != null) foreach (GameObject g in hideOnTaken) if (g != null) g.SetActive(false);
        if (hideWhenTaken) gameObject.SetActive(false);
    }
}

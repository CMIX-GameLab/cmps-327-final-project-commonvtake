using UnityEngine;

// A doorway between rooms. Can be locked until the player has a key flag (e.g. has_iron_key).
public class Door : Interactable
{
    [Tooltip("Where the player appears.")]
    public Transform destination;
    public FieldRoom destinationRoom;
    [Tooltip("Direction the player faces after going through.")]
    public Vector2 exitFacing = Vector2.down;

    [Header("Lock (optional)")]
    [Tooltip("Flag needed to open, e.g. has_iron_key. Blank = never locked.")]
    public string requiredFlag;
    [Tooltip("Flag remembered once unlocked, e.g. crypt_gate_open.")]
    public string unlockFlag;
    [Tooltip("Bars / gate shown while locked.")]
    public GameObject lockedVisual;
    public DialogueLine[] lockedLines;
    [TextArea] public string unlockText = "You unlock the gate with the Iron Key.";

    bool Locked => !string.IsNullOrEmpty(requiredFlag) && !GameSession.HasFlag(UnlockFlag);
    string UnlockFlag => string.IsNullOrEmpty(unlockFlag) ? "open_" + name : unlockFlag;

    void Reset() { verb = "Enter"; }

    void Start()
    {
        if (lockedVisual != null) lockedVisual.SetActive(Locked);
    }

    public override void Interact(PlayerController player)
    {
        if (Locked)
        {
            if (GameSession.HasFlag(requiredFlag))
            {
                if (lockedVisual != null) lockedVisual.SetActive(false);
                GameAudio.Play(a => a.defend != null ? a.defend : a.menuConfirm);
                DialogueBox.Say("", unlockText, () => QuestLog.SetFlag(UnlockFlag));
            }
            else
            {
                GameAudio.Play(a => a.menuError);
                DialogueBox.Show(lockedLines);
            }
            return;
        }
        OverworldManager m = OverworldManager.Instance;
        if (m != null) m.UseDoor(this);
    }
}

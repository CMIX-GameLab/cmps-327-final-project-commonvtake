using UnityEngine;

// Something to read: a tomb inscription, a warning carved in the wall...
public class Inscription : Interactable
{
    public DialogueLine[] lines;
    [Tooltip("Optional flag set after reading.")]
    public string setFlag;

    void Reset() { verb = "Read"; }

    public override void Interact(PlayerController player)
    {
        DialogueBox.Show(lines, () => { if (!string.IsNullOrEmpty(setFlag)) QuestLog.SetFlag(setFlag); });
    }
}

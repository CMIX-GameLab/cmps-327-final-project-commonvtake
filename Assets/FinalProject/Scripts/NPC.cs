using System.Collections.Generic;
using UnityEngine;

// What an NPC says at one point of the story. The first stage whose flags match is used.
[System.Serializable]
public class DialogueStage
{
    public string note;
    [Tooltip("Only use this stage if this flag is set (blank = always).")]
    public string requiresFlag;
    [Tooltip("Only use this stage if this flag is NOT set (blank = ignore).")]
    public string unlessFlag;
    public DialogueLine[] lines;
    [Tooltip("Flag set after the lines finish (e.g. quest_accepted).")]
    public string setFlag;
    [Tooltip("Item given after the lines (index in the Party Roster's items, -1 = none).")]
    public int rewardItem = -1;
    public int rewardAmount = 1;
    [Tooltip("Restore the party's HP and MP.")]
    public bool healParty;
}

// A person to talk to. Turns to face the player while talking.
public class NPC : Interactable
{
    public string npcName = "Caretaker";
    public SpriteAnimator animator;
    public PartyRoster roster;
    public Vector2 restFacing = Vector2.down;
    public List<DialogueStage> stages = new List<DialogueStage>();

    void Reset() { verb = "Talk"; }

    void Start()
    {
        Face(restFacing);
    }

    public override void Interact(PlayerController player)
    {
        DialogueStage stage = null;
        foreach (DialogueStage s in stages)
        {
            if (!string.IsNullOrEmpty(s.requiresFlag) && !GameSession.HasFlag(s.requiresFlag)) continue;
            if (!string.IsNullOrEmpty(s.unlessFlag) && GameSession.HasFlag(s.unlessFlag)) continue;
            stage = s;
            break;
        }
        if (stage == null) return;
        if (player != null) Face(player.transform.position - transform.position);
        DialogueBox.Show(stage.lines, () => Finish(stage));
    }

    void Finish(DialogueStage stage)
    {
        Face(restFacing);
        if (stage.rewardItem >= 0 && roster != null && stage.rewardItem < roster.items.Count)
        {
            roster.EnsureSession();
            GameSession.itemCounts[stage.rewardItem] += stage.rewardAmount;
            GameAudio.Play(a => a.itemUse);
        }
        if (stage.healParty && roster != null)
        {
            roster.EnsureSession();
            for (int i = 0; i < roster.heroes.Count; i++)
            {
                GameSession.heroHP[i] = roster.heroes[i].maxHP;
                GameSession.heroMP[i] = roster.heroes[i].maxMP;
            }
            GameAudio.Play(a => a.heal);
        }
        if (!string.IsNullOrEmpty(stage.setFlag)) QuestLog.SetFlag(stage.setFlag);
    }

    public void Face(Vector2 dir)
    {
        if (animator != null) animator.Play("Idle_" + Facing.Name(dir));
    }
}

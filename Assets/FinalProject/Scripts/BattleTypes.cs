using System.Collections.Generic;
using UnityEngine;

// Shared data types for the battle system. Edit skills/items in the Inspector
// on each BattleUnit (skills) and on the BattleManager (items).

public enum Team { Party, Enemy }

public enum SkillEffect { Damage, Heal, Revive, RestoreMP }

// Who an action is aimed at, relative to whoever uses it.
// "Opponent" = enemies for a hero, heroes for an enemy.
public enum TargetType { SingleOpponent, AllOpponents, SingleAlly, AllAllies, Self }

public enum ActionKind { Attack, Skill, Item, Defend }

[System.Serializable]
public class BattleSkill
{
    public string skillName = "Fire";
    [TextArea(1, 3)] public string description = "Deals fire damage to one enemy.";
    public int mpCost = 4;
    public SkillEffect effect = SkillEffect.Damage;
    public TargetType target = TargetType.SingleOpponent;

    [Tooltip("Strength. 100 = same as a basic attack. For Revive: % of max HP restored.")]
    public int power = 150;

    [Tooltip("Magical: uses the Magic stat and mostly ignores Defense.\nPhysical: uses Attack, can crit, and the user steps forward to strike.")]
    public bool magical = true;

    [Tooltip("Animator trigger played on the user (only if their Animator has a trigger with this name).")]
    public string animatorTrigger = "Cast";
}

[System.Serializable]
public class BattleItem
{
    public string itemName = "Potion";
    [TextArea(1, 3)] public string description = "Restores 60 HP to one ally.";
    public int count = 3;
    public SkillEffect effect = SkillEffect.Heal;
    public TargetType target = TargetType.SingleAlly;

    [Tooltip("Flat HP / MP / damage amount. For Revive: % of max HP restored.")]
    public int amount = 60;
}

// One chosen action for one turn (built by the menus or the enemy AI).
public class BattleAction
{
    public BattleUnit actor;
    public ActionKind kind;
    public BattleSkill skill;
    public BattleItem item;
    public List<BattleUnit> targets = new List<BattleUnit>();
}

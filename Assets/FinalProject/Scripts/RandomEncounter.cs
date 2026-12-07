using System.Collections.Generic;
using UnityEngine;

// Makes an encounter different every time: the child BattleUnits are a pool, and each battle uses
// the "always" units plus a random number of the others, placed on the battle slots in order.
// Put it on an encounter object (the parent of the enemy BattleUnits) in the Battle scene.
public class RandomEncounter : MonoBehaviour
{
    [Tooltip("Units that fight every time (e.g. the boss). They take the first slots.")]
    public List<BattleUnit> alwaysInclude = new List<BattleUnit>();
    [Tooltip("How many extra enemies are picked at random from the rest of the pool.")]
    public int minExtra = 1;
    public int maxExtra = 2;
    [Tooltip("Shuffle which slot each random enemy stands on. Each pool unit is used at most once per battle.")]
    public bool shufflePositions = true;
    [Tooltip("Battle positions (local to this object), filled in order.")]
    public List<Vector2> slots = new List<Vector2>();

    // Picks this battle's enemies from the pool, moves them onto the slots and hides the rest.
    public List<BattleUnit> Pick(List<BattleUnit> pool)
    {
        List<BattleUnit> chosen = new List<BattleUnit>();
        foreach (BattleUnit u in alwaysInclude)
            if (u != null && pool.Contains(u)) chosen.Add(u);

        List<BattleUnit> rest = new List<BattleUnit>();
        foreach (BattleUnit u in pool)
            if (u != null && !chosen.Contains(u)) rest.Add(u);

        int maxSlots = slots.Count > 0 ? slots.Count : pool.Count;
        int extra = Random.Range(Mathf.Max(0, minExtra), Mathf.Max(minExtra, maxExtra) + 1);
        extra = Mathf.Clamp(extra, 0, Mathf.Min(rest.Count, maxSlots - chosen.Count));
        for (int i = 0; i < extra; i++)
        {
            int k = Random.Range(0, rest.Count);
            chosen.Add(rest[k]);
            rest.RemoveAt(k);
        }
        if (chosen.Count == 0 && pool.Count > 0) chosen.Add(pool[0]);

        // Place them: "always" units keep the first slots; the random ones fill the rest (optionally shuffled).
        List<int> order = new List<int>();
        for (int i = 0; i < chosen.Count; i++) order.Add(i);
        int fixedCount = 0;
        foreach (BattleUnit u in chosen) if (alwaysInclude.Contains(u)) fixedCount++;
        if (shufflePositions)
            for (int i = order.Count - 1; i > fixedCount; i--)
            {
                int j = Random.Range(fixedCount, i + 1);
                (order[i], order[j]) = (order[j], order[i]);
            }

        for (int i = 0; i < chosen.Count && i < slots.Count; i++)
        {
            BattleUnit u = chosen[order[i]];
            u.transform.localPosition = new Vector3(slots[i].x, slots[i].y, u.transform.localPosition.z);
            SetSorting(u);
        }
        foreach (BattleUnit u in pool)
            if (u != null) u.gameObject.SetActive(chosen.Contains(u));
        return chosen;
    }

    static void SetSorting(BattleUnit u)
    {
        if (u.visual == null) return;
        SpriteRenderer sr = u.visual.GetComponent<SpriteRenderer>();
        if (sr != null) sr.sortingOrder = -Mathf.RoundToInt(u.transform.position.y * 10f);
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(1f, 0.5f, 0.2f, 0.9f);
        for (int i = 0; i < slots.Count; i++)
        {
            Vector3 p = transform.TransformPoint(slots[i]);
            Gizmos.DrawWireSphere(p + Vector3.up * 0.8f, 0.5f);
        }
    }
}

using UnityEngine;
using UnityEngine.UI;

// Small party status (HP / MP) in the corner of the field.
public class FieldPartyHUD : MonoBehaviour
{
    public PartyRoster roster;
    public Text[] nameTexts;
    public Text[] hpTexts;
    public RectTransform[] hpFills;
    public Color lowColor = new Color(1f, 0.45f, 0.35f);

    float timer;

    void Update()
    {
        timer -= Time.unscaledDeltaTime;
        if (timer > 0f || roster == null) return;
        timer = 0.2f;
        for (int i = 0; i < hpTexts.Length && i < roster.heroes.Count; i++)
        {
            HeroData h = roster.heroes[i];
            int hp = roster.CurrentHP(i);
            if (nameTexts != null && i < nameTexts.Length && nameTexts[i] != null) nameTexts[i].text = roster.NameOf(i);
            if (hpTexts[i] != null)
            {
                hpTexts[i].text = $"{hp}/{h.maxHP}";
                hpTexts[i].color = hp < h.maxHP / 4 ? lowColor : Color.white;
            }
            if (hpFills != null && i < hpFills.Length && hpFills[i] != null)
                hpFills[i].anchorMax = new Vector2(Mathf.Clamp01((float)hp / Mathf.Max(1, h.maxHP)), 1f);
        }
    }
}

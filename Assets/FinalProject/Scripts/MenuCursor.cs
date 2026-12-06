using UnityEngine;
using UnityEngine.EventSystems;

// Puts the pointing-hand cursor to the left of whichever MenuOption is selected,
// and keeps keyboard focus if the player clicks empty space. Put it on a Canvas.
public class MenuCursor : MonoBehaviour
{
    public RectTransform cursor;
    public float gap = 4f;

    GameObject last;

    void LateUpdate()
    {
        EventSystem es = EventSystem.current;
        if (cursor == null || es == null) return;

        GameObject sel = es.currentSelectedGameObject;
        if (sel == null && last != null && last.activeInHierarchy)
        {
            es.SetSelectedGameObject(last);
            sel = last;
        }

        bool show = sel != null && sel.activeInHierarchy && sel.GetComponent<MenuOption>() != null;
        cursor.gameObject.SetActive(show);
        if (!show) return;

        last = sel;
        cursor.SetAsLastSibling();
        RectTransform target = (RectTransform)sel.transform;
        Vector3[] corners = new Vector3[4];
        target.GetWorldCorners(corners); // 0 = bottom-left, 1 = top-left
        Vector3 leftMid = (corners[0] + corners[1]) * 0.5f;
        float w = cursor.rect.width * cursor.lossyScale.x;
        cursor.position = leftMid - new Vector3(w * 0.5f + gap * cursor.lossyScale.x, 0f, 0f);
    }

    public void Forget() => last = null;
}

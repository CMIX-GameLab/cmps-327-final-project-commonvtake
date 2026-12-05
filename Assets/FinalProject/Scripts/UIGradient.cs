using UnityEngine;
using UnityEngine.UI;

// Vertical color gradient for any UI Image/Text (no texture needed).
// Used for the FF-style blue window backgrounds. Change the colors in the Inspector.
[RequireComponent(typeof(Graphic))]
public class UIGradient : BaseMeshEffect
{
    public Color topColor = new Color(0.25f, 0.33f, 0.8f, 1f);
    public Color bottomColor = new Color(0.06f, 0.06f, 0.3f, 1f);

    public override void ModifyMesh(VertexHelper vh)
    {
        if (!IsActive() || vh.currentVertCount == 0) return;

        UIVertex v = new UIVertex();
        float minY = float.MaxValue, maxY = float.MinValue;
        for (int i = 0; i < vh.currentVertCount; i++)
        {
            vh.PopulateUIVertex(ref v, i);
            if (v.position.y < minY) minY = v.position.y;
            if (v.position.y > maxY) maxY = v.position.y;
        }

        float height = maxY - minY;
        for (int i = 0; i < vh.currentVertCount; i++)
        {
            vh.PopulateUIVertex(ref v, i);
            float t = height > 0f ? (v.position.y - minY) / height : 0f;
            Color c = Color.Lerp(bottomColor, topColor, t) * (Color)v.color;
            v.color = c;
            vh.SetUIVertex(v, i);
        }
    }
}

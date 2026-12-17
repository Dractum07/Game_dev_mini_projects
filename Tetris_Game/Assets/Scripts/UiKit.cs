using TMPro;
using UnityEngine;

/// <summary>
/// Tiny helpers to build world-space UI from code: flat rectangles, circles and text.
/// No prefabs, no Canvas: everything is a SpriteRenderer or a 3D TextMeshPro.
/// </summary>
public static class UiKit
{
    static Sprite solid, circle;

    /// <summary>1x1 world-unit white square. Scale it to any size and tint it with SpriteRenderer.color.</summary>
    public static Sprite Solid
    {
        get
        {
            if (solid != null) return solid;
            var tex = new Texture2D(4, 4, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Point;
            for (int y = 0; y < 4; y++)
                for (int x = 0; x < 4; x++)
                    tex.SetPixel(x, y, Color.white);
            tex.Apply();
            solid = Sprite.Create(tex, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 4);
            return solid;
        }
    }

    /// <summary>Soft-edged white circle, 1 world unit wide.</summary>
    public static Sprite Circle
    {
        get
        {
            if (circle != null) return circle;
            const int n = 64;
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            float r = n / 2f;
            for (int y = 0; y < n; y++)
            {
                for (int x = 0; x < n; x++)
                {
                    float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(r, r));
                    float a = Mathf.Clamp01((r - d) / 2f);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            }
            tex.Apply();
            circle = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), n);
            return circle;
        }
    }

    public static SpriteRenderer Rect(Transform parent, string name, Vector2 center, Vector2 size, Color color, int order)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = new Vector3(center.x, center.y, 0f);
        go.transform.localScale = new Vector3(size.x, size.y, 1f);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = Solid;
        sr.color = color;
        sr.sortingOrder = order;
        return sr;
    }

    public static SpriteRenderer Dot(Transform parent, string name, Vector2 center, float diameter, Color color, int order)
    {
        var sr = Rect(parent, name, center, new Vector2(diameter, diameter), color, order);
        sr.sprite = Circle;
        return sr;
    }

    /// <summary>
    /// World-space text. fontSize 10 is roughly one world unit tall.
    /// Left / Right alignment makes `pos` the left / right edge of the text; Center centres it.
    /// </summary>
    public static TextMeshPro Label(Transform parent, string name, Vector2 pos, string text, float fontSize,
                                    Color color, TextAlignmentOptions align, int order)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = new Vector3(pos.x, pos.y, 0f);

        var t = go.AddComponent<TextMeshPro>();
        t.text = text;
        t.fontSize = fontSize;
        t.color = color;
        t.alignment = align;
        t.fontStyle = FontStyles.Bold;
        t.sortingOrder = order;
        t.rectTransform.sizeDelta = new Vector2(30f, 4f);
        float px = align == TextAlignmentOptions.Left ? 0f : align == TextAlignmentOptions.Right ? 1f : 0.5f;
        t.rectTransform.pivot = new Vector2(px, 0.5f);
        return t;
    }
}

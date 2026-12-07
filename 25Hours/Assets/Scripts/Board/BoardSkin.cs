using UnityEngine;

/// <summary>
/// 棋盘的美术件：全部运行时生成，不依赖任何贴图资源。
/// 风格对齐《棋盘1-10-Demo》：圆角深色格、亮蓝描边预览、发光圆盘小人。
/// </summary>
public static class BoardSkin
{
    static Sprite rounded, ring, halo, dot;

    public static Color PanelBg = new Color(0.09f, 0.085f, 0.115f, 1f);
    public static Color PanelLine = new Color(0.18f, 0.17f, 0.22f, 1f);
    public static Color CellDark = new Color(0.115f, 0.11f, 0.15f, 1f);
    public static Color CellBlocked = new Color(0.075f, 0.07f, 0.095f, 1f);
    public static Color CellLit = new Color(1f, 0.84f, 0.42f, 1f);
    public static Color PreviewRing = new Color(0.72f, 0.83f, 1f, 1f);
    public static Color PreviewFill = new Color(0.36f, 0.47f, 0.72f, 1f);
    public static Color Accent = new Color(1f, 0.78f, 0.45f, 1f);
    public static Color Ink = new Color(0.90f, 0.88f, 0.84f, 1f);
    public static Color InkDim = new Color(0.60f, 0.59f, 0.64f, 1f);

    /// <summary>圆角方块（九宫格，任意尺寸都不糊）。</summary>
    public static Sprite Rounded()
    {
        if (rounded != null) return rounded;
        const int size = 64, radius = 14;
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Bilinear;
        var px = new Color32[size * size];
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float a = RoundedAlpha(x, y, size, radius);
                px[y * size + x] = new Color32(255, 255, 255, (byte)(a * 255f));
            }
        }
        tex.SetPixels32(px); tex.Apply();
        rounded = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f),
            100f, 0, SpriteMeshType.FullRect, new Vector4(radius, radius, radius, radius));
        return rounded;
    }

    /// <summary>圆角描边（中空），用来做预点亮的亮框。</summary>
    public static Sprite Ring()
    {
        if (ring != null) return ring;
        const int size = 64, radius = 14, thick = 4;
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Bilinear;
        var px = new Color32[size * size];
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float outer = RoundedAlpha(x, y, size, radius);
                float inner = RoundedAlpha(x, y, size, radius, thick);
                float a = Mathf.Clamp01(outer - inner);
                px[y * size + x] = new Color32(255, 255, 255, (byte)(a * 255f));
            }
        }
        tex.SetPixels32(px); tex.Apply();
        ring = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f),
            100f, 0, SpriteMeshType.FullRect, new Vector4(radius, radius, radius, radius));
        return ring;
    }

    /// <summary>径向发光圆（小人的光晕）。</summary>
    public static Sprite Halo()
    {
        if (halo != null) return halo;
        const int size = 128;
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Bilinear;
        var px = new Color32[size * size];
        float c = (size - 1) * 0.5f;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float d = Mathf.Sqrt((x - c) * (x - c) + (y - c) * (y - c)) / c;
                float a = Mathf.Clamp01(1f - d);
                a = a * a * a;
                px[y * size + x] = new Color32(255, 255, 255, (byte)(a * 255f));
            }
        }
        tex.SetPixels32(px); tex.Apply();
        halo = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
        return halo;
    }

    /// <summary>实心圆（小人的本体盘）。</summary>
    public static Sprite Dot()
    {
        if (dot != null) return dot;
        const int size = 64;
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Bilinear;
        var px = new Color32[size * size];
        float c = (size - 1) * 0.5f;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float d = Mathf.Sqrt((x - c) * (x - c) + (y - c) * (y - c)) / c;
                float a = Mathf.Clamp01((1f - d) * size * 0.5f);
                px[y * size + x] = new Color32(255, 255, 255, (byte)(a * 255f));
            }
        }
        tex.SetPixels32(px); tex.Apply();
        dot = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
        return dot;
    }

    public static Sprite Framed(string name) { return null; }

    static float RoundedAlpha(int x, int y, int size, int radius, int inset = 0)
    {
        float min = inset, max = size - 1 - inset;
        float cx = Mathf.Clamp(x, min + radius, max - radius);
        float cy = Mathf.Clamp(y, min + radius, max - radius);
        if (x < min || x > max || y < min || y > max) return 0f;
        float d = Vector2.Distance(new Vector2(x, y), new Vector2(cx, cy));
        return Mathf.Clamp01((radius + 0.5f) - d);
    }
}

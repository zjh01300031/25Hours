using UnityEngine;
using UnityEngine.UI;

/// <summary>事件场景没有 ShelterHUD 时的替代提示条：屏幕下方「空格 对话 白发少女」。</summary>
public static class PromptBar
{
    static Canvas canvas;
    static Text label;
    static string last;

    public static void Show(string text)
    {
        if (string.IsNullOrEmpty(text)) { Hide(); return; }
        if (last == text && canvas != null && canvas.gameObject.activeSelf) return;
        last = text;

        if (canvas == null)
        {
            canvas = RuntimeUI.CreateCanvas("提示条", 95);
            var bg = RuntimeUI.Panel(canvas.transform, "底", new Vector2(520f, 56f), new Vector2(0f, -300f),
                new Color(0f, 0f, 0f, 0.62f));
            label = RuntimeUI.Label(bg, "字", "", 26, TextAnchor.MiddleCenter,
                new Color(0.95f, 0.95f, 0.9f), Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"),
                new Vector2(500f, 46f), Vector2.zero);
        }

        label.text = text;
        canvas.gameObject.SetActive(true);
    }

    public static void Hide()
    {
        last = null;
        if (canvas != null) canvas.gameObject.SetActive(false);
    }
}

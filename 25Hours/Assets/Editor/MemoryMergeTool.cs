
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

/// <summary>把回忆片场并进主菜单场景：点「开始回忆」就地播文字，不再切场景。</summary>
public static class MemoryMergeTool
{
    const string ScenePath = "Assets/Scenes/MainMenu.unity";

    [MenuItem("工具/25小时/把回忆并进主菜单", false, 22)]
    public static void Build()
    {
        var scene = EditorSceneManager.OpenScene(ScenePath);

        if (Object.FindObjectOfType<UnityEngine.EventSystems.EventSystem>() == null)
            new GameObject("EventSystem",
                typeof(UnityEngine.EventSystems.EventSystem),
                typeof(UnityEngine.EventSystems.StandaloneInputModule));

        var canvas = Object.FindObjectOfType<Canvas>();
        if (canvas == null) { Debug.LogError("[合并] 主菜单里找不到 Canvas"); return; }

        var font = AssetDatabase.LoadAssetAtPath<Font>("Assets/Fonts/SimHei.ttf");
        if (font == null) font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

        // 背景（铺满，默认隐藏）
        var bg = FindOrCreateRect("回忆_背景", canvas.transform);
        Stretch(bg);
        var bgImg = bg.GetComponent<Image>();
        if (bgImg == null) bgImg = bg.gameObject.AddComponent<Image>();
        bgImg.color = new Color(0.05f, 0.06f, 0.08f, 1f);
        bgImg.raycastTarget = false;
        bgImg.enabled = false;

        var title = FindOrCreateText("回忆_标题", canvas.transform, font, 64, TextAnchor.MiddleCenter);
        Place(title.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -90f), new Vector2(1500f, 120f));
        title.color = new Color(0.96f, 0.92f, 0.78f);

        var body = FindOrCreateText("回忆_正文", canvas.transform, font, 40, TextAnchor.UpperLeft);
        Place(body.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1320f, 480f));
        body.color = new Color(0.92f, 0.93f, 0.96f);

        var page = FindOrCreateText("回忆_页码", canvas.transform, font, 26, TextAnchor.MiddleCenter);
        Place(page.rectTransform, new Vector2(1f, 0f), new Vector2(-70f, 70f), new Vector2(260f, 60f));
        page.color = new Color(0.65f, 0.67f, 0.72f);

        var hint = FindOrCreateText("回忆_提示", canvas.transform, font, 30, TextAnchor.MiddleCenter);
        Place(hint.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 66f), new Vector2(1200f, 60f));
        hint.color = new Color(0.72f, 0.74f, 0.80f);

        // 回忆逻辑
        var go = GameObject.Find("回忆");
        if (go == null) go = new GameObject("回忆");
        var mi = go.GetComponent<MemoryIntro>();
        if (mi == null) mi = go.AddComponent<MemoryIntro>();
        mi.background = bgImg;
        mi.titleText = title;
        mi.bodyText = body;
        mi.pageText = page;
        mi.hintText = hint;
        var menuPanel = GameObject.Find("主菜单");
        if (menuPanel == null)
        {
            var btn = GameObject.Find("按钮_开始游戏");
            if (btn != null) menuPanel = btn.transform.parent.gameObject;
        }
        mi.menuRoot = menuPanel;

        var titleRoot = GameObject.Find("标题");
        mi.hideWhileReading = titleRoot != null ? new[] { titleRoot } : new GameObject[0];
        mi.nextScene = "Shelter_L0";
        mi.quitScene = "MainMenu";
        if (mi.pages == null || mi.pages.Length == 0)
        {
            mi.pages = new[]
            {
                new MemoryIntro.Page { backgroundColor = new Color(0.06f, 0.07f, 0.10f), title = "已经很久了", text = "（这里换背景图 1）\n\n（第一页文字，空格翻页）" },
                new MemoryIntro.Page { backgroundColor = new Color(0.10f, 0.09f, 0.12f), title = "那天的第 25 小时", text = "（这里换背景图 2）\n\n（第二页文字）" },
                new MemoryIntro.Page { backgroundColor = new Color(0.05f, 0.08f, 0.09f), title = "醒来", text = "（这里换背景图 3）\n\n（最后一页，按空格进第 0 层）" }
            };
        }

        // 开始按钮文案：开始游戏 → 开始回忆
        int renamed = 0;
        foreach (var t in Object.FindObjectsOfType<Text>(true))
        {
            if (t.text != null && t.text.Contains("开始游戏"))
            {
                t.text = "开始回忆";
                renamed++;
            }
        }

        // 背景放到最底层，别挡住按钮
        bg.SetAsFirstSibling();

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("[合并] 回忆已并进 MainMenu；改名按钮 " + renamed + " 个；Pages " + mi.pages.Length + " 页");
    }

    /// <summary>一次性做完：并进主菜单 + 删掉独立的回忆场景 + 从 Build Settings 摘掉。</summary>
    [MenuItem("工具/25小时/合并回忆并删除独立场景（一次做完）", false, 23)]
    public static void ApplyAll()
    {
        Build();

        const string memPath = "Assets/Scenes/Memory_Intro.unity";
        if (AssetDatabase.LoadAssetAtPath<UnityEngine.Object>(memPath) != null)
        {
            AssetDatabase.DeleteAsset(memPath);
            Debug.Log("[合并] 已删除独立场景 " + memPath);
        }

        var list = new System.Collections.Generic.List<EditorBuildSettingsScene>();
        int removed = 0;
        foreach (var s in EditorBuildSettings.scenes)
        {
            if (s.path != null && s.path.Contains("Memory_Intro")) { removed++; continue; }
            list.Add(s);
        }
        EditorBuildSettings.scenes = list.ToArray();
        Debug.Log("[合并] Build Settings 去掉 " + removed + " 条 Memory_Intro，剩 " + list.Count + " 个场景");
        AssetDatabase.SaveAssets();
    }

    static RectTransform FindOrCreateRect(string name, Transform parent)
    {
        var t = parent.Find(name);
        if (t != null) return (RectTransform)t;
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        return (RectTransform)go.transform;
    }

    static Text FindOrCreateText(string name, Transform parent, Font font, int size, TextAnchor anchor)
    {
        var rt = FindOrCreateRect(name, parent);
        var t = rt.GetComponent<Text>();
        if (t == null)
        {
            t = rt.gameObject.AddComponent<Text>();
            t.font = font;
            t.fontSize = size;
            t.alignment = anchor;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.raycastTarget = false;
        }
        return t;
    }

    static void Stretch(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
    }

    static void Place(RectTransform rt, Vector2 anchor, Vector2 pos, Vector2 size)
    {
        rt.anchorMin = anchor;
        rt.anchorMax = anchor;
        rt.pivot = anchor;
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
    }
}

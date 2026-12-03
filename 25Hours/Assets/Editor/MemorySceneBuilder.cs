
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

/// <summary>生成「回忆」片场：菜单三选一 + 逐页空格。</summary>
public static class MemorySceneBuilder
{
    const string ScenePath = "Assets/Scenes/Memory_Intro.unity";
    const string FontPath = "Assets/Fonts/SimHei.ttf";

    [MenuItem("工具/25小时/生成回忆场景（Memory_Intro）", false, 21)]
    public static void Build()
    {
        var font = AssetDatabase.LoadAssetAtPath<Font>(FontPath);
        if (font == null) font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        // 相机
        var camGo = new GameObject("Main Camera", typeof(Camera));
        camGo.tag = "MainCamera";
        var cam = camGo.GetComponent<Camera>();
        cam.orthographic = true;
        cam.orthographicSize = 5f;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.04f, 0.045f, 0.06f);

        // 事件系统（没有它按钮点不动）
        new GameObject("EventSystem",
            typeof(UnityEngine.EventSystems.EventSystem),
            typeof(UnityEngine.EventSystems.StandaloneInputModule));

        // 画布
        var canvasGo = new GameObject("UI", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        var canvas = canvasGo.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = canvasGo.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        // 背景
        var bg = NewRect("背景", canvasGo.transform);
        Stretch(bg);
        var bgImg = bg.gameObject.AddComponent<Image>();
        bgImg.color = new Color(0.05f, 0.06f, 0.08f, 1f);
        bgImg.enabled = false;

        // 标题 / 正文 / 页码 / 提示
        var title = NewText("标题", canvasGo.transform, font, 64, TextAnchor.MiddleCenter);
        title.rectTransform.anchorMin = new Vector2(0.5f, 1f);
        title.rectTransform.anchorMax = new Vector2(0.5f, 1f);
        title.rectTransform.pivot = new Vector2(0.5f, 1f);
        title.rectTransform.anchoredPosition = new Vector2(0f, -90f);
        title.rectTransform.sizeDelta = new Vector2(1500f, 120f);
        title.color = new Color(0.96f, 0.92f, 0.78f);

        var body = NewText("正文", canvasGo.transform, font, 40, TextAnchor.UpperLeft);
        body.rectTransform.anchorMin = new Vector2(0.5f, 0.5f);
        body.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
        body.rectTransform.pivot = new Vector2(0.5f, 0.5f);
        body.rectTransform.anchoredPosition = new Vector2(0f, 0f);
        body.rectTransform.sizeDelta = new Vector2(1320f, 480f);
        body.color = new Color(0.92f, 0.93f, 0.96f);
        body.lineSpacing = 1.3f;

        var page = NewText("页码", canvasGo.transform, font, 26, TextAnchor.MiddleCenter);
        page.rectTransform.anchorMin = new Vector2(1f, 0f);
        page.rectTransform.anchorMax = new Vector2(1f, 0f);
        page.rectTransform.pivot = new Vector2(1f, 0f);
        page.rectTransform.anchoredPosition = new Vector2(-70f, 70f);
        page.rectTransform.sizeDelta = new Vector2(260f, 60f);
        page.color = new Color(0.65f, 0.67f, 0.72f);

        var hint = NewText("提示", canvasGo.transform, font, 30, TextAnchor.MiddleCenter);
        hint.rectTransform.anchorMin = new Vector2(0.5f, 0f);
        hint.rectTransform.anchorMax = new Vector2(0.5f, 0f);
        hint.rectTransform.pivot = new Vector2(0.5f, 0f);
        hint.rectTransform.anchoredPosition = new Vector2(0f, 66f);
        hint.rectTransform.sizeDelta = new Vector2(1200f, 60f);
        hint.color = new Color(0.72f, 0.74f, 0.80f);

        // 菜单
        var menu = NewRect("菜单", canvasGo.transform);
        menu.anchorMin = new Vector2(0.5f, 0.5f);
        menu.anchorMax = new Vector2(0.5f, 0.5f);
        menu.pivot = new Vector2(0.5f, 0.5f);
        menu.anchoredPosition = new Vector2(0f, -120f);
        menu.sizeDelta = new Vector2(560f, 460f);

        var menuBg = menu.gameObject.AddComponent<Image>();
        menuBg.sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
        menuBg.type = Image.Type.Sliced;
        menuBg.color = new Color(0.09f, 0.10f, 0.13f, 0.92f);

        var btnStart = NewButton(menu, "开始回忆", font, new Vector2(0f, 120f), new Vector2(440f, 96f));
        var btnContinue = NewButton(menu, "继续回忆", font, new Vector2(0f, 0f), new Vector2(440f, 96f));
        var btnQuit = NewButton(menu, "退出故事", font, new Vector2(0f, -120f), new Vector2(440f, 96f));

        // 逻辑组件
        var logic = new GameObject("回忆");
        var mi = logic.AddComponent<MemoryIntro>();
        mi.background = bgImg;
        mi.titleText = title;
        mi.bodyText = body;
        mi.pageText = page;
        mi.hintText = hint;
        mi.menuRoot = menu.gameObject;
        mi.buttonStart = btnStart;
        mi.buttonContinue = btnContinue;
        mi.buttonQuit = btnQuit;
        mi.nextScene = "Shelter_L0";
        mi.quitScene = "MainMenu";
        mi.pages = new[]
        {
            new MemoryIntro.Page { backgroundColor = new Color(0.06f, 0.07f, 0.10f), title = "已经很久了", text = "（这里换背景图 1）\n\n（这里写第一页的文字，按空格翻页）" },
            new MemoryIntro.Page { backgroundColor = new Color(0.10f, 0.09f, 0.12f), title = "那天的第 25 小时", text = "（这里换背景图 2）\n\n（第二页文字）" },
            new MemoryIntro.Page { backgroundColor = new Color(0.05f, 0.08f, 0.09f), title = "醒来", text = "（这里换背景图 3）\n\n（最后一页文字，按空格后进入第 0 层）" }
        };

        Directory.CreateDirectory("Assets/Scenes");
        EditorSceneManager.SaveScene(scene, ScenePath);

        // Build Settings：MainMenu → Memory_Intro → ...
        var order = new[] { "MainMenu", "Memory_Intro", "Shelter_L0", "Shelter_2F", "Event_01", "Event_02" }
            .Concat(Enumerable.Range(1, 10).Select(i => "Board_" + i.ToString("00")))
            .Concat(new[] { "Board_Tutorial_01", "Board_Tutorial_02" });
        var list = order
            .Select(n => "Assets/Scenes/" + n + ".unity")
            .Where(p => File.Exists(p))
            .Select(p => new EditorBuildSettingsScene(p, true))
            .ToArray();
        EditorBuildSettings.scenes = list;

        Debug.Log("[回忆] 场景已生成：" + ScenePath + "，Build Settings " + list.Length + " 个");
    }

    // ---- 小工具 ----
    static RectTransform NewRect(string name, Transform parent)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        return go.GetComponent<RectTransform>();
    }

    static void Stretch(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
    }

    static Text NewText(string name, Transform parent, Font font, int size, TextAnchor anchor)
    {
        var rt = NewRect(name, parent);
        var t = rt.gameObject.AddComponent<Text>();
        t.font = font;
        t.fontSize = size;
        t.alignment = anchor;
        t.horizontalOverflow = HorizontalWrapMode.Wrap;
        t.verticalOverflow = VerticalWrapMode.Overflow;
        t.raycastTarget = false;
        return t;
    }

    static Button NewButton(RectTransform parent, string label, Font font, Vector2 pos, Vector2 size)
    {
        var rt = NewRect("按钮_" + label, parent);
        rt.anchorMin = new Vector2(0.5f, 0.5f);
        rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;

        var img = rt.gameObject.AddComponent<Image>();
        img.sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
        img.type = Image.Type.Sliced;
        img.color = new Color(0.16f, 0.18f, 0.24f, 0.95f);

        var btn = rt.gameObject.AddComponent<Button>();
        btn.targetGraphic = img;

        var text = NewText("文字", rt, font, 40, TextAnchor.MiddleCenter);
        Stretch(text.rectTransform);
        text.text = label;
        text.color = new Color(0.95f, 0.93f, 0.86f);

        return btn;
    }
}

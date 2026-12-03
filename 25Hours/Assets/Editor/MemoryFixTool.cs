
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

public static class MemoryFixTool
{
    [MenuItem("工具/25小时/修一下回忆的引用（页码/标题）", false, 24)]
    public static void Run()
    {
        var scene = EditorSceneManager.OpenScene("Assets/Scenes/MainMenu.unity");
        var mi = Object.FindObjectOfType<MemoryIntro>();
        if (mi == null) { Debug.LogError("[回忆] 场景里找不到 Memory Intro"); return; }

        Transform canvas = null;
        var c = Object.FindObjectOfType<Canvas>();
        if (c != null) canvas = c.transform;

        // 标题：优先 回忆_标题
        Text title = null;
        if (canvas != null)
        {
            var t = canvas.Find("回忆_标题");
            if (t != null) title = t.GetComponent<Text>();
        }
        if (title == null) title = mi.titleText;
        mi.titleText = title;

        // 页码：优先 回忆_页码，没有就新建
        Text page = null;
        if (canvas != null)
        {
            var t = canvas.Find("回忆_页码");
            if (t != null) page = t.GetComponent<Text>();
            if (page == null)
            {
                page = NewText(canvas, "回忆_页码", new Vector2(1f, 0f), new Vector2(1f, 0f),
                    new Vector2(-70f, 70f), new Vector2(200f, 40f), 26, TextAnchor.MiddleRight);
                page.text = "1 / 1";
            }
        }
        mi.pageText = page;

        mi.hintText = canvas != null && canvas.Find("回忆_提示") != null
            ? canvas.Find("回忆_提示").GetComponent<Text>() : mi.hintText;

        EditorUtility.SetDirty(mi);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("[回忆] 引用已修：标题=" + (title != null ? title.name : "空") + "，页码=" + (page != null ? page.name : "空"));
    }

    static Text NewText(Transform parent, string name, Vector2 anchorMin, Vector2 anchorMax,
        Vector2 pos, Vector2 size, int fontSize, TextAnchor align)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Text));
        go.transform.SetParent(parent, false);
        var rt = go.GetComponent<RectTransform>();
        rt.anchorMin = anchorMin; rt.anchorMax = anchorMax; rt.pivot = anchorMin;
        rt.anchoredPosition = pos; rt.sizeDelta = size;
        var t = go.GetComponent<Text>();
        var f = AssetDatabase.LoadAssetAtPath<Font>("Assets/Fonts/SimHei.ttf");
        if (f != null) t.font = f;
        t.fontSize = fontSize; t.alignment = align;
        t.color = new Color(0.86f, 0.84f, 0.78f, 1f);
        t.raycastTarget = false;
        t.horizontalOverflow = HorizontalWrapMode.Overflow;
        return t;
    }

    [MenuItem("工具/25小时/把主菜单对象全部激活（标题/主菜单）", false, 25)]
    public static void ActivateMenu()
    {
        var scene = EditorSceneManager.OpenScene("Assets/Scenes/MainMenu.unity");
        int on = 0;
        foreach (var name in new[] { "主菜单视图", "标题", "主菜单" })
        {
            var go = GameObject.Find(name);
            if (go != null && !go.activeSelf) { go.SetActive(true); on++; }
        }
        // 设置/关于面板保持关闭
        foreach (var name in new[] { "设置面板", "关于面板" })
        {
            var go = GameObject.Find(name);
            if (go != null && go.activeSelf) go.SetActive(false);
        }
        var mi = Object.FindObjectOfType<MemoryIntro>();
        if (mi != null)
        {
            var bg = GameObject.Find("回忆_背景");
            if (bg != null) bg.SetActive(false);
        }
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("[回忆] 已激活 " + on + " 个主菜单对象；设置/关于面板保持关闭");
    }
}

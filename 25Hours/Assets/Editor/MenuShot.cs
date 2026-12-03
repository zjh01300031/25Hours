
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

public static class MenuShot
{
    [MenuItem("工具/25小时/截图：主菜单 + 回忆第一页", false, 31)]
    public static void Run()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/MainMenu.unity");
        var cam = Object.FindObjectOfType<Camera>();
        if (cam == null) { Debug.LogError("[截图] MainMenu 没有相机"); return; }

        Directory.CreateDirectory("D:/Unity2D/Build/25Hours/preview");

        // UI 是 Overlay，相机渲染不到 → 临时切成相机模式来拍
        var canvas = Object.FindObjectOfType<Canvas>();
        if (canvas == null) { Debug.LogError("[截图] 没有 Canvas"); return; }
        canvas.renderMode = RenderMode.ScreenSpaceCamera;
        canvas.worldCamera = cam;
        canvas.planeDistance = 1f;

        Capture(cam, "D:/Unity2D/Build/25Hours/preview/menu-main.png");

        var mi = Object.FindObjectOfType<MemoryIntro>();
        if (mi != null)
        {
            mi.PlayFromMenu();
            if (mi.background != null) mi.background.enabled = true;
            if (mi.pages != null && mi.pages.Length > 0)
            {
                if (mi.titleText != null) mi.titleText.text = mi.pages[0].title;
                if (mi.bodyText != null) mi.bodyText.text = mi.pages[0].text;
                if (mi.pageText != null) mi.pageText.text = "1 / " + mi.pages.Length;
                if (mi.hintText != null) mi.hintText.text = "空格 继续";
            }
            Capture(cam, "D:/Unity2D/Build/25Hours/preview/menu-memory.png");
        }

        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());
        Debug.Log("[截图] 完成");
    }

    static void Capture(Camera cam, string path)
    {
        Canvas.ForceUpdateCanvases();
        var rt = new RenderTexture(1600, 900, 24);
        cam.targetTexture = rt;
        cam.Render();
        RenderTexture.active = rt;
        var tex = new Texture2D(1600, 900, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, 1600, 900), 0, 0);
        tex.Apply();
        RenderTexture.active = null;
        cam.targetTexture = null;
        File.WriteAllBytes(path, tex.EncodeToPNG());
    }
}

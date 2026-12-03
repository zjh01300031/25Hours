using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 让 Scene 视图和「进入游戏后的画面」尽量一致的工具。
///
/// 起因：有些东西是运行时才生成的，编辑器里看不见（看不清就没法摆）。
/// 这里把能落到场景里的都落下来：
///   1) Screen Space - Overlay 的 Canvas 在 Scene 视图里本来就不画 → 改成 Screen Space - Camera（Play 里看起来一样）
///   2) 二层入口的金色门片原来是运行时 new Texture2D 生成的 → 生成一张真图片资源，并写进场景
/// </summary>
public static class WysiwygTool
{
    const string PortalSpritePath = "Assets/Art/UI/portal_slice.png";

    [MenuItem("工具/25小时/让 Scene 视图像游戏：UI 画布改 Screen Space - Camera")]
    public static void MakeCanvasesSceneVisible()
    {
        var cam = Camera.main;
        if (cam == null)
        {
            Debug.LogError("[WYSIWYG] 场景里找不到 Main Camera");
            return;
        }

        var canvases = Object.FindObjectsOfType<Canvas>(true);
        int changed = 0;
        foreach (var c in canvases)
        {
            if (c.renderMode == RenderMode.WorldSpace) continue;
            Undo.RecordObject(c, "Canvas → Screen Space - Camera");
            c.renderMode = RenderMode.ScreenSpaceCamera;
            c.worldCamera = cam;
            c.planeDistance = 1f;
            EditorUtility.SetDirty(c);
            changed++;
        }

        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        Debug.Log("[WYSIWYG] 已把 " + changed + " 个 Canvas 改成 Screen Space - Camera（Scene 视图现在能看到 UI）");
    }

    [MenuItem("工具/25小时/让 Scene 视图像游戏：把二层入口的门片写进场景")]
    public static void BakePortals()
    {
        var sprite = EnsurePortalSprite();
        if (sprite == null) return;

        var portals = Object.FindObjectsOfType<RoomPortal>(true);
        if (portals.Length == 0)
        {
            Debug.LogWarning("[WYSIWYG] 这个场景里没有 RoomPortal");
            return;
        }

        foreach (var p in portals)
        {
            Undo.RecordObject(p.gameObject, "Bake portal sprite");
            var sr = p.GetComponent<SpriteRenderer>();
            if (sr == null) sr = p.gameObject.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.drawMode = SpriteDrawMode.Sliced;
            sr.size = p.size;
            sr.color = p.color;
            sr.sortingOrder = 20;
            EditorUtility.SetDirty(sr);
            Debug.Log("[WYSIWYG] " + p.name + " 门片已写入场景：size=" + p.size);
        }

        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
    }

    [MenuItem("工具/25小时/一次做完：Scene 视图和游戏一致（UI + 门片 + 玩家外观）")]
    public static void DoAll()
    {
        MakeCanvasesSceneVisible();
        BakePortals();

        var anims = Object.FindObjectsOfType<PlayerAnim>(true);
        foreach (var a in anims)
        {
            var m = a.GetType().GetMethod("ApplyEditModeLook",
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            if (m != null) m.Invoke(a, null);
            EditorUtility.SetDirty(a);
        }

        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        Debug.Log("[WYSIWYG] 完成：UI 画布 / 门片 / 玩家外观都按游戏里的样子落到场景里了（Ctrl+S 保存）");
    }

    static Sprite EnsurePortalSprite()
    {
        var existing = AssetDatabase.LoadAssetAtPath<Sprite>(PortalSpritePath);
        if (existing != null) return existing;

        Directory.CreateDirectory(Path.GetDirectoryName(PortalSpritePath));
        var tex = new Texture2D(8, 8, TextureFormat.RGBA32, false);
        var px = new Color32[64];
        for (int i = 0; i < px.Length; i++) px[i] = new Color32(255, 255, 255, 255);
        tex.SetPixels32(px);
        tex.Apply();
        File.WriteAllBytes(PortalSpritePath, tex.EncodeToPNG());
        AssetDatabase.ImportAsset(PortalSpritePath, ImportAssetOptions.ForceUpdate);

        var imp = AssetImporter.GetAtPath(PortalSpritePath) as TextureImporter;
        if (imp != null)
        {
            imp.textureType = TextureImporterType.Sprite;
            imp.spriteBorder = new Vector4(2, 2, 2, 2);   // 九宫格边框，Sliced 才会按 size 拉
            imp.spritePixelsPerUnit = 8f;
            imp.SaveAndReimport();
        }

        return AssetDatabase.LoadAssetAtPath<Sprite>(PortalSpritePath);
    }
}

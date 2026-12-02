
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class ShelterArtPlacement
{
    const string ScenePath = "Assets/Scenes/Shelter_L0.unity";
    const string Dir = "Assets/Art/Shelter/";

    static Sprite Load(string file)
    {
        var path = Dir + file;
        var s = AssetDatabase.LoadAssetAtPath<Sprite>(path);
        if (s == null)
        {
            var all = AssetDatabase.LoadAllAssetsAtPath(path);
            foreach (var o in all) { var sp = o as Sprite; if (sp != null) { s = sp; break; } }
        }
        return s;
    }

    static SpriteRenderer Place(Transform parent, string name, Sprite sprite, Vector2 pos, Vector2 size, int order, bool keepAspect = false)
    {
        var old = GameObject.Find(name);
        if (old != null) Object.DestroyImmediate(old);

        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.sortingOrder = order;
        if (sprite != null)
        {
            float sx = size.x / sprite.bounds.size.x;
            float sy = size.y / sprite.bounds.size.y;
            if (keepAspect) { float s = Mathf.Min(sx, sy); sx = sy = s; }
            go.transform.localScale = new Vector3(sx, sy, 1f);
        }
        go.transform.position = new Vector3(pos.x, pos.y, 0f);
        return sr;
    }

    [MenuItem("工具/25小时/给第 0 层铺美术（背景 + 吊灯 + 拱门）", false, 31)]
    public static void Apply()
    {
        var scene = EditorSceneManager.OpenScene(ScenePath);

        var art = GameObject.Find("美术");
        if (art == null) art = new GameObject("美术");
        var t = art.transform;

        // 1) 整层背景：W003 两层全景铺满（22 x 10）
        Place(t, "美术_背景", Load("W003.jpg"), new Vector2(0f, 3.6f), new Vector2(22f, 10f), -100);

        // 2) 天花板吊灯
        Place(t, "美术_吊灯", Load("W002.jpg"), new Vector2(0f, 6.5f), new Vector2(2.6f, 1.9f), 6, true);
        Place(t, "美术_吊灯_B1", Load("W002.jpg"), new Vector2(-7.5f, -1.6f), new Vector2(2.2f, 1.6f), 6, true);

        // 3) 二层入口拱门（盖在原来的金色条上）
        Place(t, "美术_拱门", Load("W008.jpg"), new Vector2(9.6f, 1.9f), new Vector2(2.6f, 3.6f), 18, true);

        // 4) 白盒方块不再显示（碰撞体保留）
        int hidden = 0;
        foreach (var sr in Object.FindObjectsOfType<SpriteRenderer>(true))
        {
            if (sr.transform.IsChildOf(t)) continue;
            if (sr.sprite == null) continue;
            if (sr.sprite.name.StartsWith("W00")) continue;
            if (sr.sprite.texture != null && sr.sprite.texture.name == "player") continue;
            // 只隐藏白盒用的内置方图
            if (sr.sprite.name == "UISprite") { sr.enabled = false; hidden++; }
        }

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("[美术] 已铺：背景/吊灯/拱门；隐藏白盒方块 " + hidden + " 个");
    }

    [MenuItem("工具/25小时/截图：第 0 层美术预览", false, 32)]
    public static void Shot()
    {
        EditorSceneManager.OpenScene(ScenePath);
        var cam = Object.FindObjectOfType<Camera>();
        var rt = new RenderTexture(1600, 900, 24);
        cam.targetTexture = rt;
        if (cam == null) { Debug.LogError("[美术] 场景里没有相机"); return; }
        cam.transform.position = new Vector3(0f, 3.4f, -10f);
        cam.orthographicSize = 5.2f;
        cam.Render();
        RenderTexture.active = rt;
        var tex = new Texture2D(1600, 900, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, 1600, 900), 0, 0);
        tex.Apply();
        RenderTexture.active = null;
        cam.targetTexture = null;
        Directory.CreateDirectory("D:/Unity2D/Build/25Hours/preview");
        File.WriteAllBytes("D:/Unity2D/Build/25Hours/preview/art-shelter.png", tex.EncodeToPNG());
        Debug.Log("[美术] 截图 -> D:/Unity2D/Build/25Hours/preview/art-shelter.png");
    }
}

using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// 一次性修复：把美术资源（背景 W010、两条栏杆前景）按「本工程自己的 guid」重新挂回场景，
/// 并把渲染顺序整理成：背景 -100 ／ 人物 10 ／ 栏杆 25 ／ 物品 · NPC 30。
/// 之前这些引用是从副本工程抄过来的 guid，本工程里对不上 → 精灵显示为空。
/// </summary>
public static class ArtRepair
{
    const string ScenePath = "Assets/Scenes/Shelter_L0.unity";
    const string ArtDir = "Assets/Art/Shelter/";

    [MenuItem("工具/25小时/修复美术引用（背景 + 栏杆前景）", false, 90)]
    public static void Run()
    {
        Import("W010");
        Import("fg_rail_ground");
        Import("fg_rail_mid");

        var scene = EditorSceneManager.OpenScene(ScenePath);
        int fixes = 0;

        // 背景
        var bg = FindOrCreate("美术_背景");
        var bgSr = EnsureRenderer(bg);
        bgSr.sprite = Load("W010");
        bgSr.color = Color.white;
        bgSr.enabled = true;
        bgSr.sortingOrder = -100;
        bg.transform.position = new Vector3(0f, 3.988f, 0f);
        Fit(bg, bgSr, 12.58f, 8.74f); fixes++;

        // 两层栏杆前景
        fixes += Rail("前景_栏杆_一层", "fg_rail_ground", new Vector3(0f, 1.08f, 0f), 12.58f, 1.05f);
        fixes += Rail("前景_栏杆_中层", "fg_rail_mid", new Vector3(0f, 3.95f, 0f), 12.58f, 0.94f);

        // 人物在栏杆后面
        var player = GameObject.Find("玩家_主控");
        if (player != null)
        {
            var body = player.transform.Find("图");
            var sr = body != null ? body.GetComponent<SpriteRenderer>() : player.GetComponent<SpriteRenderer>();
            if (sr != null) { sr.sortingOrder = 10; fixes++; }
        }

        // 物品与 NPC 在栏杆前面
        string[] names = { "收集物", "收集物 (1)", "收集物 (2)", "收集物 (3)", "收集物 (4)", "收集物 (5)", "收集物 (6)",
                           "物品1", "npc", "收集检查点", "入口_二层", "到达点_一层", "通道指示" };
        foreach (var nm in names)
        {
            var go = GameObject.Find(nm);
            if (go == null) continue;
            var sr = go.GetComponent<SpriteRenderer>() ?? go.GetComponentInChildren<SpriteRenderer>();
            if (sr != null) { sr.sortingOrder = 30; sr.enabled = true; fixes++; }
        }

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("[修复] 完成，改动 " + fixes + " 处；背景 sprite=" + (bgSr.sprite != null ? bgSr.sprite.name : "NULL"));
    }

    static int Rail(string goName, string spriteName, Vector3 pos, float w, float h)
    {
        var go = FindOrCreate(goName);
        var sr = EnsureRenderer(go);
        sr.sprite = Load(spriteName);
        sr.color = Color.white;
        sr.enabled = true;
        sr.sortingOrder = 25;
        go.transform.position = pos;
        Fit(go, sr, w, h);
        return 1;
    }

    static GameObject FindOrCreate(string name)
    {
        var go = GameObject.Find(name);
        if (go == null) go = new GameObject(name);
        return go;
    }

    static SpriteRenderer EnsureRenderer(GameObject go)
    {
        var sr = go.GetComponent<SpriteRenderer>();
        if (sr == null) sr = go.AddComponent<SpriteRenderer>();
        sr.drawMode = SpriteDrawMode.Simple;
        return sr;
    }

    static void Fit(GameObject go, SpriteRenderer sr, float w, float h)
    {
        if (sr.sprite == null) return;
        var size = sr.sprite.bounds.size;
        go.transform.localScale = new Vector3(w / size.x, h / size.y, 1f);
    }

    static Sprite Load(string name)
    {
        var sp = AssetDatabase.LoadAssetAtPath<Sprite>(ArtDir + name + ".png");
        if (sp == null) Debug.LogError("[修复] 精灵加载失败：" + ArtDir + name + ".png");
        return sp;
    }

    static void Import(string name)
    {
        var path = ArtDir + name + ".png";
        var imp = AssetImporter.GetAtPath(path) as TextureImporter;
        if (imp == null) { Debug.LogError("[修复] 找不到贴图：" + path); return; }
        imp.textureType = TextureImporterType.Sprite;
        imp.spriteImportMode = SpriteImportMode.Single;
        imp.spritePixelsPerUnit = 100f;
        imp.mipmapEnabled = false;
        imp.alphaIsTransparency = true;
        imp.textureCompression = TextureImporterCompression.Uncompressed;
        imp.SaveAndReimport();
    }

    [MenuItem("工具/25小时/截图：修复后确认", false, 91)]
    public static void Shot()
    {
        EditorSceneManager.OpenScene(ScenePath);
        var cam = Object.FindObjectOfType<Camera>();
        var rt = new RenderTexture(1600, 900, 24);
        cam.targetTexture = rt;
        cam.transform.position = new Vector3(0f, 3.7f, -10f);
        cam.orthographicSize = 5.4f;
        cam.Render();
        RenderTexture.active = rt;
        var tex = new Texture2D(1600, 900, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, 1600, 900), 0, 0);
        tex.Apply();
        RenderTexture.active = null;
        cam.targetTexture = null;
        System.IO.Directory.CreateDirectory("D:/Unity2D/Build/25Hours/preview");
        System.IO.File.WriteAllBytes("D:/Unity2D/Build/25Hours/preview/art-repaired.png", tex.EncodeToPNG());
        Debug.Log("[修复] 截图 -> art-repaired.png");
    }
}

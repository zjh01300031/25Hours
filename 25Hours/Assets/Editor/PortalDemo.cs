
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>在第 0 层放一对传送方块：碰到 A 从 B 旁边出来，碰到 B 从 A 旁边出来。
/// 同时删掉之前那对「互相穿越」的方块（那次理解偏了）。</summary>
public static class PortalDemo
{
    const string ScenePath = "Assets/Scenes/Shelter_L0.unity";

    [MenuItem("工具/25小时/加一对传送方块（A→B）", false, 95)]
    public static void Run()
    {
        var scene = EditorSceneManager.OpenScene(ScenePath);

        foreach (var nm in new[] { "方块_A", "方块_B", "传送块_A", "传送块_B" })
        {
            var old = GameObject.Find(nm);
            if (old != null) Object.DestroyImmediate(old);
        }

        var a = Make("传送块_A", new Vector3(-5.4f, 1.15f, 0f), new Color(0.64f, 0.45f, 0.95f, 1f));
        var b = Make("传送块_B", new Vector3(1.6f, 1.15f, 0f), new Color(0.35f, 0.85f, 0.75f, 1f));

        var pa = a.AddComponent<PortalPad>();
        var pb = b.AddComponent<PortalPad>();
        pa.pair = pb;
        pb.pair = pa;
        pa.spawnOffset = new Vector3(-0.9f, 0f, 0f);   // 从 B 出来时站在 B 左边（朝外）
        pb.spawnOffset = new Vector3(0.9f, 0f, 0f);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("[传送] 传送块_A (-5.4,1.15) ⇄ 传送块_B (1.6,1.15) 已放好");
    }

    static GameObject Make(string name, Vector3 pos, Color color)
    {
        var go = new GameObject(name);
        go.transform.position = pos;

        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
        sr.color = color;
        sr.drawMode = SpriteDrawMode.Sliced;
        sr.size = new Vector2(1f, 1.6f);
        sr.sortingOrder = 12;

        var col = go.AddComponent<CircleCollider2D>();
        col.isTrigger = true;
        col.radius = 0.6f;
        return go;
    }

    [MenuItem("工具/25小时/截图：传送方块", false, 96)]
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
        System.IO.File.WriteAllBytes("D:/Unity2D/Build/25Hours/preview/portal.png", tex.EncodeToPNG());
        Debug.Log("[传送] 截图 -> portal.png");
    }
}


using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>在第 0 层放两块「能互相穿越」的方块：
/// 都挂在 Ground 层（玩家能站上去），但彼此之间 Physics2D.IgnoreCollision，
/// 其中一块会左右缓动，能直接看到它穿过另一块。</summary>
public static class PassThroughDemo
{
    const string ScenePath = "Assets/Scenes/Shelter_L0.unity";

    [MenuItem("工具/25小时/加两块能互相穿越的方块", false, 97)]
    public static void Run()
    {
        var scene = EditorSceneManager.OpenScene(ScenePath);

        foreach (var nm in new[] { "方块_A", "方块_B" })
        {
            var old = GameObject.Find(nm);
            if (old != null) Object.DestroyImmediate(old);
        }

        var a = Make("方块_A", new Vector3(-2.6f, 1.15f, 0f), new Color(0.95f, 0.55f, 0.35f, 1f));
        var b = Make("方块_B", new Vector3(-1.4f, 1.15f, 0f), new Color(0.45f, 0.75f, 0.95f, 1f));

        var pa = a.AddComponent<PassThrough>();
        var pb = b.AddComponent<PassThrough>();
        pa.other = b.GetComponent<Collider2D>();
        pb.other = a.GetComponent<Collider2D>();
        pa.demoMove = false;
        pb.demoMove = true;
        pb.moveRange = 1.4f;
        pb.moveSpeed = 0.6f;

        Physics2D.IgnoreCollision(a.GetComponent<Collider2D>(), b.GetComponent<Collider2D>(), true);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("[穿越] 方块_A (-2.6,1.15) 静止；方块_B (-1.4,1.15) 左右缓动，两者互不碰撞，玩家仍能站在上面");
    }

    static GameObject Make(string name, Vector3 pos, Color color)
    {
        var go = new GameObject(name);
        go.transform.position = pos;
        go.layer = LayerMask.NameToLayer("Ground");

        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
        sr.color = color;
        sr.drawMode = SpriteDrawMode.Sliced;
        sr.size = new Vector2(1f, 1f);
        sr.sortingOrder = 12;

        var box = go.AddComponent<BoxCollider2D>();
        box.size = new Vector2(1f, 1f);
        box.usedByEffector = false;
        return go;
    }

    [MenuItem("工具/25小时/截图：两块穿越方块", false, 98)]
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
        System.IO.File.WriteAllBytes("D:/Unity2D/Build/25Hours/preview/passthrough.png", tex.EncodeToPNG());
        Debug.Log("[穿越] 截图 -> passthrough.png");
    }
}

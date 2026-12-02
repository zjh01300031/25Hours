
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// 在 Shelter_L0 里加一块「单向平台」演示：
/// 从下面跳能穿上去，落下来能站住；从上面往下走会掉回地面（可以再跳上来）。
/// 用 PlatformEffector2D（Use One Way / Surface Arc 180 / Rotational Offset 0）。
/// </summary>
public static class OneWayDemo
{
    const string ScenePath = "Assets/Scenes/Shelter_L0.unity";
    const string Name = "演示_单向平台";

    [MenuItem("工具/25小时/加单向平台演示", false, 95)]
    public static void Run()
    {
        var scene = EditorSceneManager.OpenScene(ScenePath);

        var old = GameObject.Find(Name);
        if (old != null) Object.DestroyImmediate(old);

        var go = new GameObject(Name);
        go.transform.position = new Vector3(-4.2f, 2.6f, 0f);

        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
        sr.color = new Color(0.35f, 0.85f, 0.75f, 0.92f);
        sr.drawMode = SpriteDrawMode.Sliced;
        sr.size = new Vector2(2.6f, 0.22f);
        sr.sortingOrder = 8;    // 在人（10）后面、背景（-100）前面

        var box = go.AddComponent<BoxCollider2D>();
        box.size = new Vector2(2.6f, 0.22f);
        box.usedByEffector = true;          // ← 少了这一句效果器不生效

        var eff = go.AddComponent<PlatformEffector2D>();
        eff.useOneWay = true;
        eff.surfaceArc = 180f;
        eff.rotationalOffset = 0f;          // 0 = 朝上：只挡「从上面落下」
        eff.useSideFriction = false;
        eff.useSideBounce = false;

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("[单向平台] 已加在 (-4.2, 2.6)，2.6×0.22，effector: oneWay / arc180 / offset0");
    }

    [MenuItem("工具/25小时/截图：单向平台", false, 96)]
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
        System.IO.File.WriteAllBytes("D:/Unity2D/Build/25Hours/preview/oneway.png", tex.EncodeToPNG());
        Debug.Log("[单向平台] 截图 -> oneway.png");
    }
}

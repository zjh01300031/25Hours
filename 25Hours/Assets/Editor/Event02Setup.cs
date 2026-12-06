using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;

public static class Event02Setup
{
    public static void Run()
    {
        string bgPath = "Assets/Art/Event/event02_bg.png";
        var imp = AssetImporter.GetAtPath(bgPath) as TextureImporter;
        if (imp != null)
        {
            imp.textureType = TextureImporterType.Sprite;
            imp.spriteImportMode = SpriteImportMode.Single;
            imp.spritePixelsPerUnit = 100f;
            imp.mipmapEnabled = false;
            imp.SaveAndReimport();
        }

        var scene = EditorSceneManager.OpenScene("Assets/Scenes/Event_02.unity", OpenSceneMode.Single);

        // 1) 旧白盒的地面/墙/背景：只留碰撞，关掉图
        int hidden = 0;
        foreach (var sr in Object.FindObjectsOfType<SpriteRenderer>())
        {
            string n = sr.gameObject.name;
            if (n.StartsWith("地砖_") || n.StartsWith("墙_") || n.StartsWith("地皮") || n.StartsWith("地板裙板") || n == "背景")
            {
                sr.enabled = false;
                hidden++;
            }
        }

        // 2) 删掉旧的 4 个棋盘入口（改由三个祭台进）
        var gates = Object.FindObjectsOfType<BoardGate>();
        foreach (var g in gates) Object.DestroyImmediate(g.gameObject);

        // 3) 背景：铺满 22 宽，地面亮边压在 y=-2.9
        var old = GameObject.Find("背景图");
        if (old != null) Object.DestroyImmediate(old);
        var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(bgPath);
        var go = new GameObject("背景图");
        var sr2 = go.AddComponent<SpriteRenderer>();
        sr2.sprite = sprite;
        sr2.sortingOrder = -15;
        float drawnH = 3f;
        if (sprite != null)
        {
            float w = sprite.bounds.size.x, h = sprite.bounds.size.y;
            float k = 22f / w;
            go.transform.localScale = new Vector3(k, k, 1f);
            drawnH = h * k;
            float y = -2.9f - (0.5f - 0.68f) * drawnH;
            go.transform.position = new Vector3(0f, y, 0f);
        }

        // 4) 三个祭台：站在地面亮边上
        float[] xs = { -6.6f, 0.6f, 6.0f };
        string[] names = { "祭台_碎岩", "祭台_石堆", "祭台_石盘" };
        string[] boards = { "Board_04", "Board_05", "Board_06" };
        string[] events = { "board_04", "board_05", "board_06" };
        string[] flags = { "event2_altar1_done", "event2_altar2_done", "event2_altar3_done" };

        for (int i = 0; i < 3; i++)
        {
            var o = GameObject.Find(names[i]);
            if (o != null) Object.DestroyImmediate(o);

            var g = new GameObject(names[i]);
            g.layer = 9;
            g.transform.position = new Vector3(xs[i], -2.35f, 0f);

            var a = g.AddComponent<EventAltar>();
            a.displayName = names[i];
            a.verb = "查看";
            a.targetScene = boards[i];
            a.boardEventId = events[i];
            a.doneFlag = flags[i];
            a.requiredItemId = "";
            a.autoGuessRequiredItem = false;
            a.offerTitle = "放入一个东西";
            a.requiredItemId = "";
        }

        // 5) 相机：放大到能把走廊看满
        var cam = Object.FindObjectOfType<Camera>();
        if (cam != null)
        {
            cam.orthographic = true;
            cam.orthographicSize = 2.2f;
            cam.backgroundColor = Color.black;
        }

        // 6) 玩家出生在最左
        var top = Object.FindObjectOfType<TopDownPlayer>();
        if (top != null) top.transform.position = new Vector3(-9.5f, -1.9f, 0f);

        EditorSceneManager.SaveScene(scene, "Assets/Scenes/Event_02.unity");
        Debug.Log("[事件二] 隐藏旧图 " + hidden + " 个，删入口 " + gates.Length + " 个");
        var bgNow = GameObject.Find("背景图");
        Debug.Log("[事件二] 背景图 " + (bgNow == null ? "不存在" : ("pos=" + bgNow.transform.position + " scale=" + bgNow.transform.localScale)));
        var camNow = Object.FindObjectOfType<Camera>();
        Debug.Log("[事件二] 相机 ortho=" + (camNow == null ? -1 : camNow.orthographicSize));
        int altars = 0;
        foreach (var a in Object.FindObjectsOfType<EventAltar>()) { altars++; Debug.Log("[事件二] 祭台 " + a.name + " @ " + a.transform.position + " -> " + a.targetScene); }
        Debug.Log("[事件二] 祭台数量 " + altars);
    }
}
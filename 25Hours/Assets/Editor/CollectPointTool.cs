using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using System.Collections.Generic;

#if UNITY_EDITOR
/// <summary>
/// 一键在场景里放"可收集点"：靠近出字、按空格拿走、拿走就消失。
/// 字和图都能在 Inspector 改（collectLine / sprite）。
/// </summary>
public static class CollectPointTool
{
    const string ItemsDir = "Assets/Resources/Items";

    [MenuItem("工具/25小时/放置收集点（当前场景 · 2 个）")]
    public static void PlaceTwoHere()
    {
        var scene = EditorSceneManager.GetActiveScene();
        PlaceIn(scene.path, 2, new Vector2(-4.5f, 1.15f), new Vector2(3.2f, 1.15f));
    }

    [MenuItem("工具/25小时/放置收集点（第0层 + 事件1 各 2 个 · 一键完成）")]
    public static void PlaceBoth()
    {
        PlaceIn("Assets/Scenes/Shelter_L0.unity", 2, new Vector2(-4.5f, 1.15f), new Vector2(3.2f, 1.15f));
        PlaceIn("Assets/Scenes/Event_01.unity", 2, new Vector2(-4.2f, -2.1f), new Vector2(3.6f, -2.1f));
        EditorSceneManager.OpenScene("Assets/Scenes/Shelter_L0.unity");
        Debug.Log("[收集点] 两个场景各放好 2 个");
    }

    /// <summary>batchmode：只补第 0 层的第二个收集点（第一个已存在）。</summary>
    public static void PlaceShelterSecondBatch()
    {
        var scene = EditorSceneManager.OpenScene("Assets/Scenes/Shelter_L0.unity", OpenSceneMode.Single);
        var sprite = LoadSprite("item_06") ?? LoadSprite("doll_generic");
        var go = new GameObject("收集点_2");
        go.transform.position = new Vector3(3.2f, 1.15f, 0f);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite; sr.sortingOrder = 6;
        if (sprite != null)
        {
            var k = 0.8f / Mathf.Max(0.01f, sprite.bounds.size.y);
            go.transform.localScale = new Vector3(k, k, 1f);
        }
        var col = go.AddComponent<CircleCollider2D>();
        col.isTrigger = true; col.radius = 0.6f;
        go.layer = LayerMask.NameToLayer("Interactable");
        var a = go.AddComponent<EventAltar>();
        a.collectOnly = true;
        a.collectItemId = "item_collect_b";
        a.collectItemName = "半张折起的纸";
        a.collectLine = "墙角压着半张纸，边缘被撕过。";
        a.collectRequireEventId = "event_01";
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("[收集点] 第 0 层第二个补齐 @ (3.2, 1.15)");
    }

    /// <summary>batchmode：只补第 0 层。</summary>
    public static void PlaceShelterBatch()
    {
        PlaceIn("Assets/Scenes/Shelter_L0.unity", 2, new Vector2(-4.5f, 1.15f), new Vector2(3.2f, 1.15f));
        Debug.Log("[收集点] 第 0 层补齐");
    }

    /// <summary>batchmode 入口：两个场景各放 2 个并保存。</summary>
    public static void PlaceBothBatch()
    {
        PlaceBoth();
        Debug.Log("[收集点] batch 完成");
    }

    static void PlaceIn(string scenePath, int count, params Vector2[] positions)
    {
        var scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);

        // 已有同名就跳过，避免重复堆叠
        var exist = new List<string>();
        foreach (var go in Object.FindObjectsOfType<Transform>())
            if (go.name.StartsWith("收集点_")) exist.Add(go.name);

        var sprite = LoadSprite("item_06") ?? LoadSprite("doll_generic") ?? LoadSprite("item_doll_1");

        for (int i = 0; i < count; i++)
        {
            string nm = "收集点_" + (i + 1);
            if (exist.Contains(nm)) continue;

            var go = new GameObject(nm);
            var pos = positions.Length > i ? positions[i] : new Vector2(i * 3f, 1.15f);
            go.transform.position = new Vector3(pos.x, pos.y, 0f);

            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.sortingOrder = 6;
            if (sprite != null)
            {
                // 统一成 0.8 米高，方便远处看见
                var s = 0.8f / (sprite.bounds.size.y <= 0f ? 1f : sprite.bounds.size.y);
                go.transform.localScale = new Vector3(s, s, 1f);
            }

            var col = go.AddComponent<CircleCollider2D>();
            col.isTrigger = true;
            col.radius = 0.6f;
            go.layer = LayerMask.NameToLayer("Interactable");

            var a = go.AddComponent<EventAltar>();
            a.collectOnly = true;
            a.collectItemId = i == 0 ? "item_collect_a" : "item_collect_b";
            a.collectItemName = i == 0 ? "某人的旧钥匙" : "半张折起的纸";
            a.collectLine = i == 0 ? "地上有一把旧钥匙，柄上磨得发亮。" : "墙角压着半张纸，边缘被撕过。";

            Undo.RegisterCreatedObjectUndo(go, "place collect point");
            Debug.Log("[收集点] " + scenePath + " 生成 " + nm + " @ " + pos);
        }

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
    }

    static Sprite LoadSprite(string id)
    {
        var s = AssetDatabase.LoadAssetAtPath<Sprite>($"{ItemsDir}/{id}.png");
        return s;
    }
}
#endif

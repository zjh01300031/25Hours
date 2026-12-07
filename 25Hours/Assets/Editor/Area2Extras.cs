using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using System.Collections.Generic;

/// <summary>区域二补充：事件二的归处 + Shelter_2F 的送礼 NPC。</summary>
public static class Area2Extras
{
    [MenuItem("工具/25小时/事件二加归处 + 区域二加送礼NPC")]
    public static void Build()
    {
        AddExitToEvent02();
        AddGiftNpcTo2F();
        AssetDatabase.SaveAssets();
        EditorSceneManager.OpenScene("Assets/Scenes/Event_02.unity");
        Debug.Log("[区域二] 完成");
    }

    static void AddExitToEvent02()
    {
        var sc = EditorSceneManager.OpenScene("Assets/Scenes/Event_02.unity");
        foreach (var old in Object.FindObjectsOfType<ExitNpc>())
            if (old.name.StartsWith("归处_事件2")) Object.DestroyImmediate(old.gameObject);

        var go = new GameObject("归处_事件2");
        go.transform.position = new Vector3(8.6f, -1.5f, 0f);
        var npc = go.AddComponent<ExitNpc>();
        npc.lines = new[] { "走廊尽头的光退了。", "该回去了。" };
        npc.fadeTo = "Shelter_L0";
        npc.requiredEventId = "";
        npc.spaceTrigger = true;
        npc.autoRadius = 2.2f;
        npc.promptLine = "空格　离开";
        npc.size = new Vector2(1.3f, 3.2f);
        npc.color = new Color(0.75f, 0.95f, 1f, 0.95f);
        Debug.Log("[区域二] 事件二归处 位置 (8.6, -1.5)");
        EditorSceneManager.SaveScene(sc);
    }

    static void AddGiftNpcTo2F()
    {
        var sc = EditorSceneManager.OpenScene("Assets/Scenes/Shelter_2F.unity");
        foreach (var old in Object.FindObjectsOfType<GiftNpc>())
            Object.DestroyImmediate(old.gameObject);

        var path = "Assets/Art/Characters/npc.png";
        var spr = AssetDatabase.LoadAssetAtPath<Sprite>(path);

        var go = new GameObject("NPC_区域二");
        go.transform.position = new Vector3(-2.2f, -1.55f, 0f);
        go.layer = LayerMask.NameToLayer("Interactable");
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = spr;
        sr.sortingOrder = 12;
        if (spr != null)
        {
            float k = 1.7f / spr.bounds.size.y;
            sr.transform.localScale = new Vector3(k, k, 1f);
        }
        var col = go.AddComponent<CircleCollider2D>();
        col.isTrigger = true;
        col.radius = 0.7f;
        var g = go.AddComponent<GiftNpc>();
        g.displayName = "白衣少女";
        g.verb = "交谈";
        g.giftItemId = "item_gift_2f";
        g.giftName = "区域二的赠礼";
        g.doneFlag = "gift_2f_taken";

        Debug.Log("[区域二] NPC 位置 (-2.2, -1.55)");
        EditorSceneManager.SaveScene(sc);
    }
}

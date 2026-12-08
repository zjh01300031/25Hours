using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;

/// <summary>把区域二三件套「烘焙」进场景，这样 Scene 视图里能直接拖。</summary>
public static class Area2Bake
{
    [MenuItem("工具/25小时/区域二：把三件套烘焙进场景")]
    public static void Bake()
    {
        BakeExit();
        BakeGiftNpc();
        BakeDoor();
        AssetDatabase.SaveAssets();
        Debug.Log("[区域二] 烘焙完成（场景里可直接拖）");
    }

    static T FindNamed<T>(string n) where T : Component
    {
        foreach (var c in Object.FindObjectsOfType<T>())
            if (c.name == n) return c;
        return null;
    }

    static void BakeExit()
    {
        var sc = EditorSceneManager.OpenScene("Assets/Scenes/Event_02.unity");
        if (FindNamed<ExitNpc>("归处_事件2") != null) { EditorSceneManager.SaveScene(sc); return; }
        var go = new GameObject("归处_事件2");
        go.transform.position = new Vector3(8.4f, -1.45f, 0f);
        var npc = go.AddComponent<ExitNpc>();
        npc.lines = new string[0];   // 台词由你在 Inspector 里填
        npc.fadeTo = "Shelter_L0";
        npc.requiredEventId = "";
        npc.spaceTrigger = true;
        npc.autoRadius = 2.2f;
        npc.promptLine = "空格　离开";
        npc.size = new Vector2(1.3f, 3.2f);
        npc.color = new Color(0.75f, 0.95f, 1f, 0.95f);
        npc.doneFlag = "event02_left";
        EditorSceneManager.MarkSceneDirty(sc);
        EditorSceneManager.SaveScene(sc);
        Debug.Log("[区域二] 烘焙 归处_事件2");
    }

    static void BakeGiftNpc()
    {
        var sc = EditorSceneManager.OpenScene("Assets/Scenes/Shelter_2F.unity");
        if (FindNamed<GiftNpc>("NPC_区域二") != null) { EditorSceneManager.SaveScene(sc); return; }

        var spr = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Resources/Art/npc_2f.png");
        var go = new GameObject("NPC_区域二");
        go.transform.position = new Vector3(-2.2f, 0.9f, 0f);
        int layer = LayerMask.NameToLayer("Interactable");
        if (layer >= 0) go.layer = layer;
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
        col.radius = 0.9f;
        var g = go.AddComponent<GiftNpc>();
        g.displayName = "白衣少女";
        g.verb = "交谈";
        g.giftItemId = "item_gift_2f";
        g.giftName = "区域二的赠礼";
        g.doneFlag = "gift_2f_taken";
        EditorSceneManager.MarkSceneDirty(sc);
        EditorSceneManager.SaveScene(sc);
        Debug.Log("[区域二] 烘焙 NPC_区域二");
    }

    static void BakeDoor()
    {
        var sc = EditorSceneManager.OpenScene("Assets/Scenes/Shelter_L0.unity");
        if (FindNamed<RoomDoor>("入口_区域二") != null) { EditorSceneManager.SaveScene(sc); return; }

        var spr = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Resources/Art/door_2f.png");
        var go = new GameObject("入口_区域二");
        go.transform.position = new Vector3(8.2f, 1.7f, 0f);
        int layer = LayerMask.NameToLayer("Interactable");
        if (layer >= 0) go.layer = layer;
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = spr;
        sr.sortingOrder = 9;
        if (spr != null)
        {
            float k = 2.4f / spr.bounds.size.y;
            sr.transform.localScale = new Vector3(k, k, 1f);
        }
        var col = go.AddComponent<CircleCollider2D>();
        col.isTrigger = true;
        col.radius = 1.0f;
        var door = go.AddComponent<RoomDoor>();
        door.displayName = "区域二的门";
        door.targetScene = "Shelter_2F";
        door.spawnObjectName = "到达点_二层";
        door.requiresEventId = "event_02";
        door.lockedLine = "门里没有声音。等这里的事了结，它也许会开。";
        EditorSceneManager.MarkSceneDirty(sc);
        EditorSceneManager.SaveScene(sc);
        Debug.Log("[区域二] 烘焙 入口_区域二");
    }
}

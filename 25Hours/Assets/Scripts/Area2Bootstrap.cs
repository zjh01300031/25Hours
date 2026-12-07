using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>区域二的补充物件：运行时生成，避免被场景重建冲掉。</summary>
public static class Area2Bootstrap
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Hook()
    {
        SceneManager.sceneLoaded -= OnLoaded;
        SceneManager.sceneLoaded += OnLoaded;
    }

    static void OnLoaded(Scene sc, LoadSceneMode mode) => Ensure(sc.name);

    public static void Ensure(string sceneName)
    {
        if (sceneName == "Event_02") EnsureExit();
        else if (sceneName == "Shelter_2F") EnsureGiftNpc();
        else if (sceneName == "Shelter_L0") EnsureDoor();
    }

    static Sprite Load(string path)
    {
        var s = Resources.Load<Sprite>(path);
        if (s == null) Debug.LogWarning("[区域二] 找不到图 Resources/" + path);
        return s;
    }

    // 事件二：走廊尽头的「归处」
    static void EnsureExit()
    {
        if (Object.FindObjectOfType<ExitNpc>() != null) return;
        var go = new GameObject("归处_事件2");
        go.transform.position = new Vector3(8.4f, -1.45f, 0f);
        var npc = go.AddComponent<ExitNpc>();
        npc.lines = new[] { "走廊尽头的光退了。", "该回去了。" };
        npc.fadeTo = "Shelter_L0";
        npc.requiredEventId = "";
        npc.spaceTrigger = true;
        npc.autoRadius = 2.2f;
        npc.promptLine = "空格　离开";
        npc.size = new Vector2(1.3f, 3.2f);
        npc.color = new Color(0.75f, 0.95f, 1f, 0.95f);
        npc.doneFlag = "event02_left";
        Debug.Log("[区域二] 生成 归处_事件2");
    }

    // 区域二：送礼 NPC
    static void EnsureGiftNpc()
    {
        if (Object.FindObjectOfType<GiftNpc>() != null) return;
        var go = new GameObject("NPC_区域二");
        go.transform.position = new Vector3(-2.2f, 0.9f, 0f);

        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = Load("Art/npc_2f");
        sr.sortingOrder = 12;
        if (sr.sprite != null)
        {
            float k = 1.7f / sr.sprite.bounds.size.y;
            sr.transform.localScale = new Vector3(k, k, 1f);
        }

        var col = go.AddComponent<CircleCollider2D>();
        col.isTrigger = true;
        col.radius = 0.9f;
        int layer = LayerMask.NameToLayer("Interactable");
        if (layer >= 0) go.layer = layer;

        var g = go.AddComponent<GiftNpc>();
        g.displayName = "白衣少女";
        g.verb = "交谈";
        g.giftItemId = "item_gift_2f";
        g.giftName = "区域二的赠礼";
        g.doneFlag = "gift_2f_taken";
        Debug.Log("[区域二] 生成 NPC_区域二");
    }

    // 第 0 层：通往区域二的门（需完成事件二）
    static void EnsureDoor()
    {
        foreach (var d in Object.FindObjectsOfType<RoomDoor>())
            if (d.name == "入口_区域二") return;

        var go = new GameObject("入口_区域二");
        go.transform.position = new Vector3(8.2f, 1.7f, 0f);

        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = Load("Art/door_2f");
        sr.sortingOrder = 9;
        if (sr.sprite != null)
        {
            float k = 2.4f / sr.sprite.bounds.size.y;
            sr.transform.localScale = new Vector3(k, k, 1f);
        }
        var col = go.AddComponent<CircleCollider2D>();
        col.isTrigger = true;
        col.radius = 1.0f;
        int layer = LayerMask.NameToLayer("Interactable");
        if (layer >= 0) go.layer = layer;

        var door = go.AddComponent<RoomDoor>();
        door.displayName = "区域二的门";
        door.targetScene = "Shelter_2F";
        door.spawnObjectName = "到达点_二层";
        door.requiresEventId = "event_02";
        door.lockedLine = "门里没有声音。等这里的事了结，它也许会开。";
        Debug.Log("[区域二] 生成 入口_区域二");
    }
}

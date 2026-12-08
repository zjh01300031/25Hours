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
        if (sceneName == "Shelter_2F") { EnsureGiftNpc(); EnsurePortalPads(); }
        else if (sceneName == "Shelter_L0") { EnsureDoor(); EnsureTeleportDoors(); }
    }

    static Sprite Load(string path)
    {
        var s = Resources.Load<Sprite>(path);
        if (s == null) Debug.LogWarning("[区域二] 找不到图 Resources/" + path);
        return s;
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
        // 场景里已经有一扇「入口_区域二」（可能是 EventDoor），把它搬到一层右侧可达的位置
        var exist = GameObject.Find("入口_区域二");
        if (exist != null)
        {
            if (Vector2.Distance(exist.transform.position, new Vector2(6.55f, -1.20f)) > 0.3f)
            {
                exist.transform.position = new Vector3(6.55f, -1.20f, 0f);
                Debug.Log("[区域二] 把已有的门搬到一层右侧 (6.55,-1.20)");
            }
            return;
        }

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

    // 区域二：两块互通的传送方块（场景里没有就补上）
    static void EnsurePortalPads()
    {
        if (Object.FindObjectOfType<PortalPad>() != null) return;
        var a = MakePad("传送点_A", new Vector3(-4.2f, 1.15f, 0f));
        var b = MakePad("传送点_B", new Vector3(5.2f, 1.15f, 0f));
        a.pair = b; b.pair = a;
        a.spawnOffset = new Vector3(0.9f, 0f, 0f);
        b.spawnOffset = new Vector3(-0.9f, 0f, 0f);
        Debug.Log("[传送] 补上了传送点_A / 传送点_B");
    }

    static PortalPad MakePad(string name, Vector3 pos)
    {
        var go = new GameObject(name);
        go.transform.position = pos;
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sortingOrder = 3;
        var tex = new Texture2D(8, 8);
        var cols = new Color[64];
        for (int i = 0; i < cols.Length; i++) cols[i] = new Color(0.55f, 0.80f, 0.95f, 0.85f);
        tex.SetPixels(cols); tex.Apply();
        sr.sprite = Sprite.Create(tex, new Rect(0, 0, 8, 8), new Vector2(0.5f, 0.5f), 8f, 0, SpriteMeshType.FullRect);
        sr.transform.localScale = new Vector3(0.7f, 1.2f, 1f);
        var col = go.AddComponent<CircleCollider2D>();
        col.isTrigger = true;
        col.radius = 0.5f;
        return go.AddComponent<PortalPad>();
    }

    // 第0层：两扇「传送门」互相穿越（场景里只有碰撞体、没有脚本，运行时不回来）
    static void EnsureTeleportDoors()
    {
        var a = GameObject.Find("传送门");
        var b = GameObject.Find("传送门2");
        if (a == null || b == null)
        {
            Debug.LogWarning("[传送门] 找不到 传送门 / 传送门2");
            return;
        }

        // 先保证有碰撞体（PortalPad 有 RequireComponent，顺序反了会加不上）
        foreach (var go in new[] { a, b })
        {
            var col = go.GetComponent<Collider2D>();
            if (col == null)
            {
                var c = go.AddComponent<BoxCollider2D>();
                c.isTrigger = true;
                c.size = new Vector2(1.2f, 2.6f);
            }
            else col.isTrigger = true;
        }

        var pa = a.GetComponent<PortalPad>();
        if (pa == null) pa = a.AddComponent<PortalPad>();
        var pb = b.GetComponent<PortalPad>();
        if (pb == null) pb = b.AddComponent<PortalPad>();

        pa.pair = pb; pb.pair = pa;
        pa.spawnOffset = new Vector3(1.0f, 0f, 0f);
        pb.spawnOffset = new Vector3(-1.0f, 0f, 0f);
        pa.cooldown = pb.cooldown = 0.8f;
        Debug.Log("[传送门] 已把 传送门 / 传送门2 配成互相穿越");
    }
}

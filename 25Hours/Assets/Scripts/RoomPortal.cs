using UnityEngine;

/// <summary>
/// 房间之间的通道：玩家走进来 → 黑屏 2 秒 → 另一个房间渐显。
/// 目标场景里放一个同名的「到达点」，玩家会站在它附近出现。
/// </summary>
public class RoomPortal : MonoBehaviour
{
    [Header("去哪")]
    public string targetScene = "Shelter_2F";

    [Header("到了之后站在哪个物体旁边（目标场景里的物体名）")]
    public string spawnObjectName = "入口_一层";

    [Header("按交互键进去时显示的名字")]
    public string doorLabel = "避难所二层";

    [Tooltip("勾上 = 走进去就自动切场景；不勾 = 要按交互键（空格）才进")]
    public bool enterOnTouch = false;

    [Header("触发")]
    public float triggerRadius = 2.2f;
    public bool needFacingRight = false;

    [Header("转场时间（秒）")]
    public float fadeOut = 0.7f;
    public float blackHold = 2.0f;
    public float fadeIn = 1.0f;

    [Header("看起来的样子")]
    public Color color = new Color(1f, 0.82f, 0.30f, 1f);
    public Vector2 size = new Vector2(2.4f, 3.4f);

    [Tooltip("第一次进这个房间时，屏幕中间提示一句（留空不提示）")]
    public string firstHint = "";

    [Tooltip("上面的提示要等这个事件通关后才出（留空 = 一直出）")]
    public string hintAfterEvent = "event_02";

    [Header("解锁条件（全部通关才出现；没解锁时完全看不见、靠近也没任何提示）")]
    public string[] requiresEvents = new string[0];

    [Tooltip("还要先打出这些标记（例如和 NPC 谈过话），留空 = 不需要")]
    public string[] requiresFlags = new string[0];

    bool busy;
    float armedAt;
    SpriteRenderer look;
    CircleCollider2D body;
    bool? lastUnlocked;
    float nextLockCheck;

    void Start()
    {
        // 如果场景里已经摆好了门片（工具/25小时/一次做完 会烘焙进去），就直接用它
        var sr0 = GetComponent<SpriteRenderer>();
        if (sr0 != null && sr0.sprite != null)
        {
            sr0.drawMode = SpriteDrawMode.Sliced;
            sr0.size = size;
            sr0.color = color;
            if (sr0.sortingOrder < 20) sr0.sortingOrder = 20;
        }
        else if (GetComponent<SpriteRenderer>() == null)
        {
            var sr = gameObject.AddComponent<SpriteRenderer>();
            // 用 Unity 自带的那块九宫格图，Sliced 才能按 size 拉成一根门
            var tex = new Texture2D(8, 8, TextureFormat.RGBA32, false);
        var px = new Color32[64];
        for (int i = 0; i < px.Length; i++) px[i] = new Color32(255, 255, 255, 255);
        tex.SetPixels32(px); tex.Apply();
        sr.sprite = Sprite.Create(tex, new Rect(0, 0, 8, 8), new Vector2(0.5f, 0.5f), 8f, 0, SpriteMeshType.FullRect);
            sr.drawMode = SpriteDrawMode.Sliced;
            sr.size = size;
            sr.color = color;
            sr.sortingOrder = 20;
        }

        look = GetComponent<SpriteRenderer>();

        armedAt = Time.time + 0.6f;   // 刚进场别立刻又被弹回去

        MakeInteractive();
        ApplyLock(IsUnlocked(), true);

        if (!string.IsNullOrEmpty(firstHint)) StartCoroutine(HintOnce());
    }

    // 让这扇门也能「按交互键进去」，和棋盘入口一个用法
    void MakeInteractive()
    {
        gameObject.layer = LayerMask.NameToLayer("Interactable");

        var col = GetComponent<CircleCollider2D>();
        if (col == null) col = gameObject.AddComponent<CircleCollider2D>();
        col.isTrigger = true;
        col.radius = 1.8f;
        col.offset = new Vector2(0f, 0.6f);
        body = col;

        var door = GetComponent<RoomDoor>();
        if (door == null) door = gameObject.AddComponent<RoomDoor>();

        door.displayName = string.IsNullOrEmpty(doorLabel) ? "避难所二层" : doorLabel;
        door.verb = "进入";
        door.targetScene = targetScene;
        door.spawnObjectName = spawnObjectName;
        door.fadeOut = fadeOut;
        door.blackHold = blackHold;
        door.fadeIn = fadeIn;
    }

    /// <summary>前置事件都打完才算解锁；没填条件就永远解锁。</summary>
    public bool IsUnlocked()
    {
        if (requiresEvents == null || requiresEvents.Length == 0) return true;
        var progress = GameProgress.Ensure();
        if (progress == null) return false;

        for (int i = 0; i < requiresEvents.Length; i++)
        {
            string id = requiresEvents[i];
            if (string.IsNullOrEmpty(id)) continue;
            if (!progress.IsEventCleared(id)) return false;
        }

        if (requiresFlags != null)
        {
            for (int i = 0; i < requiresFlags.Length; i++)
            {
                string id = requiresFlags[i];
                if (string.IsNullOrEmpty(id)) continue;
                if (!progress.HasFlag(id)) return false;
            }
        }
        return true;
    }

    // 锁着的时候：看不见、也没有碰撞体（所以不会有提示条、也不会弹出任何字）
    void ApplyLock(bool unlocked, bool force)
    {
        if (!force && lastUnlocked.HasValue && lastUnlocked.Value == unlocked) return;
        lastUnlocked = unlocked;

        if (look != null) look.enabled = unlocked;
        if (body != null) body.enabled = unlocked;

        if (unlocked)
        {
            // 刚解锁时淡入一下，别突然蹦出来
            if (look != null) StartCoroutine(FadeIn());
        }
    }

    System.Collections.IEnumerator FadeIn()
    {
        float t = 0f;
        while (t < 0.6f && look != null)
        {
            t += Time.deltaTime;
            var c = color;
            c.a = Mathf.Clamp01(t / 0.6f) * color.a;
            look.color = c;
            yield return null;
        }
    }

    void OnDrawGizmos()
    {
        Gizmos.color = color;
        Gizmos.DrawWireCube(transform.position + Vector3.up * (size.y * 0.5f), new Vector3(size.x, size.y, 0.1f));
    }

    System.Collections.IEnumerator HintOnce()
    {
        yield return new WaitForSecondsRealtime(0.8f);

        if (!IsUnlocked()) yield break;
        if (!string.IsNullOrEmpty(hintAfterEvent) && !GameProgress.Ensure().IsEventCleared(hintAfterEvent))
            yield break;

        CenterHint.Show(firstHint);
    }

    void Update()
    {
        if (Time.time >= nextLockCheck)
        {
            nextLockCheck = Time.time + 0.3f;
            ApplyLock(IsUnlocked(), false);
        }

        if (lastUnlocked.HasValue && !lastUnlocked.Value) return;   // 锁着：不亮、不响应

        if (look != null)
        {
            var c = color;
            c.a = color.a * (0.62f + 0.38f * Mathf.Sin(Time.time * 2.6f));
            look.color = c;
        }

        if (!enterOnTouch) return;
        if (busy || InputGate.Blocked) return;
        if (Time.time < armedAt) return;

        Transform actor = null;
        var top = FindObjectOfType<TopDownPlayer>();
        if (top != null) actor = top.transform;
        else
        {
            var p = FindObjectOfType<ShelterPlayer>();
            if (p != null) actor = p.transform;
        }
        if (actor == null) return;

        if (Vector2.Distance(actor.position, transform.position) > triggerRadius) return;

        busy = true;
        RoomSpawn.PendingName = spawnObjectName;
        SceneFade.FadeTo(targetScene, fadeOut, blackHold, fadeIn);
    }
}

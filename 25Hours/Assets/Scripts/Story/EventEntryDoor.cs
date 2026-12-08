using System.Collections;
using UnityEngine;

/// <summary>第 0 层的事件入口：完成前置事件后才能进；锁着/解锁各有对话。</summary>
public class EventEntryDoor : InteractableBase
{
    public float detectRadius = 2.2f;
    public string targetScene = "Shelter_2F";
    public string requiredEventId = "";   // 空 = 不要求事件
    [Tooltip("另外，这块棋盘通关也算解锁（事件一最后一块是 board_03）")]
    public string unlockIfBoardCleared = "";   // 空 = 不要求棋盘

    [Header("背包检查")]
    [Tooltip("进门前必须持有的物品 id（任意一件缺失就进不去）")]
    public string[] requireItems = new string[0];
    [Tooltip("缺东西时的提示")]
    public string missingLine = "门没有反应 —— 好像还缺了什么。";

    [Header("锁着时")]
    public string lockedSpeaker = "旁白";
    public string[] lockedLines = new string[0];

    [Header("解锁后")]
    public string openSpeaker = "旁白";
    public string[] openLines = new string[0];

    void Start()
    {
        // 让玩家检测圈（ShelterInteractor 用 LayerMask 找碰撞体）能看见这扇门
        int layer = LayerMask.NameToLayer("Interactable");
        if (layer >= 0 && gameObject.layer != layer) gameObject.layer = layer;

        Debug.Log("[门] " + name + " @ " + transform.position + " -> " + targetScene + " layer=" + LayerMask.LayerToName(gameObject.layer) + " unlocked=" + Unlocked +
                  " reqEvent='" + requiredEventId + "' boardGate='" + unlockIfBoardCleared + "'");
    }

    public bool ItemsOk
    {
        get
        {
            if (requireItems == null || requireItems.Length == 0) return true;
            var gp = GameProgress.Ensure();
            foreach (var id in requireItems)
                if (!string.IsNullOrEmpty(id) && gp.ItemCount(id) <= 0) return false;
            return true;
        }
    }

    bool Unlocked
    {
        get
        {
            var gp = GameProgress.Ensure();
            if (string.IsNullOrEmpty(requiredEventId)) return true;
            if (gp.IsEventCleared(requiredEventId)) return true;
            if (!string.IsNullOrEmpty(unlockIfBoardCleared))
            {
                // 支持逗号分隔：全部通关才算解锁（例如 board_04,board_05,board_06,board_07 = 事件二打完）
                // 逗号列表 = 只要其中任意一块通关就解锁（事件二里打通任意一块即可进区域二）
                foreach (var part in unlockIfBoardCleared.Split(','))
                {
                    var id = part.Trim();
                    if (id.Length == 0) continue;
                    if (gp.IsEventCleared(id)) return true;
                }
            }
            return false;
        }
    }

    public bool IsUnlockedForDebug() { return Unlocked; }

    public override string PromptText
    {
        get
        {
            if (!Unlocked) return "查看 " + displayName;
            return ItemsOk ? "进入 " + displayName : "查看 " + displayName;
        }
    }

    public override void Interact(ShelterPlayer player)
    {
        Debug.Log("[入口] 交互触发 unlocked=" + Unlocked + " key=" + Time.frameCount);
        StartCoroutine(Run(player));
    }

    IEnumerator Run(ShelterPlayer player)
    {
        Debug.Log("[入口] Run 开始 lines=" + (lockedLines == null ? 0 : lockedLines.Length) + "/" + (openLines == null ? 0 : openLines.Length));
        if (Unlocked && !ItemsOk)
        {
            Debug.Log("[入口] 背包不满足，禁止进入");
            CenterHint.Show(string.IsNullOrEmpty(missingLine) ? "好像还缺了什么。" : missingLine, 2f);
            yield break;
        }

        bool unlocked = Unlocked;
        if (!unlocked && (lockedLines == null || lockedLines.Length == 0))
        {
            CenterHint.Show(string.IsNullOrEmpty(missingLine) ? "入口还没有打开。" : "入口还没有打开。", 2f);
            yield break;
        }
        var lines = unlocked ? openLines : lockedLines;
        var speaker = unlocked ? openSpeaker : lockedSpeaker;

        if (lines != null && lines.Length > 0)
        {
            InputGate.Blocked = true;
            if (player != null) player.InputEnabled = false;
            var top = FindObjectOfType<TopDownPlayer>();
            if (top != null) top.inputEnabled = false;

            if (ShelterDialogue.Instance != null)
            {
                ShelterDialogue.Instance.Show(string.IsNullOrEmpty(speaker) ? "旁白" : speaker, lines);
                while (ShelterDialogue.IsOpen) yield return null;
            }
            else CenterHint.Show(lines[0], 2f);

            yield return null;
            InputGate.Blocked = false;
            if (player != null) player.InputEnabled = true;
            if (top != null) top.inputEnabled = true;
        }

        if (!unlocked) yield break;

        Debug.Log("[入口] 进入 " + targetScene);
        SceneFade.FadeTo(targetScene, 0.5f, 0.6f, 0.8f);
    }

    // ── 没有 ShelterInteractor 的场景（事件关/俯视关）自己处理靠近+空格 ──
    bool selfServed;
    int armUntil = -1;
    void Update()
    {
        if (!selfServed)
        {
            if (FindObjectOfType<ShelterInteractor>() != null) return;   // 有正牌交互器就交给它
            selfServed = true;
            Debug.Log("[入口] 场景里没有 ShelterInteractor，自己处理交互：" + name);
        }
        if (Time.timeScale <= 0f || InputGate.Blocked) return;
        if (Time.frameCount < armUntil) return;   // 交互后 3 帧内不吃键，避免和对话框抢空格

        Transform who = null;
        var td = FindObjectOfType<TopDownPlayer>();
        if (td != null) who = td.transform;
        if (who == null) { var sp = FindObjectOfType<ShelterPlayer>(); if (sp != null) who = sp.transform; }
        if (who == null) return;

        bool near = Vector2.Distance(who.position, transform.position) <= detectRadius;
        EnsureSelfPrompt();
        if (selfCanvas != null)
        {
            selfCanvas.gameObject.SetActive(near);
            if (near && selfText != null) selfText.text = PromptText;
        }
        if (!near) return;
        if (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return))
        {
            KeyGuard.TakeSpace();   // 不再检查 SpaceFree，避免被别处先吃键
            armUntil = Time.frameCount + 3;
            Interact(who.GetComponent<ShelterPlayer>());
        }
    }

    // ── 事件关没有 HUD，自己画一条底部提示 ──
    Canvas selfCanvas;
    UnityEngine.UI.Text selfText;

    void EnsureSelfPrompt()
    {
        if (selfCanvas != null) return;
        var go = new GameObject("归处提示");
        go.transform.SetParent(transform, false);
        selfCanvas = go.AddComponent<Canvas>();
        selfCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
        selfCanvas.sortingOrder = 300;
        go.AddComponent<UnityEngine.UI.CanvasScaler>();

        var bar = new GameObject("底条", typeof(UnityEngine.UI.Image));
        bar.transform.SetParent(go.transform, false);
        var img = bar.GetComponent<UnityEngine.UI.Image>();
        img.color = new Color(0.05f, 0.06f, 0.09f, 0.9f);
        var brt = img.rectTransform;
        brt.anchorMin = brt.anchorMax = new Vector2(0.5f, 0f);
        brt.pivot = new Vector2(0.5f, 0f);
        brt.sizeDelta = new Vector2(720f, 58f);
        brt.anchoredPosition = new Vector2(0f, 96f);

        var t = new GameObject("字", typeof(UnityEngine.UI.Text));
        t.transform.SetParent(bar.transform, false);
        selfText = t.GetComponent<UnityEngine.UI.Text>();
        var f = Resources.Load<Font>("Fonts/SimHei");
        selfText.font = f != null ? f : Font.CreateDynamicFontFromOSFont("Microsoft YaHei", 26);
        selfText.fontSize = 26;
        selfText.alignment = TextAnchor.MiddleCenter;
        selfText.color = new Color(0.98f, 0.9f, 0.72f, 1f);
        selfText.raycastTarget = false;
        var rt = selfText.rectTransform;
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = Vector2.zero;

        go.SetActive(false);
    }

    void OnDrawGizmos()
    {
        var c = GetComponent<BoxCollider2D>();
        var size = c != null ? (Vector2)c.size : new Vector2(1.6f, 3f);
        Gizmos.color = new Color(0.35f, 0.85f, 1f, 0.55f);
        Gizmos.DrawWireCube(transform.position, new Vector3(size.x, size.y, 0f));
        Gizmos.color = new Color(0.35f, 0.85f, 1f, 0.18f);
        Gizmos.DrawCube(transform.position, new Vector3(size.x, size.y, 0.01f));
#if UNITY_EDITOR
        UnityEditor.Handles.Label(transform.position + Vector3.up * (size.y * 0.5f + 0.25f),
            "入口门 -> " + targetScene + (string.IsNullOrEmpty(requiredEventId) ? "" : "（需 " + requiredEventId + "）"));
#endif
    }
}

using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// 事件里的祭台：靠近出字 → 空格逐句 → 二选一 → 各自的台词 → 再一段对话 →
/// 投入背包里的一件东西（有提示）→ 进入指定棋盘。
///
/// 所有文字都是 Inspector 字段；面板 / 浮空字 / 判定圈都是运行时自建。
/// </summary>
public class EventAltar : InteractableBase
{
    [Header("靠近时的浮空字")]
    [Tooltip("靠近时要不要浮出这行字（关掉就只剩底部提示条）")] public bool showApproachLine = true;
    [TextArea(1, 3)] public string approachLine = "";
    string choiceTitleOverride;

    public int floatFontSize = 40;
    public float floatTextHeight = 1.25f;
    public float floatTextWidth = 6f;
    public Color floatTextColor = new Color(0.98f, 0.90f, 0.70f, 1f);

    [Header("第一段对话（空格一句一句过）")]
    public string speaker = "";
    [TextArea(1, 3)] public string[] lines = new string[0];

    [System.Serializable]
    public class AltarOption
    {
        [TextArea(1, 3)] public string[] lines = new string[0];

        [Header("选项说完之后（可留空）")]
        [Tooltip("再接一段台词")]
        [TextArea(1, 3)] public string[] nextLines = new string[0];
        [Tooltip("再接一组选项（可无限递归）")]
        public string nextTitle = "";
        public AltarOption[] nextOptions = new AltarOption[0];
    }

    [Header("二选一")]
    public string choiceTitle = "";
    [HideInInspector] public string optionA = "";
    [HideInInspector] public string optionB = "";
    [Header("选项（想几个写几个；都不填 = 不做选择）")]
    public AltarOption[] options = new AltarOption[0];
    [Header("收束对话之后的选项（也为空则直接投物）")]
    public AltarOption[] afterOptions = new AltarOption[0];
    AltarOption[] activeOptions;

    /// <summary>选项/投物面板是否正开着（玩家交互层要看它，别抢空格）</summary>
    public static bool AnyPanelOpen { get; private set; }
    bool choiceIsLegacy;
    [TextArea(1, 3)] [HideInInspector] public string[] replyA = new string[0];
    [TextArea(1, 3)] [HideInInspector] public string[] replyB = new string[0];

    [Header("选完之后的收束对话")]
    [TextArea(1, 3)] public string[] afterLines = new string[0];

    [Header("投入物品")]
    [Tooltip("必须投入这个物品 id 才能解锁（留空 = 随便投一件）")]
    public string requiredItemId = "";
    [Tooltip("投错的提示")]
    public string wrongItemText = "";
    public string offerTitle = "";
    public string offerHint = "";
    public string emptyBagText = "";
    [TextArea(1, 3)] public string offerText = "";
    [Tooltip("要先把哪个棋盘/事件打完才能用（留空 = 一开始就能用）")]
    public string requireClearedEventId = "";
    [Tooltip("没打完时靠近显示的台词")]
    public string lockedLine = "";

    [Tooltip("锁着的时候完全隐形：不浮字、按空格也没反应（勾上就什么都不显示）")]
    public bool silentWhileLocked = true;
    [Header("自动播放（不需要靠近，进门就演）")]
    [Tooltip("勾上后：满足 Require Cleared Event Id 时，进场景自动播这一段（不显示石台、不用按空格触发）")]
    public bool autoStart = false;

    [Tooltip("勾上后：先把东西给玩家，再播台词/选项")]
    public bool giveBeforeDialogue = false;

    [Header("不投物、直接结算（收尾用）")]
    [Tooltip("勾上后不走投物面板：说完台词直接给东西 / 回场景")]
    public bool skipOffer = false;

    [Header("从棋盘回来时（可勾选）")]
    [Tooltip("勾上：棋盘通关后回到本场景，会自动播一段对白/选项")]
    public bool playReturnLines = false;
    public string returnSpeaker = "";
    [TextArea(1, 3)] public string[] returnLines = new string[0];
    [Tooltip("留空 = 不弹选项，只念台词")]
    public string returnChoiceTitle = "";
    public string[] returnChoices = new string[0];
    [TextArea(1, 3)] public string[] returnChoiceLines = new string[0];
    [Tooltip("每个选项选完后去哪个场景（可留空）。填 Shelter_L0 就是『回到第 0 层』")]
    public string[] returnChoiceScenes = new string[0];
    public string returnDoneFlag = "";
    public string giveItemId = "";
    public string giveItemName = "";
    public int giveCount = 1;
    public string giveItemId2 = "";
    public string giveItemName2 = "";
    public int giveCount2 = 1;
    [Tooltip("结算后自动切到哪个场景（留空 = 不切）")]
    public string returnSceneAfter = "";

    [Tooltip("棋盘通关后，再与石台交互可以再进一次棋盘（重玩）")]
    public bool allowReenterAfterClear = false;

    [Header("纯收集点（不投物、不切场景）")]
    [Tooltip("勾上：靠近出字，按空格拿走一件东西，石台消失")]
    public bool collectOnly;
    [HideInInspector] public string collectItemId = "item_06";
    [HideInInspector] public string collectItemName = "";
    [HideInInspector] public string collectLine = "";
    [Tooltip("收集点专用前置：填 event_01 就是「过完事件1才能拿」；留空 = 一开始就能拿")]
    public string collectRequireEventId = "";

    [Tooltip("关掉就不画石台方块（美术图里已经有石头时用）")]
    public bool showBody = true;

    [Header("打完之后（棋盘 1 通关再来）")]
    [Tooltip("这时候靠近显示的名字")]
    public string brokenTitle = "";
    [Tooltip("已经投过、但棋盘还没打通时，靠近显示的一行字")]
    public string doneLine = "";
    [Tooltip("这时候按空格说的台词")]
    [TextArea(1, 2)] public string reenterLine = "";
    [TextArea(1, 3)] public string[] brokenLines = new string[0];

    [Header("进入棋盘")]
    public string targetScene = "Board_01";
    [Tooltip("哪块棋盘通关之后，这里变成「破碎的蛹」")]
    public string boardEventId = "board_01";
    public string doneFlag = "event_altar_done";

    [Header("外观（运行时自动搭）")]
    public float detectRadius = 2.2f;
    public Color bodyColor = new Color(0.80f, 0.74f, 0.55f, 1f);
    public Color glowColor = new Color(1f, 0.88f, 0.55f, 0.30f);
    public Vector2 size = new Vector2(1.0f, 0.7f);

    // ---- 运行时 ----
    [Tooltip("没填 requiredItemId 时，按 targetScene 自动推断（Board_01→item_doll_1 …）")]
    public bool autoGuessRequiredItem = true;
    Transform visual;
    bool brokenVisualApplied;
    SpriteRenderer body;
    SpriteRenderer glow;
    Canvas floatCanvas;
    Text floatText;
    Canvas sayCanvas;
    Text saySpeaker;
    Text sayBody;
    Canvas choiceCanvas;
    RectTransform choicePanel;
    Text choiceTitleText;
    readonly List<Text> optionRows = new List<Text>();
    Canvas offerCanvas;
    RectTransform offerPanel;
    Text offerTitleText;
    Text offerHintText;
    readonly List<Text> offerRows = new List<Text>();

    readonly List<string> pickIds = new List<string>();
    readonly List<string> pickNames = new List<string>();

    bool busy;
    bool wasNear;
    bool offering;
    bool done;
    int cursor;
    int armFrame;
    bool tookItem;   // 这次投入是否真的扣了东西

    static Sprite whiteSprite;
    static Font fontCache;

    protected override void Awake()
    {
        base.Awake();

        var col = GetComponent<CircleCollider2D>();
        if (col == null) col = gameObject.AddComponent<CircleCollider2D>();
        col.isTrigger = true;
        col.radius = detectRadius;

        MakeVisual();
        MakeFloatText();
    }

    /// <summary>Board_01/02/03 → item_doll_1/2/3</summary>
    public string GuessRequiredItem()
    {
        if (!string.IsNullOrEmpty(requiredItemId)) return requiredItemId;
        if (string.IsNullOrEmpty(targetScene)) return "";
        string digits = "";
        foreach (char c in targetScene) if (char.IsDigit(c)) digits += c;
        if (digits.Length == 0) return "";
        return "item_doll_" + digits.TrimStart('0');
    }

    [Tooltip("这个祭台对应的棋盘通关后，回到本场景时它自己消失（不再出现在原地）")]
    public bool hideAfterBoardCleared = false;

    [Tooltip("棋盘通关后换成这张图（留空则保留原来的白块）")]
    public Sprite brokenSprite;
    [Tooltip("通关后还能不能交互（推荐勾上，用于重进棋盘 / 看破碎描述）")]
    public bool interactableAfterClear = true;

    void Start()
    {
        if (hideAfterBoardCleared && !string.IsNullOrEmpty(boardEventId)
            && GameProgress.Ensure().IsEventCleared(boardEventId))
        {
            Debug.Log("[祭台] " + name + " 对应的 " + boardEventId + " 已通关，改为显示破碎态");
            ApplyBrokenVisual();
            StartCoroutine(ReturnIntro());
            StartOld();
            return;
        }

        StartCoroutine(ReturnIntro());
        StartOld();                       // 原来的初始化（done / 自动推断要投的人偶）
        if (autoStart) StartCoroutine(AutoRoutine());
    }

    System.Collections.IEnumerator AutoRoutine()
    {
        yield return new WaitForSeconds(0.4f);

        var progress = GameProgress.Ensure();
        if (done) yield break;
        if (!string.IsNullOrEmpty(requireClearedEventId) && !progress.IsEventCleared(requireClearedEventId)) yield break;
        string guardFlag = collectOnly
            ? (string.IsNullOrEmpty(collectItemId) ? doneFlag : "collect_" + collectItemId)
            : doneFlag;
        if (!string.IsNullOrEmpty(guardFlag) && progress.HasFlag(guardFlag)) yield break;

        if (giveBeforeDialogue && !string.IsNullOrEmpty(giveItemId))
        {
            progress.AddItem(giveItemId, Mathf.Max(1, giveCount), giveItemName);
            Toast("获得 " + (string.IsNullOrEmpty(giveItemName) ? giveItemId : giveItemName));
            yield return new WaitForSeconds(0.8f);
        }

        yield return Run(FindObjectOfType<ShelterPlayer>());
    }

    void StartOld()
    {
        // 场景里没填也能用：按要去的棋盘推断要投哪个人偶
        if (autoGuessRequiredItem && string.IsNullOrEmpty(requiredItemId))
        {
            var guess = GuessRequiredItem();
            if (!string.IsNullOrEmpty(guess))
            {
                requiredItemId = guess;
                Debug.Log("[祭台] " + name + " 按 " + targetScene + " 自动要求 " + requiredItemId);
            }
        }

        // 收集点不能和祭台共用 doneFlag（否则投过一次物，所有收集点都会被判成已收集）
        string myDoneFlag = collectOnly
            ? (string.IsNullOrEmpty(collectItemId) ? doneFlag : "collect_" + collectItemId)
            : doneFlag;
        done = !string.IsNullOrEmpty(myDoneFlag) && GameProgress.Ensure().HasFlag(myDoneFlag);
    }

    static bool loggedUpdateError;
    static EventAltar sPanelOwner;
    static bool sRunning;
    static readonly System.Collections.Generic.List<EventAltar> allAltars = new System.Collections.Generic.List<EventAltar>();

    void OnEnable() { if (!allAltars.Contains(this)) allAltars.Add(this); }
    void OnDisable() { allAltars.Remove(this); }

    // 投物成功后，把场上所有祭台的面板都关掉，避免两个祭台各开一份
    static void CloseAllPanels(EventAltar except)
    {
        foreach (var a in allAltars)
        {
            if (a == null) continue;
            a.offering = false;
            if (a.offerCanvas != null) { Destroy(a.offerCanvas.gameObject); a.offerCanvas = null; }
        }
    }   // 只允许一个祭台在演出（同一帧两个祭台都会读到空格）   // 同一时刻只允许一块祭台开面板

    void Update()
    {
        try
        {
            UpdateCore();
        }
        catch (System.Exception e)
        {
            if (!loggedUpdateError)
            {
                loggedUpdateError = true;
                Debug.LogError("[祭台] Update 异常（后续同名异常不再重复打印）：" + e);
            }
        }
    }

    void UpdateCore()
    {
        // 既不是收集点、也没有目标场景 → 这个祭台不参与任何交互（不抢空格、不弹面板）
        if (!collectOnly && string.IsNullOrEmpty(targetScene)) return;

        // 注意：sRunning 被异常吞掉时，这里兜底解锁，否则全场祭台都不响应
        if (sRunning && !busy) sRunning = false;

        // 面板永远优先：只要面板开着，就必须能按 W/S/空格/Esc，不受 done/Locked 影响
        // 面板主人已经没有任何面板在开 → 清掉，否则全场祭台都会被它永久挡死
        if (sPanelOwner != null && sPanelOwner != this)
        {
            bool ownerHasPanel = sPanelOwner.offering
                || (sPanelOwner.offerCanvas != null && sPanelOwner.offerCanvas.gameObject.activeSelf)
                || (sPanelOwner.choiceCanvas != null && sPanelOwner.choiceCanvas.gameObject.activeSelf);
            if (!ownerHasPanel) sPanelOwner = null;
        }
        if (sPanelOwner != null && sPanelOwner != this) return;   // 别的祭台面板开着，谁都不许抢
        if (offering || (offerCanvas != null && offerCanvas.gameObject.activeSelf)) { UpdateOffer(); return; }
        if (choiceCanvas != null && choiceCanvas.gameObject.activeSelf) { UpdateChoice(); return; }

        bool near = InRange();
        bool cleared = GameProgress.Ensure().IsEventCleared(boardEventId);

        // 收集点：走近就用屏幕中央提示，别再用脚底浮动字（它会被暗场压住）
        if (collectOnly)
        {
            if (near && !wasNear)
                CenterHint.Show(string.IsNullOrEmpty(collectLine) ? "空格  捡起" : collectLine, 2.5f);
            wasNear = near;
        }

        if (collectOnly && Time.frameCount % 90 == 0)
        {
            var dd = FindObjectOfType<TopDownPlayer>();
            var ss = FindObjectOfType<ShelterPlayer>();
            Vector2 who = dd != null ? (Vector2)dd.transform.position
                       : (ss != null ? (Vector2)ss.transform.position : Vector2.zero);
            Debug.Log("[收集点] " + name + " 位置=" + transform.position + " 玩家=" + who +
                      " 距离=" + Vector2.Distance(who, transform.position) +
                      " 阈值=" + (detectRadius + 1.1f) + " near=" + near +
                      " 激活=" + gameObject.activeSelf + " 锁=" + InputGate.Blocked +
                      " sRunning=" + sRunning + " busy=" + busy + " done=" + done);
        }

        // 献过东西之后，如果棋盘还没打完就不再多说；打完了走下面的「破碎的蛹」分支
        if (done && !cleared)
        {
            // 已经投过、但棋盘还没打通：靠近也要有提示，不然玩家不知道这里是什么
            MakeFloatText();
            floatText.text = string.IsNullOrEmpty(doneLine) ? approachLine : doneLine;
            if (collectOnly)
            {
                // 没完成前置事件时：不出字、也不能拿（silentWhileLocked 默认开）
                string needEv = !string.IsNullOrEmpty(collectRequireEventId) ? collectRequireEventId : requireClearedEventId;
                bool unlocked = string.IsNullOrEmpty(needEv) || GameProgress.Ensure().IsEventCleared(needEv);
                if (!unlocked)
                {
                    if (floatCanvas != null) floatCanvas.gameObject.SetActive(false);
                    return;
                }

                if (floatText != null) floatText.text = collectLine;
                if (floatCanvas != null) floatCanvas.gameObject.SetActive(near && !string.IsNullOrEmpty(collectLine));
                if (near && !busy && !sRunning && (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return)) && KeyGuard.TakeSpace())
                    Collect();
                return;
            }

            floatCanvas.gameObject.SetActive(near && !string.IsNullOrEmpty(floatText.text));

            // 投过但棋盘没打通：还能再按一次，重新走一遍投物（不用退出重进）
            if (near && !busy && !sRunning && (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return)) && KeyGuard.TakeSpace())
            {
                var p2 = NearestPlayer();
                if (p2 != null) BeginRun(p2);
            }
            return;
        }

        if (Locked())
        {
            LockMove(false);
            bool showLocked = near && !busy && !silentWhileLocked;   // 静默模式：靠近什么都不浮
            if (floatCanvas != null && floatCanvas.gameObject.activeSelf != showLocked)
                floatCanvas.gameObject.SetActive(showLocked);
            if (floatText != null && showLocked) floatText.text = lockedLine;
            return;
        }

        if (cleared)
        {
            LockMove(false);               // 通关之后随便走
            ApplyBrokenVisual();

            if (floatText != null && !string.IsNullOrEmpty(brokenTitle)) floatText.text = brokenTitle;

            bool canTouch = interactableAfterClear && near && !busy && !sRunning;
            if (floatCanvas != null && floatCanvas.gameObject.activeSelf != canTouch)
                floatCanvas.gameObject.SetActive(canTouch);

            if (canTouch && (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return)) && KeyGuard.TakeSpace())
            {
                if (allowReenterAfterClear) StartCoroutine(ReenterBoard());
                else StartCoroutine(RunBroken());
            }
            return;
        }

        if (near) LockMove(true);   // 没通关时：碰到祭台就不能再走，只能交互
        bool showApproach = near && !busy && (collectOnly ? true : showApproachLine);
        if (floatCanvas != null && floatCanvas.gameObject.activeSelf != showApproach)
        {
            if (floatCanvas != null) floatCanvas.gameObject.SetActive(showApproach);
            if (floatText != null)
            {
                // 收集点要明确告诉玩家按键，不然只有「查看」两个字看不出来
                floatText.text = collectOnly
                    ? (string.IsNullOrEmpty(collectLine) ? "空格  捡起" : collectLine)
                    : approachLine;
            }
            if (collectOnly && floatCanvas != null) floatCanvas.sortingOrder = 130;  // 压在暗场之上
        }

        // 收集点：空格 / 回车 / E 都能捡，按下时打一行日志方便排查
        if (collectOnly)
        {
            if (floatCanvas != null) floatCanvas.gameObject.SetActive(near);
            bool space = Input.GetKeyDown(KeyCode.Space) ||
                         Input.GetKeyDown(KeyCode.Return) ||
                         Input.GetKeyDown(KeyCode.KeypadEnter) ||
                         Input.GetKeyDown(KeyCode.E);
            if (near && space)
            {
                KeyGuard.TakeSpace();   // 标记本帧空格已用，不阻止自己
                Debug.Log("[收集点] 收到按键 " + name + " busy=" + busy + " sRunning=" + sRunning);
                if (!busy && !sRunning) Collect();
            }
            return;
        }

        if (near && !busy && !sRunning && !ShelterDialogue.IsOpen && Input.GetKeyDown(KeyCode.Space) && KeyGuard.TakeSpace())
        {
            BeginRun(FindObjectOfType<ShelterPlayer>());
        }
    }

    public override bool CanShowPrompt => !(Locked() && silentWhileLocked);

    public bool Locked()
    {
        if (string.IsNullOrEmpty(requireClearedEventId)) return false;
        return !GameProgress.Ensure().IsEventCleared(requireClearedEventId);
    }

    public override void Interact(ShelterPlayer player)
    {
        if (Locked())
        {
            if (!silentWhileLocked && ShelterHUD.Instance != null) Toast(lockedLine);
            return;
        }
        InteractBody(player);
    }

    void InteractBody(ShelterPlayer player)
    {
        if (busy || sRunning) return;
        if (!string.IsNullOrEmpty(boardEventId) && GameProgress.Ensure().IsEventCleared(boardEventId))
        {
            if (interactableAfterClear && allowReenterAfterClear && !string.IsNullOrEmpty(targetScene))
                StartCoroutine(ReenterBoard());
            return;
        }
        if (done) return;
        if (collectOnly) { Collect(); return; }
        BeginRun(player);
    }

    // Event_01 / Event_02 里没有 ShelterHUD，直接 Toast 会 NullReferenceException
    static void Toast(string msg)
    {
        if (string.IsNullOrEmpty(msg)) return;
        if (ShelterHUD.Instance != null) ShelterHUD.Instance.Toast(msg);
        else
        {
            // 事件关没有底部 HUD，改用屏幕中央的提示条，否则玩家什么都看不到
            CenterHint.Show(msg);
            Debug.Log("[祭台] " + msg);
        }
    }

    void Collect()
    {
        Debug.Log("[收集点] 开始收集 " + collectItemId + " / " + collectItemName);
        var gp = GameProgress.Ensure();
        gp.AddItem(collectItemId, 1, collectItemName);
        gp.SetFlag(string.IsNullOrEmpty(collectItemId) ? doneFlag : "collect_" + collectItemId);
        gp.Save();
        done = true;
        Toast("获得：" + collectItemName);
        Debug.Log("[收集点] 获得 " + collectItemId + "（" + collectItemName + "）");
        if (InventoryUI.Instance != null) InventoryUI.Instance.Refresh();
        gameObject.SetActive(false);          // 拿走就消失
    }

    /// <summary>同步占住"正在演出"，再启动协程 —— 否则两个祭台同一帧都会通过检查。</summary>
    void BeginRun(ShelterPlayer player)
    {
        if (sRunning) return;
        sRunning = true;
        StartCoroutine(Run(player));
    }

    IEnumerator Run(ShelterPlayer player)
    {
        if (collectOnly) { Collect(); yield break; }      // 纯收集点：永远不弹任何面板

        // 上一次异常退出的残留面板先关掉，否则会叠出"关不掉的投物面板"
        if (offerCanvas != null) offerCanvas.gameObject.SetActive(false);
        offering = false;
        if (choiceCanvas != null) choiceCanvas.gameObject.SetActive(false);

        busy = true;
        sRunning = true;
        InputGate.Blocked = true;
        if (player != null) player.InputEnabled = false;
        var top = FindObjectOfType<TopDownPlayer>();
        if (top != null) top.inputEnabled = false;

        yield return SayLines(lines);
        yield return null;

        // ---- 第一段选项（options 为空则用老 Option A/B；都没有就不选）----
        activeOptions = options;
        choiceIsLegacy = !(options != null && options.Length > 0);
        int optCount = (options != null && options.Length > 0) ? options.Length : CountLegacy();
        if (optCount > 0)
        {
            OpenChoice(options, optCount);
            while (choiceCanvas != null && choiceCanvas.gameObject.activeSelf) yield return null;
        }
        int picked = cursor;
        // 选中项的台词 / 后续选项 / 后续台词，全部递归执行
        if (options != null && picked >= 0 && picked < options.Length)
            yield return RunChain(options[picked]);

        yield return null;
        yield return null;
        yield return SayLines(afterLines);
        yield return null;

        if (skipOffer)
        {
            // 不投物，直接进棋盘
            if (!string.IsNullOrEmpty(doneFlag)) GameProgress.Ensure().SetFlag(doneFlag);
            done = true;
            Debug.Log($"[祭台] skipOffer -> 直接进入 {targetScene}");
            if (!string.IsNullOrEmpty(targetScene)) SceneFade.FadeTo(targetScene, 0.4f, 0.4f, 0.6f);
            yield break;
        }

        // ---- 收束对话之后的第二段选项（afterOptions 为空则直接投物）----
        if (afterOptions != null && afterOptions.Length > 0)
        {
            activeOptions = afterOptions;
            choiceIsLegacy = false;
            cursor = 0;
            OpenChoice(afterOptions, afterOptions.Length);
            while (choiceCanvas != null && choiceCanvas.gameObject.activeSelf) yield return null;
            int picked2 = cursor;
            var extra = PickLines(afterOptions, afterOptions.Length, picked2);
            if (extra != null && extra.Length > 0) yield return SayLines(extra);
            yield return null;
        }

        // ---- 投物 ----
                // ---- 收尾型：不给投物面板，直接给东西 / 回场景 ----
        if (skipOffer)
        {
            if (!string.IsNullOrEmpty(giveItemId) && !giveBeforeDialogue)
            {
                GameProgress.Ensure().AddItem(giveItemId, Mathf.Max(1, giveCount), giveItemName);
                Toast("获得 " + (string.IsNullOrEmpty(giveItemName) ? giveItemId : giveItemName));
            }
            if (!string.IsNullOrEmpty(giveItemId2))
            {
                GameProgress.Ensure().AddItem(giveItemId2, Mathf.Max(1, giveCount2), giveItemName2);
                Toast("获得 " + (string.IsNullOrEmpty(giveItemName2) ? giveItemId2 : giveItemName2));
            }
            if (!string.IsNullOrEmpty(doneFlag)) GameProgress.Ensure().SetFlag(doneFlag);
            done = true;
            busy = false;
            InputGate.Blocked = false;
            if (player != null) player.InputEnabled = true;
            if (top != null) top.inputEnabled = true;

            yield return new WaitForSeconds(1.0f);
            if (!string.IsNullOrEmpty(returnSceneAfter) && Application.CanStreamedLevelBeLoaded(returnSceneAfter))
                SceneFade.FadeTo(returnSceneAfter, 0.5f, 0.4f, 0.8f);
            yield break;
        }

bool offered = false;
        OpenOffer();
        while (offerCanvas != null && offerCanvas.gameObject.activeSelf) yield return null;
        offered = tookItem;
        Debug.Log("[祭台] 投物面板结束，offered=" + offered + " 目标场景=" + targetScene);

        sRunning = false;
        if (offered)
        {
            // 投对了就什么都不说，直接进棋盘（不要浮字、不要 Toast）
            yield return null;
            InputGate.Blocked = false;                 // 切场景前把输入放开，进去就能动
            if (player != null) player.InputEnabled = true;
            if (top != null) top.inputEnabled = true;
            GameProgress.Ensure().SetFlag(doneFlag);
            done = true;
            // 记下"回来时站在祭台旁边"，下一次进这个场景就不再回出生点
            GameProgress.SetReturnPoint((Vector2)transform.position + new Vector2(0.9f, 0f),
                                        UnityEngine.SceneManagement.SceneManager.GetActiveScene().name);
            Debug.Log("[祭台] 准备切场景 " + targetScene + " canLoad=" + Application.CanStreamedLevelBeLoaded(targetScene));
            SceneFade.FadeToForced(targetScene);
            yield break;
        }

        InputGate.Blocked = false;
        if (player != null) player.InputEnabled = true;
        var top2 = FindObjectOfType<TopDownPlayer>();
        if (top2 != null) top2.inputEnabled = true;
        busy = false;
    }

    IEnumerator SayLines(string[] list)
    {
        if (list == null || list.Length == 0) yield break;
        foreach (var line in list)
        {
            if (string.IsNullOrEmpty(line)) continue;
            SayOpen(line);
            armFrame = Time.frameCount + 2;
            while (Time.frameCount <= armFrame || !(Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return)))
                yield return null;
            SayClose();
            yield return null;
        }
    }

    IEnumerator ReturnIntro()
    {
        if (!playReturnLines) yield break;
        yield return new WaitForSeconds(0.6f);
        var gp = GameProgress.Ensure();
        if (!done || !gp.IsEventCleared(boardEventId)) yield break;
        string f = string.IsNullOrEmpty(returnDoneFlag) ? ("return_done_" + boardEventId) : returnDoneFlag;
        if (gp.HasFlag(f)) yield break;

        while (ShelterDialogue.IsOpen || InputGate.Blocked) yield return null;

        InputGate.Blocked = true;
        var p = FindObjectOfType<ShelterPlayer>();
        if (p != null) p.InputEnabled = false;
        var top = FindObjectOfType<TopDownPlayer>();
        if (top != null) top.inputEnabled = false;

        yield return SayLines(returnLines);

        if (!string.IsNullOrEmpty(giveItemId))
        {
            gp.AddItem(giveItemId, Mathf.Max(1, giveCount), giveItemName);
            Toast("获得 " + (string.IsNullOrEmpty(giveItemName) ? giveItemId : giveItemName));
        }
        if (!string.IsNullOrEmpty(giveItemId2))
        {
            gp.AddItem(giveItemId2, Mathf.Max(1, giveCount2), giveItemName2);
            Toast("获得 " + (string.IsNullOrEmpty(giveItemName2) ? giveItemId2 : giveItemName2));
        }

        if (returnChoices != null && returnChoices.Length > 0)
        {
            OpenChoiceFor(returnChoices, string.IsNullOrEmpty(returnChoiceTitle) ? "你要说什么？" : returnChoiceTitle);
            while (choiceCanvas != null && choiceCanvas.gameObject.activeSelf) yield return null;
            int pick = cursor;
            if (returnChoiceLines != null && returnChoiceLines.Length > 0 && pick < returnChoiceLines.Length)
                yield return SayLines(new string[] { returnChoiceLines[pick] });

            // 选项后跳场景（例如「回到第 0 层」）
            if (returnChoiceScenes != null && pick < returnChoiceScenes.Length && !string.IsNullOrEmpty(returnChoiceScenes[pick]))
            {
                string target = returnChoiceScenes[pick];
                gp.SetFlag(f);
                InputGate.Blocked = false;
                if (p != null) p.InputEnabled = true;
                if (top != null) top.inputEnabled = true;
                Debug.Log($"[祭台] 回来选项 {pick} -> 切场景 {target}");
                SceneFade.FadeTo(target, 0.4f, 0.4f, 0.6f);
                yield break;
            }
        }

        gp.SetFlag(f);

        // 回来对白结束后，如果填了 Return Scene After，就强制切回去
        if (!string.IsNullOrEmpty(returnSceneAfter) && Application.CanStreamedLevelBeLoaded(returnSceneAfter))
        {
            Debug.Log($"[祭台] 回来对白结束 -> 回 {returnSceneAfter}");
            yield return new WaitForSeconds(0.3f);
            SceneFade.FadeTo(returnSceneAfter, 0.4f, 0.4f, 0.6f);
            yield break;
        }

        InputGate.Blocked = false;
        if (p != null) p.InputEnabled = true;
        if (top != null) top.inputEnabled = true;
    }

    IEnumerator RunBroken()
    {
        busy = true;
        yield return SayLines(brokenLines);
        busy = false;
    }

    IEnumerator ReenterBoard()
    {
        busy = true;
        SayOpen(string.IsNullOrEmpty(reenterLine) ? "碎壳轻轻碰了一下，路又亮起来了。" : reenterLine);
        armFrame = Time.frameCount + 2;
        while (Time.frameCount <= armFrame || !(Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return)))
            yield return null;
        SayClose();
        yield return null;
        busy = false;
        if (!string.IsNullOrEmpty(targetScene)) RememberReturnPoint();
            SceneFade.FadeTo(targetScene, 0.4f, 0.3f, 0.6f);
    }

    void LockMove(bool lockIt)
    {
        var top = FindObjectOfType<TopDownPlayer>();
        if (top != null) top.inputEnabled = !lockIt;
        var sp = FindObjectOfType<ShelterPlayer>();
        if (sp != null) sp.InputEnabled = !lockIt;
    }

    void SayOpen(string line)
    {
        if (sayCanvas == null) BuildSay();
        saySpeaker.text = speaker;
        sayBody.text = line;
        sayCanvas.gameObject.SetActive(true);
    }

    void SayClose()
    {
        if (sayCanvas != null) sayCanvas.gameObject.SetActive(false);
    }

    void BuildSay()
    {
        sayCanvas = RuntimeUI.CreateCanvas("祭台对话", 320);
        var rt = (RectTransform)sayCanvas.transform;
        rt.sizeDelta = new Vector2(1920f, 1080f);

        var panel = RuntimeUI.Panel(sayCanvas.transform, "对话框",
            new Vector2(1360f, 240f), new Vector2(0f, -300f), new Color(0.04f, 0.05f, 0.07f, 1f));

        saySpeaker = RuntimeUI.Label(panel, "名字", "", 28, TextAnchor.UpperLeft,
            new Color(0.95f, 0.86f, 0.62f, 1f), UiFont(), new Vector2(1240f, 40f), new Vector2(0f, 78f));

        sayBody = RuntimeUI.Label(panel, "台词", "", 34, TextAnchor.UpperLeft,
            new Color(0.93f, 0.93f, 0.95f, 1f), UiFont(), new Vector2(1240f, 120f), new Vector2(0f, 0f));
        sayBody.lineSpacing = 1.2f;

        RuntimeUI.Label(panel, "提示", "空格 继续", 22, TextAnchor.LowerRight,
            new Color(0.6f, 0.62f, 0.66f, 1f), UiFont(), new Vector2(1240f, 34f), new Vector2(0f, -88f));

        sayCanvas.gameObject.SetActive(false);
    }

    // ---------------- 选项面板（任意项） ----------------
    int CountOptions(AltarOption[] arr)
    {
        if (arr != null && arr.Length > 0) return arr.Length;
        return 0;
    }

    int CountLegacy()
    {
        int n = 0;
        if (!string.IsNullOrEmpty(optionA)) n++;
        if (!string.IsNullOrEmpty(optionB)) n++;
        return n;
    }

    string OptionText(AltarOption[] arr, int i)
    {
        if (arr != null && arr.Length > 0 && arr[i].lines != null && arr[i].lines.Length > 0) return arr[i].lines[0];
        return i == 0 ? optionA : optionB;
    }

    string[] PickLines(AltarOption[] arr, int count, int idx)
    {
        if (arr != null && arr.Length > 0)
        {
            var ls = arr[Mathf.Clamp(idx, 0, arr.Length - 1)].lines;
            if (ls == null || ls.Length <= 1) return new string[0];   // 第一行当选项文字用掉了
            var rest = new string[ls.Length - 1];
            System.Array.Copy(ls, 1, rest, 0, rest.Length);
            return rest;
        }
        if (count <= 0) return replyA;
        return idx == 0 ? replyA : replyB;
    }

    // 用纯文本选项复用同一套选择面板
    void OpenChoiceFor(string[] texts, string title)
    {
        var arr = new AltarOption[texts.Length];
        for (int i = 0; i < texts.Length; i++) arr[i] = new AltarOption { lines = new[] { texts[i] } };
        choiceTitleOverride = title;
        OpenChoice(arr, Mathf.Min(texts.Length, optionRows.Count > 0 ? optionRows.Count : texts.Length));
    }

    IEnumerator RunChain(AltarOption opt)
    {
        if (opt == null) yield break;

        // 第 0 行是按钮上的字，已经显示在选项上了，这里从第 1 行开始念
        if (opt.lines != null && opt.lines.Length > 1)
        {
            var body = new string[opt.lines.Length - 1];
            System.Array.Copy(opt.lines, 1, body, 0, body.Length);
            yield return SayLines(body);
        }

        // 先念「选完这一项之后」的台词，再弹下一层选项
        if (opt.nextLines != null && opt.nextLines.Length > 0) yield return SayLines(opt.nextLines);

        if (opt.nextOptions != null && opt.nextOptions.Length > 0)
        {
            choiceTitleOverride = string.IsNullOrEmpty(opt.nextTitle) ? "" : opt.nextTitle;
            OpenChoice(opt.nextOptions, opt.nextOptions.Length);
            while (choiceCanvas != null && choiceCanvas.gameObject.activeSelf) yield return null;
            int pick = Mathf.Clamp(cursor, 0, opt.nextOptions.Length - 1);
            yield return RunChain(opt.nextOptions[pick]);
        }
    }

    void OpenChoice(AltarOption[] arr, int count)
    {
        if (collectOnly) return;

        sPanelOwner = this;
        AnyPanelOpen = true;
        if (choiceCanvas == null) BuildChoice(count);
        string wantTitle = string.IsNullOrEmpty(choiceTitleOverride) ? choiceTitle : choiceTitleOverride;
        bool hasTitle = !string.IsNullOrEmpty(wantTitle);
        choiceTitleText.text = hasTitle ? wantTitle : "";
        choiceTitleText.gameObject.SetActive(hasTitle);
        choiceTitleOverride = null;
        for (int i = 0; i < optionRows.Count; i++)
        {
            bool on = i < count;
            optionRows[i].gameObject.SetActive(on);
            if (on) optionRows[i].text = "   " + OptionText(arr, i);
        }
        cursor = 0;
        armFrame = Time.frameCount + 2;
        choiceCanvas.gameObject.SetActive(true);
        RefreshChoice();
    }

    void UpdateChoice()
    {
        if (Time.frameCount <= armFrame) return;
        int count = activeOptions != null && activeOptions.Length > 0 ? activeOptions.Length : (choiceIsLegacy ? CountLegacy() : 0);
        if (count <= 0) { choiceCanvas.gameObject.SetActive(false); return; }
        if (Input.GetKeyDown(KeyCode.W) || Input.GetKeyDown(KeyCode.UpArrow)) { cursor = (cursor - 1 + count) % count; RefreshChoice(); }
        if (Input.GetKeyDown(KeyCode.S) || Input.GetKeyDown(KeyCode.DownArrow)) { cursor = (cursor + 1) % count; RefreshChoice(); }
        if (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return))
        {
            choiceCanvas.gameObject.SetActive(false);
        }
    }

    void RefreshChoice()
    {
        for (int i = 0; i < optionRows.Count; i++)
        {
            optionRows[i].color = i == cursor ? new Color(1f, 0.88f, 0.55f, 1f) : new Color(0.75f, 0.76f, 0.78f, 1f);
        }
    }

    // ---------------- 投物面板 ----------------
    void RememberReturnPoint()
    {
        // 记住"从棋盘回来时站在哪"：祭台前方一点，避免和祭台重叠
        var here = transform.position + Vector3.right * 0.9f;
        BoardSession.SetReturn(here);   // 走 BoardSession，TopDownPlayer/出生点 都认它
        PlayerPrefs.SetString("ret.scene", gameObject.scene.name);
        PlayerPrefs.SetFloat("ret.x", here.x);
        PlayerPrefs.SetFloat("ret.y", here.y);
        PlayerPrefs.Save();
        Debug.Log($"[祭台] 记住返回点 {gameObject.scene.name} @ ({here.x:0.00},{here.y:0.00})");
    }

    void OpenOffer()
    {
        if (collectOnly) return;

        sPanelOwner = this;
        OpenOfferBody();
    }

    void OpenOfferBody()
    {
        AnyPanelOpen = true;
        if (offerCanvas == null) BuildOffer();
        RebuildPickList();
        Debug.Log("[祭台] " + gameObject.name + " 需要 " + GuessRequiredItem()
                  + "（" + GameProgress.Ensure().ItemName(GuessRequiredItem()) + "），背包有 " + pickIds.Count + " 件");

        offerTitleText.text = offerTitle;
        offerHintText.text = offerHint;
        for (int i = 0; i < offerRows.Count; i++)
        {
            bool on = i < pickNames.Count;
            offerRows[i].gameObject.SetActive(on);
            if (on) offerRows[i].text = (i == cursor ? "  ▶ " : "     ") + pickNames[i];
        }

        if (pickNames.Count == 0)
        {
            offerTitleText.text = offerTitle + "　（" + emptyBagText + "）";
        }

        cursor = pickNames.Count > 0 ? 0 : -1;   // 默认选中第一件，空格直接放它
        tookItem = false;
        offering = true;
        armFrame = Time.frameCount + 1;
        offerCanvas.gameObject.SetActive(true);
        RefreshOffer();

        Toast(pickNames.Count > 0
                ? "空格 放上去　·　W / S 换一件　·　Esc 离开"
                : (emptyBagText ?? "背包里没有东西"));
    }


    /// <summary>把背包里第 index 件东西放上石台；成功返回 true。</summary>

    /// <summary>item_doll_1 与 item_relic_1 视为同一件人偶：比较结尾编号。</summary>
    static bool SameDoll(string a, string b)
    {
        if (a == b) return true;
        if (string.IsNullOrEmpty(a) || string.IsNullOrEmpty(b)) return false;
        string da = System.Text.RegularExpressions.Regex.Match(a, "(\\d+)$").Value;
        string db = System.Text.RegularExpressions.Regex.Match(b, "(\\d+)$").Value;
        if (da.Length == 0 || db.Length == 0) return false;
        bool aDoll = a.Contains("doll") || a.Contains("relic");
        bool bDoll = b.Contains("doll") || b.Contains("relic");
        return aDoll && bDoll && da == db;
    }

    public bool TryPlace(string id)
    {
        if (collectOnly) { Debug.Log("[祭台] 这是收集点，不接受投物"); return false; }
        if (string.IsNullOrEmpty(targetScene))
        {
            Debug.Log("[祭台] " + gameObject.name + " 没有目标场景，不参与投物");
            Toast("这里不需要投入东西。");
            return false;
        }
        if (string.IsNullOrEmpty(id)) return false;
        string need = GuessRequiredItem();
        bool rightOne = string.IsNullOrEmpty(need) || id == need;   // 严格按 Inspector 里填的 Required Item Id

        if (!rightOne)
        {
            Toast(wrongItemText);
            Debug.Log("[祭台] 投入的不是它要的：" + id + "（要 " + need + "）");
            return false;
        }

        var gp = GameProgress.Ensure();
        string name = gp.ItemName(id);
        var sprite = ItemIcons.Load(id);

        // 人偶嵌进石台后从背包消失（棋盘里用的是 BoardSession 传过去的外观）
        gp.RemoveItem(id, 1);
        gp.Save();
        tookItem = true;

        BoardSession.Set(id, name, sprite);
        Debug.Log("[祭台] 放上 " + id + "（" + name + "），背包剩 " + gp.ItemCount(id) + " 件");
        Toast("放上去了：" + name);

        // 关键：先把"切场景"这一步做掉——面板/UI 万一抛异常也不能挡住传送
        if (!collectOnly && !string.IsNullOrEmpty(targetScene))
        {
            done = true;
            if (!string.IsNullOrEmpty(doneFlag)) gp.SetFlag(doneFlag);
            GameProgress.SetReturnPoint((Vector2)transform.position + new Vector2(0.9f, 0f),
                                        UnityEngine.SceneManagement.SceneManager.GetActiveScene().name);
            InputGate.Blocked = false;
            var pp = FindObjectOfType<ShelterPlayer>();
            if (pp != null) { pp.InputEnabled = true; pp.AutoMove = 0f; }
            var tt = FindObjectOfType<TopDownPlayer>();
            if (tt != null) tt.inputEnabled = true;
            Debug.Log("[祭台] TryPlace 内强制切场景 " + targetScene);
            SceneFade.FadeToForced(targetScene);
        }

        // UI 收尾放在最后，并且吃掉异常：界面问题不能让"进棋盘"失败
        try
        {
            if (InventoryUI.Instance != null) InventoryUI.Instance.Refresh();
            if (!collectOnly)
            {
                cursor = -1;
                offering = false;             // 协程里的 while (offering) 立刻结束
                CloseOffer();
                CloseAllPanels(this);
                Debug.Log("[祭台] 投物成功 → 已关闭所有面板");
            }
        }
        catch (System.Exception e)
        {
            Debug.LogError("[祭台] 收尾时出错（已忽略，不影响传送）：" + e);
        }
        return true;
    }

    /// <summary>调试：直接打开投物面板并放上第 index 件（-altartest 用）。</summary>
    public void DebugOffer(int index)
    {
        RebuildPickList();
        Debug.Log("[祭台调试] 用 " + gameObject.name + " collect=" + collectOnly + " target=" + targetScene + " | 背包 " + pickIds.Count + " 件：" + string.Join(",", pickIds));
        if (pickIds.Count == 0) return;
        int i = Mathf.Clamp(index, 0, pickIds.Count - 1);
        bool ok = TryPlace(pickIds[i]);
        Debug.Log("[祭台调试] 放入 " + pickIds[i] + " 结果=" + ok);
        if (ok)
        {
            GameProgress.Ensure().SetFlag(doneFlag);
            done = true;
            if (SceneFade.Busy == false) RememberReturnPoint();
            SceneFade.FadeTo(targetScene, 0.4f, 0.3f, 0.6f);
        }
    }

    void RebuildPickList()
    {
        pickIds.Clear(); pickNames.Clear();
        var prog = GameProgress.Ensure();
        if (prog == null) return;
        foreach (var kv in prog.Items)
        {
            pickIds.Add(kv.Key);
            pickNames.Add(prog.ItemName(kv.Key) + "  ×" + kv.Value);
        }
    }

    void UpdateOffer()
    {
        if (Time.frameCount <= armFrame) return;
        if (pickNames.Count == 0)
        {
            if (Input.GetKeyDown(KeyCode.Space) && ShelterHUD.Instance != null) Toast(emptyBagText);
            if (Input.GetKeyDown(KeyCode.Escape)) { CloseOffer(); }
            return;
        }
        if (Input.GetKeyDown(KeyCode.W) || Input.GetKeyDown(KeyCode.UpArrow)) { cursor = (cursor <= 0) ? pickNames.Count - 1 : cursor - 1; RefreshOffer(); }
        if (Input.GetKeyDown(KeyCode.S) || Input.GetKeyDown(KeyCode.DownArrow)) { cursor = (cursor + 1) % pickNames.Count; RefreshOffer(); }
        if (Input.GetKeyDown(KeyCode.Escape)) { cursor = -1; CloseOffer(); return; }
        if (Input.GetKeyDown(KeyCode.Space))
        {
            int idx = cursor >= 0 ? cursor : 0;
            Debug.Log("[祭台] 空格确认 idx=" + idx + " 背包里可选 " + pickIds.Count + " 件");
            if (pickIds.Count > idx)
            {
                if (!TryPlace(pickIds[idx]))
                {
                    Debug.Log("[祭台] 放入失败，面板保持打开（等玩家换一件或 Esc 取消）");
                    cursor = -1;
                    return;
                }
            }
            cursor = -1;
            CloseOffer();          // 放上去就关面板，跟不跟 Esc 无关
            Debug.Log("[祭台] 已关闭投物面板，准备切场景 " + targetScene);

            // 直接在这里切场景：不再等协程，避免"面板关了但没走"的任何可能
            if (!string.IsNullOrEmpty(targetScene) && !SceneFade.Busy)
            {
                InputGate.Blocked = false;
                var pl = FindObjectOfType<ShelterPlayer>();
                if (pl != null) { pl.InputEnabled = true; pl.AutoMove = 0f; }
                var td = FindObjectOfType<TopDownPlayer>();
                if (td != null) td.inputEnabled = true;
                GameProgress.Ensure().SetFlag(doneFlag);
                done = true;
                GameProgress.SetReturnPoint((Vector2)transform.position + new Vector2(0.9f, 0f),
                                            UnityEngine.SceneManagement.SceneManager.GetActiveScene().name);
                Debug.Log("[祭台] 面板内直接切场景 " + targetScene);
                SceneFade.FadeToForced(targetScene);
            }
        }
    }

    void CloseOffer()
    {
        if (sPanelOwner == this) sPanelOwner = null;
        AnyPanelOpen = false;
        offering = false;
        if (offerCanvas != null) { Destroy(offerCanvas.gameObject); offerCanvas = null; }
        if (choiceCanvas != null) { Destroy(choiceCanvas.gameObject); choiceCanvas = null; }
    }

    int offerScroll;

    void RefreshOffer()
    {
        int visible = Mathf.Min(offerRows.Count, 7);
        if (cursor < offerScroll) offerScroll = cursor;
        if (cursor >= offerScroll + visible) offerScroll = cursor - visible + 1;
        if (offerScroll > Mathf.Max(0, pickNames.Count - visible)) offerScroll = Mathf.Max(0, pickNames.Count - visible);
        if (offerScroll < 0) offerScroll = 0;

        for (int i = 0; i < offerRows.Count; i++)
        {
            int j = offerScroll + i;
            if (i >= visible || j >= pickNames.Count)
            {
                offerRows[i].gameObject.SetActive(false);
                continue;
            }
            offerRows[i].gameObject.SetActive(true);
            bool on = j == cursor;
            offerRows[i].color = on ? new Color(1f, 0.88f, 0.55f, 1f) : new Color(0.78f, 0.79f, 0.82f, 1f);
            offerRows[i].text = (on ? "  ▶ " : "     ") + pickNames[j];
        }
    }

    // ---------------- 搭 UI ----------------
    void MakeVisual()
    {
        if (visual != null) return;
        var root = new GameObject("图");
        root.transform.SetParent(transform, false);
        root.transform.localPosition = new Vector3(0f, size.y * 0.5f, 0f);
        visual = root.transform;

        var g = new GameObject("光");
        g.transform.SetParent(visual, false);
        glow = g.AddComponent<SpriteRenderer>();
        glow.sprite = GlowSprite();
        glow.color = glowColor;
        glow.sortingOrder = 4;
        g.transform.localScale = new Vector3(size.x * 2.2f, size.y * 2.2f, 1f);

        var b = new GameObject("台");
            b.SetActive(showBody);
        b.transform.SetParent(visual, false);
        body = b.AddComponent<SpriteRenderer>();
        body.sprite = WhiteSprite();
        body.color = bodyColor;
        body.sortingOrder = 5;
        b.transform.localScale = new Vector3(size.x, size.y, 1f);
    }

    /// <summary>把祭台换成"破碎态"贴图（幂等）。场景里 size 常被设成 0，这里顺手把缩放还原。</summary>
    void ApplyBrokenVisual()
    {
        if (brokenVisualApplied) return;
        brokenVisualApplied = true;
        if (brokenSprite == null) return;
        MakeVisual();
        if (body == null) return;
        body.sprite = brokenSprite;
        body.color = Color.white;
        body.transform.localScale = Vector3.one;
        body.gameObject.SetActive(true);
        if (visual != null) visual.localPosition = new Vector3(0f, size.y * 0.5f, 0f);
        if (glow != null) glow.color = new Color(glowColor.r, glowColor.g, glowColor.b, glowColor.a * 0.5f);
    }

    void MakeFloatText()
    {
        if (floatCanvas != null) return;
        // 屏幕下方固定位置（和底部提示条同一层），Overlay 画布最稳，不会被场景贴图盖住
        floatCanvas = RuntimeUI.CreateCanvas("祭台浮字", 96);
        var rt = (RectTransform)floatCanvas.transform;
        rt.sizeDelta = new Vector2(1920f, 1080f);

        floatText = RuntimeUI.Label(floatCanvas.transform, "字", "", floatFontSize, TextAnchor.MiddleCenter,
            floatTextColor, UiFont(), new Vector2(1500f, 220f), new Vector2(0f, -250f));
        floatText.lineSpacing = 1.25f;

        var shadow = floatText.gameObject.AddComponent<Shadow>();
        shadow.effectColor = new Color(0f, 0f, 0f, 0.9f);
        shadow.effectDistance = new Vector2(2f, -2f);

        floatCanvas.gameObject.SetActive(false);
    }

    ShelterPlayer NearestPlayer()
    {
        var p = FindObjectOfType<ShelterPlayer>();
        if (p != null)
        {
            float d1 = Vector2.Distance(p.transform.position, transform.position);
            if (d1 <= detectRadius + 1.1f) return p;
        }
        var top = FindObjectOfType<TopDownPlayer>();
        if (top != null)
        {
            float d2 = Vector2.Distance(top.transform.position, transform.position);
            if (d2 <= detectRadius + 1.1f) return null; // 俯视关卡里用 below 的 InRange 判断
        }
        return null;
    }

    bool InRange()
    {
        var p = FindObjectOfType<ShelterPlayer>();
        if (p != null && Vector2.Distance(p.transform.position, transform.position) <= detectRadius + 1.1f) return true;
        var top = FindObjectOfType<TopDownPlayer>();
        if (top != null && Vector2.Distance(top.transform.position, transform.position) <= detectRadius + 1.1f) return true;
        return false;
    }

    void BuildChoice(int count)
    {
        if (count < 1) count = 1;
        choiceCanvas = RuntimeUI.CreateCanvas("祭台选项", 300);
        float h = 170f + count * 62f;
        choicePanel = RuntimeUI.Panel(choiceCanvas.transform, "底板",
            new Vector2(900f, h), new Vector2(0f, -170f), new Color(0.04f, 0.05f, 0.07f, 1f));
        float titleY = h * 0.5f - 45f;
        choiceTitleText = RuntimeUI.Label(choicePanel, "标题", "", 34, TextAnchor.MiddleCenter,
            new Color(0.95f, 0.90f, 0.78f, 1f), UiFont(), new Vector2(700f, 60f), new Vector2(0f, titleY));
        optionRows.Clear();
        float firstY = titleY - 62f;
        for (int i = 0; i < count; i++)
        {
            var row = RuntimeUI.Label(choicePanel, "选项_" + i, "", 32, TextAnchor.MiddleLeft,
                new Color(0.78f, 0.79f, 0.82f, 1f), UiFont(), new Vector2(660f, 56f), new Vector2(0f, firstY - i * 62f));
            optionRows.Add(row);
            {
                var btn = row.gameObject.AddComponent<UnityEngine.UI.Button>();
                btn.targetGraphic = row;
                var colors = btn.colors;
                colors.normalColor = new Color(0.78f, 0.79f, 0.82f, 1f);
                colors.highlightedColor = new Color(1f, 0.88f, 0.55f, 1f);
                colors.pressedColor = new Color(1f, 0.75f, 0.35f, 1f);
                colors.selectedColor = new Color(1f, 0.92f, 0.70f, 1f);
                btn.colors = colors;
                int captured = i;
                btn.onClick.AddListener(() => ChooseByClick(captured));
            }
        }
        RuntimeUI.Label(choicePanel, "提示", "W / S 选择　空格 确定", 22, TextAnchor.MiddleCenter,
            new Color(0.6f, 0.62f, 0.66f, 1f), UiFont(), new Vector2(700f, 40f), new Vector2(0f, -h * 0.5f + 34f));
        choiceCanvas.gameObject.SetActive(false);
        AnyPanelOpen = false;
    }

    // 鼠标点选项：等同于 W/S 移到它 + 空格
    void ChooseByClick(int i)
    {
        cursor = i;
        if (choiceCanvas != null) choiceCanvas.gameObject.SetActive(false);
        Debug.Log("[祭台] 鼠标选了第 " + (i + 1) + " 项");
    }

    void BuildOffer()
    {
        offerCanvas = RuntimeUI.CreateCanvas("祭台投入", 310);
        offerPanel = RuntimeUI.Panel(offerCanvas.transform, "底板",
            new Vector2(880f, 560f), new Vector2(0f, -60f), new Color(0.04f, 0.05f, 0.07f, 1f));
        offerTitleText = RuntimeUI.Label(offerPanel, "标题", "", 32, TextAnchor.MiddleCenter,
            new Color(0.95f, 0.90f, 0.78f, 1f), UiFont(), new Vector2(700f, 56f), new Vector2(0f, 210f));
        offerHintText = RuntimeUI.Label(offerPanel, "提示", "", 22, TextAnchor.MiddleCenter,
            new Color(0.6f, 0.62f, 0.66f, 1f), UiFont(), new Vector2(700f, 40f), new Vector2(0f, -215f));
        offerRows.Clear();
        for (int i = 0; i < 8; i++)
        {
            var row = RuntimeUI.Label(offerPanel, "物品_" + i, "", 30, TextAnchor.MiddleLeft,
                new Color(0.78f, 0.79f, 0.82f, 1f), UiFont(), new Vector2(640f, 48f), new Vector2(0f, 150f - i * 46f));
            offerRows.Add(row);
            {
                var obtn = row.gameObject.AddComponent<UnityEngine.UI.Button>();
                obtn.targetGraphic = row;
                var oc = obtn.colors;
                oc.normalColor = new Color(0.78f, 0.79f, 0.82f, 1f);
                oc.highlightedColor = new Color(1f, 0.88f, 0.55f, 1f);
                obtn.colors = oc;
                int oi = i;
                obtn.onClick.AddListener(() => OfferByClick(oi));
            }
        }
        offerCanvas.gameObject.SetActive(false);
    }

    void OfferByClick(int i)
    {
        if (i < 0 || i >= pickIds.Count) return;
        cursor = i;
        if (!TryPlace(pickIds[i])) { cursor = -1; return; }
        cursor = -1;
        CloseOffer();
    }

    static Font UiFont()
    {
        if (fontCache != null) return fontCache;
        fontCache = Resources.Load<Font>("Fonts/SimHei");
        if (fontCache == null) fontCache = UnityEngine.Font.CreateDynamicFontFromOSFont("SimHei", 40);
        return fontCache;
    }

    static Sprite WhiteSprite()
    {
        if (whiteSprite != null) return whiteSprite;
        var tex = new Texture2D(4, 4, TextureFormat.RGBA32, false);
        var px = new Color32[16];
        for (int i = 0; i < px.Length; i++) px[i] = new Color32(255, 255, 255, 255);
        tex.SetPixels32(px); tex.Apply(); tex.filterMode = FilterMode.Bilinear;
        whiteSprite = Sprite.Create(tex, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 4f, 0, SpriteMeshType.FullRect);
        return whiteSprite;
    }

    static Sprite GlowSprite()
    {
        const int N = 64;
        var tex = new Texture2D(N, N, TextureFormat.RGBA32, false);
        var px = new Color32[N * N];
        for (int y = 0; y < N; y++)
            for (int x = 0; x < N; x++)
            {
                float nx = (x + 0.5f) / N * 2f - 1f;
                float ny = (y + 0.5f) / N * 2f - 1f;
                float d = Mathf.Sqrt(nx * nx + ny * ny);
                float a = Mathf.Clamp01(1f - d);
                a = a * a;
                px[y * N + x] = new Color32(255, 255, 255, (byte)(a * 255f));
            }
        tex.SetPixels32(px); tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, N, N), new Vector2(0.5f, 0.5f), N, 0, SpriteMeshType.FullRect);
    }
}
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 能「一次说好几句、让你选」的 NPC。
/// 按交互键打开选项 → W/S 选 → 空格确定 → 播放这句对应的台词。
/// Options 留空时退化成只说 Talk Lines。
/// </summary>
public class ChoiceNpc : InteractableBase
{
    [System.Serializable]
    public class Option
    {
        [Tooltip("选项上显示的文字")]
        public string text = "选项";

        [Tooltip("选这一项之后说的话（一行一句）")]
        [TextArea(1, 4)]
        public string[] lines = new string[0];

        [Tooltip("可选：背包里要有这个物品才会出现这个选项。留空 = 一直有")]
        public string requiresItemId = "";
    }

    [Tooltip("对话框左上角的名字")]
    public string speaker = "白发少女";

    [Tooltip("没有选项时直接说的话")]
    [TextArea(1, 4)]
    public string[] talkLines = new string[0];

    [Tooltip("W/S 选择的选项；requiresItemId 可以用来做「要带着某样东西才有的选项」")]
    public Option[] options = new Option[0];

    [Tooltip("界面用的字体（一般不用改）")]
    public Font font;

    [Tooltip("说完话之后，屏幕中间出的那行大字（留空不出）")]
    public string afterTalkHint = "";

    [Tooltip("非空时：这个事件通关之前，她不理你（填 event_02）。留空 = 一开始就能说话")]
    public string requireEventId = "";

    [Tooltip("事件没通关时按交互键的提示")]
    public string lockedToast = "她还没打算和你说话。";

    [Tooltip("和她说上话之后打一个标记（给门/通道当解锁条件用），留空 = 不打")]
    public string setFlagOnTalk = "";

    [Header("说完话之后：按顺序进教学关（留空 = 这一关不存在/跳过）")]
    [Tooltip("第一条教学：只在她还没教过你的时候进（tut01_done 之前）")]
    public string tutorialScene = "Board_Tutorial_01";
    [Tooltip("第二条教学：教完第一关、回第0层再找她时进")]
    public string tutorialScene2 = "Board_Tutorial_02";
    [Tooltip("第三条教学（有就填，没有留空）")]
    public string tutorialScene3 = "";

    [Header("第一关做完之后，再找她说的台词（留空就用 Talk Lines）")]
    [TextArea(1, 4)]
    public string[] talkLinesAfterTut01 = new string[0];

    [Header("第二关做完之后，再找她说的台词（留空就用 Talk Lines）")]
    [TextArea(1, 4)]
    public string[] talkLinesAfterTut02 = new string[0];

    [Header("三个教学都做完后，再和她说话给的东西")]
    public string[] rewardItemIds = new string[0];
    [Tooltip("和 rewardItemIds 一一对应的显示名字；留空就用「人偶 N」")]
    public string[] rewardItemNames = new string[0];
    public string rewardToast = "拿到了三个人偶";

    [Tooltip("完成这个标记后就消失（教学都做完默认 tut02_done；留空=永不消失）")]
    public string hideAfterFlag = "tut02_done";
    [Tooltip("给完三个人偶后写入的标记；有它就不再来")]
    public string giftDoneFlag = "npc_gifted";

    void Start()
    {
        CheckHide();
        InvokeRepeating("CheckHide", 0.5f, 0.5f);   // 不用 Update，避免和已有的 Update 冲突
    }


    void CheckHide()
    {
        if (!gameObject.activeSelf) return;

        var gp = GameProgress.Ensure();
        bool ev1 = gp.IsEventCleared("event_01");
        bool ev2 = gp.IsEventCleared("event_02");
        bool gifted = gp.HasFlag(giftDoneFlag);

        // 事件一通关后她就走了；给完东西也走；事件二通关同样算
        if (ev1 || ev2 || gifted)
        {
            Debug.Log("[NPC] 已完成（ev1=" + ev1 + " ev2=" + ev2 + " gifted=" + gifted + "），NPC 退场");
            gameObject.SetActive(false);
        }
    }


    [Tooltip("不依赖交互器：站在这个距离内按空格也能对话（兜底）")]
    public float fallbackRadius = 3f;
    float lastFallbackTime = -1f;

    void Update()
    {
        // 兜底触发：交互器找不到目标（LayerMask/Collider 出问题）时，NPC 仍然能对话
        if (InputGate.Blocked || ShelterDialogue.IsOpen) return;
        if (Time.time - lastFallbackTime < 0.3f) return;
        var player = FindObjectOfType<ShelterPlayer>();
        if (player == null) return;
        if (Vector2.Distance(player.transform.position, transform.position) > fallbackRadius) return;
        if (Input.GetKeyDown(KeyCode.Space)) { lastFallbackTime = Time.time; Interact(player); }
    }

    public override void Interact(ShelterPlayer player)
    {
        if (!string.IsNullOrEmpty(requireEventId)
            && !GameProgress.Ensure().IsEventCleared(requireEventId))
        {
            if (ShelterHUD.Instance != null) ShelterHUD.Instance.Toast(lockedToast);
            else Debug.Log("[NPC] " + lockedToast);
            return;
        }

        // 没有选项时直接说当前阶段的台词（不然会弹一个空面板，按空格没反应）
        var list = Available();
        if (list.Count == 0) { Say(LinesForStage()); return; }

        ChoiceUI.Open(this, font);
    }

    /// <summary>0 = 还没做教学一；1 = 做完一没做二；2 = 做完二没做三；3 = 全做完。</summary>
    public int Stage()
    {
        var p = GameProgress.Ensure();
        if (!p.HasFlag("tut01_done")) return 0;
        if (!p.HasFlag("tut02_done")) return 1;
        if (!p.HasFlag("tut03_done")) return 2;
        return 3;
    }

    /// <summary>按阶段挑台词：过了一关就说「下一段」的话。</summary>
    public string[] LinesForStage()
    {
        int stage = Stage();
        if (stage == 1 && talkLinesAfterTut01 != null && talkLinesAfterTut01.Length > 0)
            return talkLinesAfterTut01;
        if (stage == 2 && talkLinesAfterTut02 != null && talkLinesAfterTut02.Length > 0)
            return talkLinesAfterTut02;
        return talkLines;
    }

    public string SceneForStage()
    {
        switch (Stage())
        {
            case 0: return tutorialScene;
            case 1: return tutorialScene2;
            case 2: return tutorialScene3;
            default: return "";
        }
    }

    public List<Option> Available()
    {
        var list = new List<Option>();
        var progress = GameProgress.Ensure();
        for (int i = 0; i < options.Length; i++)
        {
            var o = options[i];
            if (o == null) continue;
            if (!string.IsNullOrEmpty(o.requiresItemId) && progress.ItemCount(o.requiresItemId) <= 0) continue;
            list.Add(o);
        }
        return list;
    }

    void MarkTalked()
    {
        if (string.IsNullOrEmpty(setFlagOnTalk)) return;
        var progress = GameProgress.Ensure();
        if (progress != null) progress.SetFlag(setFlagOnTalk);
    }

    public void Say(string[] lines)
    {
        var fallback = LinesForStage();
        var use = (lines != null && lines.Length > 0) ? lines
                : (fallback != null && fallback.Length > 0 ? fallback : talkLines);
        if (use == null || use.Length == 0)
        {
            if (ShelterHUD.Instance != null) ShelterHUD.Instance.Toast("（还没填文字）");
            return;
        }

        if (ShelterDialogue.Instance != null) ShelterDialogue.Instance.Show(speaker, use);
        else Debug.Log(speaker + "：" + string.Join(" / ", use));

        MarkTalked();   // 说过话就记一笔，二层的通道靠这个解锁

        StartCoroutine(HintAfterDialogue());
    }

    /// <summary>等对话关掉之后，屏幕中间出那行大字，然后决定：进教学关 / 发奖励。</summary>
    IEnumerator HintAfterDialogue()
    {
        yield return null;
        while (ShelterDialogue.IsOpen) yield return null;

        yield return new WaitForSecondsRealtime(0.25f);
        if (!string.IsNullOrEmpty(afterTalkHint)) CenterHint.Show(afterTalkHint);

        var progress = GameProgress.Ensure();
        int stage = Stage();

        // 三个教学都做完了 → 给三个人偶
        if (stage >= 3 && !progress.HasFlag("npc_reward_given"))
        {
            for (int i = 0; i < rewardItemIds.Length; i++)
            {
                if (string.IsNullOrEmpty(rewardItemIds[i])) continue;
                string dn = (rewardItemNames != null && i < rewardItemNames.Length && !string.IsNullOrEmpty(rewardItemNames[i]))
                    ? rewardItemNames[i] : ("人偶 " + (i + 1));
                progress.AddItem(rewardItemIds[i], 1, dn);
            }
            GameProgress.Ensure().SetFlag(giftDoneFlag);   // 给完东西 → 她就不再出现
            progress.SetFlag("npc_reward_given");
            if (ShelterHUD.Instance != null) ShelterHUD.Instance.Toast(rewardToast);
            else Debug.Log("[NPC] " + rewardToast);
            yield break;
        }

        // 还没教完 → 进这一阶段对应的教学关
        string next = SceneForStage();
        if (!string.IsNullOrEmpty(next) && Application.CanStreamedLevelBeLoaded(next))
        {
            Debug.Log("[NPC] 进入教学关：" + next + "（阶段 " + stage + "）");
            SceneFade.FadeTo(next, 0.5f, 0.35f, 0.9f);
        }
        else if (!string.IsNullOrEmpty(next))
        {
            Debug.LogWarning("[NPC] 教学关不在 Build Settings：" + next);
        }
    }
}

/// <summary>选项界面：运行时自己搭，W/S 选，空格确定。</summary>
public class ChoiceUI : MonoBehaviour
{
    public static bool IsOpen { get; private set; }

    static ChoiceUI instance;
    static ChoiceNpc current;
    static List<ChoiceNpc.Option> options = new List<ChoiceNpc.Option>();
    static List<Text> rows = new List<Text>();
    static Text title;
    static int index;
    static int openedFrame;
    static ShelterPlayer player;

    public static void Open(ChoiceNpc npc, Font font)
    {
        if (IsOpen) return;

        options = npc.Available();
        if (options.Count == 0)
        {
            npc.Say(npc.talkLines);
            return;
        }

        current = npc;
        EnsureUI(npc, font);
        index = 0;
        openedFrame = Time.frameCount;
        IsOpen = true;
        instance.gameObject.SetActive(true);
        RefreshRows();

        player = FindObjectOfType<ShelterPlayer>();
        if (player != null) player.InputEnabled = false;
        if (ShelterHUD.Instance != null) ShelterHUD.Instance.SetPrompt(null);
    }

    static void EnsureUI(ChoiceNpc npc, Font font)
    {
        if (instance != null) return;

        var canvas = RuntimeUI.CreateCanvas("选项界面", 80);
        instance = canvas.gameObject.AddComponent<ChoiceUI>();

        var panel = RuntimeUI.Panel(canvas.transform, "面板", new Vector2(900f, 460f),
            new Vector2(0f, -120f), new Color(0.04f, 0.05f, 0.07f, 0.95f));

        title = RuntimeUI.Label(panel, "名字", npc.speaker, 30, TextAnchor.MiddleLeft,
            new Color(0.96f, 0.82f, 0.45f), font, new Vector2(820f, 44f), new Vector2(0f, 180f));

        rows = RuntimeUI.Rows(panel, font, 28, 52f, 820f, 120f);

        RuntimeUI.Label(panel, "提示", "W / S 选择　空格 确定　ESC 取消", 22, TextAnchor.MiddleCenter,
            new Color(0.72f, 0.75f, 0.8f), font, new Vector2(820f, 34f), new Vector2(0f, -196f));
    }

    static void RefreshRows()
    {
        for (int i = 0; i < rows.Count; i++)
        {
            if (i >= options.Count)
            {
                rows[i].gameObject.SetActive(false);
                continue;
            }

            rows[i].gameObject.SetActive(true);
            bool on = i == index;
            rows[i].text = (on ? "▶  " : "　  ") + options[i].text;
            rows[i].color = on ? new Color(1f, 0.9f, 0.55f) : new Color(0.78f, 0.8f, 0.85f);
        }
    }

    void Update()
    {
        if (BoardIntroUI.IsPlaying || InputGate.Blocked) return;

        if (Time.frameCount == openedFrame) return;   // 打开这一帧按的空格别当成确定

        if (Input.GetKeyDown(KeyCode.W) || Input.GetKeyDown(KeyCode.UpArrow))
        {
            index = (index - 1 + options.Count) % options.Count;
            RefreshRows();
        }
        else if (Input.GetKeyDown(KeyCode.S) || Input.GetKeyDown(KeyCode.DownArrow))
        {
            index = (index + 1) % options.Count;
            RefreshRows();
        }
        else if (Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.Q))
        {
            Close();
        }
        else if (Input.GetKeyDown(KeyCode.Space))
        {
            var chosen = options[index];
            var npc = current;
            Close();
            if (npc != null) npc.Say(chosen.lines);
        }
    }

    public static void Close()
    {
        if (!IsOpen) return;
        IsOpen = false;
        if (instance != null) instance.gameObject.SetActive(false);
        if (player != null) player.InputEnabled = true;
    }
}

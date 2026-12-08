using System.Collections;
using UnityEngine;

/// <summary>第 0 层的事件入口：完成前置事件后才能进；锁着/解锁各有对话。</summary>
public class EventEntryDoor : InteractableBase
{
    public float detectRadius = 2.2f;
    public string targetScene = "Event_02";
    public string requiredEventId = "event_01";
    [Tooltip("另外，这块棋盘通关也算解锁（事件一最后一块是 board_03）")]
    public string unlockIfBoardCleared = "board_03";

    [Header("背包检查")]
    [Tooltip("进门前必须持有的物品 id（任意一件缺失就进不去）")]
    public string[] requireItems = new string[] { "item_relic_1", "item_relic_2", "item_relic_3" };
    [Tooltip("缺东西时的提示")]
    public string missingLine = "门没有反应 —— 好像还缺了什么。";

    [Header("锁着时")]
    public string lockedSpeaker = "旁白";
    public string[] lockedLines = new string[0];

    [Header("解锁后")]
    public string openSpeaker = "旁白";
    public string[] openLines = new string[0];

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
            if (!string.IsNullOrEmpty(unlockIfBoardCleared) && gp.IsEventCleared(unlockIfBoardCleared)) return true;
            return false;
        }
    }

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
    void Update()
    {
        if (!selfServed)
        {
            if (FindObjectOfType<ShelterInteractor>() != null) return;   // 有正牌交互器就交给它
            selfServed = true;
            Debug.Log("[入口] 场景里没有 ShelterInteractor，自己处理交互：" + name);
        }
        if (Time.timeScale <= 0f || InputGate.Blocked) return;

        Transform who = null;
        var td = FindObjectOfType<TopDownPlayer>();
        if (td != null) who = td.transform;
        if (who == null) { var sp = FindObjectOfType<ShelterPlayer>(); if (sp != null) who = sp.transform; }
        if (who == null) return;

        bool near = Vector2.Distance(who.position, transform.position) <= detectRadius;
        if (!near) return;
        if (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return))
            if (KeyGuard.SpaceFree && KeyGuard.TakeSpace())
                Interact(who.GetComponent<ShelterPlayer>());
    }
}

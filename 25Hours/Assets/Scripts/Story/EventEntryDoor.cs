using System.Collections;
using UnityEngine;

/// <summary>第 0 层的事件入口：完成前置事件后才能进；锁着/解锁各有对话。</summary>
public class EventEntryDoor : InteractableBase
{
    public string targetScene = "Event_02";
    public string requiredEventId = "event_01";
    [Tooltip("另外，这块棋盘通关也算解锁（事件一最后一块是 board_03）")]
    public string unlockIfBoardCleared = "board_03";

    [Header("锁着时")]
    public string lockedSpeaker = "旁白";
    public string[] lockedLines = new string[0];

    [Header("解锁后")]
    public string openSpeaker = "旁白";
    public string[] openLines = new string[0];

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

    public override string PromptText => (Unlocked ? "进入 " : "查看 ") + displayName;

    public override void Interact(ShelterPlayer player)
    {
        Debug.Log("[入口] 交互触发 unlocked=" + Unlocked + " key=" + Time.frameCount);
        StartCoroutine(Run(player));
    }

    IEnumerator Run(ShelterPlayer player)
    {
        Debug.Log("[入口] Run 开始 lines=" + (lockedLines == null ? 0 : lockedLines.Length) + "/" + (openLines == null ? 0 : openLines.Length));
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
}

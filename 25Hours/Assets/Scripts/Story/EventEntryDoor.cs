using System.Collections;
using UnityEngine;

/// <summary>第 0 层的事件入口：完成前置事件后才能进；锁着/解锁各有对话。</summary>
public class EventEntryDoor : InteractableBase
{
    public string targetScene = "Event_02";
    public string requiredEventId = "event_01";

    [Header("锁着时")]
    public string lockedSpeaker = "旁白";
    public string[] lockedLines = new string[0];

    [Header("解锁后")]
    public string openSpeaker = "旁白";
    public string[] openLines = new string[0];

    bool Unlocked => string.IsNullOrEmpty(requiredEventId)
                     || GameProgress.Ensure().IsEventCleared(requiredEventId);

    public override string PromptText => (Unlocked ? "进入 " : "查看 ") + displayName;

    public override void Interact(ShelterPlayer player) { StartCoroutine(Run(player)); }

    IEnumerator Run(ShelterPlayer player)
    {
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

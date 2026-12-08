using UnityEngine;

/// <summary>第 0 层的事件入口：完成前置事件后才能进。</summary>
public class EventEntryDoor : InteractableBase
{
    public string targetScene = "Event_02";
    public string requiredEventId = "event_01";
    public string lockedLine = "门还锁着。先把眼前的事做完。";

    bool Unlocked => string.IsNullOrEmpty(requiredEventId)
                     || GameProgress.Ensure().IsEventCleared(requiredEventId);

    public override string PromptText => (Unlocked ? "进入 " : "查看 ") + displayName;

    public override void Interact(ShelterPlayer player)
    {
        if (!Unlocked)
        {
            if (ShelterDialogue.Instance != null) ShelterDialogue.Instance.Show("旁白", new[] { lockedLine });
            else CenterHint.Show(lockedLine, 2f);
            return;
        }
        Debug.Log("[入口] 进入 " + targetScene);
        SceneFade.FadeTo(targetScene, 0.5f, 0.6f, 0.8f);
    }
}

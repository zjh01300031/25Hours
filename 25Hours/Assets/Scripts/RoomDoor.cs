using UnityEngine;

/// <summary>
/// 能「按交互键进去」的门（和棋盘入口一样的交互方式）：
/// 走近会显示「进入 避难所二层」，按空格就黑屏切场景。
/// </summary>
public class RoomDoor : InteractableBase
{
    [Header("去哪")]
    public string targetScene = "Shelter_2F";

    [Header("到了之后站在哪个物体旁边")]
    public string spawnObjectName = "到达点_二层";

    [Header("解锁条件")]
    [Tooltip("要完成哪个事件才能进；留空=随时可进")]
    public string requiresEventId = "";
    [Tooltip("没解锁时的提示")]
    public string lockedLine = "门纹丝不动。也许还有事没做完。";

    [Header("转场时间（秒）")]
    public float fadeOut = 0.7f;
    public float blackHold = 2.0f;
    public float fadeIn = 1.0f;

    bool Unlocked => string.IsNullOrEmpty(requiresEventId) || GameProgress.Ensure().IsEventCleared(requiresEventId);

    public override string PromptText => Unlocked
        ? "进入 " + displayName
        : "查看 " + displayName;

    public override void Interact(ShelterPlayer player)
    {
        if (!Unlocked)
        {
            if (ShelterDialogue.Instance != null) ShelterDialogue.Instance.Show("旁白", new[] { lockedLine });
            else CenterHint.Show(lockedLine, 2f);
            return;
        }
        if (string.IsNullOrEmpty(targetScene)) return;

        RoomSpawn.PendingName = spawnObjectName;
        SceneFade.FadeTo(targetScene, fadeOut, blackHold, fadeIn);
    }
}

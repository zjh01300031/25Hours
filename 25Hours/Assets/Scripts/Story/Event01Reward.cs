using System.Collections;
using UnityEngine;

/// <summary>
/// 事件一：从棋盘 1 回来之后结算一次 —— 交出「紧张的人偶」，拿到「怯懦之偶」和「勇气的碎片」，
/// 同时把事件一的黑暗关掉。
/// 只在第一次触发，之后记 event01_rewarded 标记。
/// </summary>
public class Event01Reward : MonoBehaviour
{
    [Header("什么时候算完成")]
    [Tooltip("哪块棋盘打完了就发奖励")]
    public string boardEventId = "board_01";

    [Header("交出去的东西")]
    public string removeItemId = "item_doll_1";
    public string removeItemName = "紧张之偶";

    [Header("拿到的东西")]
    public string gainItemId1 = "item_doll_coward";
    public string gainItemName1 = "怯懦之偶";
    public string gainItemId2 = "";
    public string gainItemName2 = "";
    [Tooltip("再额外给一枚碎片（计入碎片计数，留空不给）")]
    public string fragmentId = "courage";
    public string fragmentName = "勇气的碎片";

    [Header("演出")]
    [Tooltip("结算后记这个标记，防止重复")]
    public string rewardFlag = "event01_rewarded";
    [TextArea(1, 3)] public string toastText = "紧张之偶散开了。你握住怯懦之偶，还有一枚勇气的碎片。";

    void Start()
    {
        var prog = GameProgress.Ensure();
        if (prog == null) return;
        if (!prog.IsEventCleared(boardEventId)) return;
        if (prog.HasFlag(rewardFlag)) return;

        if (!string.IsNullOrEmpty(removeItemId) && prog.ItemCount(removeItemId) > 0)
            prog.RemoveItem(removeItemId, 1);

        if (!string.IsNullOrEmpty(gainItemId1))
            prog.AddItem(gainItemId1, 1, gainItemName1);
        if (!string.IsNullOrEmpty(gainItemId2))
            prog.AddItem(gainItemId2, 1, gainItemName2);
        if (!string.IsNullOrEmpty(fragmentId))
            prog.AddFragment(fragmentId);

        prog.SetFlag(rewardFlag);

        StartCoroutine(Announce());
    }

    IEnumerator Announce()
    {
        yield return new WaitForSeconds(0.6f);
        if (ShelterHUD.Instance != null) ShelterHUD.Instance.Toast(toastText);
        CenterHint.Show("「" + removeItemName + "」散开了　—　获得「" + gainItemName1 + "」「" + fragmentName + "」", 3.4f);
    }
}
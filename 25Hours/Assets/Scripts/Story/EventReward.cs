using System.Collections;
using UnityEngine;

/// <summary>
/// 通用事件结算：满足条件时，交出指定物品、获得若干物品与碎片，并给一次提示。
/// 和 Event01Reward 是同一套做法，只是条件与产出都能在 Inspector 里改。
/// </summary>
public class EventReward : MonoBehaviour
{
    [Header("完成条件（满足任意一组的全部条件即可）")]
    [Tooltip("这些棋盘全部通关才算完成")]
    public string[] requiredBoardIds = new string[0];
    [Tooltip("额外要求这个事件已完成（留空忽略）")]
    public string requireEventId = "";

    [Header("交出去的东西")]
    public string removeItemId = "";
    public string removeItemName = "";

    [Header("拿到的东西")]
    public string gainItemId1 = "";
    public string gainItemName1 = "";
    public int gainCount1 = 1;
    public string gainItemId2 = "";
    public string gainItemName2 = "";
    public int gainCount2 = 1;

    [Tooltip("再额外给一枚碎片（计入碎片计数，留空不给）")]
    public string fragmentId = "";
    public string fragmentName = "";

    [Header("演出")]
    [Tooltip("结算后记这个标记，防止重复（每个事件取不同名字）")]
    public string rewardFlag = "event_rewarded";
    [TextArea(1, 3)] public string toastText = "";
    [TextArea(1, 2)] public string hintText = "";
    public float hintDuration = 3.4f;

    void Start()
    {
        var prog = GameProgress.Ensure();
        if (prog == null) return;
        if (!Done(prog)) return;
        if (prog.HasFlag(rewardFlag)) return;

        if (!string.IsNullOrEmpty(removeItemId) && prog.ItemCount(removeItemId) > 0)
            prog.RemoveItem(removeItemId, 1);

        if (!string.IsNullOrEmpty(gainItemId1))
            prog.AddItem(gainItemId1, Mathf.Max(1, gainCount1), gainItemName1);
        if (!string.IsNullOrEmpty(gainItemId2))
            prog.AddItem(gainItemId2, Mathf.Max(1, gainCount2), gainItemName2);

        if (!string.IsNullOrEmpty(fragmentId))
            prog.AddFragment(fragmentId);

        prog.SetFlag(rewardFlag);
        prog.Save();

        Debug.Log("[结算] " + name + " 发放：" + gainItemName1 + (string.IsNullOrEmpty(gainItemId2) ? "" : "、" + gainItemName2));

        StartCoroutine(Announce());
    }

    bool Done(GameProgress prog)
    {
        if (requiredBoardIds != null && requiredBoardIds.Length > 0)
        {
            foreach (var id in requiredBoardIds)
            {
                if (string.IsNullOrEmpty(id)) continue;
                if (!prog.IsEventCleared(id)) return false;
            }
        }
        else
        {
            // 没填棋盘就不发，避免一进场景就送东西
            return false;
        }

        if (!string.IsNullOrEmpty(requireEventId) && !prog.IsEventCleared(requireEventId))
            return false;

        return true;
    }

    IEnumerator Announce()
    {
        yield return new WaitForSeconds(0.6f);
        if (!string.IsNullOrEmpty(toastText) && ShelterHUD.Instance != null)
            ShelterHUD.Instance.Toast(toastText);
        if (!string.IsNullOrEmpty(hintText))
            CenterHint.Show(hintText, Mathf.Max(1f, hintDuration));
    }
}

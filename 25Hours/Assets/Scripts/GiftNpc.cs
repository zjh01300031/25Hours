using System.Collections;
using UnityEngine;

/// <summary>区域二的 NPC：交互 → 说几句 → 给一件道具 → 自己消失（只给一次）。</summary>
public class GiftNpc : InteractableBase
{
    [Header("台词")]
    public string speaker = "白衣少女";
    [TextArea(1, 3)] public string[] lines = new string[0];

    [Header("给的东西")]
    public string giftItemId = "item_gift_2f";
    public string giftName = "区域二的赠礼";
    [Tooltip("要一次给多件就把 id 填在这里（非空时忽略上面两个单件字段）")]
    public string[] giftItemIds = new string[0];
    public string[] giftItemNames = new string[0];
    public string doneFlag = "gift_2f_taken";

    [Header("行为")]
    public bool hideAfterGift = true;
    public string afterGiftLine = "（她已经不在了。）";

    bool busy;

    public override bool CanInteract => !busy;

    public override string PromptText
    {
        get
        {
            if (GameProgress.Ensure().HasFlag(doneFlag)) return afterGiftLine;
            return verb + " " + displayName;
        }
    }

    public override void Interact(ShelterPlayer player)
    {
        if (busy) return;
        StartCoroutine(Run());
    }

    IEnumerator Run()
    {
        busy = true;
        bool taken = GameProgress.Ensure().HasFlag(doneFlag);

        if (!taken && ShelterDialogue.Instance != null)
        {
            ShelterDialogue.Instance.Show(speaker, lines);
            while (ShelterDialogue.IsOpen) yield return null;
        }
        else if (taken)
        {
            if (ShelterDialogue.Instance != null)
                ShelterDialogue.Instance.Show("旁白", new[] { afterGiftLine });
            busy = false;
            yield break;
        }

        var gp = GameProgress.Ensure();
        if (giftItemIds != null && giftItemIds.Length > 0)
        {
            for (int i = 0; i < giftItemIds.Length; i++)
            {
                if (string.IsNullOrEmpty(giftItemIds[i])) continue;
                string nm = (giftItemNames != null && i < giftItemNames.Length) ? giftItemNames[i] : giftItemIds[i];
                gp.AddItem(giftItemIds[i], 1, nm);
                Debug.Log("[区域二 NPC] 给出 " + giftItemIds[i] + "（" + nm + "）");
            }
        }
        else
        {
            gp.AddItem(giftItemId, 1, giftName);
            Debug.Log("[区域二 NPC] 给出 " + giftItemId + "（" + giftName + "）");
        }
        gp.SetFlag(doneFlag);
        gp.Save();
        if (InventoryUI.Instance != null) InventoryUI.Instance.Refresh();
        Debug.Log("[区域二 NPC] 给出 " + giftItemId + "（" + giftName + "），已标记 " + doneFlag);

        if (ShelterDialogue.Instance != null)
            ShelterDialogue.Instance.Show("旁白", new[] { "获得：" + giftName + "  ×1" });
        while (ShelterDialogue.IsOpen) yield return null;

        if (hideAfterGift)
        {
            var sr = GetComponentInChildren<SpriteRenderer>();
            if (sr != null) sr.enabled = false;
            foreach (var c in GetComponentsInChildren<Collider2D>()) c.enabled = false;
            gameObject.SetActive(false);
        }
        busy = false;
    }
}

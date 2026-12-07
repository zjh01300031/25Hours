using System;
using System.Collections;
using UnityEngine;

/// <summary>
/// 完成教学二后回到第 0 层的那一段：
/// 自动站到 NPC 旁边 → 多说话人对话 → 给三件物品 → 打开背包逐件查看 → NPC 消失。
/// ------------------------------------------------------------------
/// 所有会把输入锁住的步骤都包在 try/finally 里，任何异常都不会让人「永远动不了」。
/// </summary>
public class RelicReturnFlow : MonoBehaviour
{
    [Header("触发条件")]
    [Tooltip("需要这个标记才播（教学二通关会给）")]
    public string requireFlag = "tut02_done";
    [Tooltip("播完给这个标记，避免重复")]
    public string doneFlag = "relic_flow_done";

    [Header("谁站在哪")]
    public GameObject npcRoot;
    public ChoiceNpc npc;
    public float spawnOffsetX = -1.15f;
    public float spawnOffsetY = 0.1f;

    [Header("台词")]
    public string speaker = "白发少女";
    public string[] linesBefore = new string[0];

    [Header("给的东西")]
    public string[] itemIds = new string[0];
    public string[] itemNames = new string[0];
    public string[] itemTexts = new string[0];

    [Header("收尾")]
    public string hideToast = "……她走了。";
    public bool hideNpcWhenDone = true;

    bool running;
    bool reviewing;

    void Start()
    {
        if (npcRoot == null && npc != null) npcRoot = npc.gameObject;
        if (npcRoot == null) npcRoot = gameObject;

        var progress = GameProgress.Ensure();
        string last = PlayerPrefs.GetString("25h.prevScene", PlayerPrefs.GetString("25h.lastScene", ""));
        bool fromTutorial2 = last == "Board_Tutorial_02";
        bool flagOk = progress.HasFlag(requireFlag) || fromTutorial2;
        Debug.Log("[RelicFlow] 启动检查：lastScene=" + last
                  + " requireFlag(" + requireFlag + ")=" + progress.HasFlag(requireFlag)
                  + " fromTutorial2=" + fromTutorial2
                  + " doneFlag(" + doneFlag + ")=" + progress.HasFlag(doneFlag));
        if (!flagOk) return;
        if (progress.HasFlag(doneFlag)) return;
        if (fromTutorial2) progress.SetFlag(requireFlag);

        StartCoroutine(Run());
    }

    IEnumerator Run()
    {
        if (running) yield break;
        running = true;

        try
        {
            // 等两帧：让 ShelterPlayer.Start() 先把「回到避难所的落点」处理完
            yield return null;
            yield return null;
            ShelterFlow.ConsumeReturnPoint();

            InputGate.Blocked = true;
            var player = FindObjectOfType<ShelterPlayer>();
            if (player != null)
            {
                player.InputEnabled = false;
                var target = new Vector3(npcRoot.transform.position.x + spawnOffsetX,
                                         npcRoot.transform.position.y + spawnOffsetY, 0f);
                player.Teleport(target);
                Debug.Log("[RelicFlow] 传送到 NPC 旁 目标=" + target + " 实际=" + player.transform.position);
            }
            else
            {
                Debug.LogWarning("[RelicFlow] 场上找不到 ShelterPlayer，没法瞬移");
            }
            if (ShelterHUD.Instance != null) ShelterHUD.Instance.SetPrompt(null);

            yield return new WaitForSeconds(0.35f);

            if (ShelterDialogue.Instance != null && linesBefore != null && linesBefore.Length > 0)
            {
                ShelterDialogue.Instance.Show(speaker, linesBefore);
                float guard = 0f;
                while (ShelterDialogue.IsOpen && guard < 60f) { guard += Time.unscaledDeltaTime; yield return null; }
                if (ShelterDialogue.IsOpen) { Debug.LogWarning("[RelicFlow] 对话超时，强制关闭"); ShelterDialogue.Instance.Close(); }
            }
            else if (ShelterDialogue.Instance == null)
            {
                Debug.LogWarning("[RelicFlow] 场景里没有 ShelterDialogue，跳过对话");
            }
            yield return new WaitForSeconds(0.25f);

            var progress = GameProgress.Ensure();
            for (int i = 0; i < itemIds.Length; i++)
            {
                string id = itemIds[i];
                string nm = i < itemNames.Length ? itemNames[i] : id;
                progress.AddItem(id, 1, nm);
            }

            yield return new WaitForSeconds(0.15f);

            if (InventoryUI.Instance != null && itemIds.Length > 0)
            {
                reviewing = true;
                InventoryUI.Instance.BeginReview(itemIds, itemTexts, () => Finish(progress));
                float reviewGuard = 0f;
                while (reviewing && InventoryUI.Instance != null && InventoryUI.Instance.ReviewActive && reviewGuard < 180f)
                {
                    reviewGuard += Time.unscaledDeltaTime;
                    yield return null;
                }
            }
        }
        finally
        {
            // 不管怎么退出，都把输入还回去，并把这段标记为已完成
            reviewing = false;
            if (running)
            {
                running = false;
                if (hideNpcWhenDone && npcRoot != null) npcRoot.SetActive(false);
                var p = GameProgress.Ensure();
                if (p != null && !string.IsNullOrEmpty(doneFlag)) p.SetFlag(doneFlag);
            }
            InputGate.Blocked = false;
            var pl = FindObjectOfType<ShelterPlayer>();
            if (pl != null) pl.InputEnabled = true;
        }
    }

    void Update()
    {
        // 调试：F9 直接播这段演出（不用先打教学二）；F10 打印状态
        if (!running && Input.GetKeyDown(KeyCode.F9))
        {
            Debug.Log("[RelicFlow] F9 手动触发");
            StartCoroutine(Run());
            return;
        }
        if (!running && Input.GetKeyDown(KeyCode.F10))
        {
            Debug.Log("[RelicFlow] 诊断 prevScene=" + PlayerPrefs.GetString("25h.prevScene", "(无)")
                      + " curScene=" + PlayerPrefs.GetString("25h.curScene", "(无)")
                      + " tut01=" + GameProgress.Ensure().HasFlag("tut01_done")
                      + " tut02=" + GameProgress.Ensure().HasFlag("tut02_done")
                      + " done=" + GameProgress.Ensure().HasFlag(doneFlag)
                      + " flags=" + GameProgress.Ensure().FlagList());
        }

        if (!reviewing || InventoryUI.Instance == null || !InventoryUI.Instance.ReviewActive) return;
        // 详情面板开着时，空格归详情面板管（否则两边抢键，按空格像是没反应）
        if (InventoryUI.DetailOpen) return;
        if (ShelterDialogue.IsOpen) return;

        if (Input.GetKeyDown(KeyCode.W) || Input.GetKeyDown(KeyCode.UpArrow))
            InventoryUI.Instance.ReviewMove(-1);
        else if (Input.GetKeyDown(KeyCode.S) || Input.GetKeyDown(KeyCode.DownArrow))
            InventoryUI.Instance.ReviewMove(1);
        else if (Input.GetKeyDown(KeyCode.Space))
            InventoryUI.Instance.ReviewView();
    }

    void Finish(GameProgress progress)
    {
        if (!running) return;
        running = false;
        reviewing = false;

        if (hideNpcWhenDone && npcRoot != null) npcRoot.SetActive(false);
        if (progress != null && !string.IsNullOrEmpty(doneFlag)) progress.SetFlag(doneFlag);

        InputGate.Blocked = false;
        var player = FindObjectOfType<ShelterPlayer>();
        if (player != null) player.InputEnabled = true;
        if (!string.IsNullOrEmpty(hideToast) && ShelterHUD.Instance != null)
            ShelterHUD.Instance.Toast(hideToast);
    }
}

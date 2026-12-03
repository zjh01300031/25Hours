using System.Collections;
using UnityEngine;

/// <summary>
/// 教学二打完回到第 0 层时触发的一段演出：
/// 自动落到 NPC 身边 → 自动开对话 → 拿到三件物品 → 自动翻背包逐件查看 → 看完 NPC 消失。
/// 整个过程只有剧情按键有效，其它操作全部锁住。
/// </summary>
[DisallowMultipleComponent]
public class RelicReturnFlow : MonoBehaviour
{
    [Header("触发条件")]
    [Tooltip("需要先完成的标记（教学二打完）")]
    public string requireFlag = "tut02_done";
    [Tooltip("这段演出已经放过的标记")]
    public string doneFlag = "relic_flow_done";

    [Header("NPC")]
    public GameObject npcRoot;
    public ChoiceNpc npc;
    [Tooltip("玩家落在 NPC 左边多少（负=左）")]
    public float spawnOffsetX = -1.15f;
    public float spawnOffsetY = 0.1f;

    [Header("对话")]
    [Tooltip("默认说话人；想一句一换人就在台词前写「名字|」")]
    public string speaker = "白发少女";
    [Tooltip("每行可以写「名字|台词」，名字可以是 旁白 / 我 / 白发少女")]
    [TextArea(2, 4)] public string[] linesBefore =
    {
        "旁白|楼梯下面的灯还亮着，她一直站在那儿。",
        "我|……我回来了。",
        "白发少女|你回来了。",
        "我|这些东西，是留给我的吗？",
        "白发少女|拿着吧。打开背包看看——它们各自记得一点事情。",
        "旁白|她把三样东西放进你的手里，指尖很凉。",
    };

    [Header("拿到的东西")]
    public string[] itemIds = { "item_relic_1", "item_relic_2", "item_relic_3" };
    public string[] itemNames = { "旧钥匙", "玻璃片", "残缺的纸" };
    [TextArea(2, 4)]
    public string[] itemTexts =
    {
        "一把早就不配锁的钥匙，齿很浅。",
        "边缘磨得很圆的玻璃片，对着光会有一道白。",
        "纸只剩半张，上面的字迹被水泡开了。",
    };

    [Header("收尾")]
    public string hideToast = "……她走了。";
    public bool hideNpcWhenDone = true;

    bool running;
    bool reviewing;

    void Start()
    {
        if (npcRoot == null) npcRoot = gameObject;
        if (npc == null) npc = GetComponent<ChoiceNpc>();

        var progress = GameProgress.Ensure();
        string last = PlayerPrefs.GetString("25h.prevScene", PlayerPrefs.GetString("25h.lastScene", ""));
        bool fromTutorial2 = last == "Board_Tutorial_02";
        bool flagOk = progress.HasFlag(requireFlag) || fromTutorial2;
        Debug.Log("[RelicFlow] 启动检查：lastScene=" + last + " requireFlag(" + requireFlag + ")="
                  + progress.HasFlag(requireFlag) + " fromTutorial2=" + fromTutorial2
                  + " doneFlag(" + doneFlag + ")=" + progress.HasFlag(doneFlag));
        if (!flagOk) return;
        if (progress.HasFlag(doneFlag)) return;
        if (fromTutorial2) progress.SetFlag(requireFlag);   // 从教学二回来就补上标记

        StartCoroutine(Run());
    }

    IEnumerator Run()
    {
        if (running) yield break;
        running = true;

        // 等一帧：让 ShelterPlayer.Start() 先把「回到避难所的落点」处理完，
        // 否则我们的瞬移会被玩家自己的 Start 覆盖，看起来就还站在出生点。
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
        yield return new WaitForSeconds(0.25f);

        // 发东西
        var progress = GameProgress.Ensure();
        for (int i = 0; i < itemIds.Length; i++)
        {
            string id = itemIds[i];
            string nm = i < itemNames.Length ? itemNames[i] : id;
            progress.AddItem(id, 1, nm);
        }

        yield return new WaitForSeconds(0.15f);

        if (InventoryUI.Instance == null)
        {
            Finish(progress);
            yield break;
        }

        reviewing = true;
        InventoryUI.Instance.BeginReview(itemIds, itemTexts, () => Finish(progress));
        float reviewGuard = 0f;
        while (reviewing && InventoryUI.Instance != null && InventoryUI.Instance.ReviewActive && reviewGuard < 180f)
        {
            reviewGuard += Time.unscaledDeltaTime;
            yield return null;
        }

        Finish(progress);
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
        if (progress != null) progress.SetFlag(doneFlag);

        InputGate.Blocked = false;
        var player = FindObjectOfType<ShelterPlayer>();
        if (player != null) player.InputEnabled = true;
        if (!string.IsNullOrEmpty(hideToast) && ShelterHUD.Instance != null)
            ShelterHUD.Instance.Toast(hideToast);
    }
}

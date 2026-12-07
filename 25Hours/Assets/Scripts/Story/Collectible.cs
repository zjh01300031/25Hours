using UnityEngine;

/// <summary>
/// 场景里能捡起来的东西：按交互键拿进背包，然后自己消失。
/// 分组（group）决定它属于「事件一之前」还是「事件一之后」。
/// </summary>
public class Collectible : InteractableBase
{
    [Tooltip("背包里的物品 id，例如 key_01（同一个 id 捡两次会累加数量）")]
    public string itemId = "item_01";

    [Tooltip("分组：A = 第一组（凑够就进事件一）；B = 第二组（事件一之后才出现）")]
    public string group = "A";

    [Tooltip("非空时：完成这个事件之后才出现在场景里（填 event_01）。留空 = 一开始就在")]
    public string requiresEventId = "";

    [Tooltip("第一次捡到这个物品时说的话，可以留空")]
    [TextArea(1, 4)]
    public string[] lines = new string[0];

    void Start()
    {
        // 已经捡过的（背包里有）就别再出现了
        if (GameProgress.Ensure().ItemCount(itemId) > 0)
        {
            gameObject.SetActive(false);
            return;
        }

        if (!string.IsNullOrEmpty(requiresEventId)
            && !GameProgress.Ensure().IsEventCleared(requiresEventId))
        {
            gameObject.SetActive(false);
            return;
        }

        // 这一组对应的事件已经打完了：这些收集物就不该再出现
        var quest = CollectionQuest.Instance;
        if (quest != null)
        {
            string doneEvent = quest.EventOf(group);
            if (!string.IsNullOrEmpty(doneEvent) && GameProgress.Ensure().IsEventCleared(doneEvent))
                gameObject.SetActive(false);
        }
    }

    // 俯视场景：靠近就自动拿（不需要碰撞体、不需要按键）
    void Update()
    {
        if (Time.frameCount < armedFrame) return;
        var top = Object.FindObjectOfType<TopDownPlayer>();
        if (top == null) return;
        if (Vector2.Distance(top.transform.position, transform.position) <= 1.25f)
            CollectInternal(null);
    }

    // 事件关（俯视小人）里没有 ShelterInteractor，走进来就自动拿
    void OnTriggerEnter2D(Collider2D other)
    {
        if (Time.frameCount < armedFrame) return;
        var top = other.GetComponentInParent<TopDownPlayer>();
        if (top == null) return;
        CollectInternal(null);
    }

    int armedFrame;

    void Awake()
    {
        armedFrame = Time.frameCount + 2;

        // 场景里没挂图的新收集物：自己画一个绿方块，保证玩家看得见
        var sr = GetComponent<SpriteRenderer>();
        if (sr != null && sr.sprite == null)
        {
            var tex = new Texture2D(8, 8);
            for (int y = 0; y < 8; y++)
                for (int x = 0; x < 8; x++) tex.SetPixel(x, y, Color.white);
            tex.Apply();
            sr.sprite = Sprite.Create(tex, new Rect(0, 0, 8, 8), new Vector2(0.5f, 0.5f), 8f, 0, SpriteMeshType.FullRect);
            sr.color = new Color(0.55f, 0.82f, 0.55f, 0.95f);
            sr.sortingOrder = 6;
        }
    }

    void CollectInternal(ShelterPlayer player)
    {
        if (!gameObject.activeSelf) return;
        var progress = GameProgress.Ensure();
        int before = progress.ItemCount(itemId);
        progress.AddItem(itemId, 1, displayName);
        gameObject.SetActive(false);
        Debug.Log("[收集物] 拿走 " + itemId + "（" + displayName + "）");
        bool firstTime = before == 0;
        if (firstTime && lines != null && lines.Length > 0 && ShelterDialogue.Instance != null)
            ShelterDialogue.Instance.Show(displayName, lines);
        CenterHint.Show("获得：" + displayName, 2.2f);
        if (InventoryUI.Instance != null) InventoryUI.Instance.Refresh();
    }

    public override void Interact(ShelterPlayer player)
    {
        var progress = GameProgress.Ensure();
        int before = progress.ItemCount(itemId);
        progress.AddItem(itemId, 1, displayName);

        gameObject.SetActive(false);

        bool firstTime = before == 0;
        if (firstTime && lines != null && lines.Length > 0 && ShelterDialogue.Instance != null)
        {
            ShelterDialogue.Instance.Show(displayName, lines);
        }
        else if (ShelterHUD.Instance != null)
        {
            ShelterHUD.Instance.Toast("放进背包：" + displayName + "（" + progress.ItemCount(itemId) + "）");
        }

        if (CollectionQuest.Instance != null) CollectionQuest.Instance.Refresh();
    }
}

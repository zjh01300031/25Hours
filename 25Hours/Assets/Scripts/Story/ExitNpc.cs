using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

/// 事件一里的一块「归处」：棋盘三通了以后自动亮起来，
/// 玩家走过去就自动说两句话，然后送回第 0 层。
public class ExitNpc : MonoBehaviour
{
    [Header("条件")]
    [Tooltip("这块棋盘打完之后才出现/生效")]
    public string requiredEventId = "board_03";

    [Header("台词")]
    public string speaker = "旁白";
    [TextArea(1, 3)] public string[] lines = new string[]
    {
        "藤蔓退开了。",
        "来时的路，忽然变得很清楚。",
    };

    [Header("回哪去")]
    public string fadeTo = "Shelter_L0";
    public string doneFlag = "event01_left";

    [Header("外观")]
    public Color color = new Color(0.25f, 1f, 0.45f, 1f);
    public Vector2 size = new Vector2(1.3f, 3.2f);
    public float autoRadius = 2.2f;

    SpriteRenderer sr;
    bool busy, fired, loggedBusy, loggedLocked;

    void Start()
    {
        Debug.Log("[归处] ExitNpc Start " + gameObject.name + " required=" + requiredEventId);
    }

    void Awake()
    {
        // 根节点自己不要画（否则场景里手放的 SpriteRenderer 会和子物体叠成一个大方块）
        var rootSr = GetComponent<SpriteRenderer>();
        if (rootSr != null) rootSr.enabled = false;

        var child = transform.Find("图");
        if (child == null)
        {
            var go = new GameObject("图");
            go.transform.SetParent(transform, false);
            child = go.transform;
        }
        sr = child.GetComponent<SpriteRenderer>();
        if (sr == null) sr = child.gameObject.AddComponent<SpriteRenderer>();
        if (sr.sprite == null)
            sr.sprite = Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, 4, 4),
                                      new Vector2(0.5f, 0.5f), 4f, 0, SpriteMeshType.FullRect);

        // 子物体永远贴在原点中心（不要再往上顶半个身高，那个才是"跑到上面去"的原因）
        child.localPosition = Vector3.zero;
        child.localScale = new Vector3(size.x, size.y, 1f);
        sr.color = color;
        sr.sortingOrder = 6;

        Debug.Log("[归处] 位置=" + transform.position + " 尺寸=" + size);
    }

    void Update()
    {
        if (busy || fired) return;
        var gp = GameProgress.Ensure();
        // 调试：F9 无视条件直接触发，用来验证演出
        if (Input.GetKeyDown(KeyCode.F9))
        {
            Debug.Log("[归处] F9 手动触发");
            StartCoroutine(Run(FindObjectOfType<ShelterPlayer>()));
            return;
        }

        bool open = string.IsNullOrEmpty(requiredEventId) || gp.IsEventCleared(requiredEventId);

        // 没解锁时完全看不见
        if (sr != null && sr.enabled != open) sr.enabled = open;
        if (!open && !loggedLocked)
        {
            loggedLocked = true;
            Debug.Log("[归处] 还没解锁（只提示一次）：需要 " + requiredEventId + " 通关");
        }
        if (!open) return;
        if (PanelBusy())
        {
            if (!loggedBusy)
            {
                loggedBusy = true;
                Debug.Log("[归处] 被面板挡住：锁=" + InputGate.Blocked + " 对话=" + ShelterDialogue.IsOpen +
                          " 背包=" + InventoryUI.IsOpen + " 选项=" + ChoiceUI.IsOpen +
                          " 入口=" + BoardGate.IsOpen + " 暂停=" + PauseMenu.IsOpen);
            }
            return;
        }

        var p = FindObjectOfType<ShelterPlayer>();
        if (p == null) return;
        if (Vector2.Distance(p.transform.position, transform.position) > autoRadius) return;

        StartCoroutine(Run(p));
    }

    bool PanelBusy()
    {
        return InputGate.Blocked || ShelterDialogue.IsOpen || InventoryUI.IsOpen
            || ChoiceUI.IsOpen || BoardGate.IsOpen || PauseMenu.IsOpen;
    }

    IEnumerator Run(ShelterPlayer p)
    {
        busy = true;
        InputGate.Blocked = true;
        if (p != null) p.InputEnabled = false;
        var t = FindObjectOfType<TopDownPlayer>();
        if (t != null) t.inputEnabled = false;

        if (lines != null && lines.Length > 0 && ShelterDialogue.Instance != null)
        {
            ShelterDialogue.Instance.Show(speaker, lines);
            while (ShelterDialogue.IsOpen) yield return null;
            yield return new WaitForSeconds(0.15f);
        }
        Finish();
    }

    void Finish()
    {
        fired = true;
        busy = false;
        GameProgress.Ensure().SetFlag(doneFlag);
        InputGate.Blocked = false;
        var p = FindObjectOfType<ShelterPlayer>();
        if (p != null) p.InputEnabled = true;
        var t = FindObjectOfType<TopDownPlayer>();
        if (t != null) t.inputEnabled = true;
        Debug.Log("[归处] 送回 " + fadeTo);
        if (!string.IsNullOrEmpty(fadeTo)) SceneFade.FadeToForced(fadeTo);
    }
}
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
#if UNITY_EDITOR
using UnityEditor;
#endif

/// <summary>
/// 献祭机关：玩家靠近 → 冒出一行字；按空格 → 那行字消失、屏幕上换一句话；
/// 然后弹出「投入物品」面板，投入三件背包里的东西 → 进入事件场景。
///
/// 文字全部是 Inspector 里可改的字段：
///   approachLine  ← 靠近时浮在机关上方的那行字
///   interactLine  ← 按空格之后屏幕上出现的那句话
///   panelTitle / panelHint / needMoreText / doneText
///
/// 【放在场景里】
///   1. 空物体 → 挂这个脚本
///   2. Layer 选 Interactable
///   3. 别的都不用管：外观、判定圈、浮空字、面板都是运行时自己搭的
/// </summary>
public class OfferingGate : InteractableBase
{
    [Header("文字（都可以改）")]
    [Tooltip("靠近时，浮在机关上方的那一行字")]
    [TextArea(1, 3)] public string approachLine = "石台上有三个凹槽，还空着。";

    [Tooltip("按下空格之后，屏幕上出现的那句话（按空白/继续关掉）")]
    [TextArea(1, 4)] public string interactLine = "它像在等什么东西被放进去。";

    [Tooltip("面板标题")]
    public string panelTitle = "投入物品";

    [Tooltip("面板底部提示")]
    public string panelHint = "W / S 选择　空格 放上去（不消耗）　Esc 离开";

    [Tooltip("东西还不够时的提示")]
    public string needMoreText = "还差东西。";

    [Tooltip("已经献过之后再来看")]
    [TextArea(1, 3)] public string doneText = "凹槽已经暗下去了。";

    [Header("条件")]
    [Tooltip("一共要投入几件（默认 3）")]
    public int needCount = 3;

    [Tooltip("限定必须投入的物品 id；留空 = 背包里任意东西都算")]
    public string[] requiredItems = new string[0];

    [Header("投入之后去哪个事件")]
    public string eventId = "event_01";
    public string eventScene = "Event_01";

    [Tooltip("献过之后记一个标记，留空则不记（下次进来又是满的）")]
    public string doneFlag = "offering_event_01";

    [Tooltip("要等这个标记完成才能交互（空 = 一开始就能）")]
    public string requireFlag = "tut02_done";
    [Tooltip("还没解锁时说的那句话（空 = 不提示）")]
    public string lockedLine = "石台还没有反应。这里似乎还不到时候。";

    [Header("外观（运行时自动搭）")]
    public Vector2 size = new Vector2(0.8f, 1.5f);
    public Color bodyColor = new Color(0.86f, 0.72f, 0.42f, 1f);
    public Color glowColor = new Color(1f, 0.82f, 0.4f, 0.35f);
    public float detectRadius = 2.2f;

    [Header("文字大小 / 位置")]
    [Tooltip("浮空那行字的字号")]
    public int floatFontSize = 42;
    [Tooltip("浮空字相对机关的高度（越大越高）")]
    public float floatTextHeight = 1.15f;
    [Tooltip("浮空字相对机关的水平偏移（正数往右）")]
    public float floatTextOffsetX = 0f;
    [Tooltip("面板整体缩放（1 = 原大小；调大调小整块面板和里面的字一起变）")]
    public float panelScale = 1f;
    [Tooltip("浮空字的颜色")]
    public Color floatTextColor = new Color(0.98f, 0.90f, 0.70f, 1f);
    [Tooltip("浮空字的宽度（换行靠它：一行放不下就自动折行）")]
    public float floatTextWidth = 6f;
    [Tooltip("行距（多行时用）")]
    public float floatLineSpacing = 1.15f;
    [Tooltip("在 Scene 视图里直接显示这行字（方便对着位置调）")]
    public bool previewInEditor = true;

    // ---- 运行时 ----
    Transform visual;
    SpriteRenderer body;
    SpriteRenderer glow;
    Canvas floatCanvas;
    Text floatText;
    Canvas panelCanvas;
    RectTransform panel;
    Text titleText;
    Text hintText;
    Text slotText;
    Text emptyText;
    readonly List<Text> itemRows = new List<Text>();
    readonly List<string> itemIds = new List<string>();
    readonly List<string> itemLabels = new List<string>();

    bool panelOpen;
    bool done;
    int index;
    int inserted;
    ShelterPlayer ownerPlayer;

    static Font fontCache;
    static Sprite bodySprite;
    static Sprite glowSprite;

    protected override void Awake()
    {
        base.Awake();

        var col = GetComponent<CircleCollider2D>();
        if (col == null) col = gameObject.AddComponent<CircleCollider2D>();
        col.isTrigger = true;
        col.radius = detectRadius;

        gameObject.layer = LayerMask.NameToLayer("Interactable");

        BuildVisual();
        BuildFloatText();
    }

    void Start()
    {
        if (string.IsNullOrEmpty(displayName) || displayName == "东西") displayName = "石台";
        if (string.IsNullOrEmpty(verb)) verb = "查看";

        if (!string.IsNullOrEmpty(doneFlag) && GameProgress.Ensure().HasFlag(doneFlag))
            done = true;
    }

    void Update()
    {
        if (done) return;

        if (panelOpen)
        {
            HandlePanelKeys();
            return;
        }

        // 只有玩家在范围里才亮那行浮空字
        bool near = PlayerInRange();
        if (floatCanvas != null && floatCanvas.gameObject.activeSelf != near)
            floatCanvas.gameObject.SetActive(near);
    }

    bool Unlocked()
    {
        if (string.IsNullOrEmpty(requireFlag)) return true;
        return GameProgress.Ensure().HasFlag(requireFlag);
    }

    public override bool CanInteract
    {
        get { return !done; }   // 锁着也给提示条，按下去只说一句
    }

    public override void Interact(ShelterPlayer player)
    {
        if (done)
        {
            if (ShelterHUD.Instance != null) ShelterHUD.Instance.Toast(doneText);
            return;
        }
        if (!Unlocked())
        {
            if (!string.IsNullOrEmpty(lockedLine) && ShelterHUD.Instance != null)
                ShelterHUD.Instance.Toast(lockedLine);
            return;
        }

        ownerPlayer = player;
        HideFloatText();

        // 先把「屏幕上的那句话」说出来，关掉之后再弹面板
        if (!string.IsNullOrEmpty(interactLine) && ShelterDialogue.Instance != null)
        {
            ShelterDialogue.Instance.Show(string.IsNullOrEmpty(displayName) ? "石台" : displayName,
                new[] { interactLine });
            StartCoroutine(OpenPanelAfterDialogue());
        }
        else
        {
            OpenPanel();
        }
    }

    System.Collections.IEnumerator OpenPanelAfterDialogue()
    {
        yield return null;
        while (ShelterDialogue.IsOpen) yield return null;
        yield return null;
        OpenPanel();
    }

    bool PlayerInRange()
    {
        var p = ownerPlayer != null ? ownerPlayer : Object.FindObjectOfType<ShelterPlayer>();
        if (p == null) return false;
        return Vector2.Distance(p.transform.position, transform.position) <= detectRadius;
    }

    // ---------------- 外观 ----------------

    void BuildVisual()
    {
        if (visual != null) return;

        visual = new GameObject("图").transform;
        visual.SetParent(transform, false);
        visual.localPosition = Vector3.zero;

        glow = MakeRenderer("光", glowColor, 6, glowSprite != null ? glowSprite : (glowSprite = MakeGlowSprite()));
        glow.transform.localPosition = new Vector3(0f, size.y * 0.5f, 0f);
        glow.transform.localScale = new Vector3(size.x * 2.6f, size.y * 1.5f, 1f);

        body = MakeRenderer("台", bodyColor, 7, bodySprite != null ? bodySprite : (bodySprite = MakeBodySprite()));
        body.transform.localPosition = new Vector3(0f, size.y * 0.5f, 0f);
        body.transform.localScale = new Vector3(size.x, size.y, 1f);
    }

    SpriteRenderer MakeRenderer(string n, Color c, int order, Sprite sp)
    {
        var go = new GameObject(n);
        go.transform.SetParent(visual, false);
        go.layer = gameObject.layer;
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sp;
        sr.color = c;
        sr.sortingOrder = order;
        return sr;
    }

    static Sprite MakeBodySprite()
    {
        int w = 32, h = 48;
        var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Bilinear;
        var px = new Color32[w * h];
        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++)
            {
                float nx = (x + 0.5f) / w - 0.5f;
                float ny = (y + 0.5f) / h;
                bool inside = Mathf.Abs(nx) < 0.42f && ny > 0.06f && ny < 0.94f;
                // 顶部稍微收窄，像一块台子
                if (ny > 0.78f) inside = Mathf.Abs(nx) < 0.34f;
                float edge = Mathf.Max(Mathf.Abs(nx), Mathf.Abs(ny - 0.5f) * 1.6f);
                var c = inside ? (Color32)new Color(1f, 1f, 1f, Mathf.Clamp01(1.35f - edge)) : new Color32(0, 0, 0, 0);
                px[y * w + x] = c;
            }
        }
        tex.SetPixels32(px);
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0f), h);
    }

    static Sprite MakeGlowSprite()
    {
        int s = 64;
        var tex = new Texture2D(s, s, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Bilinear;
        var px = new Color32[s * s];
        for (int y = 0; y < s; y++)
        for (int x = 0; x < s; x++)
        {
            float dx = (x + 0.5f) / s - 0.5f;
            float dy = (y + 0.5f) / s - 0.5f;
            float d = Mathf.Sqrt(dx * dx + dy * dy) / 0.5f;
            float a = Mathf.Clamp01(1f - d);
            px[y * s + x] = new Color32(255, 255, 255, (byte)(a * a * 255));
        }
        tex.SetPixels32(px);
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), s);
    }

    // ---------------- 浮空那行字 ----------------

    void BuildFloatText()
    {
        if (floatCanvas != null) return;

        var go = new GameObject("浮空字");
        go.transform.SetParent(transform, false);
        go.transform.localPosition = new Vector3(floatTextOffsetX, size.y + floatTextHeight, 0f);

        floatCanvas = go.AddComponent<Canvas>();
        floatCanvas.renderMode = RenderMode.WorldSpace;
        go.AddComponent<CanvasScaler>();
        var rt = (RectTransform)go.transform;
        rt.sizeDelta = new Vector2(floatTextWidth * 100f, 90f * 3f);
        rt.localScale = Vector3.one * 0.0035f;

        floatText = RuntimeUI.Label(go.transform, "字", approachLine, floatFontSize, TextAnchor.MiddleCenter,
            floatTextColor, ResolveFont(), new Vector2(floatTextWidth * 100f, 90f * 3f), Vector2.zero);
        floatText.horizontalOverflow = HorizontalWrapMode.Wrap;
        floatText.verticalOverflow = VerticalWrapMode.Overflow;
        floatText.lineSpacing = floatLineSpacing;

        go.SetActive(false);
    }

    void HideFloatText()
    {
        if (floatCanvas != null) floatCanvas.gameObject.SetActive(false);
    }

    // ---------------- 面板 ----------------

    void OpenPanel()
    {
        panelOpen = true;
        index = 0;
        EnsurePanel();
        RebuildList();
        RefreshPanel();
        panelCanvas.gameObject.SetActive(true);

        if (ownerPlayer != null) ownerPlayer.InputEnabled = false;
        if (ShelterHUD.Instance != null) ShelterHUD.Instance.SetPrompt(null);
        HideFloatText();
    }

    void EnsurePanel()
    {
        if (panelCanvas != null) return;

        panelCanvas = RuntimeUI.CreateCanvas("献祭面板", 75);

        panel = RuntimeUI.Panel(panelCanvas.transform, "面板", new Vector2(820f, 560f), Vector2.zero,
            new Color(0.05f, 0.06f, 0.08f, 0.96f));
        // 想整体缩放就缩面板本身，别动画布
        panel.localScale = Vector3.one * Mathf.Max(0.2f, panelScale);

        titleText = RuntimeUI.Label(panel, "标题", panelTitle, 34, TextAnchor.MiddleCenter,
            new Color(0.98f, 0.84f, 0.46f), ResolveFont(), new Vector2(740f, 48f), new Vector2(0f, 240f));

        slotText = RuntimeUI.Label(panel, "槽位", "", 30, TextAnchor.MiddleCenter,
            new Color(0.92f, 0.90f, 0.84f), ResolveFont(), new Vector2(740f, 56f), new Vector2(0f, 180f));

        for (int i = 0; i < 10; i++)
        {
            var row = RuntimeUI.Label(panel, "行_" + i, "", 26, TextAnchor.MiddleLeft,
                new Color(0.82f, 0.84f, 0.88f), ResolveFont(), new Vector2(680f, 34f),
                new Vector2(0f, 110f - i * 38f));
            row.gameObject.SetActive(false);
            itemRows.Add(row);
        }

        emptyText = RuntimeUI.Label(panel, "空", "（背包里没有可以投入的东西）", 24, TextAnchor.MiddleCenter,
            new Color(0.62f, 0.64f, 0.7f), ResolveFont(), new Vector2(680f, 34f), new Vector2(0f, 0f));

        hintText = RuntimeUI.Label(panel, "提示", panelHint, 22, TextAnchor.MiddleCenter,
            new Color(0.72f, 0.75f, 0.8f), ResolveFont(), new Vector2(740f, 34f), new Vector2(0f, -230f));
    }

    void RebuildList()
    {
        itemIds.Clear();
        itemLabels.Clear();
        var progress = GameProgress.Ensure();
        foreach (var pair in progress.Items)
        {
            if (pair.Value <= 0) continue;
            itemIds.Add(pair.Key);
            itemLabels.Add(progress.ItemName(pair.Key) + "  ×" + pair.Value);
        }
        if (index >= itemIds.Count) index = 0;
    }

    void RefreshPanel()
    {
        titleText.text = panelTitle;

        var slots = new string[needCount];
        for (int i = 0; i < needCount; i++)
            slots[i] = i < inserted ? "■" : "□";
        slotText.text = "凹槽 " + string.Join(" ", slots);

        for (int i = 0; i < itemRows.Count; i++)
        {
            bool on = i < itemIds.Count;
            itemRows[i].gameObject.SetActive(on);
            if (!on) continue;
            itemRows[i].text = (i == index ? "▶ " : "   ") + itemLabels[i];
            itemRows[i].color = i == index
                ? new Color(1f, 0.86f, 0.5f)
                : new Color(0.78f, 0.8f, 0.85f);
        }

        emptyText.gameObject.SetActive(itemIds.Count == 0);
        hintText.text = panelHint;
    }

    void HandlePanelKeys()
    {
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            ClosePanel();
            return;
        }

        if (itemIds.Count > 0)
        {
            if (Input.GetKeyDown(KeyCode.W) || Input.GetKeyDown(KeyCode.UpArrow))
            {
                index = (index - 1 + itemIds.Count) % itemIds.Count;
                RefreshPanel();
                return;
            }
            if (Input.GetKeyDown(KeyCode.S) || Input.GetKeyDown(KeyCode.DownArrow))
            {
                index = (index + 1) % itemIds.Count;
                RefreshPanel();
                return;
            }
        }

        if (Input.GetKeyDown(KeyCode.Space) && itemIds.Count > 0)
        {
            InsertSelected();
        }
    }

    void InsertSelected()
    {
        string id = itemIds[index];
        if (!string.IsNullOrEmpty(id) && !MatchesRequirement(id))
        {
            if (ShelterHUD.Instance != null) ShelterHUD.Instance.Toast(needMoreText);
            return;
        }

        // 只「放上去」，不从背包拿走：事件一里的祭台还要用这几件
        // GameProgress.Ensure().RemoveItem(id, 1);
        inserted++;
        RebuildList();
        RefreshPanel();

        if (inserted >= needCount)
        {
            FinishOffering();
        }
    }

    bool MatchesRequirement(string id)
    {
        if (requiredItems == null || requiredItems.Length == 0) return true;
        foreach (var r in requiredItems)
            if (r == id) return true;
        return false;
    }

    void FinishOffering()
    {
        done = true;
        ClosePanel();

        var p = ownerPlayer != null ? ownerPlayer : Object.FindObjectOfType<ShelterPlayer>();
        if (p != null) ShelterFlow.RememberShelterPosition(p.transform.position);

        if (!string.IsNullOrEmpty(doneFlag)) GameProgress.Ensure().SetFlag(doneFlag);
        if (ShelterHUD.Instance != null) ShelterHUD.Instance.Toast("三样东西沉进石台里。");
        ShelterFlow.BeginEvent(eventId, eventScene);
    }

    void ClosePanel()
    {
        panelOpen = false;
        if (panelCanvas != null) panelCanvas.gameObject.SetActive(false);
        if (ownerPlayer != null) ownerPlayer.InputEnabled = true;
    }

    static Font ResolveFont()
    {
        if (fontCache != null) return fontCache;
        fontCache = Resources.Load<Font>("Fonts/SimHei");
        if (fontCache == null) fontCache = Font.CreateDynamicFontFromOSFont("SimHei", 32);
        return fontCache;
    }

    void OnDrawGizmos()
    {
        if (!previewInEditor) return;

        var top = transform.position + new Vector3(floatTextOffsetX, size.y + floatTextHeight, 0f);

        Gizmos.color = new Color(1f, 0.82f, 0.35f, 0.55f);
        Gizmos.DrawWireCube(transform.position + new Vector3(0f, size.y * 0.5f, 0f),
            new Vector3(size.x, size.y, 0.1f));
        Gizmos.DrawLine(top + Vector3.down * 0.06f,
            transform.position + new Vector3(0f, size.y, 0f));

#if UNITY_EDITOR
        if (!string.IsNullOrEmpty(approachLine))
        {
            var style = new GUIStyle(UnityEditor.EditorStyles.label);
            style.alignment = TextAnchor.MiddleCenter;
            style.fontSize = Mathf.Max(10, floatFontSize);
            style.normal.textColor = new Color(floatTextColor.r, floatTextColor.g, floatTextColor.b, 0.95f);
            style.wordWrap = false;
            UnityEditor.Handles.Label(top + Vector3.up * 0.25f, approachLine, style);
        }
#endif
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(1f, 0.8f, 0.3f, 0.8f);
        Gizmos.DrawWireCube(transform.position + new Vector3(0f, size.y * 0.5f, 0f),
            new Vector3(size.x, size.y, 0.1f));
        Gizmos.DrawWireSphere(transform.position, detectRadius);
    }
}

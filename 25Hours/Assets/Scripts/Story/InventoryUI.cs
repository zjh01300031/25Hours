using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 背包：Q 打开 / 关闭。W/S 选物品，空格「使用」。
/// 物品列表直接读 GameProgress（捡到的东西会自动出现）。
/// </summary>
public class InventoryUI : MonoBehaviour
{
    public static bool IsOpen { get; private set; }

    [System.Serializable]
    public class BoardLink
    {
        [Tooltip("背包里哪件物品")] public string itemId;
        [Tooltip("用掉它以后进哪个棋盘场景（要已在 Build Settings）")] public string sceneName;
        [Tooltip("提示文字，可留空")] public string label;
    }

    [Header("背包里对应能开棋盘的收集物")]
    public BoardLink[] boards = new BoardLink[0];

    public class ItemUse
    {
        public string itemId = "";
        [TextArea(1, 3)] public string useText = "（这个还没写用法）";
    }

    [Tooltip("界面用的字体（一般不用改）")]
    public Font font;

    [Tooltip("按 Q 打开/关闭")]
    public KeyCode toggleKey = KeyCode.Q;

    [Tooltip("每种物品「使用」时显示的话，没写就用默认提示")]
    public ItemUse[] uses = new ItemUse[0];

    static InventoryUI instance;
    static readonly List<string> ids = new List<string>();
    static readonly List<string> names = new List<string>();
    static readonly List<int> counts = new List<int>();
    static List<Text> rows = new List<Text>();
    static List<Image> rowIcons = new List<Image>();

    // —— 查看物品的详情面板（看图 + 文字介绍）——
    static RectTransform detailRoot;
    static Image detailImage;
    static Text detailName;
    static Text detailBody;
    static bool detailOpen;
    static int detailFrame;
    public static bool DetailOpen { get { return detailOpen; } }
    static bool detailFromReview;          // 从「查看三个」演出里打开的
    static string detailOverrideText;      // 演出自定义台词，优先于 descriptions.txt

    public static InventoryUI Instance { get { return instance; } }

    // ── 检视模式（剧情里自动翻背包用） ───────────────
    public bool ReviewActive { get; private set; }
    static string[] reviewIds;
    static string[] reviewTexts;
    static bool[] reviewSeen;
    static System.Action reviewDone;
    static Text footer;
    static readonly System.Collections.Generic.List<RectTransform> cells = new System.Collections.Generic.List<RectTransform>();
    static readonly System.Collections.Generic.List<Image> cellBgs = new System.Collections.Generic.List<Image>();
    static readonly System.Collections.Generic.List<Image> cellIcons = new System.Collections.Generic.List<Image>();
    static readonly System.Collections.Generic.List<Image> cellFrames = new System.Collections.Generic.List<Image>();
    static RectTransform gridRoot;
    static RectTransform tipRoot;
    static Text tipText;
    static int hoverCell = -1;
    static int index;
    static ShelterPlayer player;

    void Awake()
    {
        instance = this;
    }

    void Update()
    {
        if (BoardIntroUI.IsPlaying) return;
        // 背包已经打开时，即使演出把输入锁了也要能按空格查看/退出（否则详情页卡死）
        if (InputGate.Blocked && !IsOpen) return;
        // 有别的弹窗（棋盘入口 / 多选项）的时候，背包键不响应
        if (BoardGate.IsOpen || ChoiceUI.IsOpen) return;

        if (Input.GetKeyDown(toggleKey))
        {
            if (IsOpen) Close();
            else Open();
            return;
        }

        if (!IsOpen) return;

        if (detailOpen)
        {
            // 打开详情的那一帧不要立刻被同一次空格关掉
            if (Time.frameCount == detailFrame) return;
            if (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Escape) ||
                Input.GetKeyDown(KeyCode.E) || Input.GetKeyDown(toggleKey))
            {
                HideDetail();
            }
            return;
        }

        HoverUpdate();
        if (ids.Count == 0) return;

        if (Input.GetKeyDown(KeyCode.W) || Input.GetKeyDown(KeyCode.UpArrow))
        {
            index = (index - 1 + ids.Count) % ids.Count;
            KeepVisible();
            Refresh();
        }
        else if (Input.GetKeyDown(KeyCode.S) || Input.GetKeyDown(KeyCode.DownArrow))
        {
            index = (index + 1) % ids.Count;
            KeepVisible();
            Refresh();
        }
        else if (Input.GetKeyDown(KeyCode.Space))
        {
            // 有人偶图或有介绍的物品：先「查看」（图 + 文字），其它再走使用逻辑
            if (index >= 0 && index < ids.Count && HasDetail(ids[index])) ShowDetail(ids[index]);
            else Use(index);
        }
        else if (Input.GetKeyDown(KeyCode.Escape))
        {
            Close();
        }
    }

    GameObject hudRoot;
    int scroll;   // 列表滚动偏移（显示窗口的起点）


    // ---------------- 图标格子 + 悬停文字 ----------------
    const int GridCols = 6;
    const int GridRows = 2;
    const float Cell = 96f;
    const float Gap = 14f;

    void BuildGrid()
    {
        if (gridRoot != null) return;
        cells.Clear(); cellBgs.Clear(); cellIcons.Clear(); cellFrames.Clear();
        float gridW = (GridCols - 1) * (Cell + Gap) + Cell;
        float gridH = (GridRows - 1) * (Cell + Gap) + Cell;
        gridRoot = RuntimeUI.Panel(panel, "格子区", new Vector2(gridW, gridH),
            new Vector2(0f, 20f), new Color(0f, 0f, 0f, 0f));

        for (int r = 0; r < GridRows; r++)
        for (int c = 0; c < GridCols; c++)
        {
            float x = (c - (GridCols - 1) * 0.5f) * (Cell + Gap);
            float y = -(r - (GridRows - 1) * 0.5f) * (Cell + Gap);

            var cell = RuntimeUI.Panel(gridRoot, "格", new Vector2(Cell, Cell),
                new Vector2(x, y), new Color(0.10f, 0.11f, 0.14f, 0.95f));
            cellBgs.Add(cell.GetComponent<Image>());

            // 选中框先建：这样渲染在图标下面，不会盖住图标
            var frame = RuntimeUI.Panel(cell, "选中", new Vector2(Cell, Cell), Vector2.zero, new Color(1f, 0.85f, 0.35f, 0f));
            frame.GetComponent<Image>().raycastTarget = false;
            cellFrames.Add(frame.GetComponent<Image>());

            var iconGo = new GameObject("图标", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            var iconRt = (RectTransform)iconGo.transform;
            iconRt.SetParent(cell, false);
            iconRt.anchorMin = new Vector2(0.5f, 0.5f);
            iconRt.anchorMax = new Vector2(0.5f, 0.5f);
            iconRt.pivot = new Vector2(0.5f, 0.5f);
            iconRt.sizeDelta = new Vector2(Cell - 12f, Cell - 12f);
            iconRt.anchoredPosition = Vector2.zero;
            var icon = iconGo.GetComponent<Image>();
            icon.preserveAspect = true;
            icon.raycastTarget = false;
            cellIcons.Add(icon);

            cells.Add(cell);
        }

        // 悬浮提示（跟随鼠标）
        tipRoot = RuntimeUI.Panel(panel.GetComponentInParent<Canvas>().transform, "悬浮提示", new Vector2(340f, 64f),
            Vector2.zero, new Color(0.06f, 0.07f, 0.09f, 0.96f));
        tipText = RuntimeUI.Label(tipRoot, "悬浮文字", "", 24, TextAnchor.MiddleCenter,
            new Color(0.95f, 0.95f, 0.9f), font, new Vector2(320f, 56f), Vector2.zero);
        tipRoot.gameObject.SetActive(false);
        tipRoot.SetAsLastSibling();

        // 用格子了，把旧的文字列表藏掉
        for (int i = 0; i < rows.Count; i++) rows[i].gameObject.SetActive(false);
        for (int i = 0; i < rowIcons.Count; i++) rowIcons[i].enabled = false;   // 用格子了
    }

    void RefreshGrid()
    {
        if (cells.Count == 0) return;
        for (int i = 0; i < cells.Count; i++)
        {
            bool has = i < ids.Count;
            cells[i].gameObject.SetActive(has);
            if (!has) continue;
            var sp = ItemIcons.Load(ids[i]);
            cellIcons[i].sprite = sp;
            cellIcons[i].enabled = sp != null;
            cellIcons[i].color = sp != null ? Color.white : new Color(0.5f, 0.5f, 0.55f, 0.5f);
            bool sel = (i == index);
            cellFrames[i].color = sel ? new Color(1f, 0.85f, 0.35f, 0.35f) : new Color(1f, 0.85f, 0.35f, 0f);
            cellBgs[i].color = sel ? new Color(0.20f, 0.19f, 0.14f, 0.98f) : new Color(0.10f, 0.11f, 0.14f, 0.95f);
        }
    }

    void HoverUpdate()
    {
        if (panel == null) return;
        // 键盘改选中后同步格子
        RefreshGrid();
        if (!IsOpen) { if (tipRoot != null) tipRoot.gameObject.SetActive(false); return; }

        var rc = panel.GetComponentInParent<Canvas>();
        var cam = rc.renderMode == RenderMode.ScreenSpaceOverlay ? null : rc.worldCamera;
        hoverCell = -1;
        for (int i = 0; i < cells.Count; i++)
        {
            if (!cells[i].gameObject.activeSelf) continue;
            if (RectTransformUtility.RectangleContainsScreenPoint(cells[i], Input.mousePosition, cam)) { hoverCell = i; break; }
        }

        if (tipRoot != null)
        {
            bool show = hoverCell >= 0 && hoverCell < ids.Count;
            tipRoot.gameObject.SetActive(show);
            if (show)
            {
                var nm = Names(hoverCell);
                tipText.text = counts[hoverCell] > 1 ? nm + "  ×" + counts[hoverCell] : nm;
                tipRoot.position = Input.mousePosition + new Vector3(20f, 26f, 0f);
                if (index != hoverCell) { index = hoverCell; KeepVisible(); Refresh(); }
            }
        }
    }

    string Names(int i) { return (i >= 0 && i < names.Count) ? names[i] : ""; }

    void Open()
    {
        EnsureUI();
        Rebuild();
        BuildGrid();
        RefreshGrid();
        IsOpen = true;
        var hud = FindObjectOfType<ShelterHUD>();
        if (hud != null) { hudRoot = hud.gameObject; hudRoot.SetActive(false); }
        panel.gameObject.SetActive(true);
        Refresh();

        player = FindObjectOfType<ShelterPlayer>();
        if (player != null) player.InputEnabled = false;
        if (ShelterHUD.Instance != null) ShelterHUD.Instance.SetPrompt(null);
    }

    void Close()
    {
        if (!IsOpen) return;
        IsOpen = false;
        if (panel != null) panel.gameObject.SetActive(false);
        if (player != null) player.InputEnabled = true;
    }

    static RectTransform panel;


    // ---------------- 查看物品：图 + 文字 ----------------

    bool HasDetail(string id)
    {
        return ItemIcons.Load(id) != null || !string.IsNullOrEmpty(ItemTexts.Get(id));
    }

    void ShowDetail(string id) { ShowDetail(id, null); }

    void ShowDetail(string id, string overrideText)
    {
        detailOverrideText = overrideText;
        if (detailRoot == null) BuildDetail();
        detailOpen = true;
        detailFrame = Time.frameCount;

        var sprite = ItemIcons.Load(id);
        if (sprite == null)
        {
            // 没专属图就退到通用人偶图，保证「查看」里一定有东西
            sprite = ItemIcons.Load("doll_generic");
            Debug.Log("[查看] " + id + " 没有专属图，用占位图");
        }
        else
        {
            Debug.Log("[查看] " + id + " 图 " + sprite.rect.width + "x" + sprite.rect.height);
        }
        detailImage.enabled = sprite != null;
        detailImage.color = Color.white;
        detailImage.sprite = sprite;
        detailName.text = GameProgress.Ensure().ItemName(id);
        detailBody.text = !string.IsNullOrEmpty(detailOverrideText) ? detailOverrideText : ItemTexts.Get(id);

        panel.gameObject.SetActive(false);
        if (hudRoot != null) { hudRoot.SetActive(true); hudRoot = null; }
        detailRoot.gameObject.SetActive(true);
    }

    void HideDetail()
    {
        detailOpen = false;
        detailOverrideText = null;
        detailFromReview = false;
        if (detailRoot != null) detailRoot.gameObject.SetActive(false);
        if (panel != null) panel.gameObject.SetActive(true);
        Refresh();
    }

    void BuildDetail()
    {
        detailRoot = RuntimeUI.Panel(panel.parent, "查看物品", new Vector2(760f, 520f),
            new Vector2(0f, 0f), new Color(0.04f, 0.05f, 0.07f, 0.98f));

        var pic = RuntimeUI.Panel(detailRoot, "图", new Vector2(240f, 240f),
            new Vector2(-215f, 60f), new Color(1f, 1f, 1f, 0.04f));
        detailImage = pic.GetComponent<Image>();
        detailImage.color = Color.white;      // 底板是透明色，图本身要纯白才不偏暗
        detailImage.preserveAspect = true;
        detailImage.enabled = false;

        detailName = RuntimeUI.Label(detailRoot, "名字", "人偶", 30, TextAnchor.MiddleLeft,
            new Color(0.96f, 0.82f, 0.45f), font, new Vector2(380f, 40f), new Vector2(120f, 140f));

        detailBody = RuntimeUI.Label(detailRoot, "介绍", "", 24, TextAnchor.UpperLeft,
            new Color(0.88f, 0.88f, 0.9f), font, new Vector2(400f, 260f), new Vector2(110f, -20f));
        detailBody.horizontalOverflow = HorizontalWrapMode.Wrap;
        detailBody.verticalOverflow = VerticalWrapMode.Truncate;

        RuntimeUI.Label(detailRoot, "返回", "空格 / Esc 返回", 22, TextAnchor.MiddleCenter,
            new Color(0.72f, 0.75f, 0.8f), font, new Vector2(680f, 34f), new Vector2(0f, -220f));

        detailRoot.gameObject.SetActive(false);
    }

    void EnsureUI()
    {
        if (panel != null) return;

                // 场景来回切时，旧画布可能还留着：先清干净，保证只有一个背包面板
        int stale = 0;
        foreach (var c in Object.FindObjectsOfType<Canvas>())
            if (c.name == "背包界面" && c.gameObject != gameObject) { Object.Destroy(c.gameObject); stale++; }
        Debug.Log("[背包] 新建面板 实例=" + GetInstanceID() + " 清掉旧画布=" + stale);

        var canvas = RuntimeUI.CreateCanvas("背包界面", 70);
        // 不能挂在玩家子物体上：嵌套 Canvas 会继承父级缩放，面板会歪


        panel = RuntimeUI.Panel(canvas.transform, "面板", new Vector2(760f, 520f),
            new Vector2(0f, 0f), new Color(0.05f, 0.06f, 0.09f, 1f));

        RuntimeUI.Label(panel, "标题", "背包", 32, TextAnchor.MiddleLeft,
            new Color(0.96f, 0.82f, 0.45f), font, new Vector2(680f, 46f), new Vector2(0f, 224f));

        rows = RuntimeUI.Rows(panel, font, 26, 35f, 680f, 120f);

        // 每行左边留一个图标位（没有图片就空着，不影响布局）
        for (int i = 0; i < rows.Count; i++)
        {
            var go = new GameObject("图标", typeof(RectTransform), typeof(Image));
            go.transform.SetParent(rows[i].transform.parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(38f, 38f);
            rt.anchoredPosition = new Vector2(-330f, rows[i].rectTransform.anchoredPosition.y);
            var img = go.GetComponent<Image>();
            img.enabled = false;
            img.preserveAspect = true;
            rowIcons.Add(img);
        }

        RuntimeUI.Label(panel, "空提示", "（还没有东西）", 24, TextAnchor.MiddleCenter,
            new Color(0.6f, 0.62f, 0.68f), font, new Vector2(680f, 30f), new Vector2(0f, 60f)).name = "空提示";

        footer = RuntimeUI.Label(panel, "提示", "W / S 选择　空格 使用　Q 关闭", 22, TextAnchor.MiddleCenter,
            new Color(0.72f, 0.75f, 0.8f), font, new Vector2(680f, 34f), new Vector2(0f, -220f));
    }

    static bool SameDoll(string a, string b)
    {
        if (a == b) return true;
        if (string.IsNullOrEmpty(a) || string.IsNullOrEmpty(b)) return false;
        if (!(a.Contains("doll") || a.Contains("relic"))) return false;
        if (!(b.Contains("doll") || b.Contains("relic"))) return false;
        string da = System.Text.RegularExpressions.Regex.Match(a, "(\\d+)$").Value;
        string db = System.Text.RegularExpressions.Regex.Match(b, "(\\d+)$").Value;
        return da.Length > 0 && da == db;
    }

    void Rebuild()
    {
        ids.Clear();
        names.Clear();
        counts.Clear();

        var progress = GameProgress.Ensure();
        foreach (var pair in progress.Items)
        {
            if (pair.Value <= 0) continue;

            // item_doll_1 与 item_relic_1 视为同一件：只显示一行，数量相加
            int same = -1;
            for (int i = 0; i < ids.Count; i++)
                if (SameDoll(ids[i], pair.Key)) { same = i; break; }

            if (same >= 0) { counts[same] += pair.Value; continue; }

            ids.Add(pair.Key);
            names.Add(progress.ItemName(pair.Key));
            counts.Add(pair.Value);
        }

        if (index >= ids.Count) index = 0;
    }

    void KeepVisible()
    {
        int visible = rows == null ? 12 : rows.Count;
        if (index < scroll) scroll = index;
        if (index >= scroll + visible) scroll = index - visible + 1;
    }

    public void Refresh()
    {
        var empty = panel.Find("空提示");
        if (empty != null) empty.gameObject.SetActive(ids.Count == 0);

        int visible = Mathf.Min(rows.Count, 10);  // 面板内最多显示 10 行（其余靠滚动）
        if (index < scroll) scroll = index;
        if (index >= scroll + visible) scroll = index - visible + 1;
        if (scroll > Mathf.Max(0, ids.Count - visible)) scroll = Mathf.Max(0, ids.Count - visible);
        if (scroll < 0) scroll = 0;

        for (int i = 0; i < visible; i++)
        {
            int j = scroll + i;                 // 这一行对应的数据下标
            if (j >= ids.Count)
            {
                rows[i].gameObject.SetActive(false);
                continue;
            }

            rows[i].gameObject.SetActive(true);
            bool on = j == index;
            string count = counts[j] > 1 ? "  ×" + counts[j] : "";
            rows[i].text = (on ? "▶    " : "　    ") + names[j] + count;

            if (i < rowIcons.Count)
            {
                var icon = ItemIcons.Load(ids[j]);
                rowIcons[i].sprite = icon;
                rowIcons[i].enabled = icon != null;
                if (icon == null) Debug.Log("[背包] 这一行没有图：" + ids[j]);
                rowIcons[i].color = on ? Color.white : new Color(1f, 1f, 1f, 0.65f);
            }
            rows[i].color = on ? new Color(1f, 0.9f, 0.55f) : new Color(0.78f, 0.8f, 0.85f);
        }

        // 超出的行（模板里固定 12 行）一律隐藏
        for (int i = visible; i < rows.Count; i++)
        {
            rows[i].gameObject.SetActive(false);
            if (i < rowIcons.Count) rowIcons[i].enabled = false;
        }

        if (footer != null && ids.Count > 0)
        {
            footer.text = "「" + names[index] + "」（" + (index + 1) + "/" + ids.Count + "）　W / S 选择　空格 使用　Q 关闭";
        }
    }

    [Header("\u5728\u80cc\u5305\u91cc\u7528\u5B83\u5C31\u79BB\u5F00\u573A\u666F")]
    public string leaveItemId = "";   // 留空 = 不在背包里触发离场
    public string leaveScene = "Shelter_L0";
    [TextArea(1, 3)] public string leaveToast = "\u4F60\u628A\u5B83\u63E1\u5728\u624B\u91CC\uFF0C\u8D70\u5411\u51FA\u53E3\u3002";

    void Use(int i)
    {
        if (i < 0 || i >= ids.Count) return;

        string id = ids[i];
        string name = names[i];

        // 0) 特殊道具：在背包里用它 = 离开这个场景
        if (!string.IsNullOrEmpty(leaveItemId) && id == leaveItemId && !string.IsNullOrEmpty(leaveScene))
        {
            Close();
            if (ShelterHUD.Instance != null) ShelterHUD.Instance.Toast(leaveToast);
            SceneFade.FadeTo(leaveScene, 0.6f, 0.8f, 1.1f);
            return;
        }

        // 1) 先看是不是「能开棋盘的收集物」
        if (boards != null)
        {
            for (int k = 0; k < boards.Length; k++)
            {
                var link = boards[k];
                if (link == null || string.IsNullOrEmpty(link.itemId) || link.itemId != id) continue;
                if (string.IsNullOrEmpty(link.sceneName)) continue;

                if (!Application.CanStreamedLevelBeLoaded(link.sceneName))
                {
                    if (ShelterHUD.Instance != null)
                        ShelterHUD.Instance.Toast("场景 " + link.sceneName + " 不在 Build Settings 里");
                    return;
                }

                BoardSession.Set(id, name, null);
                Close();
                if (ShelterHUD.Instance != null)
                    ShelterHUD.Instance.Toast(string.IsNullOrEmpty(link.label) ? "带着「" + name + "」进入棋盘…" : link.label);
                SceneFade.FadeTo(link.sceneName, 0.45f, 0.3f, 0.85f);
                return;
            }
        }

        // 2) 普通物品：显示 ItemUse 里写好的话
        string text = null;
        if (uses != null)
        {
            for (int k = 0; k < uses.Length; k++)
            {
                if (uses[k] != null && uses[k].itemId == id) { text = uses[k].useText; break; }
            }
        }

        if (ShelterHUD.Instance != null)
        {
            ShelterHUD.Instance.Toast(text != null ? text : "「" + name + "」现在还用不上");
        }
    }

    // ══════════ 检视模式 ══════════
    public void BeginReview(string[] itemIds, string[] texts, System.Action onDone)
    {
        EnsureUI();
        reviewIds = itemIds ?? new string[0];
        reviewTexts = texts ?? new string[0];
        reviewSeen = new bool[reviewIds.Length];
        reviewDone = onDone;
        ReviewActive = true;

        ids.Clear(); names.Clear(); counts.Clear();
        var progress = GameProgress.Ensure();
        for (int i = 0; i < reviewIds.Length; i++)
        {
            ids.Add(reviewIds[i]);
            names.Add(progress.ItemName(reviewIds[i]));
            counts.Add(1);
        }
        index = 0;

        IsOpen = true;
        panel.gameObject.SetActive(true);
        Refresh();

        player = FindObjectOfType<ShelterPlayer>();
        if (player != null) player.InputEnabled = false;
        if (ShelterHUD.Instance != null) ShelterHUD.Instance.SetPrompt(null);
        if (footer != null) footer.text = "W / S 选择　空格 查看　（看完三个就会收起来）";
    }

    public void ReviewMove(int delta)
    {
        if (!ReviewActive || ids.Count == 0) return;
        index = (index + delta + ids.Count) % ids.Count;
        Refresh();
        if (footer != null) footer.text = "「" + names[index] + "」　W / S 选择　空格 查看";
    }

    /// <summary>查看当前物品：弹大图 + 名字 + 介绍；三个都看完自动收尾（返回 true）。</summary>
    public bool ReviewView()
    {
        if (!ReviewActive || ids.Count == 0) return false;

        string id = ids[index];
        string name = names[index];
        string text = null;
        for (int i = 0; i < reviewIds.Length && i < reviewTexts.Length; i++)
        {
            if (reviewIds[i] == id) { text = reviewTexts[i]; break; }
        }
        if (string.IsNullOrEmpty(text)) text = "「" + name + "」——看不太懂，但心里有点发紧。";

        detailFromReview = true;
        ShowDetail(id, text);

        for (int i = 0; i < reviewIds.Length; i++)
            if (reviewIds[i] == id) reviewSeen[i] = true;

        bool all = true;
        for (int i = 0; i < reviewSeen.Length; i++) if (!reviewSeen[i]) { all = false; break; }
        if (all)
        {
            // 三个都看过：收起详情，结束演出
            HideDetail();
            EndReview();
            return true;
        }
        return false;
    }

    public void EndReview()
    {
        if (!ReviewActive) return;
        ReviewActive = false;
        IsOpen = false;
        if (panel != null) panel.gameObject.SetActive(false);
        if (player != null) player.InputEnabled = true;

        var done = reviewDone;
        reviewDone = null;
        if (done != null) done();
    }
}

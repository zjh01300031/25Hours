using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 内层棋盘（白盒）：一个可以真的玩的最小棋盘。
///
/// 玩法：先点上面一个技能，再点棋盘里的一格 —— 技能形状覆盖到的格子会翻转（亮↔暗）。
/// 每个技能有次数限制，用完就没了。可用格全部亮起 = 通关。
///
/// UI 是运行时用 RuntimeUI 搭的（不依赖场景里预先摆好的界面），
/// 想改颜色/大小/技能，改 Inspector 上的字段就行。
/// </summary>
public class PuzzleController : EventRoomBase
{
    [Header("关卡数据（可选）")]
    [Tooltip("策划给的 JSON（Assets/Resources/Board/*.json）。填了就以它为准，覆盖下面的宽/高/哑格/技能。")]
    public TextAsset layoutJson;

    [Header("棋盘（没填 JSON 时用这里的值）")]
    [Tooltip("宽（格）")]
    public int width = 5;
    [Tooltip("高（格）")]
    public int height = 5;
    [Tooltip("哑格，格式 x,y（左下角是 0,0）")]
    public string[] blockedCells = new string[0];

    [Tooltip("勾上：技能会把格子翻转（亮↔暗），能拿来做唯一解的关卡；不勾：只点亮，白盒默认，保证打得通。")]
    public bool toggleCells = false;

    [Tooltip("覆盖率到多少算通关。1 = 100%")]
    [Range(0.1f, 1f)]
    public float clearThreshold = 1f;

    [Header("技能（留空就用默认三件）")]
    public PuzzleSkill[] skills;

    [Tooltip("通关后回哪个场景。填了（比如 Event_01）就只回这一层，不回第0层")]
    public string returnScene;

    [System.Serializable]
    public class BoardReward
    {
        public string itemId = "";
        public string itemName = "";
        public int count = 1;
    }

    [Header("通关奖励（想给几件写几件）")]
    public BoardReward[] rewards = new BoardReward[0];


    [Header("小人（WASD 走动，空格放技能）")]
    [Tooltip("留空就用内置白方块。想换成立绘就拖 Assets/Art/Characters/player.png 进来")]
    public Sprite avatarSprite;
    [Tooltip("棋盘上代表玩家的人偶图标（Resources/Items 下的名字）")]
    public string avatarItemId = "item_doll_1";
    [Tooltip("走动时每格间隔（秒）")]
    public float moveRepeat = 0.14f;

    [Header("外观")]
    public Font font;
    [Tooltip("白盒阶段：勾上就不管行动次数，随便走（上线前关掉）")]
    public bool ignoreMoveLimit = false;

    /// <summary>开场对话/演出期间锁住棋盘输入（BoardIntro 用）。</summary>
    [HideInInspector] public bool inputLocked = false;

    [Tooltip("不显示最上面那行状态字（剩余步数/点亮数）")] public bool hideStatusLine = true;

    public float cellSize = 112f;
    public float gap = 10f;
    public Color litColor = new Color(0.92f, 0.26f, 0.24f);
    public Color darkColor = new Color(0.16f, 0.18f, 0.22f);
    public Color blockedColor = new Color(0.07f, 0.08f, 0.10f);
    public Color frameColor = new Color(0.10f, 0.11f, 0.14f);
    [Tooltip("镜像格的底色（没点亮）")]
    public Color mirrorColor = new Color(0.36f, 0.26f, 0.55f);
    [Tooltip("镜像格点亮后的颜色")]
    public Color mirrorLitColor = new Color(0.74f, 0.58f, 0.98f);

    /// <summary>把某一格换成一张图（美术素材占位用）。</summary>
    [System.Serializable]
    public class CellArt
    {
        public int x;
        public int y;
        public Sprite sprite;
    }

    [Header("把格子换成图片（留空 = 用纯色）")]
    public CellArt[] cellArts = new CellArt[0];
    public Color textColor = new Color(0.92f, 0.92f, 0.90f);
    public Color accentColor = new Color(1f, 0.78f, 0.45f);

    [Header("预点亮（选好技能、还没放的时候先看会亮哪几格）")]
    public bool previewBeforeCast = true;
    [Tooltip("还没亮、这次会被点亮的格子")] public Color previewColor = new Color(1f, 0.84f, 0.42f, 1f);
    [Tooltip("本来就亮着、这次会重叠覆盖的格子")] public Color previewOverlapColor = new Color(0.78f, 0.60f, 0.30f, 1f);
    [Tooltip("镜像格复制出来的预览格")] public Color previewMirrorColor = new Color(0.56f, 0.72f, 1f, 1f);
    [Range(0f, 1f)] public float previewBlend = 0.75f;

    readonly HashSet<int> previewFresh = new HashSet<int>();
    readonly HashSet<int> previewMirror = new HashSet<int>();
    readonly HashSet<int> previewOverlap = new HashSet<int>();

    bool IsPreviewing
    {
        get
        {
            return previewBeforeCast && !finished && selectedSkill >= 0
                   && skills != null && selectedSkill < skills.Length
                   && skills[selectedSkill].charges > 0;
        }
    }

    void CollectPreview()
    {
        previewFresh.Clear();
        previewOverlap.Clear();
        previewMirror.Clear();
        if (!IsPreviewing) return;

        var offsets = FlippedOffsets(skills[selectedSkill].shape);
        var covered = board.Expand(offsets, cursor);
        for (int i = 0; i < covered.Count; i++)
        {
            var c = covered[i];
            int key = c.y * width + c.x;
            if (board.IsLit(c.x, c.y)) previewOverlap.Add(key);
            else if (board.IsMirror(c.x, c.y)) previewMirror.Add(key);
            else previewFresh.Add(key);
        }
    }


    /// <summary>覆盖率变化时触发：(0~1 的覆盖率, 亮格数, 可用格数)</summary>
    public event Action<float, int, int> CoverageChanged;

    /// <summary>某一格状态变化时触发：(x, y, 现在是否亮)</summary>
    public event Action<int, int, bool> CellChanged;

    /// <summary>用了技能时触发：(技能序号, 技能名, 剩余次数)</summary>
    public event Action<int, string, int> SkillUsed;

    /// <summary>通关时触发一次</summary>
    public event Action Cleared;

    /// <summary>当前覆盖率（0~1），外部系统直接读这个。</summary>
    /// <summary>这一关的行动次数上限（0 或负数 = 不限）。</summary>
    public int MoveLimit { get { return moveLimit; } }

    public float Coverage { get { return board == null ? 0f : board.Coverage; } }

    /// <summary>是否已经通关。</summary>
    public bool IsCleared { get { return finished; } }

    /// <summary>棋盘数据（只读用途：外部做小地图/存档时用）。</summary>
    public PuzzleBoard Board { get { return board; } }

    PuzzleBoard board;
    readonly List<Image> cellImages = new List<Image>();
    readonly List<Button> skillButtons = new List<Button>();
    readonly List<Text> skillTexts = new List<Text>();
    readonly List<Text> skillChargeTexts = new List<Text>();

    // 编辑器预览里摆的尺寸/位置（运行时照着用，做到「Scene 改了就生效」）
    Vector2 adoptBoardPos = new Vector2(-9999f, -9999f);
    float adoptCell = 0f;
    float adoptGap = 0f;

    Text coverageText;

    // ── Demo 风格 UI（右栏） ──
    Image[] previewRings;      // 每格一块描边，用来做预点亮
    Image avatarHalo;
    Text actionValueText, litValueText, wasteText;
    Image actionBarFill, litBarFill;
    readonly List<Text> skillRowTexts = new List<Text>();
    Text hintText;
    Text legendText;
    Text winText;
    int[] initialCharges;
    string[] pendingLit;
    int selectedSkill = -1;
    bool finished;

    [Header("教学模式（由 BoardTutorial 控制，别手改）")]
    public bool guidedMode = false;
    KeyCode filterKey = KeyCode.None;

    /// 教学关：只认这个键；传 KeyCode.None 解除
    public void SetInputFilter(KeyCode key)
    {
        guidedMode = key != KeyCode.None;
        filterKey = key;
    }

    /// 一键通关（教学关用）
    public void ForceComplete()
    {
        if (finished) return;
        for (int y = 0; y < board.Height; y++)
            for (int x = 0; x < board.Width; x++)
                board.SetLit(x, y, true);
        Refresh();
        finished = true;
        StartCoroutine(WinRoutine());
    }

    bool Allowed(KeyCode k)
    {
        return !guidedMode || filterKey == KeyCode.None || filterKey == k;
    }

    public int startX = -1;          // 设计稿给的起始格；<0 表示用默认
    public int startY = -1;
    int moveLimit;
    string[] mirrorCells;                  // 设计稿给的放技能次数上限；0 = 不限
    int movesUsed;
    bool flipX;   // 左右翻转技能形状（← →）
    bool flipY;   // 上下翻转技能形状（↑ ↓）
    Vector2Int lastDir;                          // 上一次移动方向，用来判「同向连走不花行动」
    readonly List<bool[]> historyLit = new List<bool[]>();
    readonly List<int[]> historyCharges = new List<int[]>();
    readonly List<Vector2Int> historyPos = new List<Vector2Int>();
    readonly List<int> historyUsed = new List<int>();
    readonly List<Vector2Int> historyDir = new List<Vector2Int>();

    [Tooltip("白盒阶段：按 Tab 直接把所有可用格点亮并通关，方便连着看下一块棋盘。上线前关掉")]
    public bool allowDebugClear = true;

    string lastCoverageText;
    string[] lastChargeText;
    bool refreshDirty;   // 同一帧里多次请求刷新，只真正跑一次

    Image avatarImage;
    RectTransform boardRoot;
    RectTransform background;
    Vector2Int cursor;
    float nextMove;

    Vector2 avatarFrom, avatarTo;
    float avatarT = 1f;
    float avatarStep = 0.085f;   // 一格走多久（越小越快）
    float castCooldown;          // 施法冷却，防止连按空格抖
    const float CastInterval = 0.12f;

    /// <summary>不画那个橙色占位方块（棋盘自己就是可见的）。</summary>
    protected override void Awake() { }

    protected override void Start()
    {
        base.Start();
        BuildBoard();
        BuildUI();
        if (selectedSkill < 0 && skills.Length > 0) selectedSkill = 0;
        if (startX >= 0 && startX < width && startY >= 0 && startY < height)
            cursor = new Vector2Int(startX, startY);
        Refresh();
        SnapCursor();
    }

    /// <summary>进入 Play 时先删掉编辑模式留下的静态预览，再画能点的那套。</summary>
    static void RemoveEditorPreview()
    {
        var previews = FindObjectsOfType<BoardPreviewMarker>(true);
        for (int i = 0; i < previews.Length; i++)
            Destroy(previews[i].gameObject);
    }

    void BuildBoard()
    {
        cellArts = new CellArt[0];   // demo 版面不用格子贴图
        ApplyLayoutIfAny();
        AdoptEditorLayout();
        FitCellsToScreen();

        if (skills == null || skills.Length == 0)
        {
            skills = new[]
            {
                new PuzzleSkill("微光", PuzzleShape.Single, 6),
                new PuzzleSkill("回响", PuzzleShape.Cross, 4),
                new PuzzleSkill("共振", PuzzleShape.Square3, 2),
            };
        }

        initialCharges = new int[skills.Length];
        for (int i = 0; i < skills.Length; i++) initialCharges[i] = skills[i].charges;

        board = new PuzzleBoard(width, height);
        board.SetBlockedCells(blockedCells);
        board.SetMirrorCells(mirrorCells);

        if (pendingLit != null)
        {
            foreach (var raw in pendingLit)
            {
                if (string.IsNullOrEmpty(raw)) continue;
                var parts = raw.Split(',');
                if (parts.Length != 2) continue;
                int x, y;
                if (int.TryParse(parts[0].Trim(), out x) && int.TryParse(parts[1].Trim(), out y))
                    board.SetLit(x, y, true);
            }
            pendingLit = null;
        }
    }

    // ---------------- 界面 ----------------

    /// <summary>把编辑器预览画布里摆好的位置/格子尺寸读进来，运行时照此摆放。</summary>
    void AdoptEditorLayout()
    {
        var marker = FindObjectOfType<BoardPreviewMarker>(true);
        if (marker == null) return;

        var root = marker.transform;
        Transform boardRoot = root.Find("棋盘");
        if (boardRoot == null) boardRoot = root.Find("格子系统");
        if (boardRoot == null)
        {
            var f = root.GetComponentsInChildren<RectTransform>(true)
                .FirstOrDefault(r => r.name.StartsWith("格_0_0"));
            if (f != null) boardRoot = f.parent;
        }
        if (boardRoot != null)
        {
            var rect = boardRoot.GetComponent<RectTransform>();
            if (rect != null) adoptBoardPos = rect.anchoredPosition;
        }

        var first = root.GetComponentsInChildren<RectTransform>(true)
            .FirstOrDefault(r => r.name.StartsWith("格_0_0"));
        if (first != null)
        {
            adoptCell = first.sizeDelta.x;
            var gaps = root.GetComponentsInChildren<RectTransform>(true)
                .FirstOrDefault(r => r.name.StartsWith("格_1_0"));
            if (gaps != null) adoptGap = Mathf.Abs(gaps.anchoredPosition.x - first.anchoredPosition.x) - adoptCell;
        }

        Debug.Log("[棋盘] 采用编辑器预览的布局：位置 " + adoptBoardPos + "，格子 " + adoptCell + "，间隙 " + adoptGap);
    }

    void FitCellsToScreen()
    {
        // 棋盘落在覆盖率（y≈448）和技能条（y=-350）之间：可用区域 1660 × 640
        bool tut = guidedMode;
        float usableW = tut ? 1180f : 1660f;
        float usableH = tut ? 470f : 640f;

        // 总尺寸 = n*cell + (n-1)*gap，且 gap = 0.09*cell  →  cell = avail / (n + 0.09*(n-1))
        float cw = usableW / (width + 0.09f * Mathf.Max(0, width - 1));
        float ch = usableH / (height + 0.09f * Mathf.Max(0, height - 1));

        cellSize = Mathf.Clamp(Mathf.Floor(Mathf.Min(cw, ch)), 34f, tut ? 150f : 120f);
        gap = Mathf.Max(3f, Mathf.Round(cellSize * 0.09f));

        if (adoptCell > 1f) cellSize = adoptCell;
        if (adoptGap > -1f && adoptGap < 200f) gap = Mathf.Max(0f, adoptGap);
    }


    /// <summary>教学关：直接接管场景里的编辑预览画布，做到「编辑时看到什么，进去就是什么」。</summary>
    bool TryAdoptPreviewUI()
    {
        var marker = FindObjectOfType<BoardPreviewMarker>(true);
        if (marker == null) return false;

        var canvas = marker.GetComponent<Canvas>();
        if (canvas == null) canvas = marker.GetComponentInParent<Canvas>();
        if (canvas == null) return false;

        canvas.sortingOrder = 50;
        var root = canvas.transform;

        background = root.Find("背景") as RectTransform;
        boardRoot = root.Find("格子系统") as RectTransform;
        if (boardRoot == null) return false;

        var coverage = root.Find("覆盖率");
        if (coverage != null)
        {
            coverageText = coverage.GetComponent<Text>();
            // 非教学关要显示「剩余 N 步」（之前这里一律关掉，顶部就什么都不显示了）
            if (coverageText != null) coverageText.gameObject.SetActive(!hideStatusLine && !guidedMode);
        }
        var hintObj = root.Find("提示");
        if (hintObj != null)
        {
            hintText = hintObj.GetComponent<Text>();
            if (hintText != null) hintText.gameObject.SetActive(!guidedMode);
        }
        var legend = root.Find("图例");
        if (legend != null) legend.gameObject.SetActive(false);
        HideIfFound(root, "重置");
        HideIfFound(root, "重置字");
        // 预览里的技能槽是占位（固定三格），运行时按真实技能重建
        foreach (var nm in new[] { "技能_微光", "技能_回响", "技能_共振" })
        {
            var old = root.Find(nm);
            if (old != null) Destroy(old.gameObject);
        }

        if (!guidedMode)
        {
            float totalWidth = skills.Length * 230f + (skills.Length - 1) * 120f;
            for (int i = 0; i < skills.Length; i++)
            {
                int index = i;
                float x = -totalWidth * 0.5f + 115f + i * 350f;
                var slot = RuntimeUI.Panel(root, "技能_" + skills[i].name,
                    new Vector2(230f, 76f), new Vector2(x, -350f), new Color(0.18f, 0.20f, 0.25f, 1f));
                var img2 = slot.GetComponent<Image>();
                img2.raycastTarget = true;
                var btn2 = slot.gameObject.AddComponent<Button>();
                btn2.targetGraphic = img2;
                btn2.onClick.AddListener(delegate { SelectSkill(index); });
                skillButtons.Add(btn2);
                BuildSkillIcon(slot, skills[i].shape);
                skillChargeTexts.Add(MakeChargeLabel(slot));
            }

            var resetObj = root.Find("重置");
            if (resetObj != null)
            {
                var rb = resetObj.GetComponent<Button>();
                if (rb == null) rb = resetObj.gameObject.AddComponent<Button>();
                rb.transition = Selectable.Transition.None;
                rb.onClick.RemoveAllListeners();
                rb.onClick.AddListener(delegate { ResetPuzzle(); });
            }
            var resetLabel = root.Find("重置字");
            if (resetLabel != null) resetLabel.gameObject.SetActive(true);
            HideIfFound(root, "重置");
        }

        // 格子：接管预览里那批（按名字解析坐标，按 y*width+x 的顺序填进列表）
        var found = new System.Collections.Generic.Dictionary<int, Image>();
        foreach (var img in boardRoot.GetComponentsInChildren<Image>(true))
        {
            var parts = img.name.Split('_');
            if (parts.Length != 3 || parts[0] != "格") continue;
            int cx, cy;
            if (!int.TryParse(parts[1], out cx) || !int.TryParse(parts[2], out cy)) continue;
            if (cx < 0 || cx >= width || cy < 0 || cy >= height) continue;
            found[cy * width + cx] = img;

            var btn = img.GetComponent<Button>();
            if (btn == null) btn = img.gameObject.AddComponent<Button>();
            btn.transition = Selectable.Transition.None;
            int bx = cx, by = cy;
            btn.onClick.RemoveAllListeners();
            btn.onClick.AddListener(delegate { OnCellClicked(bx, by); });
            img.raycastTarget = true;
        }

        cellImages.Clear();
        for (int i = 0; i < width * height; i++)
        {
            Image img;
            cellImages.Add(found.TryGetValue(i, out img) ? img : null);
        }

        Transform avatar = boardRoot.Find("小人");
        if (avatar == null) avatar = root.Find("小人");
        if (avatar == null)
        {
            foreach (var img in root.GetComponentsInChildren<Image>(true))
            {
                if (img.name == "小人") { avatar = img.transform; break; }
            }
        }
        if (avatar != null) avatarImage = avatar.GetComponent<Image>();
        if (avatarImage == null) return false;
        if (BoardSession.DollSprite != null)
        {
            avatarImage.sprite = BoardSession.DollSprite;
            avatarImage.type = Image.Type.Simple;
            avatarImage.color = Color.white;
            avatarImage.preserveAspect = true;
        }

        winText = RuntimeUI.Label(root, "通关字", "", 56, TextAnchor.MiddleCenter,
            new Color(1f, 0.93f, 0.68f, 0f), font, new Vector2(1200f, 120f), Vector2.zero);

        SnapCursor();
        Destroy(marker);
        return true;
    }



    void HideIfFound(Transform root, string name)
    {
        var t = root.Find(name);
        if (t != null) t.gameObject.SetActive(false);
    }

    /// <summary>照 demo 的样子重排：左边圆角棋盘 + 右边三块信息面板。</summary>
    void BuildDemoUI()
    {
        if (font == null) font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

        HideStrayPreviewCanvases();

        var canvas = RuntimeUI.CreateCanvas("棋盘UI", 50);
        RuntimeUI.Panel(canvas.transform, "背景", new Vector2(4000f, 3000f), Vector2.zero, new Color(0.055f, 0.05f, 0.07f, 1f));

        float cs = cellSize;          // 112
        float gp = gap;
        float boardW = width * cs + (width - 1) * gp;
        float boardH = height * cs + (height - 1) * gp;
        float boardCenterX = -260f;

        var boardRoot = new GameObject("棋盘", typeof(RectTransform));
        boardRoot.transform.SetParent(canvas.transform, false);
        var br = boardRoot.GetComponent<RectTransform>();
        br.anchorMin = br.anchorMax = new Vector2(0.5f, 0.5f);
        br.pivot = new Vector2(0.5f, 0.5f);
        br.anchoredPosition = new Vector2(boardCenterX, 20f);
        br.sizeDelta = new Vector2(boardW, boardH);

        previewRings = new Image[width * height];
        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                int cx = x, cy = y;
                var cell = RuntimeUI.Panel(boardRoot.transform, "格_" + x + "_" + y,
                    new Vector2(cs, cs), CellPosition(x, y), BoardSkin.CellDark);
                var image = cell.GetComponent<Image>();
                image.sprite = BoardSkin.Rounded();
                image.type = Image.Type.Sliced;
                image.raycastTarget = true;

                var button = cell.gameObject.AddComponent<Button>();
                button.targetGraphic = image;
                button.onClick.AddListener(() => OnCellClicked(cx, cy));

                // demo 版面不贴格子图（格子上那张立绘就是旧的 cell art）
                if (guidedMode)
                {
                    var art = FindCellArt(cx, cy);
                    if (art != null)
                    {
                        image.sprite = art;
                        image.type = Image.Type.Simple;
                        image.preserveAspect = false;
                    }
                }

                // 预点亮描边（默认隐藏）
                var ringGo = RuntimeUI.Panel(cell.transform, "预亮", new Vector2(cs, cs), Vector2.zero,
                    new Color(1f, 1f, 1f, 0f));
                var ringImg = ringGo.GetComponent<Image>();
                ringImg.sprite = BoardSkin.Ring();
                ringImg.type = Image.Type.Sliced;
                ringImg.raycastTarget = false;
                ringImg.enabled = false;
                previewRings[y * width + x] = ringImg;

                cellImages.Add(image);
            }
        }

        // 小人：投入的人偶图标（不再用立绘）
        cursor = new Vector2Int(startX >= 0 ? startX : width / 2, startY >= 0 ? startY : height / 2);
        var halo = RuntimeUI.Panel(boardRoot.transform, "光晕", new Vector2(cs * 1.18f, cs * 1.18f),
            CellPosition(cursor.x, cursor.y), new Color(0.75f, 0.85f, 1f, 0.18f));
        avatarHalo = halo.GetComponent<Image>();
        avatarHalo.sprite = BoardSkin.Halo();
        avatarHalo.enabled = false;
        avatarHalo.raycastTarget = false;

        var avatar = RuntimeUI.Panel(boardRoot.transform, "小人",
            new Vector2(cs * 0.80f, cs * 0.80f), CellPosition(cursor.x, cursor.y), Color.white);
        avatarImage = avatar.GetComponent<Image>();
        var avSprite = ItemIcons.Load(avatarItemId);
        if (avSprite == null) avSprite = avatarSprite;
        avatarImage.sprite = avSprite != null ? avSprite : BoardSkin.Dot();
        avatarImage.type = Image.Type.Simple;
        avatarImage.preserveAspect = true;
        avatarImage.raycastTarget = false;

        // ── 右侧栏（留白更大、层级更轻） ──
        float px = 342f, pw = 340f;
        actionValueText = MakeStatPanel(canvas.transform, "行动", "剩余行动", new Vector2(px, 300f), pw, 76f, out actionBarFill);
        litValueText    = MakeStatPanel(canvas.transform, "点亮", "点亮",     new Vector2(px, 214f), pw, 76f, out litBarFill);
        wasteText       = MakeStatPanel(canvas.transform, "无效覆盖", "无效覆盖", new Vector2(px, 128f), pw, 76f, out _);

        // 技能面板（行高放宽，文字与图标分开排）
        float rowH = 48f, rowGap = 8f;
        float skillH = 52f + skills.Length * (rowH + rowGap);
        var skillPanel = RuntimeUI.Panel(canvas.transform, "技能面板", new Vector2(pw, skillH),
            new Vector2(px, 40f - skillH * 0.5f), BoardSkin.PanelBg);
        skillPanel.GetComponent<Image>().sprite = BoardSkin.Rounded();
        skillPanel.GetComponent<Image>().type = Image.Type.Sliced;
        RuntimeUI.Label(skillPanel, "标题", "技能（数字键选择）", 16, TextAnchor.MiddleLeft,
            BoardSkin.InkDim, font, new Vector2(pw - 48f, 20f), new Vector2(0f, skillH * 0.5f - 18f));

        float rowW = pw - 32f;
        for (int i = 0; i < skills.Length; i++)
        {
            int index = i;
            float rowY = skillH * 0.5f - 62f - i * (rowH + rowGap);
            var row = RuntimeUI.Panel(skillPanel, "技能行_" + i, new Vector2(rowW, rowH),
                new Vector2(0f, rowY), new Color(0.13f, 0.13f, 0.17f, 1f));
            var rowImg = row.GetComponent<Image>();
            rowImg.sprite = BoardSkin.Rounded();
            rowImg.type = Image.Type.Sliced;
            rowImg.raycastTarget = true;

            var btn = row.gameObject.AddComponent<Button>();
            btn.targetGraphic = rowImg;
            btn.onClick.AddListener(() => SelectSkill(index));
            skillButtons.Add(btn);

            // 四列固定：键号 | 图标 | 名字 | ×次数
            RuntimeUI.Label(row, "键", (i + 1).ToString(), 16, TextAnchor.MiddleCenter,
                BoardSkin.InkDim, font, new Vector2(22f, 22f), new Vector2(-rowW * 0.5f + 20f, 0f));

            BuildSkillIcon(row, skills[i].shape, new Vector2(-rowW * 0.5f + 56f, 0f));

            var nameText = RuntimeUI.Label(row, "名", skills[i].name, 19, TextAnchor.MiddleLeft,
                BoardSkin.Ink, font, new Vector2(150f, 26f), new Vector2(-rowW * 0.5f + 160f, 0f));
            nameText.horizontalOverflow = HorizontalWrapMode.Overflow;
            skillRowTexts.Add(nameText);

            var charge = RuntimeUI.Label(row, "次", "×" + skills[i].charges, 18, TextAnchor.MiddleRight,
                BoardSkin.Accent, font, new Vector2(46f, 22f), new Vector2(rowW * 0.5f - 30f, 0f));
            skillChargeTexts.Add(charge);
        }

        // 目标面板
        var goalPanel = RuntimeUI.Panel(canvas.transform, "目标面板", new Vector2(pw, 92f),
            new Vector2(px, -244f), BoardSkin.PanelBg);
        goalPanel.GetComponent<Image>().sprite = BoardSkin.Rounded();
        goalPanel.GetComponent<Image>().type = Image.Type.Sliced;
        var goal = RuntimeUI.Label(goalPanel, "目标", BuildGoalText(), 18, TextAnchor.UpperLeft,
            BoardSkin.InkDim, font, new Vector2(pw - 30f, 76f), Vector2.zero);
        goal.horizontalOverflow = HorizontalWrapMode.Wrap;
        goal.verticalOverflow = VerticalWrapMode.Truncate;

        hintText = RuntimeUI.Label(canvas.transform, "提示",
            "WASD 移动（同向连走只算 1 次行动） · 1-" + skills.Length + " 选技能 · ←→↑↓ 翻转 · 空格 释放 · Z 撤销 · R 重置",
            18, TextAnchor.MiddleCenter, BoardSkin.InkDim, font, new Vector2(1160f, 22f), new Vector2(0f, -344f));

        winText = RuntimeUI.Label(canvas.transform, "通关", "", 46, TextAnchor.MiddleCenter,
            BoardSkin.Accent, font, new Vector2(1200f, 70f), Vector2.zero);
        winText.gameObject.SetActive(false);
    }

    void HideStrayPreviewCanvases()
    {
        foreach (var cv in FindObjectsOfType<Canvas>())
        {
            if (cv == null || cv.name == "棋盘UI") continue;
            if (cv.name.Contains("预览") || cv.name.Contains("编辑"))
            {
                cv.gameObject.SetActive(false);
                Debug.Log("[棋盘] 隐藏场景里的旧预览画布：" + cv.name);
            }
        }
    }

    string BuildGoalText()
    {
        int playable = board != null ? board.PlayableCount : width * height;
        string g = "目标：点亮全部 " + playable + " 格（" + width + "×" + height + "）。\n";
        if (moveLimit > 0) g += "行动上限 " + moveLimit + " 次。\n";
        g += "镜像格会以自身为原点再翻一份形状。";
        return g;
    }

    Text MakeStatPanel(Transform parent, string name, string label, Vector2 pos, float w, float h, out Image barFill)
    {
        var panel = RuntimeUI.Panel(parent, name, new Vector2(w, h), pos, BoardSkin.PanelBg);
        panel.GetComponent<Image>().sprite = BoardSkin.Rounded();
        panel.GetComponent<Image>().type = Image.Type.Sliced;

        RuntimeUI.Label(panel, "标题", label, 18, TextAnchor.MiddleLeft, BoardSkin.InkDim, font,
            new Vector2(w - 32f, 20f), new Vector2(0f, 30f));

        var value = RuntimeUI.Label(panel, "值", "—", 30, TextAnchor.MiddleLeft, BoardSkin.Ink, font,
            new Vector2(w - 32f, 34f), new Vector2(0f, 4f));
        value.fontStyle = FontStyle.Bold;

        var barBg = RuntimeUI.Panel(panel, "条底", new Vector2(w - 32f, 6f), new Vector2(0f, -28f),
            new Color(0.2f, 0.2f, 0.26f, 1f));
        barBg.GetComponent<Image>().sprite = BoardSkin.Rounded();
        barBg.GetComponent<Image>().type = Image.Type.Sliced;

        var fill = RuntimeUI.Panel(barBg, "条", new Vector2(w - 32f, 6f), Vector2.zero, BoardSkin.Accent);
        var fillRt = fill.GetComponent<RectTransform>();
        fillRt.anchorMin = new Vector2(0f, 0f);
        fillRt.anchorMax = new Vector2(1f, 1f);
        fillRt.offsetMin = Vector2.zero;
        fillRt.offsetMax = Vector2.zero;
        fillRt.pivot = new Vector2(0f, 0.5f);
        fill.GetComponent<Image>().type = Image.Type.Filled;
        fill.GetComponent<Image>().fillMethod = Image.FillMethod.Horizontal;
        fill.GetComponent<Image>().fillAmount = 1f;
        fill.GetComponent<Image>().sprite = BoardSkin.Rounded();
        fill.GetComponent<Image>().color = BoardSkin.Accent;
        barFill = fill.GetComponent<Image>();

        return value;
    }

    void BuildUI()
    {
        if (!guidedMode)
        {
            RemoveEditorPreview();     // 不再用场景里那套旧排版
            BuildDemoUI();
            return;
        }

        if (TryAdoptPreviewUI()) { Refresh(); return; }

        if (font == null) font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

        var canvas = RuntimeUI.CreateCanvas("棋盘UI", 50);
        RuntimeUI.Panel(canvas.transform, "背景", new Vector2(4000f, 3000f), Vector2.zero, frameColor);

        // 不再画顶部大字标题（人偶名放在覆盖率那一行里）
        coverageText = RuntimeUI.Label(canvas.transform, "覆盖率", "", 26,
            TextAnchor.MiddleCenter, accentColor, font, new Vector2(1200f, 44f), new Vector2(0f, 470f));
        if (hideStatusLine || guidedMode) coverageText.gameObject.SetActive(false);

        // 棋盘
        var boardRoot = new GameObject("棋盘", typeof(RectTransform));
        boardRoot.transform.SetParent(canvas.transform, false);
        var boardRect = boardRoot.GetComponent<RectTransform>();
        boardRect.anchorMin = boardRect.anchorMax = new Vector2(0.5f, 0.5f);
        boardRect.pivot = new Vector2(0.5f, 0.5f);
        boardRect.anchoredPosition = adoptBoardPos.x > -9000f
            ? adoptBoardPos
            : new Vector2(0f, guidedMode ? 10f : 60f);
        boardRect.sizeDelta = new Vector2(width * cellSize + (width - 1) * gap,
                                          height * cellSize + (height - 1) * gap);

        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                int cx = x, cy = y;
                var cell = RuntimeUI.Panel(boardRoot.transform, "格_" + x + "_" + y,
                    new Vector2(cellSize, cellSize), CellPosition(x, y), darkColor);
                var image = cell.GetComponent<Image>();
                image.raycastTarget = true;

                var button = cell.gameObject.AddComponent<Button>();
                button.targetGraphic = image;
                button.onClick.AddListener(() =>
        {
            if (guidedMode) { SetHint("教学里只用键盘：跟着箭头按提示的键"); return; }
            OnCellClicked(cx, cy);
        });

                var art = FindCellArt(cx, cy);
                if (art != null)
                {
                    image.sprite = art;
                    image.type = Image.Type.Simple;
                    image.preserveAspect = false;   // 铺满整格
                }

                var label = RuntimeUI.Label(cell, "字", "", 30, TextAnchor.MiddleCenter,
                    new Color(0.85f, 0.87f, 0.9f, 0.55f), font,
                    new Vector2(cellSize, cellSize), Vector2.zero);
                if (board.IsBlocked(cx, cy)) label.text = "—";

                cellImages.Add(image);
            }
        }

        // 小人
        cursor = new Vector2Int(width / 2, height / 2);
        var avatar = RuntimeUI.Panel(boardRoot.transform, "小人",
            new Vector2(cellSize * 0.62f, cellSize * 0.62f), CellPosition(cursor.x, cursor.y), Color.white);
        avatarImage = avatar.GetComponent<Image>();
        var sprite = BoardSession.DollSprite != null ? BoardSession.DollSprite : avatarSprite;
        avatarImage.sprite = sprite != null ? sprite : Marker.White;
        avatarImage.type = Image.Type.Simple;
        avatarImage.preserveAspect = true;
        avatarImage.color = BoardSession.DollSprite != null ? Color.white : new Color(0.9f, 0.33f, 0.28f, 1f);
        avatarImage.raycastTarget = false;

        bool simple = guidedMode;   // 教学：只留棋盘 + 小人

        if (!simple)
        {
        // 技能按钮
        float totalWidth = skills.Length * 230f + (skills.Length - 1) * 120f;
        for (int i = 0; i < skills.Length; i++)
        {
            int index = i;
            float x = -totalWidth * 0.5f + 115f + i * 350f;

            var slot = RuntimeUI.Panel(canvas.transform, "技能_" + skills[i].name,
                new Vector2(230f, 76f), new Vector2(x, -350f), new Color(0.18f, 0.20f, 0.25f, 1f));
            var image = slot.GetComponent<Image>();
            image.raycastTarget = true;

            var button = slot.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            button.onClick.AddListener(() =>
        {
            if (guidedMode) { SetHint("教学里只用键盘：跟着箭头按提示的键"); return; }
            SelectSkill(index);
        });
            skillButtons.Add(button);

            BuildSkillIcon(slot, skills[i].shape);

            skillChargeTexts.Add(MakeChargeLabel(slot));
        }

        // 重置
        var reset = RuntimeUI.Panel(canvas.transform, "重置", new Vector2(170f, 56f),
            new Vector2(820f, -350f), new Color(0.18f, 0.20f, 0.25f, 1f));
        var resetImage = reset.GetComponent<Image>();
        resetImage.raycastTarget = true;
        var resetButton = reset.gameObject.AddComponent<Button>();
        resetButton.targetGraphic = resetImage;
        resetButton.onClick.AddListener(() =>
        {
            if (guidedMode) { SetHint("教学里只用键盘：跟着箭头按提示的键"); return; }
            ResetPuzzle();
        });
        RuntimeUI.Label(reset, "字", "重置 (R)", 26, TextAnchor.MiddleCenter, textColor, font,
            new Vector2(170f, 56f), Vector2.zero);

        RuntimeUI.Label(canvas.transform, "图例",
            "紫色格 = 镜像格：技能盖到它时，这块形状会以它为原点再翻一份",
            22, TextAnchor.MiddleCenter, new Color(0.76f, 0.66f, 0.96f), font,
            new Vector2(1400f, 30f), new Vector2(0f, -392f));

        hintText = RuntimeUI.Label(canvas.transform, "提示", "WASD 移动：换方向走 1 格 = 1 次行动，同向连走免费　·　1-6 选技能 · ←→↑↓ 翻转 · 空格 释放（不扣行动）· Z 撤销 · R 重置 · Esc 退出", 24,
            TextAnchor.MiddleCenter, new Color(0.7f, 0.72f, 0.75f), font,
            new Vector2(1400f, 40f), new Vector2(0f, -430f));

        }   // end !simple

        winText = RuntimeUI.Label(canvas.transform, "通关", "", 46, TextAnchor.MiddleCenter,
            accentColor, font, new Vector2(1200f, 70f), new Vector2(0f, 0f));
        winText.gameObject.SetActive(false);
    }

    /// <summary>
    /// 有 JSON 就以 JSON 为准：大小、哑格、技能、初始亮格、翻转开关、通关阈值。
    /// 没有 JSON 就用 Inspector 上的值。
    /// </summary>
    void ApplyLayoutIfAny()
    {
        var layout = PuzzleLayoutLoader.Load(layoutJson);
        if (layout == null) return;

        if (layout.width > 0) width = layout.width;
        if (layout.height > 0) height = layout.height;

        if (layout.blockedCells != null) blockedCells = layout.blockedCells;

        toggleCells = layout.toggleCells;
        if (layout.clearThreshold > 0f) clearThreshold = layout.clearThreshold;

        if (layout.skills != null && layout.skills.Count > 0)
        {
            var list = new List<PuzzleSkill>();
            foreach (var s in layout.skills)
            {
                list.Add(new PuzzleSkill(s.name, PuzzleLayoutLoader.ParseShape(s.shape), s.charges));
            }
            skills = list.ToArray();
        }

        if (layout.startX >= 0) { startX = layout.startX; startY = layout.startY; }
        moveLimit = layout.moveLimit;

        // 镜像格先存起来，board 建好后再塞进去（ApplyLayoutIfAny 早于 board 创建）
        mirrorCells = layout.mirrorCells;
        pendingLit = layout.litCells;

        Debug.Log("[棋盘] 已按 JSON 加载：" + layoutJson.name + "（" + width + "×" + height + "，" +
                  (skills == null ? 0 : skills.Length) + " 个技能）");
    }

    Vector2 CellPosition(int x, int y)
    {
        float step = cellSize + gap;
        return new Vector2((x - (width - 1) * 0.5f) * step, (y - (height - 1) * 0.5f) * step);
    }

    // ---------------- 交互 ----------------

    /// <summary>技能卡右下角的「× N」：大号加粗 + 深色描边，深色卡面上也看得清。</summary>
    Text MakeChargeLabel(RectTransform slot)
    {
        // 放到技能卡右边外面，不压住示意图
        var label = RuntimeUI.Label(slot, "次", "", 36, TextAnchor.MiddleLeft, accentColor, font,
            new Vector2(110f, 46f), new Vector2(120f, 0f));
        label.fontStyle = FontStyle.Bold;
        label.horizontalOverflow = HorizontalWrapMode.Overflow;
        label.verticalOverflow = VerticalWrapMode.Overflow;
        var outline = label.gameObject.AddComponent<Outline>();
        outline.effectColor = new Color(0.02f, 0.03f, 0.05f, 1f);
        outline.effectDistance = new Vector2(2f, -2f);
        return label;
    }

    /// <summary>技能按钮里画一个 3×3 的小图：亮起来的那几格就是这个技能会点亮的位置。</summary>
    void BuildSkillIcon(RectTransform slot, PuzzleShape shape)
    {
        BuildSkillIcon(slot, shape, new Vector2(0f, 4f));
    }

    void BuildSkillIcon(RectTransform slot, PuzzleShape shape, Vector2 basePos)
    {
        var offsets = new List<Vector2Int>(PuzzleSkill.Offsets(shape));
        float cell = 16f, step = 20f;

        for (int y = -1; y <= 1; y++)
        {
            for (int x = -1; x <= 1; x++)
            {
                bool on = offsets.Contains(new Vector2Int(x, y));
                var pos = basePos + new Vector2(x * step, y * step);
                var dot = RuntimeUI.Panel(slot, "点", new Vector2(cell, cell), pos,
                    on ? accentColor : new Color(0.45f, 0.48f, 0.54f, 0.35f));
                var image = dot.GetComponent<Image>();
                image.raycastTarget = false;
            }
        }
    }

    void SelectSkill(int index)
    {
        if (finished) return;
        if (skills[index].charges <= 0)
        {
            SetHint("「" + skills[index].name + "」已经用完了");
            return;
        }

        selectedSkill = index;
        Image slotImage = index < skillButtons.Count ? skillButtons[index].GetComponent<Image>() : null;
        if (slotImage != null && isActiveAndEnabled) StartCoroutine(PulseRoutine(slotImage, 0f));
        SetHint("已选第 " + (index + 1) + " 个技能（看按钮上的小图案），空格或点格子放");
        Refresh();
    }

    void OnCellClicked(int x, int y)
    {
        if (guidedMode) return;
        cursor = new Vector2Int(x, y);
        SnapCursor();
        CastAt(x, y);
    }

    /// <summary>照设计稿：锚点=小人所在格；形状按 ←→↑↓ 翻转；覆盖到镜像格时整块 180° 再出现一次。</summary>
    void CastAt(int x, int y)
    {
        if (finished) return;
        if (!board.InBounds(x, y) || board.IsBlocked(x, y)) { SetHint("这一格用不了"); return; }
        if (selectedSkill < 0) { SetHint("先按 1-6 选一个技能"); return; }

        var skill = skills[selectedSkill];
        if (skill.charges <= 0) { SetHint("「" + skill.name + "」已经用完了"); return; }

        var offsets = FlippedOffsets(skill.shape);
        var cells = board.Expand(offsets, new Vector2Int(x, y));
        if (cells.Count == 0) { SetHint("这个位置覆盖不到棋盘内"); return; }

        PushHistory();
        int skillIndex = selectedSkill;
        skill.charges--;

        int added = 0;
        for (int i = 0; i < cells.Count; i++)
        {
            var c = cells[i];
            if (!board.IsLit(c.x, c.y))
            {
                board.SetLit(c.x, c.y, true);
                added++;
            }
        }

        lastDir = Vector2Int.zero;   // 施法会打断连续移动
        if (skill.charges <= 0) selectedSkill = -1;

        Refresh();
        SkillUsed?.Invoke(skillIndex, skill.name, skill.charges);

        for (int i = 0; i < cells.Count; i++)
        {
            var c = cells[i];
            float delay = Mathf.Abs(c.x - x) + Mathf.Abs(c.y - y);
            PulseCell(c.x, c.y, delay * 0.022f);
        }
        PulseAvatar();

        if (added == 0) SetHint("无效覆盖：" + cells.Count + " 格已经全亮了");
        else SetHint("");

        if (!finished && board.LitCount >= board.PlayableCount)
        {
            finished = true;
            StartCoroutine(WinRoutine());
        }
    }

    List<Vector2Int> FlippedOffsets(PuzzleShape shape)
    {
        var offsets = PuzzleSkill.Offsets(shape);
        var list = new List<Vector2Int>(offsets.Length);
        for (int i = 0; i < offsets.Length; i++)
        {
            int ox = flipX ? -offsets[i].x : offsets[i].x;
            int oy = flipY ? -offsets[i].y : offsets[i].y;
            list.Add(new Vector2Int(ox, oy));
        }
        return list;
    }

    static string ShapeSignature(PuzzleShape shape, bool fx, bool fy)
    {
        var offsets = PuzzleSkill.Offsets(shape);
        var keys = new List<string>(offsets.Length);
        for (int i = 0; i < offsets.Length; i++)
        {
            int ox = fx ? -offsets[i].x : offsets[i].x;
            int oy = fy ? -offsets[i].y : offsets[i].y;
            keys.Add(ox + "," + oy);
        }
        keys.Sort(System.StringComparer.Ordinal);
        return string.Join("|", keys.ToArray());
    }

    void FlipHorizontal()
    {
        if (selectedSkill < 0) { SetHint("先选一个技能再翻转方向"); return; }
        var shape = skills[selectedSkill].shape;
        if (ShapeSignature(shape, !flipX, flipY) == ShapeSignature(shape, flipX, flipY))
        {
            SetHint("这个方向翻转不会改变技能形状");
            return;
        }
        flipX = !flipX;
        Refresh();
        SetHint("技能方向：左右翻转" + (flipX ? "（已翻）" : "") + (flipY ? " · 上下翻转（已翻）" : ""));
    }

    void FlipVertical()
    {
        if (selectedSkill < 0) { SetHint("先选一个技能再翻转方向"); return; }
        var shape = skills[selectedSkill].shape;
        if (ShapeSignature(shape, flipX, !flipY) == ShapeSignature(shape, flipX, flipY))
        {
            SetHint("这个方向翻转不会改变技能形状");
            return;
        }
        flipY = !flipY;
        Refresh();
        SetHint("技能方向：" + (flipX ? "左右翻转（已翻）· " : "") + "上下翻转" + (flipY ? "（已翻）" : ""));
    }

    void PushHistory()
    {
        var litSnap = new bool[width * height];
        for (int y = 0; y < height; y++)
            for (int x = 0; x < width; x++)
                litSnap[y * width + x] = board.IsLit(x, y);

        var chargesSnap = new int[skills.Length];
        for (int i = 0; i < skills.Length; i++) chargesSnap[i] = skills[i].charges;

        historyLit.Add(litSnap);
        historyCharges.Add(chargesSnap);
        historyPos.Add(cursor);
        historyUsed.Add(movesUsed);
        historyDir.Add(lastDir);

        if (historyLit.Count > 64)
        {
            historyLit.RemoveAt(0); historyCharges.RemoveAt(0); historyPos.RemoveAt(0);
            historyUsed.RemoveAt(0); historyDir.RemoveAt(0);
        }
    }

    void Undo()
    {
        if (historyLit.Count == 0) { SetHint("没有可以撤销的了"); return; }

        int last = historyLit.Count - 1;
        var litSnap = historyLit[last];
        var chargesSnap = historyCharges[last];

        for (int y = 0; y < height; y++)
            for (int x = 0; x < width; x++)
                board.SetLit(x, y, litSnap[y * width + x]);

        for (int i = 0; i < skills.Length && i < chargesSnap.Length; i++) skills[i].charges = chargesSnap[i];

        cursor = historyPos[last];
        movesUsed = historyUsed[last];
        lastDir = historyDir[last];
        finished = false;

        historyLit.RemoveAt(last); historyCharges.RemoveAt(last); historyPos.RemoveAt(last);
        historyUsed.RemoveAt(last); historyDir.RemoveAt(last);

        SnapCursor();
        Refresh();
        SetHint("撤销了上一步");
    }

    void DebugClear()
    {
        for (int y = 0; y < height; y++)
            for (int x = 0; x < width; x++)
                if (!board.IsBlocked(x, y)) board.SetLit(x, y, true);

        Refresh();
        SetHint("[调试] 一键完成：全部点亮");

        if (!finished)
        {
            finished = true;
            StartCoroutine(WinRoutine());
        }
    }

    void GrantRewards()
    {
        if (rewards == null || rewards.Length == 0) return;
        var gp = GameProgress.Ensure();
        string got = "";
        for (int i = 0; i < rewards.Length; i++)
        {
            var r = rewards[i];
            if (r == null || string.IsNullOrEmpty(r.itemId) || r.count <= 0) continue;
            string nm = string.IsNullOrEmpty(r.itemName) ? r.itemId : r.itemName;
            gp.AddItem(r.itemId, r.count, nm);
            got += (got.Length > 0 ? "、" : "") + nm + " ×" + r.count;
            Debug.Log("[棋盘奖励] " + EventId + " 发放 " + r.itemId + " ×" + r.count + "（" + nm + "）");
        }
        gp.Save();
        if (InventoryUI.Instance != null) InventoryUI.Instance.Refresh();
        if (got.Length > 0) ShelterHUD.Instance?.Toast("获得 " + got);
    }

    IEnumerator WinRoutine()
    {
        Cleared?.Invoke();
        GrantRewards();
        winText.text = "全部点亮 · 通关";
        winText.gameObject.SetActive(true);
        SetHint("事件一完成，正在返回第 0 层…");
        ShelterHUD.Instance?.Toast("覆盖 " + Mathf.RoundToInt(board.Coverage * 100f) + "% · 事件一完成");

        yield return new WaitForSecondsRealtime(1.4f);

        if (!string.IsNullOrEmpty(returnScene) && Application.CanStreamedLevelBeLoaded(returnScene))
        {
            GameProgress.Ensure().MarkEventCleared(EventId);
            SceneFade.FadeTo(returnScene, 0.45f, 0.3f, 0.85f);
            yield break;
        }

        Complete();
    }

    /// <summary>重置棋盘。restoreCharges = true 时技能次数也回到初始值（外部调也行）。</summary>
    public void ResetBoard(bool restoreCharges = false)
    {
        if (finished) return;
        board.Reset();

        if (restoreCharges && initialCharges != null)
        {
            for (int i = 0; i < skills.Length && i < initialCharges.Length; i++)
                skills[i].charges = initialCharges[i];
        }

        selectedSkill = -1;
        movesUsed = 0;
        lastDir = Vector2Int.zero;
        historyLit.Clear(); historyCharges.Clear(); historyPos.Clear();
        historyUsed.Clear(); historyDir.Clear();
        movesUsed = 0;
        SetHint(restoreCharges ? "棋盘、步数、技能次数都已重置" : "棋盘已清空（技能次数不返还）");
        Refresh();
    }

    void ResetPuzzle() { ResetBoard(true); }

    void SetHint(string text)
    {
        if (hintText != null) hintText.text = text;
    }

    Sprite FindCellArt(int x, int y)
    {
        if (cellArts == null) return null;
        for (int i = 0; i < cellArts.Length; i++)
        {
            var a = cellArts[i];
            if (a != null && a.sprite != null && a.x == x && a.y == y) return a.sprite;
        }
        return null;
    }

    /// <summary>请求刷新：同一帧内多次调用只会真正执行一次（LateUpdate 里做），避免掉帧。</summary>
    // 美术给的格子图：没点亮 / 点亮
    static Sprite sCellNormal, sCellLit;
    static bool sCellLoaded;
    static void LoadCellSprites()
    {
        if (sCellLoaded) return;
        sCellLoaded = true;
        sCellNormal = Resources.Load<Sprite>("Board/cell_normal_c");
        sCellLit = Resources.Load<Sprite>("Board/cell_lit_c");
    }

    void Refresh()
    {
        refreshDirty = true;
    }

    void LateUpdate()
    {
        if (!refreshDirty) return;
        refreshDirty = false;
        DoRefresh();
    }

    void DoRefresh()
    {
        CollectPreview();

        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                var image = cellImages[y * width + x];
                if (image == null) continue;

                if (FindCellArt(x, y) != null)
                {
                    // 换成图片的格子：没点亮＝原图；点亮＝变红
                    bool artOn = board.IsLit(x, y);
                    image.color = artOn ? litColor : Color.white;
                    CellChanged?.Invoke(x, y, artOn);
                }
                else if (board.IsBlocked(x, y))
                {
                    image.color = blockedColor;
                }
                else
                {
                    bool on = board.IsLit(x, y);
                    LoadCellSprites();
                    if (!board.IsMirror(x, y) && sCellNormal != null && sCellLit != null)
                    {
                        // 有美术图就贴图：未点亮＝W015，点亮＝W016
                        image.sprite = on ? sCellLit : sCellNormal;
                        image.type = Image.Type.Sliced;
                        image.color = Color.white;
                    }
                    else if (board.IsMirror(x, y)) image.color = on ? mirrorLitColor : mirrorColor;
                    else image.color = on ? litColor : darkColor;
                    CellChanged?.Invoke(x, y, on);
                }
            }
        }

        // 预点亮：demo 的做法是给格子套一圈亮边（不改棋盘状态，也不改底色）
        if (previewRings != null)
        {
            for (int i = 0; i < previewRings.Length; i++)
            {
                if (previewRings[i] == null) continue;
                bool on = previewFresh.Contains(i) || previewMirror.Contains(i) || previewOverlap.Contains(i);
                previewRings[i].enabled = on;
                if (!on) continue;
                if (previewOverlap.Contains(i))
                    previewRings[i].color = new Color(0.95f, 0.72f, 0.40f, 0.75f);
                else if (previewMirror.Contains(i))
                    previewRings[i].color = new Color(BoardSkin.PreviewRing.r, BoardSkin.PreviewRing.g, 1f, 1f);
                else
                    previewRings[i].color = BoardSkin.PreviewRing;
            }
        }

        for (int i = 0; !guidedMode && i < skills.Length && i < skillButtons.Count; i++)
        {
            bool usable = skills[i].charges > 0;
            string chargeStr = "×" + skills[i].charges;
            if (lastChargeText == null || lastChargeText.Length != skills.Length)
                lastChargeText = new string[skills.Length];
            if (lastChargeText[i] != chargeStr)
            {
                lastChargeText[i] = chargeStr;
                skillChargeTexts[i].text = chargeStr;
            }
            skillChargeTexts[i].color = usable ? accentColor : new Color(0.5f, 0.5f, 0.5f);

            var image = skillButtons[i].GetComponent<Image>();
            if (i == selectedSkill) image.color = new Color(0.95f, 0.72f, 0.35f, 1f);
            else image.color = usable ? new Color(0.22f, 0.25f, 0.31f, 1f) : new Color(0.13f, 0.14f, 0.16f, 1f);

            if (i < skillTexts.Count) skillTexts[i].color = usable ? textColor : new Color(0.55f, 0.55f, 0.55f);
            skillButtons[i].interactable = usable;
        }

        int lit = board.LitCount;
        int playable = board.PlayableCount;

        // —— demo 版右栏 ——
        if (actionValueText != null)
        {
            int leftMoves = moveLimit > 0 ? Mathf.Max(0, moveLimit - movesUsed) : -1;
            actionValueText.text = leftMoves >= 0 ? (leftMoves + " / " + moveLimit) : "不限";
            if (actionBarFill != null)
                actionBarFill.fillAmount = moveLimit > 0 ? Mathf.Clamp01((float)leftMoves / moveLimit) : 1f;
            if (litValueText != null) litValueText.text = lit + " / " + playable;
            if (litBarFill != null)
                litBarFill.fillAmount = playable > 0 ? Mathf.Clamp01((float)lit / playable) : 0f;
            if (wasteText != null)
            {
                int total = previewFresh.Count + previewMirror.Count + previewOverlap.Count;
                float waste = total > 0 ? (float)previewOverlap.Count / total * 100f : 0f;
                wasteText.text = waste.ToString("0.0") + " %";
            }
        }
        int percent = Mathf.RoundToInt(board.Coverage * 100f);
        if (coverageText != null && coverageText.gameObject.activeSelf)
        {
            string who = string.IsNullOrEmpty(BoardSession.DollName) ? "" : BoardSession.DollName + "　·　";
            int left = moveLimit > 0 ? Mathf.Max(0, moveLimit - movesUsed) : -1;

            string actionPart = left > 0
                ? "剩余 " + left + " 步　·　"
                : (left == 0 ? "步数已用完　·　" : "步数不限　·　");

            string coverageStr = actionPart + who + "点亮 " + lit + " / " + playable
                + "　·　" + percent + "%";
            if (lastCoverageText != coverageStr)
            {
                lastCoverageText = coverageStr;
                coverageText.text = coverageStr;
            }

            // 行动次数快用完时整行变色提醒
            coverageText.color = left == 0 ? new Color(0.95f, 0.42f, 0.38f)
                               : left > 0 && left <= 2 ? new Color(0.96f, 0.80f, 0.42f)
                                                       : accentColor;
        }

        CoverageChanged?.Invoke(board.Coverage, lit, playable);
    }

    Vector2 CursorPosition()
    {
        return CellPosition(cursor.x, cursor.y) + new Vector2(0f, cellSize * 0.3f);
    }

    void SnapCursor()
    {
        if (avatarImage == null) return;
        avatarTo = CursorPosition();
        avatarFrom = avatarTo;
        avatarT = 1f;
        avatarImage.rectTransform.anchoredPosition = avatarTo;
    }

    void UpdateCursor()
    {
        if (avatarImage == null) return;
        avatarFrom = avatarImage.rectTransform.anchoredPosition;
        avatarTo = CursorPosition();
        avatarT = 0f;
    }

    /// <summary>每帧把小人往目标格平滑推进（不是瞬移）。</summary>
    void AnimateAvatar()
    {
        if (avatarImage == null || avatarT >= 1f) return;
        avatarT = Mathf.Min(1f, avatarT + Time.deltaTime / Mathf.Max(0.02f, avatarStep));
        float k = Mathf.SmoothStep(0f, 1f, avatarT);
        avatarImage.rectTransform.anchoredPosition = Vector2.LerpUnclamped(avatarFrom, avatarTo, k);
    }

    /// <summary>格子闪一下：亮起来的地方放大 + 提亮，再回落到正常色。</summary>
    void PulseCell(int x, int y, float delay = 0f)
    {
        int index = y * width + x;
        if (index < 0 || index >= cellImages.Count) return;
        var image = cellImages[index];
        if (image != null && isActiveAndEnabled) StartCoroutine(PulseRoutine(image, delay));
    }

    IEnumerator PulseRoutine(Image image, float delay)
    {
        if (delay > 0f) yield return new WaitForSecondsRealtime(delay);
        if (image == null) yield break;

        var rt = image.rectTransform;
        Color baseColor = image.color;
        Color flash = baseColor.a < 1f ? Color.Lerp(baseColor, Color.white, 0.65f) : baseColor;
        float t = 0f, dur = 0.18f;

        while (t < dur && image != null)
        {
            t += Time.deltaTime;
            float k = Mathf.Clamp01(t / dur);
            image.color = Color.Lerp(flash, baseColor, k);
            rt.localScale = Vector3.one * (1.12f - 0.12f * k);
            yield return null;
        }

        if (image != null)
        {
            image.color = baseColor;
            rt.localScale = Vector3.one;
        }
    }

    void PulseAvatar()
    {
        if (avatarImage != null && isActiveAndEnabled) StartCoroutine(PulseAvatarRoutine());
    }

    IEnumerator PulseAvatarRoutine()
    {
        var rt = avatarImage.rectTransform;
        float t = 0f, dur = 0.14f;
        while (t < dur && avatarImage != null)
        {
            t += Time.deltaTime;
            float k = Mathf.Clamp01(t / dur);
            rt.localScale = Vector3.one * (1f + 0.14f * Mathf.Sin(k * Mathf.PI));
            yield return null;
        }
        if (avatarImage != null) rt.localScale = Vector3.one;
    }

    void MoveCursor(int dx, int dy)
    {
        if (finished) return;

        var dir = new Vector2Int(dx, dy);
        var next = new Vector2Int(Mathf.Clamp(cursor.x + dx, 0, width - 1),
                                  Mathf.Clamp(cursor.y + dy, 0, height - 1));

        if (next == cursor) { SetHint("走到棋盘外了"); return; }
        if (board.IsBlocked(next.x, next.y)) { SetHint("这里是形状外 / 障碍格，走不过去"); return; }

        int cost = (lastDir == dir) ? 0 : 1;   // 往同一个方向连着走不算新行动
        if (!ignoreMoveLimit && moveLimit > 0 && movesUsed + cost > moveLimit)
        {
            SetHint("行动用完了（已用 " + movesUsed + " / " + moveLimit + "）· 只能同向继续走 · R 重置");
            if (ShelterHUD.Instance != null) ShelterHUD.Instance.Toast("行动次数用完了 · 按 R 重置棋盘");
            return;
        }

        PushHistory();
        movesUsed += cost;
        cursor = next;
        lastDir = dir;
        UpdateCursor();
        Refresh();          // 走位后立刻重算预点亮（以前靠每帧刷新兜着）

        if (cost > 0 && moveLimit > 0)
            SetHint("换方向走 1 格 · 消耗 1 次行动（剩 " + Mathf.Max(0, moveLimit - movesUsed) + " / " + moveLimit + "）");
        else if (cost > 0)
            SetHint("换方向走 1 格 · 消耗 1 次行动");
        else
            SetHint(board.IsMirror(next.x, next.y)
            ? "这一格是镜像格：盖上去的形状会以它为原点再翻一份"
            : "同向连走 · 不消耗行动");
    }

    void CastSelected()
    {
        if (finished) return;
        CastAt(cursor.x, cursor.y);
    }

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.Escape) && Allowed(KeyCode.Escape))
        {
            PauseMenu.Toggle();
            return;
        }

        if (finished) return;
        if (inputLocked) return;

        if (Input.GetKeyDown(KeyCode.R) && Allowed(KeyCode.R)) { ResetPuzzle(); return; }

        if ((Input.GetKeyDown(KeyCode.LeftArrow) || Input.GetKeyDown(KeyCode.RightArrow)) && (Allowed(KeyCode.LeftArrow) || Allowed(KeyCode.RightArrow)))
        {
            FlipHorizontal();
            return;
        }

        if ((Input.GetKeyDown(KeyCode.UpArrow) || Input.GetKeyDown(KeyCode.DownArrow)) && (Allowed(KeyCode.UpArrow) || Allowed(KeyCode.DownArrow)))
        {
            FlipVertical();
            return;
        }

        if (Input.GetKeyDown(KeyCode.Z) && Allowed(KeyCode.Z)) { Undo(); return; }

        if (allowDebugClear && Input.GetKeyDown(KeyCode.Tab) && Allowed(KeyCode.Tab))
        {
            DebugClear();
            return;
        }

        for (int i = 0; i < skills.Length && i < 9; i++)
            if (Input.GetKeyDown(KeyCode.Alpha1 + i) && Allowed(KeyCode.Alpha1 + i)) SelectSkill(i);

        AnimateAvatar();
        if (castCooldown > 0f) castCooldown -= Time.deltaTime;

        bool left = Input.GetKey(KeyCode.A) && Allowed(KeyCode.A);
        bool right = Input.GetKey(KeyCode.D) && Allowed(KeyCode.D);
        bool up = Input.GetKey(KeyCode.W) && Allowed(KeyCode.W);
        bool down = Input.GetKey(KeyCode.S) && Allowed(KeyCode.S);

        int dx = right ? 1 : (left ? -1 : 0);
        int dy = up ? 1 : (down ? -1 : 0);
        if (dx != 0 && dy != 0) dy = 0;   // 斜着按就先走横向

        bool pressedNow =
            (Input.GetKeyDown(KeyCode.A) && Allowed(KeyCode.A)) || (Input.GetKeyDown(KeyCode.D) && Allowed(KeyCode.D)) ||
            (Input.GetKeyDown(KeyCode.W) && Allowed(KeyCode.W)) || (Input.GetKeyDown(KeyCode.S) && Allowed(KeyCode.S));

        if ((dx != 0 || dy != 0) && (pressedNow || Time.time >= nextMove))
        {
            MoveCursor(dx, dy);
            nextMove = Time.time + (pressedNow ? 0.26f : moveRepeat);
        }

        if (Input.GetKeyDown(KeyCode.Space) && castCooldown <= 0f && Allowed(KeyCode.Space))
        {
            CastSelected();
            castCooldown = CastInterval;
        }
    }
}


using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 进棋盘前先播一段主角自己的话，空格翻页/跳过，说完才放开棋盘输入。
/// </summary>
public class BoardIntro : MonoBehaviour
{
    public PuzzleController board;
    public string speaker = "主角";
    public string[] lines = new string[0];
    public Font font;
    public bool lockBoardWhileTalking = true;

    /// <summary>开场独白是否还挂着（其他脚本据此忽略按键）。</summary>
    public static bool Talking { get; private set; }

    Canvas canvas;
    Text speakerText;
    Text bodyText;
    Text hintText;
    int page;

    void Start()
    {
        if (board == null) board = FindObjectOfType<PuzzleController>();
        if (lines == null || lines.Length == 0) { Finish(); return; }
        if (lockBoardWhileTalking && board != null) board.inputLocked = true;
        Talking = true;
        Build();
        Show(0);
    }

    void Build()
    {
        var go = new GameObject("开场对话", typeof(Canvas), typeof(CanvasScaler));
        go.transform.SetParent(transform, false);
        canvas = go.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 85;
        var scaler = go.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);

        var panel = new GameObject("面板", typeof(RectTransform), typeof(Image));
        panel.transform.SetParent(go.transform, false);
        var rt = panel.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0f, 0f);
        rt.anchorMax = new Vector2(1f, 0f);
        rt.pivot = new Vector2(0.5f, 0f);
        rt.sizeDelta = new Vector2(-260f, 300f);
        rt.anchoredPosition = new Vector2(0f, 70f);
        panel.GetComponent<Image>().color = new Color(0.03f, 0.04f, 0.06f, 0.94f);

        speakerText = MakeText(panel.transform, "说话人", 34, TextAnchor.UpperLeft,
            new Color(1f, 0.86f, 0.62f), new Vector2(-40f, -28f), new Vector2(600f, 48f));
        bodyText = MakeText(panel.transform, "正文", 38, TextAnchor.UpperLeft,
            new Color(0.93f, 0.93f, 0.9f), new Vector2(-40f, -86f), new Vector2(560f, 54f));
        hintText = MakeText(panel.transform, "提示", 24, TextAnchor.LowerRight,
            new Color(0.85f, 0.87f, 0.9f, 0.6f), new Vector2(40f, 18f), new Vector2(420f, 34f));
        hintText.text = "空格 继续";
    }

    Text MakeText(Transform parent, string name, int size, TextAnchor anchor, Color color, Vector2 offset, Vector2 sizeDelta)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Text));
        go.transform.SetParent(parent, false);
        var text = go.GetComponent<Text>();
        text.font = font != null ? font : Resources.Load<Font>("Fonts/SimHei");
        text.fontSize = size;
        text.alignment = anchor;
        text.color = color;
        text.horizontalOverflow = HorizontalWrapMode.Wrap;
        text.verticalOverflow = VerticalWrapMode.Overflow;
        text.raycastTarget = false;
        var rt = go.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0f, 1f);
        rt.anchorMax = new Vector2(0f, 1f);
        rt.pivot = new Vector2(0f, 1f);
        rt.anchoredPosition = offset;
        rt.sizeDelta = sizeDelta;
        return text;
    }

    void Show(int index)
    {
        page = index;
        speakerText.text = speaker;
        bodyText.text = lines[index];
        hintText.text = (index + 1 < lines.Length ? "空格 继续" : "空格 开始");
    }

    void Update()
    {
        if (canvas == null) return;
        if (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter))
        {
            if (page + 1 < lines.Length) Show(page + 1);
            else Finish();
        }
    }

    void Finish()
    {
        if (canvas != null) Destroy(canvas.gameObject);
        canvas = null;
        Talking = false;
        if (board != null) board.inputLocked = false;
        enabled = false;
    }
}

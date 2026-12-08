using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 对话框：一句一句打字显示，E / 空格 / 鼠标左键继续，ESC 关掉。
/// 打开时会把玩家输入关掉，关掉后恢复。
/// </summary>
public class ShelterDialogue : MonoBehaviour
{
    public static ShelterDialogue Instance { get; private set; }
    public static bool IsOpen { get; private set; }
    public static int LastClosedFrame = -10;

    public GameObject panel;
    public Text speakerText;
    public Text bodyText;
    public Text hintText;
    public ShelterPlayer player;

    [Tooltip("每秒打出几个字")]
    public float charsPerSecond = 45f;

    string[] lines;
    string defaultSpeaker = "";
    int index;
    int openedFrame;
    float reveal;
    string currentLine = "";

    void Awake()
    {
        Instance = this;
        IsOpen = false;
        if (panel != null) panel.SetActive(false);
    }


    /// <summary>场景里没摆对话框（或引用丢了）时，运行时自己搭一个，保证一定有字。</summary>
    void EnsureUI()
    {
        if (panel != null && speakerText != null && bodyText != null) return;

        var canvas = RuntimeUI.CreateCanvas("对话框(自动)", 200);
        panel = canvas.gameObject;

        Font font = Resources.Load<Font>("Fonts/SimHei");
        if (font == null) font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

        RuntimeUI.Panel(canvas.transform, "底", new Vector2(1080f, 190f), new Vector2(0f, -330f),
            new Color(0.06f, 0.07f, 0.09f, 0.92f));

        speakerText = RuntimeUI.Label(canvas.transform, "说话人", "", 30, TextAnchor.MiddleLeft,
            new Color(0.95f, 0.92f, 0.80f), font, new Vector2(1000f, 40f), new Vector2(0f, -258f));

        bodyText = RuntimeUI.Label(canvas.transform, "正文", "", 28, TextAnchor.UpperLeft,
            new Color(0.94f, 0.94f, 0.92f), font, new Vector2(1000f, 96f), new Vector2(0f, -320f));

        hintText = RuntimeUI.Label(canvas.transform, "提示", "", 20, TextAnchor.MiddleRight,
            new Color(0.58f, 0.60f, 0.62f), font, new Vector2(1000f, 26f), new Vector2(0f, -400f));

        panel.SetActive(false);
        Debug.Log("[对话] 场景里没有对话框，已自动搭建");
    }

    public void Show(string speaker, string[] newLines)
    {
        if (newLines == null || newLines.Length == 0) return;
        EnsureUI();

        lines = newLines;
        defaultSpeaker = speaker;
        index = 0;
        openedFrame = Time.frameCount;
        if (speakerText != null) speakerText.text = string.IsNullOrEmpty(speaker) ? "……" : speaker;
        if (hintText != null) hintText.text = "E / 空格 继续　·　ESC 关闭";
        if (panel != null) panel.SetActive(true);

        IsOpen = true;
        if (player != null)
        {
            player.InputEnabled = false;
            var rb = player.GetComponent<Rigidbody2D>();
            if (rb != null) rb.velocity = new Vector2(0f, rb.velocity.y);
        }

        BeginLine();
    }

    /// <summary>一行写法：「名字|台词」。没有竖线就用 Show 传进来的默认名字。</summary>
    void BeginLine()
    {
        string raw = lines[index] ?? "";
        string who = defaultSpeaker;
        int bar = raw.IndexOf('|');
        if (bar > 0)
        {
            who = raw.Substring(0, bar).Trim();
            raw = raw.Substring(bar + 1);
        }

        if (speakerText != null) speakerText.text = string.IsNullOrEmpty(who) ? "……" : who;
        currentLine = raw;
        reveal = 0f;
        if (bodyText != null) bodyText.text = "";
    }

    void Update()
    {
        // 对话框本身是「逃离键」，任何时候都要能推进/关闭
        if (!IsOpen) return;
        if (Time.frameCount == openedFrame) return;

        if (Input.GetKeyDown(KeyCode.Escape))
        {
            Close();
            return;
        }

        bool advance = Input.GetKeyDown(KeyCode.E) || Input.GetKeyDown(KeyCode.Space) || Input.GetMouseButtonDown(0);

        if (!advance)
        {
            if (bodyText != null && reveal < currentLine.Length)
            {
                reveal += Time.unscaledDeltaTime * charsPerSecond;
                int count = Mathf.Clamp(Mathf.FloorToInt(reveal), 0, currentLine.Length);
                bodyText.text = currentLine.Substring(0, count);
            }

            return;
        }

        // 还在打字 → 先把这句显示完
        if (bodyText != null && bodyText.text.Length < currentLine.Length)
        {
            bodyText.text = currentLine;
            reveal = currentLine.Length;
            return;
        }

        index++;
        if (index >= lines.Length) Close();
        else BeginLine();
    }

    public void Close()
    {
        IsOpen = false;
        LastClosedFrame = Time.frameCount;
        if (panel != null) panel.SetActive(false);
        if (player != null) player.InputEnabled = true;
    }
}

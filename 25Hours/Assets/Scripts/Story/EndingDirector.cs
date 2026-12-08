using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// 演出场景导演：进场自动开演对话 → 选项 → 下一句 → 黑屏结尾。
/// 背景图请自己拖到 图片_背景 的 Sprite 上。
/// </summary>
public class EndingDirector : MonoBehaviour
{
    [System.Serializable]
    public class Choice
    {
        public string text = "选择";
        [TextArea(1, 4)] public string[] lines = new string[0];
        public string nextScene = "";
    }

    [Header("背景（自己在 图片_背景 上换图）")]
    public SpriteRenderer background;

    [Header("进场台词（自动开始）")]
    [TextArea(1, 4)] public string[] introLines = new string[0];

    [Header("选项（留空=没有选项）")]
    public string choiceTitle = "";
    public Choice[] choices = new Choice[0];

    [Header("下一场景（无选项时用）")]
    public string nextScene = "";

    [Header("结尾黑屏：从第几句开始渐黑（-1=不黑）")]
    public int fadeFromLine = -1;
    [TextArea(1, 3)] public string[] endingLines = new string[0];
    public string menuScene = "MainMenu";
    public float holdAfterEnd = 3f;

    Canvas canvas;
    Image panel;
    Text speakerText;
    Text bodyText;
    Text hintText;
    Image black;
    Font font;

    void Start() { StartCoroutine(Play()); }

    IEnumerator Play()
    {
        BuildUI();
        yield return new WaitForSeconds(0.4f);

        if (introLines.Length > 0) yield return Say(introLines);

        if (choices.Length > 0)
        {
            int picked = 0;
            yield return Choose(pickedIdx => picked = pickedIdx);
            var c = choices[Mathf.Clamp(picked, 0, choices.Length - 1)];
            if (c.lines.Length > 0) yield return Say(c.lines);
            if (!string.IsNullOrEmpty(c.nextScene)) yield return Go(c.nextScene);
            yield break;
        }

        if (!string.IsNullOrEmpty(nextScene)) yield return Go(nextScene);
    }

    IEnumerator Go(string scene)
    {
        Debug.Log("[演出] 切到 " + scene);
        SceneFade.FadeTo(scene, 0.6f, 0.25f, 0.7f);
        yield return null;
    }

    // ---------- 台词 ----------
    IEnumerator Say(string[] lines)
    {
        Show();
        for (int i = 0; i < lines.Length; i++)
        {
            string raw = lines[i] ?? "";
            int bar = raw.IndexOf('|');
            string who = bar > 0 ? raw.Substring(0, bar).Trim() : "";
            string body = bar > 0 ? raw.Substring(bar + 1) : raw;
            speakerText.text = who;
            bodyText.text = body;
            UpdateFade(i, lines.Length);

            yield return null;
            while (!Input.GetKeyDown(KeyCode.Space) && !Input.GetKeyDown(KeyCode.E))
                yield return null;
            yield return null;
        }

        if (fadeFromLine >= 0 && black != null)
        {
            black.color = new Color(0, 0, 0, 1f);
            HideDialog();
            HideDialog();
            bodyText.gameObject.SetActive(true);
            foreach (var l in endingLines)
            {
                bodyText.text = l;
                yield return null;
                while (!Input.GetKeyDown(KeyCode.Space)) yield return null;
                yield return null;
            }
            yield return new WaitForSeconds(holdAfterEnd);
            if (!string.IsNullOrEmpty(menuScene)) SceneFade.FadeTo(menuScene, 0.5f, 0.2f, 0.8f);
        }
        else Hide();
    }

    void UpdateFade(int index, int total)
    {
        if (fadeFromLine < 0 || black == null) return;
        if (index < fadeFromLine) { black.color = new Color(0, 0, 0, 0); return; }
        int span = Mathf.Max(1, total - fadeFromLine);
        float a = Mathf.Clamp01((index - fadeFromLine + 1f) / span);
        black.color = new Color(0, 0, 0, a);
    }

    // ---------- 选项 ----------
    IEnumerator Choose(System.Action<int> onPick)
    {
        Show();
        speakerText.text = "";
        bodyText.text = choiceTitle;

        int idx = 0;
        var labels = new Text[choices.Length];
        for (int i = 0; i < choices.Length; i++)
        {
            labels[i] = MakeRow(i, choices[i].text);
        }

        RefreshRows(labels, idx);
        yield return null;
        while (true)
        {
            if (Input.GetKeyDown(KeyCode.W) || Input.GetKeyDown(KeyCode.UpArrow))
            { idx = (idx - 1 + choices.Length) % choices.Length; RefreshRows(labels, idx); }
            else if (Input.GetKeyDown(KeyCode.S) || Input.GetKeyDown(KeyCode.DownArrow))
            { idx = (idx + 1) % choices.Length; RefreshRows(labels, idx); }
            else if (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.E))
            {
                yield return null;
                foreach (var l in labels) if (l != null) Destroy(l.gameObject);
                onPick(idx);
                yield break;
            }
            yield return null;
        }
    }

    Text MakeRow(int i, string text)
    {
        var go = new GameObject("选项" + i, typeof(RectTransform), typeof(Text));
        go.transform.SetParent(canvas.transform, false);
        var rt = go.GetComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = new Vector2(900f, 44f);
        rt.anchoredPosition = new Vector2(0f, -40f - i * 56f);
        var t = go.GetComponent<Text>();
        t.font = font; t.fontSize = 30; t.alignment = TextAnchor.MiddleCenter;
        t.text = text;
        return t;
    }

    void RefreshRows(Text[] labels, int idx)
    {
        for (int i = 0; i < labels.Length; i++)
        {
            bool on = i == idx;
            labels[i].text = (on ? "▶  " : "　  ") + choices[i].text;
            labels[i].color = on ? new Color(1f, 0.9f, 0.55f) : new Color(0.78f, 0.8f, 0.85f);
        }
    }

    // ---------- UI ----------
    void BuildUI()
    {
        canvas = RuntimeUI.CreateCanvas("演出UI", 250);
        font = Resources.Load<Font>("Fonts/SimHei");
        if (font == null) font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

        panel = RuntimeUI.Panel(canvas.transform, "底", new Vector2(1080f, 200f), new Vector2(0f, -330f),
            new Color(0.06f, 0.07f, 0.09f, 0.92f)).GetComponent<Image>();

        speakerText = RuntimeUI.Label(canvas.transform, "说话人", "", 30, TextAnchor.MiddleLeft,
            new Color(0.95f, 0.92f, 0.80f), font, new Vector2(1000f, 40f), new Vector2(0f, -258f));

        bodyText = RuntimeUI.Label(canvas.transform, "正文", "", 30, TextAnchor.UpperLeft,
            new Color(0.94f, 0.94f, 0.92f), font, new Vector2(1000f, 110f), new Vector2(0f, -320f));

        hintText = RuntimeUI.Label(canvas.transform, "提示", "空格 继续", 20, TextAnchor.MiddleRight,
            new Color(0.58f, 0.60f, 0.62f), font, new Vector2(1000f, 24f), new Vector2(0f, -410f));

        var blackGo = new GameObject("黑幕", typeof(RectTransform), typeof(Image));
        blackGo.transform.SetParent(canvas.transform, false);
        var brt = blackGo.GetComponent<RectTransform>();
        brt.anchorMin = Vector2.zero; brt.anchorMax = Vector2.one;
        brt.offsetMin = brt.offsetMax = Vector2.zero;
        black = blackGo.GetComponent<Image>();
        black.color = new Color(0, 0, 0, 0);
        black.raycastTarget = false;
        blackGo.transform.SetAsLastSibling();

        Hide();
    }

    void Show()
    {
        if (panel != null) panel.gameObject.SetActive(true);
        if (speakerText != null) speakerText.gameObject.SetActive(true);
        if (bodyText != null) bodyText.gameObject.SetActive(true);
        if (hintText != null) hintText.gameObject.SetActive(true);
    }

    void HideDialog()
    {
        if (panel != null) panel.gameObject.SetActive(false);
        if (speakerText != null) speakerText.gameObject.SetActive(false);
        if (bodyText != null) bodyText.gameObject.SetActive(false);
        if (hintText != null) hintText.gameObject.SetActive(false);
    }

    void Hide() => HideDialog();
}
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

/// <summary>事件关里“能对话、有选项、选项可以切区域”的通用物件。
/// 走近出提示 → 空格 → 念台词 → 弹选项 → 选中项念台词并可切场景。
/// 自带 UI，不依赖 HUD，放到任何场景都能用。</summary>
public class StoryProp : MonoBehaviour
{
    [System.Serializable]
    public class Option
    {
        [TextArea(1, 2)] public string title = "";      // 按钮上的字
        [TextArea(1, 3)] public string[] lines = new string[0];   // 点了之后说的话
        [Tooltip("选完切到哪个场景（留空 = 不切）")] public string targetScene = "";
    }

    [Header("外观")]
    public string displayName = "物件";
    public Color bodyColor = new Color(0.72f, 0.80f, 0.86f, 1f);
    public Vector2 bodySize = new Vector2(0.9f, 1.4f);

    [Header("对话")]
    public string speaker = "";
    [TextArea(1, 3)] public string approachText = "空格  查看";
    [TextArea(1, 3)] public string[] lines = new string[0];
    public Option[] options = new Option[0];

    [Header("触发")]
    public float radius = 2.0f;
    public bool oneShot = false;

    static bool busy;
    static Canvas canvas;
    static Text speakerText, bodyText, hintText;
    static RectTransform sayPanel, choicePanel;
    static Text[] optionRows;
    static Button[] optionButtons;
    static int cursor;
    static bool choosing;

    bool near, used;
    SpriteRenderer sr;
    Canvas promptCanvas;
    Text promptText;

    void Awake()
    {
        sr = GetComponent<SpriteRenderer>();
        if (sr == null) sr = gameObject.AddComponent<SpriteRenderer>();
        if (sr.sprite == null) sr.sprite = MakeSprite();
        sr.color = bodyColor;
        sr.sortingOrder = 6;
        transform.localScale = new Vector3(bodySize.x, bodySize.y, 1f);

        var col = GetComponent<BoxCollider2D>();
        if (col == null) col = gameObject.AddComponent<BoxCollider2D>();
        col.isTrigger = true;
        col.size = Vector2.one;

        BuildPrompt();
    }

    void BuildPrompt()
    {
        if (promptCanvas != null) return;
        promptCanvas = RuntimeUI.CreateCanvas("物件提示_" + name, 61);
        promptText = RuntimeUI.Label(promptCanvas.transform, "字", "", 24, TextAnchor.MiddleCenter,
            new Color(0.95f, 0.92f, 0.80f), UiFont(), new Vector2(420f, 34f), Vector2.zero);
        promptCanvas.gameObject.SetActive(false);
    }

    void Update()
    {
        if (busy || used) { if (promptCanvas != null && promptCanvas.gameObject.activeSelf) promptCanvas.gameObject.SetActive(false); return; }

        var player = FindObjectOfType<ShelterPlayer>();
        if (player == null) return;

        float d = Vector2.Distance(player.transform.position, transform.position);
        near = d <= radius;

        if (promptCanvas != null)
        {
            promptCanvas.gameObject.SetActive(near);
            if (near)
            {
                promptCanvas.transform.position = transform.position + Vector3.up * 1.2f;
                promptText.text = string.IsNullOrEmpty(approachText) ? "空格  查看 " + displayName : approachText;
            }
        }

        if (near && (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return)))
            StartCoroutine(Run(player));
    }

    IEnumerator Run(ShelterPlayer player)
    {
        busy = true;
        if (player != null) player.InputEnabled = false;
        if (promptCanvas != null) promptCanvas.gameObject.SetActive(false);

        yield return Say(lines);

        if (options != null && options.Length > 0)
        {
            cursor = 0;
            choosing = true;
            OpenChoice();
            while (choosing) yield return null;
            int pick = Mathf.Clamp(cursor, 0, options.Length - 1);
            CloseChoice();
            yield return Say(options[pick].lines);

            if (!string.IsNullOrEmpty(options[pick].targetScene))
            {
                CloseSay();
                busy = false;
                if (player != null) player.InputEnabled = true;
                SceneFade.FadeTo(options[pick].targetScene, 0.5f, 0.4f, 0.6f);
                if (oneShot) used = true;
                yield break;
            }
        }

        CloseSay();
        busy = false;
        if (player != null) player.InputEnabled = true;
        if (oneShot) used = true;
    }

    IEnumerator Say(string[] arr)
    {
        if (arr == null || arr.Length == 0) yield break;
        EnsureCanvas();
        sayPanel.gameObject.SetActive(true);
        for (int i = 0; i < arr.Length; i++)
        {
            speakerText.text = speaker;
            bodyText.text = arr[i];
            hintText.text = "空格 继续";
            yield return null;
            while (!(Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.Escape)))
                yield return null;
            yield return null;
        }
        sayPanel.gameObject.SetActive(false);
    }

    void OpenChoice()
    {
        EnsureCanvas();
        choicePanel.gameObject.SetActive(true);
        for (int i = 0; i < optionRows.Length; i++)
        {
            bool on = i < options.Length;
            optionRows[i].gameObject.SetActive(on);
            optionButtons[i].gameObject.SetActive(on);
            if (on) optionRows[i].text = options[i].title;
        }
    }

    void CloseChoice() { if (choicePanel != null) choicePanel.gameObject.SetActive(false); }
    void CloseSay() { if (sayPanel != null) sayPanel.gameObject.SetActive(false); }

    static void EnsureCanvas()
    {
        if (canvas != null) return;
        canvas = RuntimeUI.CreateCanvas("物件对话", 205);

        sayPanel = RuntimeUI.Panel(canvas.transform, "对话框", new Vector2(1100f, 210f),
            new Vector2(0f, -330f), new Color(0.05f, 0.06f, 0.08f, 0.96f));
        speakerText = RuntimeUI.Label(sayPanel, "人", "", 26, TextAnchor.MiddleLeft,
            new Color(0.70f, 0.86f, 0.95f), UiFont(), new Vector2(1000f, 32f), new Vector2(0f, 66f));
        bodyText = RuntimeUI.Label(sayPanel, "话", "", 30, TextAnchor.MiddleLeft,
            new Color(0.92f, 0.92f, 0.90f), UiFont(), new Vector2(1000f, 80f), new Vector2(0f, 6f));
        hintText = RuntimeUI.Label(sayPanel, "提示", "空格 继续", 20, TextAnchor.MiddleRight,
            new Color(0.58f, 0.60f, 0.62f), UiFont(), new Vector2(1000f, 26f), new Vector2(0f, -78f));
        sayPanel.gameObject.SetActive(false);

        choicePanel = RuntimeUI.Panel(canvas.transform, "选项", new Vector2(620f, 400f),
            new Vector2(0f, 90f), new Color(0.05f, 0.06f, 0.08f, 0.96f));
        optionRows = new Text[6];
        optionButtons = new Button[6];
        for (int i = 0; i < 6; i++)
        {
            var row = RuntimeUI.Label(choicePanel, "选项_" + i, "", 30, TextAnchor.MiddleLeft,
                new Color(0.80f, 0.81f, 0.84f), UiFont(), new Vector2(560f, 56f), new Vector2(0f, 150f - i * 62f));
            optionRows[i] = row;
            var btn = row.gameObject.AddComponent<Button>();
            btn.targetGraphic = row;
            int captured = i;
            btn.onClick.AddListener(() => { cursor = captured; choosing = false; });
            optionButtons[i] = btn;
        }
        choicePanel.gameObject.SetActive(false);
    }

    static Font UiFont()
    {
        var f = Resources.Load<Font>("Fonts/SimHei");
        if (f == null) f = Font.CreateDynamicFontFromOSFont("SimHei", 40);
        return f;
    }

    static Sprite MakeSprite()
    {
        var tex = new Texture2D(4, 4, TextureFormat.RGBA32, false);
        var px = new Color32[16];
        for (int i = 0; i < 16; i++) px[i] = new Color32(255, 255, 255, 235);
        tex.SetPixels32(px); tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 4f, 0, SpriteMeshType.FullRect);
    }
}

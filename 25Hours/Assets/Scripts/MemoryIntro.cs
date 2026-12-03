
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// 回忆片场：先给「开始回忆 / 继续回忆 / 退出故事」，选开始后一页一页按空格往下走，
/// 走完自动进入下一场（默认第 0 层）。文字和背景都在 Pages 里填。
/// </summary>
public class MemoryIntro : MonoBehaviour
{
    [System.Serializable]
    public class Page
    {
        [Tooltip("这一页的背景图（留空就用下面这个颜色）")]
        public Sprite background;
        [Tooltip("这一页的背景色（没填图时用）")]
        public Color backgroundColor = new Color(0.05f, 0.06f, 0.08f, 1f);
        [Tooltip("这一页的标题（可留空）")]
        public string title = "";
        [Tooltip("这一页的正文")]
        [TextArea(2, 6)]
        public string text = "";
    }

    [Header("页面")]
    public Page[] pages = new Page[0];

    [Header("场景跳转")]
    [Tooltip("走完回忆后进入哪一场")]
    public string nextScene = "Shelter_L0";
    [Tooltip("选「退出故事」回到哪一场")]
    public string quitScene = "MainMenu";

    [Header("界面引用（生成场景时自动填好）")]
    public Image background;
    public Text titleText;
    public Text bodyText;
    public Text pageText;
    public Text hintText;
    public GameObject menuRoot;
    [Tooltip("读回忆时要一起藏起来的东西（比如大标题、装饰）")] public GameObject[] hideWhileReading = new GameObject[0];
    public Button buttonStart;
    public Button buttonContinue;
    public Button buttonQuit;

    [Header("手感")]
    public float charsPerSecond = 32f;

    const string PageKey = "memory.page";
    const string DoneKey = "memory.done";

    bool reading;
    int index;
    float reveal;
    string currentText = "";
    bool leaving;
    string authoredBody;
    string authoredTitle;

    static void EnsureEventSystem()
    {
        if (UnityEngine.EventSystems.EventSystem.current != null) return;
        if (Object.FindObjectOfType<UnityEngine.EventSystems.EventSystem>() != null) return;

        var go = new GameObject("EventSystem",
            typeof(UnityEngine.EventSystems.EventSystem),
            typeof(UnityEngine.EventSystems.StandaloneInputModule));
        go.transform.SetParent(null);
        Debug.Log("[回忆] 场景里没有 EventSystem，已自动补一个");
    }

    void Awake()
    {
        // 记下场景里手打的内容：Pages 里没填文字时就用它们
        if (bodyText != null) authoredBody = bodyText.text;
        if (titleText != null) authoredTitle = titleText.text;
    }

    void Start()
    {
        EnsureEventSystem();

        if (menuRoot != null) menuRoot.SetActive(true);
        if (background != null) background.enabled = false;
        if (titleText != null) titleText.text = "第 25 小时";
        if (bodyText != null) bodyText.text = "";
        if (pageText != null) pageText.text = "";
        if (hintText != null) hintText.text = "";

        if (buttonStart != null) buttonStart.onClick.AddListener(StartMemory);
        if (buttonContinue != null) buttonContinue.onClick.AddListener(ContinueMemory);
        if (buttonQuit != null) buttonQuit.onClick.AddListener(QuitStory);
        RefreshContinueButton();
    }

    void RefreshContinueButton()
    {
        if (buttonContinue == null) return;
        int saved = PlayerPrefs.GetInt(PageKey, 0);
        bool can = saved > 0 && saved < pages.Length;
        buttonContinue.interactable = can;
        var label = buttonContinue.GetComponentInChildren<Text>();
        if (label != null) label.text = can ? "继续回忆" : "继续回忆（暂无）";
    }

    /// <summary>读回忆时藏起主菜单与装饰。</summary>
    void SetReadingVisuals(bool reading)
    {
        if (menuRoot != null) menuRoot.SetActive(!reading);
        if (hideWhileReading != null)
            foreach (var go in hideWhileReading) if (go != null) go.SetActive(!reading);
    }

    /// <summary>主菜单点「开始回忆」时调用：藏起菜单，从头开始播。</summary>
    public void PlayFromMenu()
    {
        SetReadingVisuals(true);
        StartMemory();
    }

    public void StartMemory()
    {
        PlayerPrefs.SetInt(PageKey, 0);
        PlayerPrefs.SetInt(DoneKey, 0);
        PlayerPrefs.Save();
        BeginReading(0);
    }

    public void ContinueMemory()
    {
        int saved = PlayerPrefs.GetInt(PageKey, 0);
        if (saved <= 0 || saved >= pages.Length)
        {
            BeginReading(0);
            return;
        }
        BeginReading(saved);
    }

    public void QuitStory()
    {
        if (leaving) return;
        leaving = true;
        if (!string.IsNullOrEmpty(quitScene) && Application.CanStreamedLevelBeLoaded(quitScene))
            SceneFade.FadeTo(quitScene, 0.4f, 0.2f, 0.6f);
        else
            Application.Quit();
    }

    void BeginReading(int from)
    {
        if (pages == null || pages.Length == 0)
        {
            Debug.LogWarning("[回忆] Pages 还是空的，直接进入下一场");
            FinishMemory();
            return;
        }

        index = Mathf.Clamp(from, 0, pages.Length - 1);
        reading = true;
        // 以前在场景里把这些对象关过，这里强制打开，避免「黑屏没字」
        if (background != null && !background.gameObject.activeSelf) background.gameObject.SetActive(true);
        if (titleText != null && !titleText.gameObject.activeSelf) titleText.gameObject.SetActive(true);
        if (bodyText != null && !bodyText.gameObject.activeSelf) bodyText.gameObject.SetActive(true);
        if (pageText != null && !pageText.gameObject.activeSelf) pageText.gameObject.SetActive(true);
        if (hintText != null && !hintText.gameObject.activeSelf) hintText.gameObject.SetActive(true);
        if (menuRoot != null) menuRoot.SetActive(false);
        if (background != null) background.enabled = true;
        ShowPage();
    }

    void ShowPage()
    {
        var p = pages[index];
        if (background != null)
        {
            background.sprite = p.background != null ? p.background : background.sprite;
            background.color = p.background != null ? Color.white : p.backgroundColor;
            background.preserveAspect = false;
        }
        if (titleText != null) titleText.text = string.IsNullOrEmpty(p.title) ? authoredTitle : p.title;
        currentText = string.IsNullOrEmpty(p.text) ? (authoredBody ?? "") : p.text;
        reveal = 0f;
        if (bodyText != null) bodyText.text = "";
        if (pageText != null) pageText.text = (index + 1) + " / " + pages.Length;
        if (hintText != null) hintText.text = "空格 继续　·　ESC 退出故事";
    }

    void Update()
    {
        if (!reading || leaving) return;
        if (InputGate.Blocked) return;

        if (Input.GetKeyDown(KeyCode.Escape))
        {
            QuitStory();
            return;
        }

        // 打字机
        if (bodyText != null && reveal < currentText.Length)
        {
            reveal += Time.unscaledDeltaTime * charsPerSecond;
            int count = Mathf.Clamp(Mathf.FloorToInt(reveal), 0, currentText.Length);
            bodyText.text = currentText.Substring(0, count);
        }

        bool advance = Input.GetKeyDown(KeyCode.Space)
                       || Input.GetKeyDown(KeyCode.Return)
                       || Input.GetMouseButtonDown(0);
        if (!advance) return;

        // 还没打完 → 先把这页打完
        if (bodyText != null && bodyText.text.Length < currentText.Length)
        {
            bodyText.text = currentText;
            reveal = currentText.Length;
            return;
        }

        index++;
        PlayerPrefs.SetInt(PageKey, index);
        PlayerPrefs.Save();

        if (index >= pages.Length) FinishMemory();
        else ShowPage();
    }

    void FinishMemory()
    {
        if (leaving) return;
        leaving = true;
        reading = false;
        PlayerPrefs.SetInt(DoneKey, 1);
        PlayerPrefs.SetInt(PageKey, 0);
        PlayerPrefs.Save();

        Debug.Log("[回忆] 回忆结束，进入 " + nextScene);
        if (!string.IsNullOrEmpty(nextScene) && Application.CanStreamedLevelBeLoaded(nextScene))
            SceneFade.FadeTo(nextScene, 0.6f, 0.4f, 1.0f);
        else
            Debug.LogError("[回忆] 场景不在 Build Settings 里：" + nextScene);
    }
}

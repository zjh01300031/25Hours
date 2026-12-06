using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// 全局暂停菜单：任意场景按 Esc 弹出（继续游戏 / 设置 / 回到主菜单 / 退出棋盘）。
/// 棋盘场景里 Esc 不再直接退出，而是先弹这个。
/// </summary>
public class PauseMenu : MonoBehaviour
{
    public static bool IsOpen { get; private set; }

    static PauseMenu instance;
    Canvas canvas;
    RectTransform panel;
    readonly List<Text> items = new List<Text>();
    readonly List<string> labels = new List<string>();
    readonly List<System.Action> actions = new List<System.Action>();
    int index;

    Font font;

    void Awake()
    {
        if (instance != null && instance != this) { Destroy(gameObject); return; }
        instance = this;

        font = Resources.Load<Font>("Fonts/SimHei");
        if (font == null) font = Font.CreateDynamicFontFromOSFont("SimHei", 24);

        Build();
        Hide();
    }

    void Build()
    {
        canvas = RuntimeUI.CreateCanvas("暂停菜单", 500);
        canvas.transform.SetParent(transform, false);

        panel = RuntimeUI.Panel(canvas.transform, "面板", new Vector2(420f, 380f), Vector2.zero,
            new Color(0.04f, 0.05f, 0.07f, 0.96f));

        RuntimeUI.Label(panel, "标题", "暂停", 30, TextAnchor.MiddleCenter,
            new Color(0.96f, 0.82f, 0.45f), font, new Vector2(380f, 40f), new Vector2(0f, 140f));

        for (int i = 0; i < 4; i++)
        {
            var t = RuntimeUI.Label(panel, "项" + i, "", 26, TextAnchor.MiddleCenter,
                Color.white, font, new Vector2(340f, 40f), new Vector2(0f, 70f - i * 52f));
            items.Add(t);
        }

        RuntimeUI.Label(panel, "提示", "W / S 选择　空格 确定　Esc 返回游戏", 20, TextAnchor.MiddleCenter,
            new Color(0.7f, 0.72f, 0.78f), font, new Vector2(380f, 30f), new Vector2(0f, -150f));
    }

    public static void Toggle()
    {
        if (instance == null)
        {
            var go = new GameObject("暂停菜单");
            instance = go.AddComponent<PauseMenu>();
        }
        if (IsOpen) instance.Hide(); else instance.Show();
    }

    void Show()
    {
        BuildItems();
        index = 0;
        IsOpen = true;
        InputGate.Blocked = true;
        Time.timeScale = 0f;
        canvas.gameObject.SetActive(true);
        Refresh();
    }

    void Hide()
    {
        IsOpen = false;
        InputGate.Blocked = false;
        Time.timeScale = 1f;
        if (canvas != null) canvas.gameObject.SetActive(false);
    }

    bool IsBoard()
    {
        string s = SceneManager.GetActiveScene().name;
        return s.StartsWith("Board_");
    }

    void BuildItems()
    {
        labels.Clear(); actions.Clear();

        labels.Add("继续游戏"); actions.Add(Hide);
        labels.Add("设置"); actions.Add(null);           // 占位：暂时只提示
        if (IsBoard())
        {
            labels.Add("退出棋盘");
            actions.Add(delegate
            {
                Hide();
                var pc = FindObjectOfType<PuzzleController>();
                if (pc != null) pc.SendMessage("Leave", SendMessageOptions.DontRequireReceiver);
            });
        }
        else
        {
            labels.Add("回到主菜单");
            actions.Add(delegate
            {
                Hide();
                SceneFade.FadeTo("MainMenu");
            });
        }

        for (int i = 0; i < items.Count; i++)
        {
            bool on = i < labels.Count;
            items[i].gameObject.SetActive(on);
            if (on) items[i].text = labels[i];
        }
    }

    void Update()
    {
        if (!IsOpen) return;

        if (Input.GetKeyDown(KeyCode.W) || Input.GetKeyDown(KeyCode.UpArrow)) { index = (index - 1 + labels.Count) % labels.Count; Refresh(); }
        else if (Input.GetKeyDown(KeyCode.S) || Input.GetKeyDown(KeyCode.DownArrow)) { index = (index + 1) % labels.Count; Refresh(); }
        else if (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return))
        {
            var a = actions[index];
            if (a != null) a();
            else if (ShelterHUD.Instance != null) ShelterHUD.Instance.Toast("设置还没做，先继续玩吧");
        }
        else if (Input.GetKeyDown(KeyCode.Escape)) Hide();
    }

    void Refresh()
    {
        for (int i = 0; i < items.Count; i++)
        {
            if (!items[i].gameObject.activeSelf) continue;
            bool on = i == index;
            items[i].color = on ? new Color(0.96f, 0.82f, 0.45f) : new Color(0.8f, 0.82f, 0.86f);
            items[i].text = on ? "▸ " + labels[i] : labels[i];
        }
    }
}
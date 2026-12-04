
using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

/// 教学关：只允许玩家按提示的那个键，按对一次就前进到下一步。
/// 挂在教学场景里，指向该场景的 PuzzleController。
public class BoardTutorial : MonoBehaviour
{
    [Serializable]
    public class Step
    {
        public string hint = "按 W";
        public KeyCode key = KeyCode.W;

        [Tooltip("键帽上显示的字，例如 空格 / D / 2 / ←")]
        public string keyLabel = "空格";

        [Tooltip("按下去会发生什么（第二行小字）")]
        public string detail = "";

    }

    [Header("棋盘")]
    public PuzzleController board;

    [Header("步骤（按顺序，只认这一步指定的键）")]
    public Step[] steps = new Step[0];

    [Header("界面（编辑器里可改位置/字号/颜色）")]
    public Image keycap;
    public Text keycapText;
    public Text actionText;
    public Text progressText;

    [Header("全部完成后")]
    public string completeFlag = "tut01_done";
    public string nextScene = "";          // 留空则回 returnScene

    int index;
    Text hintText;
    bool done;
    float blink;

    void Start()
    {
        if (board == null) board = FindObjectOfType<PuzzleController>();
        if (keycapText == null || actionText == null) BuildHint();
        ApplyStep();
        Cursor.visible = false;   // 教学里用键盘，鼠标藏起来
        if (TutorialShot.Requested) gameObject.AddComponent<TutorialShot>();
    }

    void BuildHint()
    {
        var canvas = RuntimeUI.CreateCanvas("教学提示", 62);

        // 键帽：一个大方块，中间写着要按的键
        var capRect = RuntimeUI.Panel(canvas.transform, "键帽",
            new Vector2(180f, 180f), new Vector2(0f, 400f), new Color(0.10f, 0.12f, 0.16f, 0.97f));
        keycap = capRect.GetComponent<Image>();
        var capBorder = RuntimeUI.Panel(canvas.transform, "键帽边",
            new Vector2(196f, 196f), new Vector2(0f, 400f), new Color(1f, 0.86f, 0.35f, 0.85f));
        capBorder.SetAsFirstSibling();
        keycapText = RuntimeUI.Label(capRect, "键名", "空格", 76, TextAnchor.MiddleCenter,
            new Color(1f, 0.93f, 0.65f), null, new Vector2(170f, 110f), Vector2.zero);

        // 两行说明
        actionText = RuntimeUI.Label(canvas.transform, "动作说明", "", 40, TextAnchor.UpperCenter,
            Color.white, null, new Vector2(1400f, 200f), new Vector2(0f, 240f));

        // 底部进度
        var panel = RuntimeUI.Panel(canvas.transform, "提示条",
            new Vector2(700f, 66f), new Vector2(0f, -330f), new Color(0.06f, 0.07f, 0.09f, 0.92f));
        hintText = RuntimeUI.Label(panel, "提示", "", 30, TextAnchor.MiddleCenter, Color.white, null,
            new Vector2(660f, 54f), Vector2.zero);
    }

    void ApplyStep()
    {
        if (index >= steps.Length) return;
        var s = steps[index];
        board.SetInputFilter(s.key);
        if (progressText != null) progressText.text = "第 " + (index + 1) + " / " + steps.Length + " 步";
        if (hintText != null) hintText.text = "第 " + (index + 1) + " / " + steps.Length + " 步";
        if (keycapText != null) keycapText.text = string.IsNullOrEmpty(s.keyLabel) ? "?" : s.keyLabel;
        if (keycap != null) keycap.color = new Color(0.16f, 0.18f, 0.24f, 0.98f);
        if (actionText != null)
        {
            actionText.text = s.hint + (string.IsNullOrEmpty(s.detail) ? "" : "\n" + s.detail);
        }
        Debug.Log("[教学] 第 " + (index + 1) + " 步：" + s.hint + "（只认 " + s.key + "）");
    }

    void Update()
    {
        if (done || steps.Length == 0) return;
        if (index >= steps.Length) return;
        if (board != null && board.IsCleared) { Finish(); return; }
        // 开场独白还挂着的时候，空格是在翻台词，不算「按了这一步的键」
        if (BoardIntro.Talking) return;
        if (board != null && board.inputLocked) return;

        if (!Input.GetKeyDown(steps[index].key)) return;
        index++;
        // 等这一帧过去再换过滤器：否则本帧的按键会被新过滤器挡掉，人会「没反应」
        StartCoroutine(NextStepNextFrame());
    }

    IEnumerator NextStepNextFrame()
    {
        yield return null;
        if (index >= steps.Length) Finish();
        else ApplyStep();
    }

    void Finish()
    {
        if (done) return;
        done = true;
        if (board != null)
        {
            board.SetInputFilter(KeyCode.None);
            board.ForceComplete();
        }
        // 通关后由 PuzzleController 自己回 returnScene；标记留给自己
        Cursor.visible = true;
        GameProgress.Ensure().SetFlag(completeFlag);
        Debug.Log("[教学] 完成，标记 " + completeFlag);
    }

    void OnDestroy() { Cursor.visible = true; }

    public void Skip()
    {
        index = steps.Length;
        Finish();
    }
}

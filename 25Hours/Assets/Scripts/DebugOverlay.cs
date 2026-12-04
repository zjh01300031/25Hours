using UnityEngine;
using UnityEngine.UI;

/// <summary>调试面板：游戏里按 F1 开关，右上角显示坐标/速度/踩地/输入/总锁/摇杆轴。</summary>
public class DebugOverlay : MonoBehaviour
{
    Text label;
    ShelterPlayer player;
    float t;

    void Awake()
    {
        var canvas = RuntimeUI.CreateCanvas("调试面板", 200);
        DontDestroyOnLoad(canvas.gameObject);
        var font = Font.CreateDynamicFontFromOSFont(new[] { "Consolas", "Microsoft YaHei", "SimHei" }, 18);
        label = RuntimeUI.Label(canvas.transform, "文本", "", 18, TextAnchor.UpperLeft,
            new Color(0.6f, 1f, 0.7f), font, new Vector2(620f, 240f), new Vector2(0f, 0f));
        var rt = label.rectTransform;
        rt.anchorMin = new Vector2(1f, 1f);
        rt.anchorMax = new Vector2(1f, 1f);
        rt.pivot = new Vector2(1f, 1f);
        rt.anchoredPosition = new Vector2(-20f, -20f);
        label.gameObject.SetActive(false);
    }

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.F1))
            label.gameObject.SetActive(!label.gameObject.activeSelf);

        if (label == null || !label.gameObject.activeSelf) return;

        if (player == null) player = FindObjectOfType<ShelterPlayer>();

        t += Time.unscaledDeltaTime;
        if (t < 0.1f) return;
        t = 0f;

        if (player == null) { label.text = "没有玩家"; return; }

        var p = player.transform.position;
        var v = player.Velocity;
        var box = player.GetComponent<BoxCollider2D>();
        var rb = player.GetComponent<Rigidbody2D>();
        string rbInfo = rb == null ? "无刚体"
            : string.Format("body={0} sim={1} sleep={2}", rb.bodyType, rb.simulated, rb.IsSleeping());
        label.text = string.Format(
            "x {0:0.00}  y {1:0.00}  vx {2:0.00}  vy {3:0.00}\n踩地 {4}   输入 {5}   总锁 {6}\n摇杆轴 {7:0.00}   时间 {8:0.00}   脚本 {9}\n{10}   盒 {11}\nU帧 {12}  F帧 {13}  F里的horizontal {14:0.00}  写入后vx {15:0.00}",
            p.x, p.y, v.x, v.y,
            player.IsGrounded ? "是" : "否",
            player.InputEnabled ? "开" : "关",
            InputGate.Blocked ? "开" : "关",
            Input.GetAxisRaw("Horizontal"),
            Time.timeScale,
            player.enabled ? "开" : "关",
            rbInfo,
            box != null ? box.size.ToString() : "-",
            player.dbgUpdateTicks, player.dbgFixedTicks, player.dbgLastHorizontal, player.dbgLastVelX);
        label.text += "\n" + player.dbgFixedInfo;
    }
}

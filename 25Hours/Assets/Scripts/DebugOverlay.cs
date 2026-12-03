using UnityEngine;
using UnityEngine.UI;

/// <summary>调试面板：游戏里按 F1 开关，右上角显示玩家坐标/速度/是否踩地/输入是否被锁。</summary>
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
            new Color(0.6f, 1f, 0.7f), font, new Vector2(560f, 200f), new Vector2(0f, 0f));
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
        {
            label.gameObject.SetActive(!label.gameObject.activeSelf);
        }

        if (label == null || !label.gameObject.activeSelf) return;

        if (player == null) player = FindObjectOfType<ShelterPlayer>();

        t += Time.unscaledDeltaTime;
        if (t < 0.1f) return;
        t = 0f;

        if (player == null)
        {
            label.text = "没有玩家";
            return;
        }

        var p = player.transform.position;
        var v = player.Velocity;
        var box = player.GetComponent<BoxCollider2D>();
        label.text = string.Format(
            "x {0:0.00}  y {1:0.00}  vx {2:0.00}  vy {3:0.00}\n踩地 {4}  输入 {5}\n碰撞盒 {6}",
            p.x, p.y, v.x, v.y,
            player.IsGrounded ? "是" : "否",
            player.InputEnabled ? "开" : "关",
            box != null ? box.size.ToString() : "-");
    }
}

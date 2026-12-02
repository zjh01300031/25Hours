using System;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>白盒验收用：只在命令行带 -stairprobe 时运行。
/// 把玩家放到楼梯下面，自动往右顶 6 秒，把位置打进日志，看能不能爬上楼梯。</summary>
public class StairProbe : MonoBehaviour
{
    ShelterPlayer player;
    Rigidbody2D body;
    float t;
    float nextLog;
    bool started;

    public static bool Requested
    {
        get { return Array.IndexOf(Environment.GetCommandLineArgs(), "-stairprobe") >= 0; }
    }

    void Start()
    {
        Debug.Log("[探针] 启动，当前场景 " + SceneManager.GetActiveScene().name);
        if (SceneManager.GetActiveScene().name != "Shelter_L0")
        {
            SceneManager.LoadScene("Shelter_L0");
        }
    }

    void Update()
    {
        if (started) return;

        player = FindObjectOfType<ShelterPlayer>();
        if (player == null) return;

        body = player.GetComponent<Rigidbody2D>();
        player.InputEnabled = false;

        var start = new Vector3(-4.5f, 1.4f, 0f);
        player.transform.position = start;
        if (body != null) body.position = start;

        started = true;
        Debug.Log("[探针] 开始，起点 " + start);
    }

    void FixedUpdate()
    {
        if (!started || player == null || body == null) return;

        t += Time.fixedDeltaTime;
        body.velocity = new Vector2(3.2f, body.velocity.y);

        if (t >= nextLog)
        {
            nextLog = t + 0.4f;
            Debug.Log(string.Format("[探针] t={0:0.0} x={1:0.00} y={2:0.00} vy={3:0.00}",
                t, player.transform.position.x, player.transform.position.y, body.velocity.y));
        }

        if (t > 6f)
        {
            Debug.Log(string.Format("[探针] 结束 x={0:0.00} y={1:0.00}",
                player.transform.position.x, player.transform.position.y));
            Application.Quit();
        }
    }
}

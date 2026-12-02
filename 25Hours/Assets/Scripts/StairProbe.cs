using System;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>白盒验收用，命令行参数：
/// -stairprobe      从 (-4.5,1.4) 往右顶 6 秒（测楼梯/平台/右墙）
/// -wallprobe       从 (2.0,1.2) 往右顶 4 秒（只测右墙，不会上楼梯）
/// -wallprobeleft   从 (-2.0,1.2) 往左顶 4 秒（测左墙）
/// </summary>
public class StairProbe : MonoBehaviour
{
    ShelterPlayer player;
    Rigidbody2D body;
    float t;
    float nextLog;
    bool started;

    Vector3 startPos = new Vector3(-4.5f, 1.4f, 0f);
    float dirX = 1f;
    float duration = 6f;

    static bool HasArg(string key)
    {
        return Array.IndexOf(Environment.GetCommandLineArgs(), key) >= 0;
    }

    public static bool Requested
    {
        get { return HasArg("-stairprobe") || HasArg("-wallprobe") || HasArg("-wallprobeleft"); }
    }

    void Start()
    {
        if (HasArg("-wallprobe")) { startPos = new Vector3(2f, 1.2f, 0f); dirX = 1f; duration = 4f; }
        else if (HasArg("-wallprobeleft")) { startPos = new Vector3(-2f, 1.2f, 0f); dirX = -1f; duration = 4f; }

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

        player.transform.position = startPos;
        if (body != null) body.position = startPos;

        started = true;
        Debug.Log("[探针] 开始，起点 " + startPos + " 方向 " + dirX);
    }

    void FixedUpdate()
    {
        if (!started || player == null || body == null) return;

        t += Time.fixedDeltaTime;
        body.velocity = new Vector2(3.2f * dirX, body.velocity.y);

        if (t >= nextLog)
        {
            nextLog = t + 0.4f;
            Debug.Log(string.Format("[探针] t={0:0.0} x={1:0.00} y={2:0.00} vy={3:0.00}",
                t, player.transform.position.x, player.transform.position.y, body.velocity.y));
        }

        if (t > duration)
        {
            Debug.Log(string.Format("[探针] 结束 x={0:0.00} y={1:0.00}",
                player.transform.position.x, player.transform.position.y));
            Application.Quit();
        }
    }
}

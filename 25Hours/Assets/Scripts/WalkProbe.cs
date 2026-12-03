using System;
using System.Collections;
using System.Text;
using UnityEngine;

/// <summary>
/// 走路探针（只在命令行带 -walkprobe 时挂上）：
/// 直接进二层，按住「往右走」，每 0.5 秒打一行位置/速度/受阻情况，
/// 用来定位「走到中间走不动」到底是碰撞挡住、还是脚本把输入锁了。
/// </summary>
public class WalkProbe : MonoBehaviour
{
    public static bool Requested
    {
        get { return Array.IndexOf(Environment.GetCommandLineArgs(), "-walkprobe") >= 0; }
    }

    string scene = "Shelter_2F";
    float atX = float.NaN, atY = float.NaN;

    // 不依赖场景里有没有 AppBoot：只要命令行带 -walkprobe，任何场景启动都会挂上
    static bool booted;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void AutoBoot()
    {
        if (!Requested || booted) return;
        booted = true;
        new GameObject("走路探针").AddComponent<WalkProbe>();
    }

    void Awake()
    {
        var args = Environment.GetCommandLineArgs();
        for (int i = 0; i < args.Length - 1; i++)
        {
            if (args[i] == "-scene") scene = args[i + 1];
            if (args[i] == "-atx") float.TryParse(args[i + 1], out atX);
            if (args[i] == "-aty") float.TryParse(args[i + 1], out atY);
        }

        DontDestroyOnLoad(gameObject);
        StartCoroutine(Run());
    }

    IEnumerator Run()
    {
        yield return null;
        if (UnityEngine.SceneManagement.SceneManager.GetActiveScene().name != scene)
        {
            UnityEngine.SceneManagement.SceneManager.LoadScene(scene);
            yield return null;
            yield return null;
        }
        yield return new WaitForSeconds(1.2f);

        var player = FindObjectOfType<ShelterPlayer>();
        if (player == null)
        {
            Debug.Log("[走查] 场景里没有 ShelterPlayer");
            Quit();
            yield break;
        }

        if (!float.IsNaN(atX) && !float.IsNaN(atY))
        {
            player.Teleport(new Vector3(atX, atY, 0f));
            yield return new WaitForSeconds(0.6f);
        }

        // 先干站 3 秒，让刚体有机会休眠，用来复现「站久了就动不了」
        yield return new WaitForSeconds(3f);
        var rb = player.GetComponent<Rigidbody2D>();
        Debug.Log("[走查] 站着不动 3 秒后 sleeping=" + (rb != null ? rb.IsSleeping().ToString() : "-"));
        Debug.Log("[走查] 场景=" + scene + " 起点=" + player.transform.position);

        // 先往右 3 秒，再往左 3 秒，两边都试
        StartCoroutine(Walk(1f, 3f));
        yield return new WaitForSeconds(3.2f);
        StartCoroutine(Walk(-1f, 3f));
        yield return new WaitForSeconds(3.2f);

        Debug.Log("[走查] 结束 终点=" + player.transform.position);
        Quit();
        yield break;
    }

    IEnumerator Walk(float dir, float seconds)
    {
        var player = FindObjectOfType<ShelterPlayer>();
        if (player == null) yield break;
        player.AutoMove = dir;

        float t = 0f;
        while (t < seconds)
        {
            var p = player.transform.position;
            var v = player.Velocity;
            var body = player.GetComponent<BoxCollider2D>();
            string hit = "none";

            if (body != null)
            {
                var b = body.bounds;
                var probe = new Vector2(b.center.x + b.extents.x + 0.06f, b.center.y);
                var hits = Physics2D.OverlapBoxAll(probe, new Vector2(0.1f, b.size.y * 0.9f), 0f);
                var sb = new StringBuilder();
                foreach (var h in hits)
                {
                    if (h == body) continue;
                    sb.Append(h.name + "(L" + h.gameObject.layer + ",trig=" + (h.isTrigger ? 1 : 0) + ",x=" + h.bounds.center.x.ToString("0.00") + ") ");
                }
                if (sb.Length > 0) hit = sb.ToString();
            }

            Debug.Log(string.Format("[走查] t={0:0.0} pos=({1:0.00},{2:0.00}) vx={3:0.00} input={4} gate={5} blocked={6} 前方={7}",
                t, p.x, p.y, v.x, player.InputEnabled, player.AutoMove, InputGate.Blocked, hit));

            yield return new WaitForSeconds(0.5f);
            t += 0.5f;
        }

        player.AutoMove = 0f;
    }

    void Quit()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}

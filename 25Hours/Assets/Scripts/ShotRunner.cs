using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>命令行截图：-loadscene 场景名 -shot 输出路径</summary>
public class ShotRunner : MonoBehaviour
{
    static string Arg(string key)
    {
        var a = Environment.GetCommandLineArgs();
        for (int i = 0; i < a.Length - 1; i++) if (a[i] == key) return a[i + 1];
        return null;
    }

    static bool spawned;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        if (spawned) return;
        if (!Requested && string.IsNullOrEmpty(Arg("-loadscene"))) return;
        Spawn();
    }

    public static bool Requested { get { return !string.IsNullOrEmpty(Arg("-shot")); } }

    public static void Spawn()
    {
        spawned = true;
        var go = new GameObject("ShotRunner");
        DontDestroyOnLoad(go);
        go.AddComponent<ShotRunner>();
    }

    void Start() { StartCoroutine(Run()); }

    IEnumerator Run()
    {
        string mc = Arg("-markcleared");
        if (!string.IsNullOrEmpty(mc))
        {
            var gp = GameProgress.Ensure();
            foreach (var id in mc.Split(','))
            {
                if (!string.IsNullOrEmpty(id))
                {
                    gp.MarkEventCleared(id.Trim());
                    Debug.Log("[测试] 标记通关 " + id.Trim());
                }
            }
        }

        string scene = Arg("-loadscene");
        string path = Arg("-shot");

        if (!string.IsNullOrEmpty(scene))
        {
            SceneManager.LoadScene(scene);
            yield return null;
            yield return null;
        }


        // -bag：塞三个人偶并打开背包，用来截背包图
        if (!string.IsNullOrEmpty(Arg("-bag")))
        {
            var gp = GameProgress.Ensure();
            gp.AddItem("item_doll_1", 1, "\u4EBA\u5076 1");
            gp.AddItem("item_doll_2", 1, "\u4EBA\u5076 2");
            gp.AddItem("item_doll_3", 1, "\u4EBA\u5076 3");
            gp.AddItem("item_06", 1, "\u65E7\u94A5\u5319");
            Debug.Log("[背包测试] 已塞 4 件物品");
            var inv = UnityEngine.Object.FindObjectOfType<InventoryUI>(true);
            if (inv != null)
            {
                inv.SendMessage("Open", SendMessageOptions.DontRequireReceiver);
                Debug.Log("[背包测试] 已调用 Open");

                if (!string.IsNullOrEmpty(Arg("-altartest")))
                {
                    var altars = UnityEngine.Object.FindObjectsOfType<EventAltar>();
                    Debug.Log("[截图] 场景里祭台数量=" + altars.Length);
                    if (altars.Length > 0)
                    {
                        int pick = 0;
                        int.TryParse(Arg("-altartest"), out pick);
                        EventAltar real = null;
                        string wantName = Arg("-altarname");
                        foreach (var a in altars)
                        {
                            if (a.collectOnly) continue;
                            if (!string.IsNullOrEmpty(wantName) && a.name != wantName) continue;
                            real = a; break;
                        }
                        if (real == null) real = altars[0];
                        real.DebugOffer(pick);
                    }
                }

                string bp = Arg("-boardpreview");
            if (!string.IsNullOrEmpty(bp))
            {
                var pc = UnityEngine.Object.FindObjectOfType<PuzzleController>();
                if (pc != null)
                {
                    int idx = 0;
                    int.TryParse(bp, out idx);
                    pc.SendMessage("SelectSkill", idx, SendMessageOptions.DontRequireReceiver);
                    Debug.Log("[棋盘预览测试] 已选技能 " + idx);
                }
            }

            if (!string.IsNullOrEmpty(Arg("-bagdetail")))
                {
                    inv.SendMessage("ShowDetail", "item_doll_1", SendMessageOptions.DontRequireReceiver);
                    Debug.Log("[背包测试] 已打开 item_doll_1 的查看面板");
                }
            }
            else Debug.Log("[背包测试] 没找到 InventoryUI");
        }

        if (!string.IsNullOrEmpty(Arg("-pause")))
        {
            yield return new WaitForSeconds(2f);
            PauseMenu.Toggle();
            Debug.Log("[截图] 已打开暂停菜单");
            yield return new WaitForSeconds(0.5f);
        }

        // -altar：把玩家挪到祭台旁边，方便截图看效果
        if (!string.IsNullOrEmpty(Arg("-altar")))
        {
            var altar = FindObjectOfType<EventAltar>();
            var top = FindObjectOfType<TopDownPlayer>();
            if (altar != null && top != null)
            {
                top.transform.position = altar.transform.position + new Vector3(-1.4f, 0f, 0f);
                Debug.Log("[截图] 玩家挪到祭台旁 " + top.transform.position);
            }
            yield return new WaitForSeconds(0.8f);
        }

        // -altartalk：自动开一次祭台流程，方便截图看对话/选项
        if (!string.IsNullOrEmpty(Arg("-altartalk")))
        {
            var altar2 = FindObjectOfType<EventAltar>();
            if (altar2 != null) altar2.Interact(null);
            yield return new WaitForSeconds(1.0f);
        }

        if (string.IsNullOrEmpty(path)) yield break;
        Debug.Log("[截图] 启动 " + path + " scene=" + SceneManager.GetActiveScene().name);
        yield return new WaitForSeconds(1.8f);
        ScreenCapture.CaptureScreenshot(path);
        Debug.Log("[截图] " + path);
        yield return new WaitForSeconds(1.0f);
        Application.Quit();

        if (System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-diag") >= 0)
            StartCoroutine(DiagDump());   // DIAGDUMP
    }

    static System.Collections.IEnumerator DiagDump()
    {
        yield return new WaitForSeconds(1.5f);
        var p = UnityEngine.Object.FindObjectOfType<TopDownPlayer>();
        var q = UnityEngine.Object.FindObjectOfType<ShelterPlayer>();
        Debug.Log("[诊断] TopDownPlayer=" + (p ? p.name + "@" + p.transform.position : "无")
                  + "  ShelterPlayer=" + (q ? q.name + "@" + q.transform.position : "无"));
        foreach (var sr in UnityEngine.Object.FindObjectsOfType<SpriteRenderer>())
            Debug.Log("[诊断] SpriteRenderer " + sr.name + " sprite=" + (sr.sprite ? sr.sprite.name : "null")
                      + " en=" + sr.enabled + " order=" + sr.sortingOrder
                      + " pos=" + sr.transform.position + " scale=" + sr.transform.localScale
                      + " active=" + sr.gameObject.activeInHierarchy);
    }
}

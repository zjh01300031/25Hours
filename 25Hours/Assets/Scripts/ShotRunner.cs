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

        // 场景重载后 GameProgress 可能重建，这里再补一次通关标记
        if (!string.IsNullOrEmpty(mc))
        {
            var gp2 = GameProgress.Ensure();
            foreach (var id in mc.Split(','))
                if (!string.IsNullOrEmpty(id)) gp2.MarkEventCleared(id.Trim());
            Debug.Log("[测试] 重载后再次标记通关 " + mc);
        }

        // -teleport x,y：把玩家挪到指定点（探针用）
        string tp = Arg("-teleport");
        if (!string.IsNullOrEmpty(tp))
        {
            var parts = tp.Split(',');
            if (parts.Length == 2)
            {
                float tx = float.Parse(parts[0]), ty = float.Parse(parts[1]);
                yield return null; yield return null;
                Transform who = null;
                var pl = UnityEngine.Object.FindObjectOfType<ShelterPlayer>();
                if (pl != null) who = pl.transform;
                if (who == null)
                {
                    var tdp = UnityEngine.Object.FindObjectOfType<TopDownPlayer>();
                    if (tdp != null) who = tdp.transform;
                }
                if (who != null)
                {
                    var rb = who.GetComponent<Rigidbody2D>();
                    who.position = new Vector3(tx, ty, 0f);
                    if (rb != null) rb.position = new Vector2(tx, ty);
                    Debug.Log("[遥测] 玩家移动到 " + tx + "," + ty + "（" + who.name + "）");
                }
            }
        }



        if (!string.IsNullOrEmpty(Arg("-bagrt")))
        {
            Debug.Log("[背包往返] 去事件一再回来");
            UnityEngine.SceneManagement.SceneManager.LoadScene("Event_01");
            yield return new WaitForSeconds(1.6f);
            UnityEngine.SceneManagement.SceneManager.LoadScene("Shelter_L0");
            yield return new WaitForSeconds(1.6f);
            var inv2 = UnityEngine.Object.FindObjectOfType<InventoryUI>();
            if (inv2 != null) inv2.SendMessage("Open", SendMessageOptions.DontRequireReceiver);
            Debug.Log("[背包往返] 回来后重新打开背包 inv=" + (inv2 != null));
            yield return new WaitForSeconds(0.6f);
        }

        // -bag：塞三个人偶并打开背包，用来截背包图
        if (!string.IsNullOrEmpty(Arg("-bag")))
        {
            var gp = GameProgress.Ensure();
            if (!string.IsNullOrEmpty(Arg("-bagmany")))
                for (int k = 0; k < 20; k++) gp.AddItem("item_bulk_" + k, 1, "test item " + k);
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

                string et = Arg("-exittest");
            if (!string.IsNullOrEmpty(et))
            {
                var exit = UnityEngine.Object.FindObjectOfType<ExitNpc>();
                var sp = UnityEngine.Object.FindObjectOfType<ShelterPlayer>();
                if (exit != null)
                {
                    exit.SendMessage("Run", sp, SendMessageOptions.DontRequireReceiver);
                    Debug.Log("[归处测试] 已调用 Run，speaker=" + exit.speaker + " lines=" + (exit.lines == null ? -1 : exit.lines.Length));
                }
                else Debug.LogWarning("[归处测试] 场景里没有 ExitNpc");
            }

            if (!string.IsNullOrEmpty(Arg("-bagscroll")))
            {
                var inv3 = UnityEngine.Object.FindObjectOfType<InventoryUI>();
                if (inv3 != null)
                {
                    int delta = 15;
                    int.TryParse(Arg("-bagscroll"), out delta);
                    inv3.SendMessage("MoveSelection", delta, SendMessageOptions.DontRequireReceiver);
                    Debug.Log("[背包滚动测试] MoveSelection " + delta);
                }
            }

            if (!string.IsNullOrEmpty(Arg("-pickupdbg")))
            {
                var picks = UnityEngine.Object.FindObjectsOfType<SimplePickup>();
                Debug.Log("[拾取测试] 场景内收集物 " + picks.Length + " 个");
                foreach (var pk in picks) pk.DebugPickup();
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

            string ce = Arg("-clearevent");
            if (!string.IsNullOrEmpty(ce))
            {
                foreach (var id in ce.Split(','))
                {
                    GameProgress.Ensure().MarkEventCleared(id.Trim());
                    Debug.Log("[测试] 已清关 " + id.Trim());
                }
            }

            string sf = Arg("-setflag");
            if (!string.IsNullOrEmpty(sf))
            {
                GameProgress.Ensure().SetFlag(sf);
                Debug.Log("[测试] 已设置标记 " + sf);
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

using System.Collections;
using UnityEngine;

/// <summary>临时诊断：-diag 时把场景里的玩家与所有 SpriteRenderer 打到 Player.log。</summary>
public class EventDiag : MonoBehaviour
{
    static bool spawned;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        if (spawned) return;
        var args = System.Environment.GetCommandLineArgs();
        if (System.Array.IndexOf(args, "-diag") < 0) return;
        UnityEngine.SceneManagement.SceneManager.sceneLoaded += OnScene;
        var sc = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
        if (sc == "Event_01" || sc == "Event_02") Spawn(sc);

    }

    static void OnScene(UnityEngine.SceneManagement.Scene scene, UnityEngine.SceneManagement.LoadSceneMode mode)
    {
        if (spawned) return;
        if (scene.name == "Event_01" || scene.name == "Event_02") Spawn(scene.name);
    }

    static void Spawn(string sc)
    {
        if (spawned) return;
        spawned = true;
        new GameObject("事件诊断").AddComponent<EventDiag>();
        Debug.Log("[诊断] 已挂上诊断器：" + sc);
    }

    IEnumerator Start()
    {
        yield return new WaitForSeconds(1.2f);
        DumpAll();
        var td = UnityEngine.Object.FindObjectOfType<TopDownPlayer>();
        var sp = UnityEngine.Object.FindObjectOfType<ShelterPlayer>();
        Debug.Log("[诊断] TopDown=" + (td ? td.name + " @" + td.transform.position : "无")
                  + " | Shelter=" + (sp ? sp.name + " @" + sp.transform.position : "无"));
        foreach (var sr in UnityEngine.Object.FindObjectsOfType<SpriteRenderer>())
        {
            Debug.Log("[诊断] SR " + sr.name
                      + " sprite=" + (sr.sprite ? sr.sprite.name + "(" + sr.sprite.rect.width + "x" + sr.sprite.rect.height + ")" : "null")
                      + " en=" + sr.enabled + " order=" + sr.sortingOrder
                      + " layer=" + sr.gameObject.layer
                      + " worldPos=" + sr.transform.position
                      + " local=" + sr.transform.localPosition
                      + " scale=" + sr.transform.lossyScale
                      + " active=" + sr.gameObject.activeInHierarchy
                      + " color=" + sr.color);
        }
    }

    public static void DumpAll()
    {
        var all = Object.FindObjectsOfType<SpriteRenderer>(true);
        Undo_Log("[dumpsr] 共 " + all.Length + " 个 SpriteRenderer");
        foreach (var r in all)
        {
            Undo_Log(string.Format("[dumpsr] {0} | sprite={1} | order={2} | layer={3} | world={4} | active={5} | en={6} | color={7}",
                r.gameObject.name, r.sprite != null ? r.sprite.name : "null", r.sortingOrder,
                r.sortingLayerName, r.transform.position, r.gameObject.activeInHierarchy, r.enabled, r.color));
        }
    }

    static void Undo_Log(string msg) { UnityEngine.Debug.Log(msg); }
}
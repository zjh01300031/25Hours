using System.Collections;
using System.Text;
using UnityEngine;

/// <summary>-itest：把当前场景里所有可交互物列一遍，检查层、碰撞体、CanInteract、交互半径。</summary>
public class InteractAudit : MonoBehaviour
{
    public static bool Requested =>
        System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-itest") >= 0;

    IEnumerator Start()
    {
        yield return new WaitForSeconds(3.0f);
        var sb = new StringBuilder();
        sb.AppendLine("[交互检查] 场景 " + UnityEngine.SceneManagement.SceneManager.GetActiveScene().name);

        var player = FindObjectOfType<ShelterPlayer>();
        var inter = player != null ? player.GetComponent<ShelterInteractor>() : null;
        sb.AppendLine("[交互检查] 玩家=" + (player != null) + " 交互器=" + (inter != null) +
                      (inter != null ? " 半径=" + inter.radius + " 层掩码=" + inter.interactableMask.value : ""));

        var all = FindObjectsOfType<InteractableBase>(true);
        sb.AppendLine("[交互检查] 共 " + all.Length + " 个可交互物");
        foreach (var it in all)
        {
            var go = it.gameObject;
            var col = go.GetComponentInChildren<Collider2D>();
            bool layerOk = inter == null || inter.interactableMask == 0 ||
                           (inter.interactableMask.value & (1 << go.layer)) != 0;
            float dist = player != null ? Vector2.Distance(player.transform.position, go.transform.position) : -1f;
            sb.AppendLine(string.Format(
                "[交互检查] {0,-16} 类型={1,-18} 层={2}({3}) 碰撞={4} 激活={5} CanInteract={6} 距玩家={7:F2}",
                go.name, it.GetType().Name, LayerMask.LayerToName(go.layer), layerOk ? "掩码内" : "掩码外",
                col != null ? col.GetType().Name + (col.isTrigger ? "(触发)" : "") : "无",
                go.activeInHierarchy, it.CanInteract, dist));
        }
        Debug.Log(sb.ToString());
    }
}
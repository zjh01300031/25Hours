using UnityEngine;

/// 出生点：在 Scene 里拖这个物体，人物就会从这里开始。
/// 挂在一个空物体上，物体名叫「出生点」。
public class SpawnPoint : MonoBehaviour
{
    [Tooltip("留空 = 自动找场景里的玩家（ShelterPlayer / TopDownPlayer）")]
    public Transform player;
    [Tooltip("勾上 = 只在场景刚进入时用一次，之后人物自己走")]
    public bool applyOnStart = true;

    void Awake()
    {
        if (!applyOnStart) return;
        Apply();
    }

    void Start() { Apply(); }   // 再应用一次，防止别的脚本在 Awake 里又挪了位置

    public void Apply()
    {
        if (player == null)
        {
            var a = FindObjectOfType<ShelterPlayer>();
            if (a != null) player = a.transform;
            else
            {
                var b = FindObjectOfType<TopDownPlayer>();
                if (b != null) player = b.transform;
            }
        }
        if (player == null) return;

        var rb = player.GetComponent<Rigidbody2D>();
        if (rb != null) { rb.velocity = Vector2.zero; rb.position = transform.position; }
        player.position = transform.position;
    }

    void OnDrawGizmos()
    {
        Gizmos.color = new Color(0.35f, 0.8f, 1f, 0.9f);
        Gizmos.DrawWireSphere(transform.position, 0.35f);
        Gizmos.DrawLine(transform.position + Vector3.up * 0.35f, transform.position + Vector3.up * 1.15f);
        Gizmos.DrawWireCube(transform.position + Vector3.up * 1.35f, new Vector3(0.35f, 0.4f, 0.1f));
#if UNITY_EDITOR
        UnityEditor.Handles.Label(transform.position + Vector3.up * 1.7f, "出生点");
#endif
    }
}
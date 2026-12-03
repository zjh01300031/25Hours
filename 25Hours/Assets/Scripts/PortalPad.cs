
using UnityEngine;

/// <summary>传送方块：人物碰到这块，就从 pair（另一块）旁边出来。
/// 两块互相配对，默认来回都能用；出来时会带一点缓动，不会立刻被再次传走。</summary>
[RequireComponent(typeof(Collider2D))]
public class PortalPad : MonoBehaviour
{
    [Tooltip("配对的另一块（走到这块会从那块旁边出来）")]
    public PortalPad pair;

    [Tooltip("到达时的偏移：人物出现在这块方块的 位置 + 这个偏移")]
    public Vector3 spawnOffset = new Vector3(0.9f, 0f, 0f);

    [Tooltip("两块之间多久内不能再次传送（防抖，秒）")]
    public float cooldown = 0.6f;

    static float nextAllowed;

    void Reset()
    {
        var col = GetComponent<Collider2D>();
        if (col != null) col.isTrigger = true;
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (pair == null) return;
        if (Time.time < nextAllowed) return;

        var player = other.GetComponentInParent<ShelterPlayer>();
        if (player == null) return;

        nextAllowed = Time.time + cooldown;

        Vector3 target = pair.transform.position + pair.spawnOffset;
        player.transform.position = target;
        var rb = player.GetComponent<Rigidbody2D>();
        if (rb != null)
        {
            rb.position = target;
            rb.velocity = Vector2.zero;
            rb.WakeUp();
        }

        Debug.Log("[传送] " + name + " -> " + pair.name + "，落点 " + target);
    }

}


using UnityEngine;

/// <summary>挂在方块上：和 other 之间互相忽略碰撞（两块能穿过彼此），
/// 但仍然会和玩家/地面正常碰撞。</summary>
[RequireComponent(typeof(Collider2D))]
public class PassThrough : MonoBehaviour
{
    public Collider2D other;
    [Tooltip("演示用：勾上就让这块方块左右缓缓移动，能直接看到它穿过另一块")]
    public bool demoMove = false;
    public float moveRange = 1.4f;
    public float moveSpeed = 0.6f;

    Collider2D self;
    Vector3 home;

    void Awake()
    {
        self = GetComponent<Collider2D>();
        home = transform.position;
        Apply();
    }

    void OnEnable()
    {
        Apply();
    }

    void Apply()
    {
        if (self == null) self = GetComponent<Collider2D>();
        if (other == null) return;
        Physics2D.IgnoreCollision(self, other, true);
    }

    void Update()
    {
        if (!demoMove) return;
        float dx = Mathf.Sin(Time.time * moveSpeed) * moveRange;
        transform.position = new Vector3(home.x + dx, home.y, home.z);
    }
}

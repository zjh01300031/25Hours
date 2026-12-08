using UnityEngine;

/// 出生点：在 Scene 里拖这个物体，人物就会从这里开始。
[DefaultExecutionOrder(10000)]   // 一定要晚于玩家自己的 Start
public class SpawnPoint : MonoBehaviour
{
    [Tooltip("留空 = 自动找场景里的玩家（ShelterPlayer / TopDownPlayer）")]
    public Transform player;
    [Tooltip("勾上 = 只在场景刚进入时用一次，之后人物自己走")]
    public bool applyOnStart = true;
    [Tooltip("返回点 / 出生点允许的横向范围（防止站在地板外面）")]
    public float clampMinX = -11.4f;
    public float clampMaxX = 11.4f;

    int frames;   // 前几帧反复压一次，防止玩家脚本在 Start 里又把自己挪走

    void Awake() { if (applyOnStart) Apply(); }
    void Start() { if (applyOnStart) Apply(); }

    void LateUpdate()
    {
        if (!applyOnStart) return;
        if (frames++ < 3) Apply();
        else enabled = false;   // 稳定后就不管了
    }

    /// <summary>把落点吸到"地面碰撞体上方"，避免出生在地板里面动不了</summary>
    static Vector2 SnapToGround(Vector2 p, float halfHeight)
    {
        // 只在点位附近、且朝着"脚下"的碰撞体上落地；不要被上方的墙/天花板吸走
        int groundMask = LayerMask.GetMask("Ground");
        var hits = Physics2D.RaycastAll(new Vector2(p.x, p.y + 0.8f), Vector2.down, 1.4f, groundMask);
        float best = float.NegativeInfinity;
        foreach (var h in hits)
        {
            if (h.collider == null || h.collider.isTrigger) continue;
            if (h.normal.y < 0.6f) continue;                 // 只认"朝上"的面
            if (h.point.y > best) best = h.point.y;
        }
        if (best == float.NegativeInfinity)
        {
            Debug.Log("[出生点] " + p + " 脚下 1.4 米内没有地面，保持原位置");
            return p;
        }
        Debug.Log("[出生点] " + p + " → 落到地面 y=" + best);
        return new Vector2(p.x, best + halfHeight + 0.05f);
    }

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

        // 从棋盘回来时用祭台旁边的位置，而不是场景里的出生点
        Vector2 back;
        if (GameProgress.ConsumeReturnPoint(gameObject.scene.name, out back))
        {
            // 只在"真的没地面"时才夹取：祭台旁的返回点本来就在场地内
            if (back.x < clampMinX || back.x > clampMaxX)
            {
                var probe = SnapToGround(new Vector2(back.x, back.y), 0.72f);
                if (Mathf.Abs(probe.y - back.y) > 1.2f) back.x = Mathf.Clamp(back.x, clampMinX, clampMaxX);
            }

            back = SnapToGround(back, 0.72f);
            var rb0 = player.GetComponent<Rigidbody2D>();
            if (rb0 != null) { rb0.velocity = Vector2.zero; rb0.position = back; }
            player.position = back;
            var sp0 = player.GetComponent<ShelterPlayer>();
            if (sp0 != null) sp0.spawnPoint = back;
            Debug.Log("[出生点] 用棋盘返回点 " + back + "（场景 " + gameObject.scene.name + "）");
            return;
        }

        var sp = player.GetComponent<ShelterPlayer>();
        if (sp != null) sp.spawnPoint = transform.position;   // 掉下去重生也用它

        Vector3 basePos = transform.position;
        // 从棋盘回来：优先用 BoardSession 里记的那座祭台位置
        if (BoardSession.ConsumeReturn(out var boardBack))
        {
            var landedBoard = SnapToGround(boardBack, 0.72f);
            var pl0 = FindObjectOfType<ShelterPlayer>();
            var tp0 = FindObjectOfType<TopDownPlayer>();
            if (tp0 != null) { tp0.transform.position = landedBoard; }
            else if (pl0 != null) { pl0.transform.position = landedBoard; }
            Debug.Log($"[出生点] 用棋盘返回点 {landedBoard}（场景 {gameObject.scene.name}）");
            return;
        }
        // 从棋盘回来：直接站回那座祭台前面，而不是出生点
        if (PlayerPrefs.GetString("ret.scene", "") == gameObject.scene.name)
        {
            basePos = new Vector3(PlayerPrefs.GetFloat("ret.x", transform.position.x),
                                  PlayerPrefs.GetFloat("ret.y", transform.position.y), 0f);
            PlayerPrefs.DeleteKey("ret.scene");
            PlayerPrefs.Save();
            Debug.Log($"[出生点] 使用返回点 ({basePos.x:0.00},{basePos.y:0.00}) 于 {gameObject.scene.name}");
        }
        var landing = SnapToGround(basePos, 0.72f);
        var rb = player.GetComponent<Rigidbody2D>();
        if (rb != null) { rb.velocity = Vector2.zero; rb.position = landing; }
        player.position = landing;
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
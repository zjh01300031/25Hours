using UnityEngine;

/// <summary>
/// 事件层（探索区）用的俯视角色：WASD / 方向键八方向走动，不跳、不受重力。
/// 照着美术给的俯视立绘换图：把 Sprite 拖到图子物体的 Sprite Renderer 上。
/// </summary>
[RequireComponent(typeof(Rigidbody2D))]
public class TopDownPlayer : MonoBehaviour
{
    public float speed = 4.5f;
    [Tooltip("走路时轻微上下，想完全不动就关掉")]
    public bool bob = true;
    public float bobAmount = 0.02f;
    public float bobSpeed = 10f;

    [Tooltip("允许上下走（W/S）。关掉就只有 A/D 左右走")]
    public bool allowVertical = false;

    [Tooltip("关掉就站住不动（弹面板、转场时用）")]
    public bool inputEnabled = true;

    public SpriteRenderer spriteRenderer;

    Rigidbody2D rb;
    Vector2 input;
    float facing = 1f;
    Vector3 basePos;
    float timer;

    void Start()
    {
        GuardFigureOffset();
    }

    // 护子图：编辑器/换图时被拧到远处就会"人没了"，这里拉回来
    void GuardFigureOffset()
    {
        var fig = transform.Find("图");
        if (fig == null) return;
        var lp = fig.localPosition;
        if (Mathf.Abs(lp.x) > 3f || Mathf.Abs(lp.y) > 3f)
        {
            fig.localPosition = new Vector3(0f, -0.62f, 0f);
            Debug.LogWarning("[护子图] 图偏移异常(" + lp.ToString("0.00") + ")，已拉回 (0,-0.62)");
        }
    }

    void UnusedStart()
    {
        // 换房间过来的：站到到达点旁边
        Vector3 portalPos;
        if (RoomSpawn.Consume(out portalPos))
        {
            transform.position = portalPos;
            var body0 = GetComponent<Rigidbody2D>();
            if (body0 != null) body0.position = portalPos;
            return;
        }

        // 从棋盘回来时，站在进门前的位置（而不是场景出生点）
        Vector3 back;
        if (BoardSession.ConsumeReturn(out back))
        {
            transform.position = back;
            var body = GetComponent<Rigidbody2D>();
            if (body != null) body.position = back;
        }
    }

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        rb.gravityScale = 0f;
        rb.freezeRotation = true;
        rb.interpolation = RigidbodyInterpolation2D.Interpolate;

        if (spriteRenderer == null) spriteRenderer = GetComponentInChildren<SpriteRenderer>();
        if (spriteRenderer != null) basePos = spriteRenderer.transform.localPosition;
    }

    Vector2 ReadInput()
    {
        float x = 0f, y = 0f;
        if (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow)) x -= 1f;
        if (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow)) x += 1f;
        if (allowVertical)
        {
            if (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow)) y -= 1f;
            if (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow)) y += 1f;
        }
        return new Vector2(x, y);
    }

    float logT;

    void Update()
    {
        logT += Time.unscaledDeltaTime;
        if (logT > 1.5f)
        {
            logT = 0f;
            if (!inputEnabled || InputGate.Blocked)
                Debug.Log("[俯视玩家] 动不了：inputEnabled=" + inputEnabled + " 总锁=" + InputGate.Blocked +
                          " 位置=" + transform.position);
        }

        bool canMove = inputEnabled && !InputGate.Blocked;
        input = canMove ? ReadInput() : Vector2.zero;
        if (input.sqrMagnitude > 1f) input.Normalize();

        if (Mathf.Abs(input.x) > 0.01f) facing = input.x > 0f ? 1f : -1f;

        UpdateDiag();

        if (spriteRenderer != null && bob)
        {
            if (input.sqrMagnitude > 0.01f)
            {
                timer += Time.deltaTime * bobSpeed;
                spriteRenderer.transform.localPosition = basePos + Vector3.up * (Mathf.Sin(timer) * bobAmount);
            }
            else
            {
                timer = 0f;
                spriteRenderer.transform.localPosition = basePos;
            }

            // 朝向交给 PlayerAnim（flipX）处理，这里只做上下浮动，
            // 否则两边同时翻 = 翻两次 = 看起来在倒着走
        }
    }

    void FixedUpdate()
    {
        rb.velocity = input * speed;
    }

    // ------- 排查用：每秒把状态写进 D:\Unity2D\Build\topdown_debug.txt -------
    float diagTimer;
    static bool diagFailed;

    void UpdateDiag()
    {
        if (diagFailed) return;
        diagTimer += Time.unscaledDeltaTime;
        if (diagTimer < 1f) return;
        diagTimer = 0f;

        try
        {
            string path = "D:/Unity2D/Build/topdown_debug.txt";
            System.IO.Directory.CreateDirectory("D:/Unity2D/Build");
            string line = string.Format(
                "{0:HH:mm:ss}  pos=({1:0.00},{2:0.00})  input=({3:0},{4:0})  vel=({5:0.00},{6:0.00})  speed={7}  body={8}  simulated={9}  enabled={10}  ts={11:0.00}  focused={12}\n",
                System.DateTime.Now, transform.position.x, transform.position.y,
                input.x, input.y, rb.velocity.x, rb.velocity.y, speed,
                rb.bodyType, rb.simulated, enabled, Time.timeScale, Application.isFocused);
            System.IO.File.AppendAllText(path, line);
        }
        catch { diagFailed = true; }
    }
}
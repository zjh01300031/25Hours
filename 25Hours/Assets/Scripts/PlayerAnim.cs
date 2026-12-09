using UnityEngine;

/// <summary>
/// 玩家走路动画：站着时用第一帧，移动时按 fps 循环 Resources/Player/walk_* 。
/// AppBoot 在启动时自动挂到玩家的「图」上，不需要手动摆预制体。
/// </summary>
[DisallowMultipleComponent]
[ExecuteAlways]
public class PlayerAnim : MonoBehaviour
{
    public SpriteRenderer target;
    public Sprite[] frames;

    [Tooltip("站着时用的图；留空会自动找 Resources/Player/idle、Player/stand，再不行用走路第 1 帧")]
    public Sprite idleSprite;

    [Tooltip("站着用走路动画的第几帧（0 开始）；-1 = 第 0 帧")]
    public int idleFrameIndex = 1;
    public float fps = 9f;
    public float moveThreshold = 0.05f;

    [Header("朝向与播放")]
    [Tooltip("按移动方向左右翻面（向左走就面向左）")]
    public bool flipWithVelocity = true;

    [Tooltip("要把走路帧倒着播（看起来像倒放）就勾上")]
    public bool reverseWalkCycle = false;

    [Header("缩放")]
    [Tooltip("勾上 = 不改动你在 Inspector 里设的 Scale（推荐，方便自己调大小）")]
    public bool keepAuthoredScale = true;

    Rigidbody2D body;
    int index;
    float timer;
    Sprite originalSprite;
    float lastWorldX = float.NaN;
    Vector3 originalScale;

    void Awake()
    {
        if (target == null) target = GetComponent<SpriteRenderer>();
        if (target != null)
        {
            originalSprite = target.sprite;
            originalScale = target.transform.localScale;
        }
    }

    void OnEnable()
    {
        if (!Application.isPlaying) ApplyEditModeLook();
    }

    /// <summary>编辑器里也让 Scene 视图显示「游戏里那个样子」（第一帧 + 正确大小）。</summary>
    void ApplyEditModeLook()
    {
        if (target == null) target = GetComponent<SpriteRenderer>();
        if (target == null) return;
        if (idleSprite == null)
        {
            idleSprite = Resources.Load<Sprite>("Player/idle");
            if (idleSprite == null) idleSprite = Resources.Load<Sprite>("Player/stand");
            if (idleSprite == null) idleSprite = Resources.Load<Sprite>("Player/站立");
        }

        if (frames == null || frames.Length == 0)
        {
            var all = Resources.LoadAll<Sprite>("PlayerWalk");
            if (all != null && all.Length > 0)
            {
                System.Array.Sort(all, (a, b) => string.CompareOrdinal(a.name, b.name));
                frames = all;
            }
        }
        if (frames == null || frames.Length == 0) return;

        if (originalSprite == null)
        {
            originalSprite = target.sprite;
            originalScale = target.transform.localScale;
        }

        if (!keepAuthoredScale)
        {
            float wantH = originalSprite != null ? originalSprite.bounds.size.y * Mathf.Abs(originalScale.y) : 1.45f;
            float haveH = frames[0].bounds.size.y * Mathf.Abs(originalScale.y);
            if (wantH > 0.01f && haveH > 0.01f)
            {
                float k = wantH / haveH;
                var want = new Vector3(originalScale.x * k, originalScale.y * k, originalScale.z);
                if ((target.transform.localScale - want).sqrMagnitude > 1e-8f)
                    target.transform.localScale = want;
            }
        }

        // 编辑器里也把跑偏的「图」掰回来，免得 Scene 视图看不到人
        var lp = target.transform.localPosition;
        if (Mathf.Abs(lp.x) > 2f || Mathf.Abs(lp.y) > 3f)
        {
            target.transform.localPosition = new Vector3(0f, -0.66f, lp.z);
            Debug.Log("[修正] Scene 视图里「图」位置异常 " + lp + " → (0,-0.66)");
        }

        if (target.sprite != IdleFrame) target.sprite = IdleFrame;
    }

    void Start()
    {
        if (target == null) target = GetComponent<SpriteRenderer>();
        if (body == null) body = GetComponentInParent<Rigidbody2D>();

        if (frames == null || frames.Length == 0)
        {
            var all = Resources.LoadAll<Sprite>("PlayerWalk");
            if (all != null && all.Length > 0)
            {
                System.Array.Sort(all, (a, b) => string.CompareOrdinal(a.name, b.name));
                frames = all;
            }
        }

        if (target == null || frames == null || frames.Length == 0) return;

        // 新图的分辨率和原来那张不一样（PPU 不同），按世界高度把缩放补回去，
        // 否则会变成「一张脸铺满屏幕」。
        if (!keepAuthoredScale)
        {
            float wantH = originalSprite != null ? originalSprite.bounds.size.y * Mathf.Abs(originalScale.y) : 0f;
            float haveH = frames[0].bounds.size.y * Mathf.Abs(originalScale.y);
            if (wantH > 0.01f && haveH > 0.01f)
            {
                float k = wantH / haveH;
                target.transform.localScale = new Vector3(originalScale.x * k, originalScale.y * k, originalScale.z);
            }
        }

        target.sprite = IdleFrame;
    }

    Sprite IdleFrame
    {
        get
        {
            if (idleSprite != null) return idleSprite;
            if (frames != null && frames.Length > 0)
            {
                int i = idleFrameIndex < 0 ? 0 : Mathf.Clamp(idleFrameIndex, 0, frames.Length - 1);
                return frames[i];
            }
            return null;
        }
    }

    void Update()
    {
        // 每帧兜底：谁把「图」挪跑了都掰回来，否则人物看不见
        if (target != null)
        {
            var lp = target.transform.localPosition;
            if (Mathf.Abs(lp.x) > 2f || Mathf.Abs(lp.y) > 3f)
                target.transform.localPosition = new Vector3(0f, -0.66f, lp.z);
        }

        if (target == null || frames == null || frames.Length < 2) return;

        float vx = body != null ? body.velocity.x : 0f;
        float nowX = (target.transform.parent != null ? target.transform.parent.position.x : target.transform.position.x);
        float dx = float.IsNaN(lastWorldX) ? 0f : nowX - lastWorldX;
        lastWorldX = nowX;
        float speed = body != null ? body.velocity.magnitude : Mathf.Abs(vx);
        bool moving = speed > moveThreshold;

        // 朝哪边就往哪边翻（横版 / 俯视都用同一套）
        // 朝向：直接看输入（最直观），没输入时再看位移
        float h = 0f;
        try { h = Input.GetAxisRaw("Horizontal"); } catch { h = 0f; }

        if (flipWithVelocity && target != null)
        {
            if (Mathf.Abs(h) > 0.1f) target.flipX = h < 0f;
            else if (Mathf.Abs(dx) > 0.002f) target.flipX = dx < 0f;
            else if (Mathf.Abs(vx) > 0.05f) target.flipX = vx < 0f;

            var sc = target.transform.localScale;
            if (sc.x < 0f) { sc.x = Mathf.Abs(sc.x); target.transform.localScale = sc; }
        }

        if (!moving)
        {
            index = 0;
            timer = 0f;
            if (target.sprite != IdleFrame) target.sprite = IdleFrame;
            return;
        }

        timer += Time.deltaTime * fps;
        if (timer >= 1f)
        {
            timer -= 1f;
            index = (index + 1) % frames.Length;
            int draw = reverseWalkCycle ? (frames.Length - 1 - index) : index;
            target.sprite = frames[draw];
        }
    }
}

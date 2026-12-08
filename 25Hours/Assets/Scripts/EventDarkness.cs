using UnityEngine;

/// <summary>
/// 事件场景「只有身边亮」：一张中间透明、四周全黑的正方形贴图盖在相机前面，
/// 洞的中心每帧跟着玩家。纯 2D 贴图实现，不依赖光照/管线。
/// </summary>
public class EventDarkness : MonoBehaviour
{
    [Tooltip("洞的半径（世界单位）")]
    public float radius = 3.2f;

    [Tooltip("边缘过渡宽度（世界单位）")]
    public float softness = 1.6f;

    [Tooltip("亮区高度倍数：1=圆形，2=竖直方向亮两倍（高度可调）")]
    public float heightScale = 1f;

    [Tooltip("该事件通关后暗场自动消失（留空=不消失）")]
    public string hideAfterEventId = "board_01";

    [Tooltip("最黑处的不透明度")]
    [Range(0f, 1f)] public float darkness = 1f;

    [Tooltip("要盖住场景里所有东西，给个比它们都高的值")]
    public int sortingOrder = 120;

    SpriteRenderer sr;
    Camera cam;
    Transform camT;
    ShelterPlayer player;
    TopDownPlayer topDown;
    float cacheRadius = -1f, cacheSoft = -1f, cacheSize = -1f;
    Transform whoT;

    void Start()
    {
        // 事件一打完之后，这层不再黑暗
        if (!string.IsNullOrEmpty(hideAfterEventId) && GameProgress.Ensure().IsEventCleared(hideAfterEventId))
        {
            gameObject.SetActive(false);
            return;
        }
        Init();
    }

    void Init()
    {
        cam = Camera.main;
        if (cam != null)
        {
            camT = cam.transform;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Color.black;
        }
        Build();
        BuildOuterMasks();
        FindPlayer();
    }

    void Build()
    {
        if (cam == null) return;
        var go = new GameObject("暗场");
        go.transform.SetParent(transform, false);
        sr = go.AddComponent<SpriteRenderer>();
        sr.color = new Color(0f, 0f, 0f, darkness);
        sr.sortingOrder = sortingOrder;
        sr.sprite = MakeMask(radius, softness, heightScale, Size());
        cacheRadius = radius; cacheSoft = softness; cacheSize = Size();
    }

    float Size()
    {
        if (cam == null) return 30f;
        float h = cam.orthographicSize * 2f;
        float w = h * cam.aspect;
        // 以玩家为圆心，要能盖住「玩家到画面最远角」的距离，再留 6 米余量
        float offX = 0f, offY = 0f;
        if (whoT != null && camT != null)
        {
            Vector3 d = whoT.position - camT.position;
            offX = Mathf.Abs(d.x); offY = Mathf.Abs(d.y);
        }
        float far = Mathf.Sqrt((offX + w * 0.5f) * (offX + w * 0.5f) + (offY + h * 0.5f) * (offY + h * 0.5f));
        return (far + 6f) * 2f;
    }


    /// <summary>
    /// 背景图以外的地方永远黑：在背景图四边各放一块黑幕，盖在暗场之上（order +1）。
    /// 光圈再大也照不到背景图以外。
    /// </summary>
    void BuildOuterMasks()
    {
        var bgGo = GameObject.Find("背景图");
        if (bgGo == null) { Debug.Log("[暗场] 没找到「背景图」，跳过外圈遮罩"); return; }
        var bgSr = bgGo.GetComponent<SpriteRenderer>();
        if (bgSr == null || bgSr.sprite == null) return;

        Bounds b = bgSr.bounds;
        const float BIG = 240f;
        var root = new GameObject("事件黑边");
        root.transform.SetParent(transform.parent, false);

        AddQuad(root.transform, "黑边_左", b.min.x - BIG * 0.5f, (b.min.y + b.max.y) * 0.5f, BIG, b.size.y + BIG * 2f);
        AddQuad(root.transform, "黑边_右", b.max.x + BIG * 0.5f, (b.min.y + b.max.y) * 0.5f, BIG, b.size.y + BIG * 2f);
        AddQuad(root.transform, "黑边_上",  (b.min.x + b.max.x) * 0.5f, b.max.y + BIG * 0.5f,
                b.size.x, BIG);
        AddQuad(root.transform, "黑边_下",  (b.min.x + b.max.x) * 0.5f, b.min.y - BIG * 0.5f,
                b.size.x, BIG);
        Debug.Log("[暗场] 背景图外已加黑边，背景 bounds=" + b.min + " ~ " + b.max);
    }

    void AddQuad(Transform parent, string name, float cx, float cy, float w, float h)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.position = new Vector3(cx, cy, 0f);
        var srq = go.AddComponent<SpriteRenderer>();
        srq.sprite = Solid();
        srq.color = new Color(0f, 0f, 0f, 1f);
        srq.sortingOrder = sortingOrder + 1;
        // 1x1 白图的 PPU 是 1，所以 scale 就是世界尺寸
        go.transform.localScale = new Vector3(w, h, 1f);
    }

    static Sprite _solid;
    static Sprite Solid()
    {
        if (_solid != null) return _solid;
        var t = new Texture2D(1, 1, TextureFormat.RGBA32, false);
        t.SetPixel(0, 0, Color.white);
        t.Apply();
        _solid = Sprite.Create(t, new Rect(0, 0, 1, 1), new Vector2(0.5f, 0.5f), 1f, 0, SpriteMeshType.FullRect);
        return _solid;
    }

    static Sprite MakeMask(float r, float soft, float hScale, float worldSize)
    {
        const int N = 256;
        var tex = new Texture2D(N, N, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        tex.filterMode = FilterMode.Bilinear;

        float half = N * 0.5f;
        float halfWorld = worldSize * 0.5f;
        float holeFrac = Mathf.Clamp(r / Mathf.Max(0.01f, halfWorld), 0f, 0.99f);
        float softFrac = Mathf.Max(0.002f, soft / Mathf.Max(0.01f, halfWorld));

        var px = new Color32[N * N];
        for (int y = 0; y < N; y++)
        {
            for (int x = 0; x < N; x++)
            {
                float dx = (x + 0.5f - half) / half;
                float dy = (y + 0.5f - half) / half / Mathf.Max(0.05f, hScale);
                float d = Mathf.Sqrt(dx * dx + dy * dy);     // 0=中心, 1=边缘
                float a = Mathf.Clamp01((d - holeFrac) / softFrac);
                px[y * N + x] = new Color32(0, 0, 0, (byte)(a * 255f));
            }
        }
        tex.SetPixels32(px);
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, N, N), new Vector2(0.5f, 0.5f), N, 0, SpriteMeshType.FullRect);
    }

    void FindPlayer()
    {
        player = FindObjectOfType<ShelterPlayer>();
        topDown = FindObjectOfType<TopDownPlayer>();
    }

    void LateUpdate()
    {
        if (cam == null || sr == null) return;
        if (player == null && topDown == null) FindPlayer();

        // 通关了就彻底消失
        if (!string.IsNullOrEmpty(hideAfterEventId) && GameProgress.Ensure().IsEventCleared(hideAfterEventId))
        {
            if (sr != null) sr.enabled = false;
            var masks = transform.parent != null ? transform.parent.Find("事件黑边") : null;
            if (masks != null) masks.gameObject.SetActive(false);
            return;
        }

        float size = Size();
        if (!Mathf.Approximately(cacheRadius, radius) || !Mathf.Approximately(cacheSoft, softness)
            || !Mathf.Approximately(cacheSize, size))
        {
            cacheRadius = radius; cacheSoft = softness; cacheSize = size;
            sr.sprite = MakeMask(radius, softness, heightScale, size);
        }

        if (sr.transform.parent != camT)
        {
            sr.transform.SetParent(camT, false);
            sr.transform.localRotation = Quaternion.identity;
        }
        sr.transform.localScale = new Vector3(size, size, 1f);

        Transform who = player != null ? player.transform : (topDown != null ? topDown.transform : camT);
        whoT = who;
        // 相机没旋转没缩放 → 玩家在相机空间的 xy 就是「相对画面中心」的偏移
        Vector3 local = camT.InverseTransformPoint(new Vector3(who.position.x, who.position.y, camT.position.z));
        sr.transform.localPosition = new Vector3(local.x, local.y, 1f);
    }
}

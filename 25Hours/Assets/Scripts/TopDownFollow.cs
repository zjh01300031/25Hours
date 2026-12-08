using UnityEngine;

/// <summary>事件关（俯视）跟随相机：跟住玩家、把视野夹在房间内，并统一成正交 4.5。</summary>
public class TopDownFollow : MonoBehaviour
{
    public Transform target;
    public float smooth = 8f;
    [Header("房间范围")]
    public float minX = -11.2f, maxX = 11.2f;
    public float minY = -5f, maxY = 7f;
    [Header("视角")]
    public bool forceOrtho = true;
    public float orthoSize = 4.5f;
    [Header("只显示背景图范围（不给就自动找「背景图」）")]
    public bool fitToBackground = false;
    [Header("构图：人物在画面水平方向的 0~1 位置（0.667 = 右侧 2/3，0.333 = 左侧 1/3）")]
    [Range(0.1f, 0.9f)] public float screenAnchorX = 0.667f;
    public SpriteRenderer background;

    Camera cam;

    void Start()
    {
        cam = GetComponent<Camera>();
        Debug.Log("[构图] cam=" + name + " ortho=" + (cam != null ? cam.orthographic.ToString() : "?") +
                  " size=" + (cam != null ? cam.orthographicSize.ToString("0.00") : "?") +
                  " anchor=" + screenAnchorX.ToString("0.000"));
        if (cam != null && forceOrtho)
        {
            cam.orthographic = true;
            cam.orthographicSize = orthoSize;
        }
    }

    void LateUpdate()
    {
        if (target == null)
        {
            Transform found = null;
            var a = FindObjectOfType<ShelterPlayer>();
            if (a != null) found = a.transform;
            if (found == null)
            {
                var b = FindObjectOfType<TopDownPlayer>();
                if (b != null) found = b.transform;
            }
            if (found == null) return;
            target = found;
        }
        if (cam == null) cam = GetComponent<Camera>();

        if (fitToBackground) FitToBackground();

        float halfH = cam != null ? cam.orthographicSize : orthoSize;
        float halfW = cam != null ? cam.orthographicSize * cam.aspect : orthoSize * 16f / 9f;

        // 让 target 落在屏幕 widthFrac 处：相机相对目标左移 (0.5 - f) * 视野宽
        float biasX = (0.5f - screenAnchorX) * halfW * 2f;
        float tx = Mathf.Clamp(target.position.x + biasX, minX + halfW, maxX - halfW);
        float ty = Mathf.Clamp(target.position.y, minY + halfH, maxY - halfH);
        var want = new Vector3(tx, ty, transform.position.z);
        transform.position = Vector3.Lerp(transform.position, want, 1f - Mathf.Exp(-smooth * Time.deltaTime));
    }

    /// <summary>编辑器里也能用：立刻按当前 target/anchor 摆一次相机（菜单"相机预览"会调）。</summary>
    public void ApplyNow()
    {
        if (cam == null) cam = GetComponent<Camera>();
        var t = target;
        if (t == null)
        {
            var a = FindObjectOfType<ShelterPlayer>();
            if (a != null) t = a.transform;
            if (t == null)
            {
                var b = FindObjectOfType<TopDownPlayer>();
                if (b != null) t = b.transform;
            }
        }
        if (t == null || cam == null) return;

        if (cam.orthographic && forceOrtho) cam.orthographicSize = orthoSize;
        float halfH = cam.orthographicSize;
        float halfW = halfH * cam.aspect;
        float biasX = (0.5f - screenAnchorX) * halfW * 2f;
        float tx = Mathf.Clamp(t.position.x + biasX, minX + halfW, maxX - halfW);
        float ty = Mathf.Clamp(t.position.y, minY + halfH, maxY - halfH);
        var p = new Vector3(tx, ty, transform.position.z);
        transform.position = p;
        Debug.Log("[相机] 已对齐玩家，位置=" + p.ToString("0.00") + " size=" + cam.orthographicSize.ToString("0.00") + " anchor=" + screenAnchorX.ToString("0.000"));
    }

    void FitToBackground()
    {
        if (background == null)
        {
            var bgGo = GameObject.Find("背景图");
            if (bgGo != null) background = bgGo.GetComponent<SpriteRenderer>();
        }
        if (background == null || background.sprite == null || cam == null) return;

        Bounds b = background.bounds;

        // 缩放：让画面高度不超过背景高度，宽度不超过背景宽度，取更紧的那个
        float needH = b.extents.y;                       // 半高
        float needW = b.extents.x / Mathf.Max(0.01f, cam.aspect); // 半高（宽度换算）
        float size = Mathf.Min(needH, needW);
        if (size > 0.05f) cam.orthographicSize = size;

        float halfH = cam.orthographicSize;
        float halfW = halfH * cam.aspect;

        // 相机中心永远待在「背景图减去半个视口」的范围内 → 视口不会越出背景
        float cx = Mathf.Clamp(target.position.x, b.min.x + halfW, b.max.x - halfW);
        float cy = Mathf.Clamp(target.position.y, b.min.y + halfH, b.max.y - halfH);

        // 背景比视口还小的极端情况：直接居中
        if (b.size.x <= halfW * 2f) cx = b.center.x;
        if (b.size.y <= halfH * 2f) cy = b.center.y;

        var want2 = new Vector3(cx, cy, transform.position.z);
        transform.position = Vector3.Lerp(transform.position, want2, 1f - Mathf.Exp(-smooth * Time.deltaTime));
    }
}

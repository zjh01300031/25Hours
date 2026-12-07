using UnityEngine;
using UnityEngine.UI;

/// <summary>最简单的一版收集物：靠近浮字，按空格进背包，然后自己消失。</summary>
public class SimplePickup : MonoBehaviour
{
    public string itemId = "item_collect_a";
    public string itemName = "某件东西";
    public string line = "空格  捡起";
    public float radius = 1.6f;
    public float textHeight = 1.2f;

    [Header("外观（可选）")]
    public Sprite sprite;                       // 拖一张 Sprite 进来就能看到图
    public Vector2 spriteSize = new Vector2(0.8f, 0.8f);
    public float spriteHeightOffset = 0.45f;    // 图相对物体原点的竖直偏移
    public int sortingOrder = 20;

    Canvas canvas;
    Text text;

    // 只在"本次运行"里记住：每次 Play / 每次开游戏都能重新捡一次
    static readonly System.Collections.Generic.HashSet<string> pickedInSession =
        new System.Collections.Generic.HashSet<string>();

    void Start()
    {
        if (pickedInSession.Contains(itemId))
        {
            gameObject.SetActive(false);
            return;
        }
        EnsureUI();
        ApplySprite();
    }

    void ApplySprite()
    {
        if (sprite == null) return;
        var sr = GetComponentInChildren<SpriteRenderer>();
        if (sr == null)
        {
            var go = new GameObject("图");
            go.transform.SetParent(transform, false);
            sr = go.AddComponent<SpriteRenderer>();
        }
        sr.sprite = sprite;
        sr.sortingOrder = sortingOrder;
        var b = sprite.bounds.size;
        float k = Mathf.Min(spriteSize.x / Mathf.Max(0.0001f, b.x),
                            spriteSize.y / Mathf.Max(0.0001f, b.y));
        sr.transform.localScale = new Vector3(k, k, 1f);
        sr.transform.localPosition = new Vector3(0f, spriteHeightOffset, 0f);
    }
    void OnDisable() { if (canvas != null) canvas.gameObject.SetActive(false); }

    void EnsureUI()
    {
        if (canvas != null) return;
        var go = new GameObject("拾取提示", typeof(Canvas));
        go.transform.SetParent(transform, false);
        canvas = go.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 300;

        var t = new GameObject("字", typeof(Text));
        t.transform.SetParent(go.transform, false);
        text = t.GetComponent<Text>();
        text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        text.fontSize = 26;
        text.alignment = TextAnchor.MiddleCenter;
        text.color = new Color(1f, 0.95f, 0.78f, 1f);
        text.raycastTarget = false;
        var rt = text.rectTransform;
        rt.sizeDelta = new Vector2(640f, 60f);
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        canvas.gameObject.SetActive(false);
    }

    void Update()
    {
        EnsureUI();
        var who = FindWho();
        if (who == null) { canvas.gameObject.SetActive(false); return; }

        float d = Vector2.Distance(who.position, transform.position);
        bool near = d <= radius;

        // 把字摆到物件头顶
        var cam = Camera.main;
        if (canvas != null && near && cam != null)
        {
            Vector3 sp = cam.WorldToScreenPoint(transform.position + Vector3.up * textHeight);
            canvas.gameObject.SetActive(sp.z > 0f);
            text.text = line;
            text.rectTransform.position = sp;
        }
        else if (canvas != null)
        {
            canvas.gameObject.SetActive(false);
        }

        if (near && Input.GetKeyDown(KeyCode.Space) && KeyGuard.SpaceFree && KeyGuard.TakeSpace())
        {
            var gp = GameProgress.Ensure();
            gp.AddItem(itemId, 1, itemName);
            gp.Save();
            if (InventoryUI.Instance != null) InventoryUI.Instance.Refresh();
            pickedInSession.Add(itemId);
            string msg = "获得：" + itemName;
            if (ShelterHUD.Instance != null) ShelterHUD.Instance.Toast(msg);
            CenterHint.Show(msg, 2.2f);       // 两种都弹，保证一定看得到
            Debug.Log("[拾取] " + name + " -> " + itemId + "（" + itemName + "）");
            gameObject.SetActive(false);
        }
    }

    static Transform FindWho()
    {
        var td = FindObjectOfType<TopDownPlayer>();
        if (td != null) return td.transform;
        var sp = FindObjectOfType<ShelterPlayer>();
        return sp != null ? sp.transform : null;
    }
}

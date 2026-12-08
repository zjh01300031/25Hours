using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>交互式收集物：靠近底部出字 → 空格后逐句翻页 → 最后告知获得什么 → 消失。</summary>
public class SimplePickup : MonoBehaviour
{
    public string itemId = "item_collect_a";
    public string itemName = "某件东西";
    public string promptLine = "空格  捡起";
    public float radius = 1.6f;
    [Tooltip("走进范围就自动捡（不依赖按键）")]
    public bool autoPickWhenNear = false;   // 默认只认按键
    float nearSince = -1f;

    [Header("台词（留空就不弹对话）")]
    [TextArea(1, 2)] public string pickupLine = "";
    [TextArea(1, 2)] public string gainLine = "";

    [Header("外观（可选）")]
    public Sprite sprite;
    public Vector2 spriteSize = new Vector2(0.8f, 0.8f);
    public float spriteHeightOffset = 0.45f;
    public int sortingOrder = 20;

    static readonly HashSet<string> pickedInSession = new HashSet<string>();
    static SimplePickup busyOwner;

    Canvas canvas;
    Text prompt;
    bool running;

    void Start()
    {
        if (pickedInSession.Contains(itemId)) { gameObject.SetActive(false); return; }
        ApplySprite();
        EnsurePrompt();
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
        float k = Mathf.Min(spriteSize.x / Mathf.Max(0.0001f, b.x), spriteSize.y / Mathf.Max(0.0001f, b.y));
        sr.transform.localScale = new Vector3(k, k, 1f);
        sr.transform.localPosition = new Vector3(0f, spriteHeightOffset, 0f);
    }

    void EnsurePrompt()
    {
        if (canvas != null) return;
        var go = new GameObject("拾取提示");
        DontDestroyOnLoad(go);
        canvas = go.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 320;
        go.AddComponent<CanvasScaler>();

        var bar = new GameObject("底条", typeof(Image));
        bar.transform.SetParent(go.transform, false);
        var img = bar.GetComponent<Image>();
        img.color = new Color(0.05f, 0.06f, 0.09f, 0.9f);
        var brt = img.rectTransform;
        brt.anchorMin = brt.anchorMax = new Vector2(0.5f, 0f);
        brt.pivot = new Vector2(0.5f, 0f);
        brt.sizeDelta = new Vector2(720f, 58f);
        brt.anchoredPosition = new Vector2(0f, 96f);

        var t = new GameObject("字", typeof(Text));
        t.transform.SetParent(bar.transform, false);
        prompt = t.GetComponent<Text>();
        prompt.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        prompt.fontSize = 26;
        prompt.alignment = TextAnchor.MiddleCenter;
        prompt.color = new Color(0.98f, 0.9f, 0.72f, 1f);
        prompt.raycastTarget = false;
        var rt = prompt.rectTransform;
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = Vector2.zero;

        canvas.gameObject.SetActive(false);
    }

    void Update()
    {
        if (running) return;
        // 有对话/面板开着时不抢
        if (ShelterDialogue.IsOpen || InputGate.Blocked) { if (canvas) canvas.gameObject.SetActive(false); return; }

        var who = FindWho();
        if (who == null) { if (canvas) canvas.gameObject.SetActive(false); return; }

        bool near = Vector2.Distance(who.position, transform.position) <= radius;
        if (canvas != null)
        {
            canvas.gameObject.SetActive(near);
            if (near && prompt != null) prompt.text = promptLine;
        }
        if (!near) { nearSince = -1f; return; }
        if (autoPickWhenNear)
        {
            if (nearSince < 0f) nearSince = Time.time;
            if (Time.time - nearSince > 0.3f) { StartCoroutine(Pickup()); return; }
        }

        if (Input.GetKeyDown(KeyCode.Space))
        {
            Debug.Log("[拾取] 收到空格 " + name + " near=" + near);
            KeyGuard.TakeSpace();
            StartCoroutine(Pickup());
        }
    }

    public void DebugPickup()
    {
        Debug.Log("[拾取] DebugPickup 调用 " + name + " 距离=" + Vector2.Distance(transform.position, FindWho() != null ? FindWho().position : transform.position));
        StartCoroutine(Pickup());
    }

    IEnumerator Pickup()
    {
        // 不再用 static busyOwner 拦：场景切换时协程被中断会把 static 卡死，导致之后永远捡不起来
        if (running) yield break;
        busyOwner = this;
        running = true;
        if (canvas != null) canvas.gameObject.SetActive(false);

        pickedInSession.Add(itemId);
        var gp = GameProgress.Ensure();
        gp.AddItem(itemId, 1, itemName);
        gp.Save();
        if (InventoryUI.Instance != null) InventoryUI.Instance.Refresh();

        var list = new System.Collections.Generic.List<string>();
        if (!string.IsNullOrEmpty(pickupLine)) list.Add(pickupLine);
        if (!string.IsNullOrEmpty(gainLine)) list.Add(gainLine);
        if (list.Count > 0 && ShelterDialogue.Instance != null)
            ShelterDialogue.Instance.Show("旁白", list.ToArray());
        Debug.Log("[拾取] " + name + " -> " + itemId + "（" + itemName + "）");

        // 等对话读完关掉，再让物件消失
        while (ShelterDialogue.IsOpen) yield return null;
        gameObject.SetActive(false);
        running = false;
        busyOwner = null;
    }

    static Transform FindWho()
    {
        var td = FindObjectOfType<TopDownPlayer>();
        if (td != null) return td.transform;
        var sp = FindObjectOfType<ShelterPlayer>();
        return sp != null ? sp.transform : null;
    }
}

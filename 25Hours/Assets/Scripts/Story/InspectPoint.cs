using System.Collections;
using UnityEngine;
using UnityEngine.UI;

/// <summary>房间里可以「查看」的静物：靠近按空格 → 说话 → 关掉。</summary>
public class InspectPoint : InteractableBase
{
    [Header("台词")]
    public string speaker = "旁白";
    [TextArea(1, 3)]
    public string[] lines = new string[0];

    [Header("外观")]
    public float radius = 1.8f;
    public bool showGizmo = true;

    bool busy;

    void Awake()
    {
        var col = GetComponent<CircleCollider2D>();
        if (col == null) col = gameObject.AddComponent<CircleCollider2D>();
        col.isTrigger = true;
        col.radius = radius;
        Debug.Log("[静物] 就绪 " + displayName + " @ " + transform.position);
    }


    // ---- 提示条（事件关没有 HUD，自己画一个跟随的浮字）----
    static Font uiFont;
    Canvas canvas; Text label;

    void EnsurePrompt()
    {
        if (canvas != null) return;
        if (uiFont == null)
        {
            uiFont = Resources.Load<Font>("Fonts/SimHei");
            if (uiFont == null) uiFont = Font.CreateDynamicFontFromOSFont("Microsoft YaHei", 34);
            if (uiFont == null) uiFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        }
        var go = new GameObject("查看提示");
        go.transform.SetParent(transform, false);
        canvas = go.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 60;
        go.AddComponent<CanvasScaler>().uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        go.GetComponent<CanvasScaler>().referenceResolution = new Vector2(1920, 1080);
        var t = new GameObject("文字").AddComponent<Text>();
        t.transform.SetParent(go.transform, false);
        t.font = uiFont; t.fontSize = 34; t.alignment = TextAnchor.MiddleCenter;
        t.color = new Color(1f, 0.95f, 0.8f);
        t.raycastTarget = false;
        t.rectTransform.sizeDelta = new Vector2(520, 60);
        label = t;
        canvas.enabled = false;
    }

    void LateUpdate()
    {
        EnsurePrompt();
        var cam = Camera.main;
        bool near = false;
        if (cam != null)
        {
            var p = transform.position;
            var sp = cam.WorldToScreenPoint(new Vector3(p.x, p.y + 0.8f, 0f));
            Transform who = null;
            var spBase = FindObjectOfType<ShelterPlayer>();
            if (spBase != null) who = spBase.transform;
            if (who == null) { var tp = FindObjectOfType<TopDownPlayer>(); if (tp != null) who = tp.transform; }
            if (who != null) near = Vector2.Distance(who.position, p) < radius + 0.6f;
            label.transform.position = sp;
        }
        canvas.enabled = near;
        if (near) label.text = "空格  " + (string.IsNullOrEmpty(verb) ? "查看" : verb) + " " + displayName;
    }

    public override void Interact(ShelterPlayer player)
    {
        if (busy) return;
        if (lines == null || lines.Length == 0) { CenterHint.Show("没什么特别的。", 1.6f); return; }
        StartCoroutine(Run());
    }

    IEnumerator Run()
    {
        busy = true;
        InputGate.Blocked = true;
        if (ShelterDialogue.Instance != null)
        {
            ShelterDialogue.Instance.Show(string.IsNullOrEmpty(speaker) ? "旁白" : speaker, lines);
            while (ShelterDialogue.IsOpen) yield return null;
        }
        else CenterHint.Show(lines[0], 2f);
        InputGate.Blocked = false;
        busy = false;
    }

    void OnDrawGizmos()
    {
        if (!showGizmo) return;
        Gizmos.color = new Color(0.4f, 0.9f, 1f, 0.7f);
        Gizmos.DrawWireSphere(transform.position, radius);
    }
}

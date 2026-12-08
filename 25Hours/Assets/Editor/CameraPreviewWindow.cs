using UnityEditor;
using UnityEngine;

/// <summary>
/// 相机预览窗口：实时显示"游戏会看到什么"，并在编辑器里直接调相机参数。
/// 菜单：工具 / 25小时 / 相机预览（调相机用）
/// </summary>
public class CameraPreviewWindow : EditorWindow
{
    Camera cam;
    RenderTexture rt;
    Vector2 scroll;
    double lastRepaint;

    [MenuItem("工具/25小时/相机预览（调相机用）")]
    public static void Open()
    {
        var w = GetWindow<CameraPreviewWindow>("相机预览");
        w.minSize = new Vector2(520f, 380f);
        w.Show();
    }

    void OnEnable()
    {
        EditorApplication.update += Tick;
        PickCamera();
    }

    void OnDisable()
    {
        EditorApplication.update -= Tick;
        ReleaseRT();
    }

    void Tick()
    {
        if (EditorApplication.timeSinceStartup - lastRepaint > 0.05)
        {
            lastRepaint = EditorApplication.timeSinceStartup;
            Repaint();
        }
    }

    void PickCamera()
    {
        var main = Camera.main;
        if (main != null) cam = main;
        else if (cam == null) cam = FindObjectOfType<Camera>();
    }

    void EnsureRT(int w, int h)
    {
        if (rt != null && rt.width == w && rt.height == h) return;
        ReleaseRT();
        rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32);
        rt.antiAliasing = 2;
        rt.Create();
    }

    void ReleaseRT()
    {
        if (rt != null)
        {
            rt.Release();
            DestroyImmediate(rt);
            rt = null;
        }
    }

    void OnGUI()
    {
        EditorGUILayout.Space(4);
        EditorGUILayout.BeginHorizontal();
        cam = (Camera)EditorGUILayout.ObjectField("相机", cam, typeof(Camera), true);
        if (GUILayout.Button("用 Main Camera", GUILayout.Width(110)))
        {
            cam = Camera.main;
            PickCamera();
        }
        EditorGUILayout.EndHorizontal();

        if (cam == null)
        {
            EditorGUILayout.HelpBox("场景里没有相机。先选中带 Camera 的对象，或点上面的按钮。", MessageType.Warning);
            return;
        }

        var follow = cam.GetComponent<TopDownFollow>();
        EditorGUI.BeginChangeCheck();
        bool ortho = EditorGUILayout.Toggle("正交", cam.orthographic);
        float size = EditorGUILayout.Slider("视野大小（orthographicSize）", cam.orthographicSize, 0.5f, 20f);
        float anchor = 0.5f;
        if (follow != null)
        {
            anchor = EditorGUILayout.Slider("人物在画面水平位置（0.333 左 1/3，0.667 右 2/3）", follow.screenAnchorX, 0.1f, 0.9f);
        }
        if (EditorGUI.EndChangeCheck())
        {
            Undo.RecordObject(cam, "调相机");
            cam.orthographic = ortho;
            cam.orthographicSize = size;
            SceneView.RepaintAll();
        }

        if (follow != null)
        {
            var st = EditorGUILayout.ObjectField("跟随目标", follow.target, typeof(Transform), true);
            if (st != follow.target)
            {
                Undo.RecordObject(follow, "设跟随目标");
                follow.target = (Transform)st;
            }

            GUI.enabled = true;
            if (GUILayout.Button("把相机摆到玩家（应用锚点）"))
            {
                Undo.RecordObject(follow, "对齐相机");
                Undo.RecordObject(cam.transform, "对齐相机");
                follow.ApplyNow();
                SceneView.RepaintAll();
            }

            if (follow.screenAnchorX != anchor)
            {
                Undo.RecordObject(follow, "调锚点");
                follow.screenAnchorX = anchor;
            }
        }

        EditorGUILayout.Space(2);
        EditorGUILayout.LabelField("下面是相机实时画面（和游戏里一致，含 UI）", EditorStyles.boldLabel);

        int w = Mathf.Max(64, (int)position.width - 16);
        int h = Mathf.RoundToInt(w * 9f / 16f);
        EnsureRT(Mathf.Min(w, 1280), Mathf.Min(h, 720));

        // 把场景相机渲染到贴图（编辑器里也能拿到 Overlay UI）
        var prev = cam.targetTexture;
        cam.targetTexture = rt;
        cam.Render();
        cam.targetTexture = prev;

        GUI.DrawTexture(new Rect(8, GUILayoutUtility.GetLastRect().yMax + 6, w, h), rt, ScaleMode.ScaleToFit, false);
        GUILayout.Space(h + 10);
    }
}

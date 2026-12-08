using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;

/// <summary>只动相机：把事件关相机从 CameraRig2D 换成 TopDownFollow（跟手 + 人物在 2/3 + 与预览一致）。不碰任何其他物体。</summary>
public static class CameraOnlyFix
{
    [MenuItem("工具/25小时/只动相机：事件关换成跟手（2/3 构图）")]
    public static void Apply()
    {
        foreach (var scenePath in new[] { "Assets/Scenes/Event_01.unity", "Assets/Scenes/Event_02.unity" })
        {
            var scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
            var cam = Object.FindObjectOfType<Camera>();
            if (cam == null) { Debug.LogWarning("[相机] 无相机 " + scenePath); continue; }
            var go = cam.gameObject;

            var rig = go.GetComponent<CameraRig2D>();
            if (rig != null) { rig.enabled = false; Object.DestroyImmediate(rig); }

            var follow = go.GetComponent<TopDownFollow>();
            if (follow == null) follow = go.AddComponent<TopDownFollow>();

            SpriteRenderer bg = null;
            foreach (var r in Object.FindObjectsOfType<SpriteRenderer>())
                if (r.name.StartsWith("背景")) { bg = r; break; }

            var b = bg != null ? bg.bounds : new Bounds(Vector3.zero, new Vector3(22f, 12f, 1f));
            follow.target = null;
            follow.smooth = 8f;
            follow.minX = b.min.x; follow.maxX = b.max.x;
            follow.minY = b.min.y; follow.maxY = b.max.y;
            follow.forceOrtho = true;
            follow.orthoSize = 9f;
            follow.fitToBackground = false;
            follow.background = bg;
            follow.screenAnchorX = 0.667f;

            cam.orthographic = true;
            cam.orthographicSize = 9f;

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log($"[相机] {scenePath} -> TopDownFollow size=9 anchor=0.667 背景={bg?.name} 边界 x {follow.minX:0.0}..{follow.maxX:0.0}");
        }
        AssetDatabase.SaveAssets();
    }
}

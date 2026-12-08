using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using System.Reflection;

/// <summary>事件关真正的相机是 Cinemachine Virtual Camera（Lens Ortho Size 29.5、Follow 为空）。
/// 这里只动它：Follow 指向玩家 + Screen X = 2/3，并关掉 Main Camera 上的脚本，避免互相打架。</summary>
public static class VCamFix
{
    [MenuItem("工具/25小时/只动相机：Cinemachine 跟玩家（2/3）")]
    public static void Apply()
    {
        foreach (var scenePath in new[] { "Assets/Scenes/Event_01.unity", "Assets/Scenes/Event_02.unity" })
        {
            var scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);

            // 1) 找玩家
            Transform player = null;
            foreach (var t in Object.FindObjectsOfType<Transform>())
                if (t.name == "玩家") { player = t; break; }

            // 2) 找 CinemachineVirtualCamera（反射，避免硬依赖）
            Component vcam = null;
            foreach (var c in Object.FindObjectsOfType<MonoBehaviour>())
                if (c != null && c.GetType().Name == "CinemachineVirtualCamera") { vcam = c; break; }

            // 3) 关掉 Main Camera 上的脚本（它会和 Cinemachine 抢相机）
            foreach (var cam in Object.FindObjectsOfType<Camera>())
            {
                var rig = cam.GetComponent("CameraRig2D");
                if (rig != null) { var mb = rig as MonoBehaviour; if (mb) mb.enabled = false; }
                var follow = cam.GetComponent("TopDownFollow");
                if (follow != null) { var mb = follow as MonoBehaviour; if (mb) mb.enabled = false; }
            }

            if (vcam == null) { Debug.LogWarning("[相机] 没有 Cinemachine 虚拟相机: " + scenePath); EditorSceneManager.SaveScene(scene); continue; }

            var t2 = vcam.GetType();
            if (player != null)
            {
                var f = t2.GetProperty("Follow", BindingFlags.Public | BindingFlags.Instance);
                if (f != null) f.SetValue(vcam, player);
            }
            var lensProp = t2.GetProperty("m_Lens", BindingFlags.Public | BindingFlags.Instance);
            if (lensProp != null)
            {
                object lens = lensProp.GetValue(vcam);
                var fov = lens.GetType().GetField("OrthographicSize", BindingFlags.Public | BindingFlags.Instance);
                if (fov != null) fov.SetValue(lens, 9f);
                var mode = lens.GetType().GetField("Orthographic", BindingFlags.Public | BindingFlags.Instance);
                if (mode != null) mode.SetValue(lens, true);
                lensProp.SetValue(vcam, lens);
            }
            // Screen X = 2/3（FramingTransposer）
            var comp = t2.GetMethod("GetCinemachineComponent", new System.Type[0]);
            var body = t2.GetMethods();
            foreach (var m in body)
            {
                if (m.Name != "GetCinemachineComponent") continue;
                var ps = m.GetParameters();
                if (ps.Length != 1) continue;
                object fb = null;
                try { fb = m.Invoke(vcam, new object[] { ps[0].ParameterType }); } catch { }
                if (fb == null) continue;
                var fbx = fb.GetType().GetField("m_ScreenX", BindingFlags.Public | BindingFlags.Instance);
                if (fbx != null) fbx.SetValue(fb, 0.667f);
                var fby = fb.GetType().GetField("m_ScreenY", BindingFlags.Public | BindingFlags.Instance);
                if (fby != null) fby.SetValue(fb, 0.5f);
                Debug.Log("[相机] ScreenX 0.667 应用到 " + fb.GetType().Name);
            }

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log($"[相机] {scenePath} vcam={vcam.name} follow={(player != null ? player.name : "无")} lens=9 ScreenX=0.667");
        }
        AssetDatabase.SaveAssets();
    }
}

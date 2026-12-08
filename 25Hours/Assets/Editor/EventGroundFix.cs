using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;

/// <summary>事件关补一块地面碰撞（美术有地，但场景缺 collider 时用）。菜单：工具/25小时/事件关补地面</summary>
public static class EventGroundFix
{
    [MenuItem("工具/25小时/事件关补地面（事件一/事件二）")]
    public static void Apply()
    {
        foreach (var scene in new[] { "Assets/Scenes/Event_01.unity", "Assets/Scenes/Event_02.unity" })
        {
            var s = EditorSceneManager.OpenScene(scene, OpenSceneMode.Single);

            var old = GameObject.Find("地板碰撞_补");
            if (old != null) Object.DestroyImmediate(old);

            var go = new GameObject("地板碰撞_补");
            go.transform.position = new Vector3(0f, -3.18f, 0f);
            var col = go.AddComponent<BoxCollider2D>();
            col.size = new Vector2(20f, 0.6f);
            int ground = LayerMask.NameToLayer("Ground");
            go.layer = ground >= 0 ? ground : 0;
            go.AddComponent<GroundTag>();

            EditorSceneManager.MarkSceneDirty(s);
            EditorSceneManager.SaveScene(s);
            Debug.Log("[地面] " + scene + " 已补地板碰撞 layer=" + LayerMask.LayerToName(go.layer));
        }

        // 场景保存后要同步进 Build Settings 列表（已在列表里就无需处理）
        AssetDatabase.SaveAssets();
    }
}

/// <summary>仅用于给补的地面打标记，便于识别。</summary>
public class GroundTag : MonoBehaviour { }

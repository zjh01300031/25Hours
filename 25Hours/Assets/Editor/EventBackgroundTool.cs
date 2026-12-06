using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;

namespace TwentyFiveHours
{
    /// <summary>
    /// 事件关背景图一键铺板：把选中的 Sprite 摆到房间正中、缩放到正好铺满。
    /// </summary>
    public static class EventBackgroundTool
    {
        // Event_01 / Event_02 的房间尺寸（地砖范围 22.4 宽，上下墙之间约 12 高，中心 (0,1)）
        static readonly Vector2 RoomCenter = new Vector2(0f, 1f);
        static readonly Vector2 RoomSize = new Vector2(24f, 13f);

        [MenuItem("工具/25小时/把选中的精灵铺满事件房间（当背景图）")]
        public static void FitSelected()
        {
            var go = Selection.activeGameObject;
            if (go == null)
            {
                EditorUtility.DisplayDialog("没选中东西", "先在 Hierarchy / Scene 里选中一张 Sprite（SpriteRenderer）。", "好");
                return;
            }

            var sr = go.GetComponent<SpriteRenderer>();
            if (sr == null || sr.sprite == null)
            {
                EditorUtility.DisplayDialog("不是精灵", "这个物体上没有 SpriteRenderer 或者没放图。", "好");
                return;
            }

            Undo.RecordObject(go.transform, "铺满事件房间");
            Undo.RecordObject(sr, "铺满事件房间");

            var size = sr.sprite.bounds.size;
            go.transform.position = new Vector3(RoomCenter.x, RoomCenter.y, 0f);
            go.transform.localScale = new Vector3(RoomSize.x / Mathf.Max(0.0001f, size.x),
                                                   RoomSize.y / Mathf.Max(0.0001f, size.y), 1f);

            sr.drawMode = SpriteDrawMode.Simple;
            sr.sortingOrder = -90;   // 在「背景」之上、地砖之下
            sr.color = Color.white;
            go.layer = 0;

            if (go.name.StartsWith("New Sprite") || go.name == "Sprite")
                go.name = "背景图";

            EditorUtility.SetDirty(go);
            EditorSceneManager.MarkSceneDirty(go.scene);
            Debug.Log("[背景图] 已铺满房间：位置 " + RoomCenter + "，缩放 " + go.transform.localScale + "，sortingOrder -90");
        }
    }
}
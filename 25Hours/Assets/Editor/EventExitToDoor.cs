using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>把事件 1/2 的「归处」从 ExitNpc 换成和第 0 层入口门一致的 EventEntryDoor。</summary>
public static class EventExitToDoor
{
    [MenuItem("工具/25小时/事件1-2 的归处换成入口门（一次做完）")]
    public static void ApplyAll()
    {
        Convert("Assets/Scenes/Event_01.unity", "event_01", "Shelter_L0");
        Convert("Assets/Scenes/Event_02.unity", "event_02", "Shelter_L0");
        AssetDatabase.SaveAssets();
        Debug.Log("[归处] 已换成入口门");
    }

    static void Convert(string path, string ev, string target)
    {
        var scene = EditorSceneManager.OpenScene(path);
        foreach (var ex in Object.FindObjectsOfType<ExitNpc>())
        {
            var go = ex.gameObject;
            var lines = ex.lines;
            var speaker = ex.speaker;
            Object.DestroyImmediate(ex, true);

            var door = go.AddComponent<EventEntryDoor>();
            door.targetScene = target;
            door.requiredEventId = "";   // 离开事件不设门槛
            door.unlockIfBoardCleared = "";
            door.requireItems = new string[0];
            door.displayName = "第 0 层";
            door.verb = "离开";
            door.openSpeaker = string.IsNullOrEmpty(speaker) ? "旁白" : speaker;
            door.openLines = lines != null && lines.Length > 0 ? lines : new[] { "走廊尽头似乎亮了一点。", "回去吧。" };
            door.lockedLines = new string[0];
            Debug.Log("[归处] " + go.name + " -> EventEntryDoor(" + target + ")");
        }
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
    }
}

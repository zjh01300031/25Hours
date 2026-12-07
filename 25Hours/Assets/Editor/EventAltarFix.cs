using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class EventAltarFix
{
    [MenuItem("工具/25小时/补齐事件一的祭台2和祭台3")]
    public static void AddAltars()
    {
        var scene = EditorSceneManager.OpenScene("Assets/Scenes/Event_01.unity");

        Make("祭台2", new Vector3(-9.2f, -2.95f, 0f), "Board_02", "board_02", "event_altar2_done");
        Make("祭台3", new Vector3(8.2f, -2.95f, 0f), "Board_03", "board_03", "event_altar3_done");

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("[补祭台] 完成");
    }

    static void Make(string name, Vector3 pos, string target, string boardId, string doneFlag)
    {
        var existing = GameObject.Find(name);
        if (existing != null) { Debug.Log("[补祭台] 已存在 " + name); return; }

        var go = new GameObject(name);
        go.transform.position = pos;

        var a = go.AddComponent<EventAltar>();
        a.targetScene = target;
        a.boardEventId = boardId;
        a.doneFlag = doneFlag;
        a.requireClearedEventId = "";
        a.showBody = false;
        a.showApproachLine = true;
        a.approachLine = "石台上有一个浅浅的凹槽。";
        a.silentWhileLocked = true;
        a.detectRadius = 1.0f;

        Debug.Log("[补祭台] 新建 " + name + " -> " + target);
    }
}

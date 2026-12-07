using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;

public static class EndingSeeder
{
    [MenuItem("工具/25小时/在事件一放收尾人偶（棋盘三完成后）")]
    public static void Apply()
    {
        var scene = EditorSceneManager.OpenScene("Assets/Scenes/Event_01.unity");

        var flow = Object.FindObjectOfType<LevelFlow>();
        if (flow != null)
        {
            flow.waitForFlag = true;
            flow.waitFlag = "event01_end";
            EditorUtility.SetDirty(flow);
        }

        var old = GameObject.Find("尽头的人偶");
        if (old != null) Object.DestroyImmediate(old);

        var go = new GameObject("尽头的人偶");
        go.transform.position = new Vector3(8.6f, -1.9f, 0f);
        var a = go.AddComponent<EventAltar>();
        a.displayName = "尽头的人偶";
        a.verb = "上前";
        a.requireClearedEventId = "board_03";
        a.silentWhileLocked = true;
        a.showBody = false;
        a.speaker = "尽头的人偶";
        a.lines = new[]
        {
            "棋盘的最后一格亮起来的时候，它就在这里了。",
            "她把那只旧灯放在你手边，像是早就准备好。",
        };
        a.choiceTitle = "你要怎么做？";
        a.optionA = "伸手接过";
        a.optionB = "先看着她";
        a.replyA = new[] { "你：……谢谢。", "人偶没有回答，只是把手收了回去。" };
        a.replyB = new[] { "你：你在等这个吗。", "它没有回答，灯芯轻轻晃了一下。" };
        a.afterLines = new[] { "「剩下的路，要你自己走了。」" };
        a.skipOffer = true;
        a.giveItemId = "item_relic_end";
        a.giveItemName = "熄灭的灯芯";
        a.giveCount = 1;
        a.doneFlag = "event01_end";
        a.returnSceneAfter = "Shelter_L0";
        a.targetScene = "";
        a.boardEventId = "";
        EditorUtility.SetDirty(go);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
        Debug.Log("[EndingSeeder] 已放置收尾人偶，LevelFlow 改为等待 event01_end");
    }
}

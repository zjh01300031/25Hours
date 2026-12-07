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
        a.displayName = "熄灭的灯芯";
        a.verb = "收下";
        a.requireClearedEventId = "board_03";
        a.silentWhileLocked = true;
        a.showBody = false;
        a.autoStart = true;
        a.giveBeforeDialogue = true;
        a.speaker = "旁白";
        a.lines = new[]
        {
            "最后一格亮起时，口袋里多了一样东西。",
            "你摸到一小截温热的灯芯——它还在轻轻发亮。",
        };
        a.choiceTitle = "你要拿它怎么办？";
        a.optionA = "握在手里";
        a.optionB = "先收进口袋";
        a.replyA = new[] { "你：还烫着。", "光从指缝里漏出来，照亮了走廊尽头。" };
        a.replyB = new[] { "你：……先放着吧。", "口袋轻轻一沉，像有人应了一声。" };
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

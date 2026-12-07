using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;

public static class VineGateSeeder
{
    [MenuItem("工具/25小时/关卡03：藤蔓门 + 收尾对话")]
    public static void Apply()
    {
        var scene = EditorSceneManager.OpenScene("Assets/Scenes/Event_01.unity");

        // 原来的祭台3 不要了（关卡03 改由藤蔓门进入）
        foreach (var t in Object.FindObjectsOfType<EventAltar>())
        {
            if (t.name.Contains("祭台3") || t.name.Contains("\u796D\u53F03"))
            {
                Object.DestroyImmediate(t.gameObject);
                Debug.Log("[VineGate] 删掉旧祭台3");
            }
        }

        var old = GameObject.Find("藤蔓门");
        if (old != null) Object.DestroyImmediate(old);
        var oldEnd = GameObject.Find("半话之角");
        if (oldEnd != null) Object.DestroyImmediate(oldEnd);

        // A. 入口：藤蔓门
        var door = new GameObject("藤蔓门");
        door.transform.position = new Vector3(8.2f, -1.9f, 0f);
        var d = door.AddComponent<EventAltar>();
        d.displayName = "藤蔓门";
        d.verb = "观察";
        d.showBody = true;
        d.silentWhileLocked = true;
        d.requireClearedEventId = "board_03";
        d.speaker = "旁白";
        d.lines = new[] { "藤蔓缠住的半地下门。", "藤蔓底下，好像有什么东西。" };
        d.choiceTitle = "要怎么做？";
        d.options = new[]
        {
            new EventAltar.AltarOption { text = "用手扒开", lines = new[] { "你：缠得很紧。", "你：只能试试这个了。" } },
            new EventAltar.AltarOption { text = "先看着",   lines = new[] { "你：……还是得碰它。" } },
        };
        d.afterOptions = new[]
        {
            new EventAltar.AltarOption { text = "点燃藤蔓", lines = new[] { "火苗顺着藤蔓爬上去，门缝里透出光。" } },
            new EventAltar.AltarOption { text = "退开两步", lines = new[] { "你退开两步，火还是自己烧起来了。" } },
        };
        d.requiredItemId = "item_doll_3";
        d.offerTitle = "把哪个人偶放进火里？";
        d.targetScene = "Board_03";
        d.boardEventId = "board_03";
        d.doneFlag = "vine_door_done";
        d.autoGuessRequiredItem = false;
        EditorUtility.SetDirty(door);

        // B. 收尾：棋盘3 打通后自动播
        var end = new GameObject("半话之角");
        end.transform.position = new Vector3(8.2f, -1.9f, 0f);
        var e = end.AddComponent<EventAltar>();
        e.displayName = "半话之角";
        e.showBody = false;
        e.autoStart = true;
        e.giveBeforeDialogue = false;
        e.requireClearedEventId = "board_03";
        e.speaker = "旁白";
        e.lines = new[]
        {
            "灰烬里躺着两样东西。",
            "一只是「客离之偶」，一截是「慷慨的碎片」。",
            "墙上还挂着一只完好的「半话之角」。",
        };
        e.choiceTitle = "要怎么做？";
        e.options = new[]
        {
            new EventAltar.AltarOption { text = "让它来找我吧", lines = new[] { "你：好……", "你：你来接我。", "你：先进吧。" } },
            new EventAltar.AltarOption { text = "吹响它",       lines = new[] { "号角只响了一声，走廊尽头亮起来。" } },
        };
        e.afterLines = new string[0];
        e.skipOffer = true;
        e.giveItemId = "item_doll_3";
        e.giveItemName = "客离之偶";
        e.giveCount = 1;
        e.giveItemId2 = "item_shard_generous";
        e.giveItemName2 = "慷慨的碎片";
        e.giveCount2 = 1;
        e.doneFlag = "board03_after_done";
        e.returnSceneAfter = "Shelter_L0";
        e.targetScene = "";
        e.boardEventId = "board_03";
        EditorUtility.SetDirty(end);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
        Debug.Log("[VineGate] 关卡03：藤蔓门 + 半话之角 已布置");
    }
}

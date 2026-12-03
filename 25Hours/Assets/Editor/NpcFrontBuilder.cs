
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// 让白毛 NPC 一开始就站在第 0 层，和她说话才进教学关。
public static class NpcFrontBuilder
{
    const string ScenePath = "Assets/Scenes/Shelter_L0.unity";

    [MenuItem("工具/25小时/让 NPC 一开始就在第 0 层（对话进教学）", false, 71)]
    public static void Run()
    {
        var scene = EditorSceneManager.OpenScene(ScenePath);
        var npc = GameObject.Find("npc");
        if (npc == null) { Debug.LogError("[NPC] 找不到 npc"); return; }

        // 1) 去掉「事件二通关才出现」的组件
        var after = npc.GetComponent<NpcAfterEvent>();
        if (after != null) Object.DestroyImmediate(after);

        // 2) 打开所有渲染/碰撞/交互
        foreach (var sr in npc.GetComponentsInChildren<SpriteRenderer>(true)) sr.enabled = true;
        foreach (var col in npc.GetComponentsInChildren<Collider2D>(true)) col.enabled = true;
        var cn = npc.GetComponent<ChoiceNpc>();
        if (cn != null) cn.enabled = true;

        // 3) 不用等任何事件
        if (cn != null)
        {
            cn.requireEventId = "";
            cn.setFlagOnTalk = "npc_talked_2f";
            cn.tutorialScene = "Board_Tutorial_01";
            cn.rewardItemIds = new[] { "item_doll_1", "item_doll_2", "item_doll_3" };
            cn.rewardToast = "拿到了三个人偶";
            cn.afterTalkHint = "";
            if (cn.talkLines == null || cn.talkLines.Length == 0)
                cn.talkLines = new[] { "【……】", "【还不能告诉你，你继续回忆吧】" };
            EditorUtility.SetDirty(cn);
        }

        // 4) 摆在地面中间偏右
        npc.transform.position = new Vector3(4.6f, 0.95f, 0f);
        npc.layer = LayerMask.NameToLayer("Interactable");

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("[NPC] 已在第 0 层常驻：" + npc.transform.position + "，对话 -> Board_Tutorial_01");
    }
}

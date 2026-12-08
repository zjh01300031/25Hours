using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;

public static class Area2Set
{
    [MenuItem("工具/25小时/区域二：NPC 给三个人偶 + 三个棋盘祭台")]
    public static void Build()
    {
        var sc = EditorSceneManager.OpenScene("Assets/Scenes/Shelter_2F.unity");

        var npc = Object.FindObjectOfType<GiftNpc>();
        if (npc != null)
        {
            npc.giftItemIds = new[] { "item_relic_1", "item_relic_2", "item_relic_3" };
            npc.giftItemNames = new[] { "紧张的人偶", "夸张的人偶", "不屑的人偶" };
            Debug.Log("[区域二] NPC 改为给三个人偶");
        }
        else Debug.LogWarning("[区域二] 场景里没有 GiftNpc");

        string[] boards = { "Board_08", "Board_09", "Board_10" };
        string[] ids = { "board_08", "board_09", "board_10" };
        string[] items = { "item_relic_1", "item_relic_2", "item_relic_3" };
        string[] names = { "棋盘 8 的入口", "棋盘 9 的入口", "棋盘 10 的入口" };
        float[] xs = { -4.5f, 0.6f, 5.4f };

        for (int i = 0; i < 3; i++)
        {
            string nm = "祭台_区域二_" + boards[i];
            foreach (var a in Object.FindObjectsOfType<EventAltar>())
                if (a.name == nm) Object.DestroyImmediate(a.gameObject);

            var go = new GameObject(nm);
            go.transform.position = new Vector3(xs[i], 1.15f, 0f);
            int layer = LayerMask.NameToLayer("Interactable");
            if (layer >= 0) go.layer = layer;
            var col = go.AddComponent<CircleCollider2D>();
            col.isTrigger = true;
            col.radius = 1.1f;

            var alt = go.AddComponent<EventAltar>();
            alt.displayName = names[i];
            alt.verb = "查看";
            alt.showBody = true;
            alt.targetScene = boards[i];
            alt.boardEventId = ids[i];
            alt.doneFlag = "event2_altar_" + ids[i];
            alt.requiredItemId = items[i];
            alt.showApproachLine = false;
            Debug.Log("[区域二] 祭台 " + nm + " -> " + boards[i]);
        }

        EditorSceneManager.MarkSceneDirty(sc);
        EditorSceneManager.SaveScene(sc);
        AssetDatabase.SaveAssets();
        Debug.Log("[区域二] 祭台完成");
    }
}

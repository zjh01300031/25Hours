using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// 第二区域（避难所二层）里的三块棋盘：Board_08 / Board_09 / Board_10
// 进入方式：一层右下角通道 → 二层；二层地板上有三块棋盘入口，投对应人偶即可进入。
public static class Area02Builder
{
    const string SceneDir = "Assets/Scenes";
    const string Area02Scene = "Shelter_2F";

    [MenuItem("工具/25小时/生成第二区域（二层三个棋盘 Board_08~10）", false, 18)]
    public static void BuildAll()
    {
        // 1) 三块棋盘场景
        ExploreBuilder.BuildBoard("Board_08", 11, 12, "board_08", "board_08", Area02Scene);
        ExploreBuilder.BuildBoard("Board_09", 8, 9, "board_09", "board_09", Area02Scene);
        ExploreBuilder.BuildBoard("Board_10", 12, 16, "board_10", "board_10", Area02Scene);

        // 2) 把三个入口放进二层
        var scene = EditorSceneManager.OpenScene(SceneDir + "/" + Area02Scene + ".unity", OpenSceneMode.Single);

        var old = Object.FindObjectsOfType<BoardGate>(true);
        for (int i = 0; i < old.Length; i++)
        {
            Object.DestroyImmediate(old[i].gameObject);
        }

        var specs = new[]
        {
            new { title = "棋盘 8",  scene = "Board_08", doll = 8,  x = -3f },
            new { title = "棋盘 9",  scene = "Board_09", doll = 9,  x = 1f },
            new { title = "棋盘 10", scene = "Board_10", doll = 10, x = 5f },
        };

        for (int i = 0; i < specs.Length; i++)
        {
            var sp = specs[i];
            var go = new GameObject("棋盘入口_" + sp.doll);
            go.transform.position = new Vector3(sp.x, 1.2f, 0f);

            var gate = go.AddComponent<BoardGate>();
            gate.gateTitle = sp.title;
            gate.introText = "石台上有一个凹槽，形状像一个人偶。";
            gate.requiredItemId = "item_doll_" + sp.doll;
            gate.requiredItemName = "人偶 " + sp.doll;
            gate.boardScene = sp.scene;
            gate.triggerRadius = 1.8f;

            // 棋盘 10 要先完成棋盘 8 和棋盘 9
            if (sp.doll == 10)
            {
                gate.requiresEvents = new[] { "board_08", "board_09" };
                gate.lockedHint = "棋盘 10 还锁着 —— 先完成棋盘 8 和棋盘 9。";
            }

            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
            sr.drawMode = SpriteDrawMode.Sliced;
            sr.size = gate.gateSize;
            sr.color = gate.gateColor;
            sr.sortingOrder = 3;

            var col = go.AddComponent<CircleCollider2D>();
            col.isTrigger = true;
            col.radius = 0.9f;
            col.offset = new Vector2(0f, 0.6f);
            go.layer = LayerMask.NameToLayer("Interactable");
        }

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);

        // 3) Build Settings 补上三块棋盘
        var list = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
        var order = new[]
        {
            "MainMenu", "Shelter_L0", "Shelter_2F", "Event_01", "Event_02",
            "Board_01", "Board_02", "Board_03", "Board_04", "Board_05",
            "Board_06", "Board_07", "Board_08", "Board_09", "Board_10"
        };
        list.Clear();
        for (int i = 0; i < order.Length; i++)
        {
            string path = SceneDir + "/" + order[i] + ".unity";
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(path) != null)
            {
                list.Add(new EditorBuildSettingsScene(path, true));
            }
        }
        EditorBuildSettings.scenes = list.ToArray();

        Debug.Log("[第二区域] Board_08~10 已生成，并在 " + Area02Scene + " 里放了三个棋盘入口");
    }
}

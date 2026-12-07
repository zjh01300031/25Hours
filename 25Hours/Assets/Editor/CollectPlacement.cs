using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class CollectPlacement
{
    [MenuItem("工具/25小时/重建四个收集物（事件1×2 第0层×2）")]
    public static void Rebuild()
    {
        Place("Assets/Scenes/Event_01.unity", new[]
        {
            new V { name = "拾取物_事件1_1", pos = new Vector3(-4.6f, -2.46f, 0f), id = "item_collect_c", itemName = "蜷缩的人偶" },
            new V { name = "拾取物_事件1_2", pos = new Vector3(5.5f, -2.39f, 0f),  id = "item_collect_d", itemName = "蜷曲的人偶" },
        });
        Place("Assets/Scenes/Shelter_L0.unity", new[]
        {
            new V { name = "拾取物_第0层_1", pos = new Vector3(-3.0f, 0.95f, 0f), id = "item_doll_4", itemName = "旧布人偶" },
            new V { name = "拾取物_第0层_2", pos = new Vector3(4.2f, 0.95f, 0f),  id = "item_doll_5", itemName = "褪色的人偶" },
        });
        Debug.Log("[收集物] 重建完成");
    }

    class V { public string name; public Vector3 pos; public string id; public string itemName; }

    static void Place(string path, V[] list)
    {
        var scene = EditorSceneManager.OpenScene(path);

        // 旧的收集点（同名的先删，删之前打印清单）
        foreach (var oldName in new[] { "收集点_1", "收集点_2" })
        {
            var old = GameObject.Find(oldName);
            if (old != null) { Debug.Log("[收集物] 删除旧物体：" + oldName); Object.DestroyImmediate(old); }
        }

        foreach (var v in list)
        {
            if (GameObject.Find(v.name) != null) { Debug.Log("[收集物] 已存在：" + v.name); continue; }
            var go = new GameObject(v.name);
            go.transform.position = v.pos;
            var p = go.AddComponent<SimplePickup>();
            p.itemId = v.id;
            p.itemName = v.itemName;
            Debug.Log("[收集物] 新建 " + v.name + " @ " + v.pos + " -> " + v.id);
        }

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
    }
}

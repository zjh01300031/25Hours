using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using System.Collections.Generic;

public static class SpawnSetup
{
    struct S { public string scene, obj; public Vector3 pos; }

    public static void Run()
    {
        var list = new List<S>
        {
            new S { scene = "Assets/Scenes/Shelter_L0.unity", obj = "出生点", pos = new Vector3(2.6f, 1.0f, 0f) },
            new S { scene = "Assets/Scenes/Shelter_2F.unity",  obj = "出生点", pos = new Vector3(-7.0f, 1.0f, 0f) },
            new S { scene = "Assets/Scenes/Event_01.unity",    obj = "出生点", pos = new Vector3(-9.5f, -1.9f, 0f) },
            new S { scene = "Assets/Scenes/Event_02.unity",    obj = "出生点", pos = new Vector3(-10.4f, -2.2f, 0f) },
        };

        foreach (var it in list)
        {
            var sc = EditorSceneManager.OpenScene(it.scene, OpenSceneMode.Single);
            var old = GameObject.Find(it.obj);
            if (old != null) Object.DestroyImmediate(old);

            var go = new GameObject(it.obj);
            go.transform.position = it.pos;
            go.AddComponent<SpawnPoint>();

            EditorSceneManager.MarkSceneDirty(sc);
            EditorSceneManager.SaveScene(sc, it.scene);
            Debug.Log("[出生点] " + it.scene + " @ " + it.pos);
        }
    }

    [MenuItem("工具/25小时/在当前场景放一个出生点（拖到你要的位置）")]
    public static void AddHere()
    {
        var cam = Camera.main;
        Vector3 p = cam != null ? cam.transform.position + Vector3.down : Vector3.zero;
        var go = new GameObject("出生点");
        go.transform.position = p;
        go.AddComponent<SpawnPoint>();
        Undo.RegisterCreatedObjectUndo(go, "add spawn");
        Selection.activeGameObject = go;
    }

    [UnityEditor.MenuItem("工具/25小时/在当前场景放一个「区域图切换器」")]
    public static void AddAreaSwap()
    {
        var go = new GameObject("区域图切换器");
        UnityEditor.Undo.RegisterCreatedObjectUndo(go, "Add AreaSpriteSwap");
        go.AddComponent<AreaSpriteSwap>();
        UnityEditor.Selection.activeGameObject = go;
        Debug.Log("[区域图] 已放进场景，把要换图的 SpriteRenderer 拖进 Entries，填 Before / After");
    }
}

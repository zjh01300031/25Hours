using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;

public static class Tutorial2FlagBake
{
    [MenuItem("工具/25小时/教学二：加完成标记（tut02_done）")]
    public static void Bake()
    {
        var sc = EditorSceneManager.OpenScene("Assets/Scenes/Board_Tutorial_02.unity");
        var go = GameObject.Find("教学完成标记");
        if (go == null)
        {
            go = new GameObject("教学完成标记");
            go.AddComponent<BoardClearFlag>();
        }
        var c = go.GetComponent<BoardClearFlag>();
        c.flag = "tut02_done";
        c.returnScene = "Shelter_L0";
        EditorSceneManager.MarkSceneDirty(sc);
        EditorSceneManager.SaveScene(sc);
        AssetDatabase.SaveAssets();
        Debug.Log("[教学二] 已放完成标记");
    }
}

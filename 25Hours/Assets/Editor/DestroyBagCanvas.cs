using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class DestroyBagCanvas
{
    [MenuItem("\u5DE5\u5177/25\u5C0F\u65F6/\u5220\u6389\u573A\u666F\u91CC\u6B8B\u7559\u7684\u80CC\u5305\u753B\u5E03")]
    public static void Run()
    {
        int total = 0;
        var scene = EditorSceneManager.GetActiveScene();
        if (scene.path == null || !scene.path.EndsWith("Shelter_L0.unity"))
        {
            EditorSceneManager.OpenScene("Assets/Scenes/Shelter_L0.unity");
            scene = EditorSceneManager.GetActiveScene();
        }
        foreach (var go in Object.FindObjectsOfType<GameObject>())
        {
            if (go == null) continue;
            if (go.name.StartsWith("\u80CC\u5305"))
            {
                Debug.Log("[\u6E05\u7406] \u5220\u6389 " + go.name + " @ " + go.transform.position);
                Object.DestroyImmediate(go);
                total++;
            }
        }
        if (total > 0)
        {
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }
        Debug.Log("[\u6E05\u7406] \u80CC\u5305\u6B8B\u7559\u5BF9\u8C61\u5171 " + total + " \u4E2A");
    }
}

using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;

public static class Area2PlayerBake
{
    [MenuItem("工具/25小时/区域二：把玩家换成走路帧动画")]
    public static void Bake()
    {
        var sc = EditorSceneManager.OpenScene("Assets/Scenes/Shelter_2F.unity");

        var player = Object.FindObjectOfType<ShelterPlayer>();
        if (player == null) { Debug.LogError("[区域二] 场景里没有 ShelterPlayer"); return; }

        var frames = Resources.LoadAll<Sprite>("PlayerWalk");
        if (frames == null || frames.Length == 0) { Debug.LogError("[区域二] 读不到 Resources/PlayerWalk"); return; }

        // 角色外观子物体
        Transform vis = player.transform.Find("图");
        if (vis == null)
        {
            var go = new GameObject("图");
            go.transform.SetParent(player.transform, false);
            vis = go.transform;
        }
        vis.localPosition = new Vector3(0f, -0.725f, 0f);
        var sr = vis.GetComponent<SpriteRenderer>();
        if (sr == null) sr = vis.gameObject.AddComponent<SpriteRenderer>();
        sr.sprite = frames[0];
        sr.sortingOrder = 10;

        // 根物体上的旧方框贴图去掉
        var rootSr = player.GetComponent<SpriteRenderer>();
        if (rootSr != null) rootSr.enabled = false;

        var anim = player.GetComponent<PlayerAnim>();
        if (anim == null) anim = player.gameObject.AddComponent<PlayerAnim>();
        anim.target = sr;
        anim.frames = frames;
        anim.fps = 9f;
        anim.keepAuthoredScale = true;

        EditorSceneManager.MarkSceneDirty(sc);
        EditorSceneManager.SaveScene(sc);
        AssetDatabase.SaveAssets();
        Debug.Log("[区域二] 玩家已换成走路帧（帧数 " + frames.Length + "）");
    }
}

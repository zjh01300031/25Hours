using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;

public static class Area2PlayerBake2
{
    [MenuItem("工具/25小时/区域二：把玩家换成走路帧动画（第二版）")]
    public static void Bake()
    {
        var sc = EditorSceneManager.OpenScene("Assets/Scenes/Shelter_2F.unity");
        var player = Object.FindObjectOfType<ShelterPlayer>();
        if (player == null) { Debug.LogError("[区域二] 没找到 ShelterPlayer"); return; }

        var frames = Resources.LoadAll<Sprite>("PlayerWalk");
        if (frames == null || frames.Length == 0) { Debug.LogError("[区域二] 读不到 PlayerWalk"); return; }

        // 1) 关掉玩家身上所有自带 SpriteRenderer（包括旧方块）
        foreach (var sr in player.GetComponentsInChildren<SpriteRenderer>(true))
            if (sr.gameObject != player.transform.Find("图")?.gameObject)
                sr.enabled = false;

        // 2) 确保子物体「图」存在并挂最新帧
        var vis = player.transform.Find("图");
        if (vis == null)
        {
            var go = new GameObject("图");
            go.transform.SetParent(player.transform, false);
            vis = go.transform;
        }
        vis.gameObject.SetActive(true);
        vis.localPosition = new Vector3(0f, -0.725f, 0f);
        vis.localRotation = Quaternion.identity;
        vis.localScale = Vector3.one;

        var sr2 = vis.GetComponent<SpriteRenderer>();
        if (sr2 == null) sr2 = vis.gameObject.AddComponent<SpriteRenderer>();
        sr2.enabled = true;
        sr2.sprite = frames[0];
        sr2.sortingOrder = 10;
        sr2.color = Color.white;

        var anim = player.GetComponent<PlayerAnim>();
        if (anim == null) anim = player.gameObject.AddComponent<PlayerAnim>();
        anim.target = sr2;
        anim.frames = frames;
        anim.fps = 9f;
        anim.keepAuthoredScale = true;

        EditorSceneManager.MarkSceneDirty(sc);
        EditorSceneManager.SaveScene(sc);
        AssetDatabase.SaveAssets();
        Debug.Log("[区域二] 玩家外观：图 sprite=" + frames[0].name + "，帧 " + frames.Length);
    }
}

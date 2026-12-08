using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;

public static class EventEntryBake
{
    [MenuItem("工具/25小时/第0层加通往事件二的入口（需完成事件一）")]
    public static void Bake()
    {
        var sc = EditorSceneManager.OpenScene("Assets/Scenes/Shelter_L0.unity");
        foreach (var old in Object.FindObjectsOfType<EventEntryDoor>()) Object.DestroyImmediate(old.gameObject);

        var spr = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Resources/Art/door_2f.png");
        var go = new GameObject("入口_事件二");
        go.transform.position = new Vector3(6.8f, 1.15f, 0f);
        int layer = LayerMask.NameToLayer("Interactable");
        if (layer >= 0) go.layer = layer;

        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = spr;
        sr.sortingOrder = 30;
        if (spr != null)
        {
            float k = 2.2f / spr.bounds.size.y;
            sr.transform.localScale = new Vector3(k, k, 1f);
        }
        var col = go.AddComponent<CircleCollider2D>();
        col.isTrigger = true;
        col.radius = 1.3f;

        var d = go.AddComponent<EventEntryDoor>();
        d.displayName = "事件二的门";
        d.targetScene = "Event_02";
        d.requiredEventId = "event_01";
        d.unlockIfBoardCleared = "board_03";
        d.lockedSpeaker = "旁白";
        d.lockedLines = new string[]
        {
            "门缝里没有光。",
            "先把这里的事了结，它也许就会开了。"
        };
        d.openSpeaker = "旁白";
        d.openLines = new string[]
        {
            "门开了。",
            "里面是另一段路。"
        };

        EditorSceneManager.MarkSceneDirty(sc);
        EditorSceneManager.SaveScene(sc);
        AssetDatabase.SaveAssets();
        Debug.Log("[入口] 烘焙 入口_事件二 于 (6.8, 1.15)");
    }
}

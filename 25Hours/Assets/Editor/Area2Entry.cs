using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;

public static class Area2Entry
{
    [MenuItem("工具/25小时/第0层加通往区域二的入口（需完成事件二）")]
    public static void Build()
    {
        var sc = EditorSceneManager.OpenScene("Assets/Scenes/Shelter_L0.unity");
        foreach (var old in Object.FindObjectsOfType<RoomDoor>())
            if (old.name.StartsWith("入口_区域二")) Object.DestroyImmediate(old.gameObject);

        var spr = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/Shelter/W008.png");

        var go = new GameObject("入口_区域二");
        go.transform.position = new Vector3(8.6f, 1.0f, 0f);
        go.layer = LayerMask.NameToLayer("Interactable");
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = spr;
        sr.sortingOrder = 9;
        if (spr != null)
        {
            float k = 2.4f / spr.bounds.size.y;
            sr.transform.localScale = new Vector3(k, k, 1f);
        }
        var col = go.AddComponent<CircleCollider2D>();
        col.isTrigger = true;
        col.radius = 0.9f;

        var d = go.AddComponent<RoomDoor>();
        d.displayName = "区域二的门";
        d.verb = "进入";
        d.targetScene = "Shelter_2F";
        d.spawnObjectName = "到达点_二层";
        d.requiresEventId = "event_02";
        d.lockedLine = "门里没有声音。等这里的事了结，它也许会开。";

        Debug.Log("[区域二] 第0层入口放好：(8.6, 1.0)");
        EditorSceneManager.SaveScene(sc);
        AssetDatabase.SaveAssets();
    }
}


using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class OrderDump
{
    [MenuItem("工具/25小时/打印层级与位置", false, 80)]
    public static void Run()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/Shelter_L0.unity");
        var all = Object.FindObjectsOfType<SpriteRenderer>(true);
        System.Array.Sort(all, (a, b) => b.sortingOrder.CompareTo(a.sortingOrder));
        foreach (var s in all)
        {
            var p = s.transform.position;
            Debug.Log("[层] " + s.sortingOrder.ToString().PadLeft(4) + "  enabled=" + (s.enabled ? 1 : 0) +
                      "  x=" + p.x.ToString("0.00") + " y=" + p.y.ToString("0.00") +
                      "  scale=" + s.transform.localScale.x.ToString("0.00") +
                      "  sprite=" + (s.sprite != null ? s.sprite.name : "NULL") +
                      "  go=" + s.gameObject.name + "  parent=" + (s.transform.parent != null ? s.transform.parent.name : "-"));
        }
    }
}

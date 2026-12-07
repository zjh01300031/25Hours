using UnityEditor;
using UnityEngine;

public static class PickupReset
{
    [MenuItem("工具/25小时/清空拾取记录（收集物会重新出现）")]
    public static void Clear()
    {
        int n = 0;
        foreach (var k in new[] { "item_collect_c", "item_collect_d", "item_doll_4", "item_doll_5" })
        {
            PlayerPrefs.DeleteKey("pickup." + k);
            n++;
        }
        PlayerPrefs.Save();
        Debug.Log("[拾取] 已清空 " + n + " 条拾取记录");
    }
}

using System.Collections.Generic;
using System.IO;
using UnityEngine;

/// <summary>
/// 物品文字介绍：放在 Assets/Resources/Items/descriptions.txt
/// 每行一条： id|介绍文字      （# 开头是注释）
/// </summary>
public static class ItemTexts
{
    static Dictionary<string, string> map;

    static void Load()
    {
        if (map != null) return;
        map = new Dictionary<string, string>();

        var asset = Resources.Load<TextAsset>("Items/descriptions");
        if (asset == null) { Debug.Log("[物品] 没有 descriptions.txt，介绍都会是空的"); return; }

        foreach (var raw in asset.text.Split('\n'))
        {
            var line = raw.Trim().TrimEnd('\r');
            if (line.Length == 0 || line.StartsWith("#")) continue;
            int bar = line.IndexOf('|');
            if (bar <= 0) continue;
            string id = line.Substring(0, bar).Trim();
            string text = line.Substring(bar + 1).Trim().Replace("\\n", "\n");
            map[id] = text;
        }
        Debug.Log("[物品] 读到 " + map.Count + " 条介绍");
    }

    public static string Get(string itemId)
    {
        if (string.IsNullOrEmpty(itemId)) return "";
        Load();
        string t;
        if (map.TryGetValue(itemId, out t)) return t;
        return "";
    }

    public static void ClearCache() { map = null; }
}
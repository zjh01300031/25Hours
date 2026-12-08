using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 背包图标：把图片放到 Assets/Resources/Items/ 下，文件名 = 物品 id 就能显示。
///
/// 查找顺序（找到就用）：
///   1. Items/item_doll_1        ← 推荐，直接用 id
///   2. Items/doll_1             ← 去掉开头的 item_
///   3. Items/人偶 1 / 人偶1     ← 用背包里显示的名字
/// 都找不到就只显示文字，不会报错。
/// </summary>
public static class ItemIcons
{
    static readonly Dictionary<string, Sprite> cache = new Dictionary<string, Sprite>();
    static readonly HashSet<string> warned = new HashSet<string>();

    public static Sprite Load(string itemId)
    {
        if (string.IsNullOrEmpty(itemId)) return null;

        Sprite hit;
        if (cache.TryGetValue(itemId, out hit)) return hit;

        Sprite s = null;

        s = Resources.Load<Sprite>("Items/" + itemId);

        if (s == null && itemId.StartsWith("item_"))
        {
            string shortId = itemId.Substring(5);
            s = Resources.Load<Sprite>("Items/" + shortId);
            if (s == null) s = Resources.Load<Sprite>("Items/doll_" + shortId);
        }

        if (s == null)
        {
            var gp = GameProgress.Instance;
            if (gp != null)
            {
                string name = gp.ItemName(itemId);
                if (!string.IsNullOrEmpty(name))
                {
                    s = Resources.Load<Sprite>("Items/" + name);
                    if (s == null) s = Resources.Load<Sprite>("Items/" + name.Replace(" ", ""));
                }
            }
        }

        if (s == null)
        {
            // 兜底：统一用「未知人偶」占位图，免得背包里空一块
            s = Resources.Load<Sprite>("Items/doll_generic");
            if (!warned.Contains(itemId))
            {
                warned.Add(itemId);
                Debug.Log("[背包] " + itemId + " 没有专属图标，先用占位图（把图放到 Assets/Resources/Items/" + itemId + ".png 就有了）");
            }
        }

        if (s == null)
        {
            // 连占位图都没有：现场生成一张灰底白框，至少能看见"这里有个格子"
            var tex = new Texture2D(32, 32, TextureFormat.RGBA32, false);
            var c = new Color(0.42f, 0.45f, 0.52f, 1f);
            for (int y = 0; y < 32; y++)
                for (int x = 0; x < 32; x++)
                {
                    bool edge = x < 3 || y < 3 || x > 28 || y > 28;
                    tex.SetPixel(x, y, edge ? new Color(0.75f, 0.78f, 0.85f) : c);
                }
            tex.Apply();
            s = Sprite.Create(tex, new Rect(0, 0, 32, 32), new Vector2(0.5f, 0.5f), 32f, 0, SpriteMeshType.FullRect);
            Debug.LogWarning("[背包] " + itemId + " 没有图标，也没有占位图，临时生成方块");
        }

        cache[itemId] = s;
        return s;
    }

    /// <summary>放完图以后调一下，免得缓存还是「没图」。</summary>
    public static void ClearCache() { cache.Clear(); }
}

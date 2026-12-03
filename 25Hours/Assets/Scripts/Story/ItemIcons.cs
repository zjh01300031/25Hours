using UnityEngine;

/// <summary>
/// 背包图标：把图片放到 Assets/Resources/Items/物品id.png 就能显示，缺图时只显示名字。
/// </summary>
public static class ItemIcons
{
    public static Sprite Load(string itemId)
    {
        if (string.IsNullOrEmpty(itemId)) return null;
        return Resources.Load<Sprite>("Items/" + itemId);
    }
}

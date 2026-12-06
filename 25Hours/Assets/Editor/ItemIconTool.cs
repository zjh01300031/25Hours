using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>
/// 工具/25小时/把选中的图片设为物品图标：
/// 选一张或多张贴图 → 点菜单 → 自动导入为 Sprite、复制到 Assets/Resources/Items/、文件名用作物品 id。
/// </summary>
public static class ItemIconTool
{
    const string TargetDir = "Assets/Resources/Items";

    [MenuItem("工具/25小时/把选中的图片设为物品图标（文件名=物品id）")]
    public static void ImportSelected()
    {
        var objs = Selection.objects;
        if (objs == null || objs.Length == 0)
        {
            EditorUtility.DisplayDialog("没有选中任何东西", "先在 Project 里选中一张或多张图片。", "好");
            return;
        }

        Directory.CreateDirectory(TargetDir);

        int done = 0;
        foreach (var o in objs)
        {
            string path = AssetDatabase.GetAssetPath(o);
            if (string.IsNullOrEmpty(path)) continue;
            string ext = Path.GetExtension(path).ToLowerInvariant();
            if (ext != ".png" && ext != ".jpg" && ext != ".jpeg") continue;

            string fileName = Path.GetFileNameWithoutExtension(path) + ".png";
            string dest = TargetDir + "/" + fileName;

            if (Path.GetFullPath(path) != Path.GetFullPath(dest))
                AssetDatabase.CopyAsset(path, dest);

            var importer = AssetImporter.GetAtPath(dest) as TextureImporter;
            if (importer != null)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.spritePixelsPerUnit = 100f;
                importer.mipmapEnabled = false;
                importer.alphaIsTransparency = true;
                importer.SaveAndReimport();
            }
            done++;
        }

        AssetDatabase.Refresh();
        ItemIcons.ClearCache();
        EditorUtility.DisplayDialog("完成", "已处理 " + done + " 张图，放到 " + TargetDir + "。\n文件名就是物品 id（例如 item_doll_1.png）。", "好");
    }

    [MenuItem("工具/25小时/清掉物品图标缓存（换图后点这个）")]
    public static void ClearIconCache()
    {
        ItemIcons.ClearCache();
        Debug.Log("[图标] 缓存已清");
    }
}

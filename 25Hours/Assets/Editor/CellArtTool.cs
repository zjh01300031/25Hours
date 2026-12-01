using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// 把某一块棋盘的某一格换成一张图（白盒阶段验证「格子可以换成美术素材」）。
/// 菜单：工具/25小时/给棋盘 1 的左上角换上 cell_board01
/// </summary>
public static class CellArtTool
{
    const string BoardScene = "Assets/Scenes/Board_01.unity";
    const string ArtPath = "Assets/Art/Board/cell_board01.jpg";

    [MenuItem("工具/25小时/给棋盘 1 的左上角换上 cell_board01", false, 21)]
    public static void ApplyToBoard01()
    {
        ConfigureImporter();

        var scene = EditorSceneManager.OpenScene(BoardScene);
        var board = Object.FindObjectOfType<PuzzleController>();
        if (board == null)
        {
            Debug.LogError("[格子图] Board_01 里没找到 PuzzleController");
            return;
        }

        var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(ArtPath);
        if (sprite == null)
        {
            Debug.LogError("[格子图] 没读到 Sprite：" + ArtPath);
            return;
        }

        board.cellArts = new[]
        {
            new PuzzleController.CellArt { x = 0, y = board.height - 1, sprite = sprite }
        };

        EditorUtility.SetDirty(board);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();

        Debug.Log("[格子图] 棋盘 1 的 (0," + (board.height - 1) + ") 已换成 " + ArtPath);
    }


    [MenuItem("工具/25小时/把棋盘 1 的小人换成 cell_board01", false, 22)]
    public static void AvatarToBoard01()
    {
        ConfigureImporter();
        var scene = EditorSceneManager.OpenScene(BoardScene);
        var board = Object.FindObjectOfType<PuzzleController>();
        if (board == null) { Debug.LogError("[格子图] 没有 PuzzleController"); return; }

        var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(ArtPath);
        if (sprite == null) { Debug.LogError("[格子图] 没读到 Sprite：" + ArtPath); return; }

        board.avatarSprite = sprite;
        board.cellArts = new PuzzleController.CellArt[0];   // 立绘改用「会走的小人」
        EditorUtility.SetDirty(board);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
        Debug.Log("[格子图] 棋盘 1 的小人已换成 " + ArtPath);
    }

    static void ConfigureImporter()
    {
        var importer = AssetImporter.GetAtPath(ArtPath) as TextureImporter;
        if (importer == null)
        {
            AssetDatabase.ImportAsset(ArtPath, ImportAssetOptions.ForceUpdate);
            importer = AssetImporter.GetAtPath(ArtPath) as TextureImporter;
        }
        if (importer == null)
        {
            Debug.LogError("[格子图] 导入失败：" + ArtPath);
            return;
        }

        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.spritePixelsPerUnit = 100f;
        importer.mipmapEnabled = false;
        importer.alphaIsTransparency = true;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.filterMode = FilterMode.Bilinear;

        var settings = new TextureImporterSettings();
        importer.ReadTextureSettings(settings);
        settings.spriteMeshType = SpriteMeshType.FullRect;
        settings.spriteAlignment = (int)SpriteAlignment.Center;
        importer.SetTextureSettings(settings);
        importer.SaveAndReimport();

        Debug.Log("[格子图] 导入设置已改（Sprite / Single / PPU 100 / 不压缩）");
    }
}

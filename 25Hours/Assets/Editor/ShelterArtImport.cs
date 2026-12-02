
using System.IO;
using UnityEditor;
using UnityEngine;

public static class ShelterArtImport
{
    const string Dir = "Assets/Art/Shelter";

    [MenuItem("工具/25小时/导入避难所美术（W001~W009）", false, 30)]
    public static void Run()
    {
        var files = Directory.GetFiles(Dir);
        int n = 0;
        foreach (var f in files)
        {
            var path = f.Replace('\\', '/');
            if (path.EndsWith(".meta")) continue;
            if (!path.EndsWith(".png") && !path.EndsWith(".jpg")) continue;

            var imp = AssetImporter.GetAtPath(path) as TextureImporter;
            if (imp == null) continue;

            imp.textureType = TextureImporterType.Sprite;
            imp.spritePixelsPerUnit = 100f;
            imp.mipmapEnabled = false;
            imp.alphaIsTransparency = true;
            imp.filterMode = FilterMode.Bilinear;
            imp.textureCompression = TextureImporterCompression.Uncompressed;

            var settings = new TextureImporterSettings();
            imp.ReadTextureSettings(settings);
            settings.spriteMeshType = SpriteMeshType.FullRect;
            settings.spriteAlignment = (int)SpriteAlignment.Center;

            bool isAtlas = path.EndsWith("W001.png");
            if (isAtlas)
            {
                settings.spriteMode = (int)SpriteImportMode.Multiple;
                imp.SetTextureSettings(settings);

                var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
                int cols = 4, rows = 2;
                float cw = tex.width / (float)cols;
                float ch = tex.height / (float)rows;
                var metas = new SpriteMetaData[cols * rows];
                int i = 0;
                for (int r = 0; r < rows; r++)
                {
                    for (int c = 0; c < cols; c++)
                    {
                        float x = c * cw;
                        float y = tex.height - (r + 1) * ch;
                        metas[i].name = "W001_" + i;
                        metas[i].rect = new Rect(x, y, cw, ch);
                        metas[i].alignment = (int)SpriteAlignment.Center;
                        metas[i].pivot = new Vector2(0.5f, 0.5f);
                        i++;
                    }
                }
                imp.spritesheet = metas;
                Debug.Log("[美术] 切成 " + metas.Length + " 块：" + path + "  格子 " + cw + "x" + ch);
            }
            else
            {
                settings.spriteMode = (int)SpriteImportMode.Single;
                imp.SetTextureSettings(settings);
            }

            imp.SaveAndReimport();
            n++;
        }
        AssetDatabase.Refresh();
        Debug.Log("[美术] 导入完成：" + n + " 张");
    }
}

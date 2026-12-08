using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>区域二：放两个互相配对的传送方块（走进去从另一块旁边出来）。</summary>
public static class Area2PortalSeeder
{
    const string ArtPath = "Assets/Art/UI/portal_pad.png";

    [MenuItem("工具/25小时/区域二：放两个互相传送的方块")]
    public static void Apply()
    {
        var sprite = EnsureSprite();
        var scene = EditorSceneManager.OpenScene("Assets/Scenes/Shelter_2F.unity", OpenSceneMode.Single);

        var a = MakePad("传送点_A", new Vector3(-4.2f, 1.15f, 0f), sprite, new Vector3(1.2f, 0f, 0f));
        var b = MakePad("传送点_B", new Vector3(5.2f, 1.15f, 0f), sprite, new Vector3(-1.2f, 0f, 0f));

        var pa = a.GetComponent<PortalPad>();
        var pb = b.GetComponent<PortalPad>();
        pa.pair = pb;
        pb.pair = pa;
        pa.cooldown = 0.8f;
        pb.cooldown = 0.8f;

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("[传送] 区域二两块方块已放好，A↔B 互相配对");
    }

    static GameObject MakePad(string name, Vector3 pos, Sprite sprite, Vector3 spawnOffset)
    {
        var old = GameObject.Find(name);
        if (old != null) Object.DestroyImmediate(old);

        var go = new GameObject(name);
        go.transform.position = pos;

        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.color = new Color(0.55f, 0.95f, 0.95f, 0.9f);
        sr.sortingOrder = 8;
        go.transform.localScale = new Vector3(0.95f, 1.75f, 1f);

        var col = go.AddComponent<BoxCollider2D>();
        col.isTrigger = true;
        col.size = Vector2.one;

        var pad = go.AddComponent<PortalPad>();
        pad.spawnOffset = spawnOffset;
        return go;
    }

    static Sprite EnsureSprite()
    {
        var s = AssetDatabase.LoadAssetAtPath<Sprite>(ArtPath);
        if (s != null) return s;

        Directory.CreateDirectory(Path.GetDirectoryName(ArtPath));
        int w = 32, h = 32;
        var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                float dx = Mathf.Abs(x - w * 0.5f) / (w * 0.5f);
                float dy = Mathf.Abs(y - h * 0.5f) / (h * 0.5f);
                float edge = Mathf.Max(dx, dy);
                float a = edge > 0.92f ? 0.95f : (edge > 0.78f ? 0.45f : 0.18f);
                tex.SetPixel(x, y, new Color(0.75f, 1f, 1f, a));
            }
        tex.Apply();
        File.WriteAllBytes(ArtPath, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
        AssetDatabase.ImportAsset(ArtPath, ImportAssetOptions.ForceUpdate);

        var ti = (TextureImporter)AssetImporter.GetAtPath(ArtPath);
        ti.textureType = TextureImporterType.Sprite;
        ti.spritePixelsPerUnit = 32f;
        ti.mipmapEnabled = false;
        ti.alphaIsTransparency = true;
        ti.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Sprite>(ArtPath);
    }
}

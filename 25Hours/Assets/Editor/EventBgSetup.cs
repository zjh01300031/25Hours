using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;

namespace TwentyFiveHours
{
    /// <summary>把 event01_bg.jpg 设成 Sprite 并铺进 Event_01（batchmode 也能跑）。</summary>
    public static class EventBgSetup
    {
        const string TexPath = "Assets/Art/Event/event01_bg.jpg";
        const string ScenePath = "Assets/Scenes/Event_01.unity";

        [MenuItem("工具/25小时/把 event01_bg 装进事件一当背景")]
        public static void Run()
        {
            var ti = AssetImporter.GetAtPath(TexPath) as TextureImporter;
            if (ti == null) { Debug.LogError("[背景图] 找不到 " + TexPath); return; }
            ti.textureType = TextureImporterType.Sprite;
            ti.spriteImportMode = SpriteImportMode.Single;
            ti.spritePixelsPerUnit = 100f;
            ti.mipmapEnabled = false;
            ti.filterMode = FilterMode.Bilinear;
            ti.wrapMode = TextureWrapMode.Clamp;
            ti.maxTextureSize = 8192;
            ti.SaveAndReimport();

            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(TexPath);
            if (sprite == null) { Debug.LogError("[背景图] 导入成 Sprite 失败"); return; }

            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            GameObject go = null;
            foreach (var t in scene.GetRootGameObjects())
                if (t.name == "背景图") go = t;
            if (go == null)
            {
                go = new GameObject("背景图");
                go.AddComponent<SpriteRenderer>();
            }

            var sr = go.GetComponent<SpriteRenderer>();
            if (sr == null) sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.drawMode = SpriteDrawMode.Simple;
            sr.color = Color.white;
            sr.sortingOrder = -15;
            go.layer = 0;

            float sizeX = sprite.bounds.size.x;
            float k = 24f / Mathf.Max(0.0001f, sizeX);
            go.transform.position = new Vector3(0f, 1f, 0f);
            go.transform.localScale = new Vector3(k, k, 1f);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);
            Debug.Log("[背景图] 已放入 Event_01：图 " + sprite.rect.width + "x" + sprite.rect.height
                      + "，缩放 " + k.ToString("0.###") + "，世界尺寸 "
                      + (sizeX * k).ToString("0.##") + " x " + (sprite.bounds.size.y * k).ToString("0.##"));
        }
    }
}
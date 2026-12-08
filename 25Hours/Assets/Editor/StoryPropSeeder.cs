using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>事件1 放 3 个、事件2 放 4 个「能对话/有选项/能切区域」的物件。</summary>
public static class StoryPropSeeder
{
    [MenuItem("工具/25小时/事件关：铺可对话物件")]
    public static void Apply()
    {
        Seed("Assets/Scenes/Event_01.unity", new (string, Vector3, string[], StoryProp.Option[])[]
        {
            ("物件_灯台", new Vector3(-6.2f, -2.35f, 0f),
             new[] { "灯台上的油已经烧干了。", "灯芯还是热的。" },
             new[]
             {
                 new StoryProp.Option { title = "把手按上去", lines = new[] { "指尖传来一点温度。" }, targetScene = "" },
                 new StoryProp.Option { title = "先回第 0 层", lines = new[] { "你退后两步。" }, targetScene = "Shelter_L0" },
             }),
            ("物件_旧木箱", new Vector3(-2.4f, -2.35f, 0f),
             new[] { "木箱上落着厚厚一层灰。" },
             new[]
             {
                 new StoryProp.Option { title = "打开看看", lines = new[] { "里面只有几块碎布。" } },
                 new StoryProp.Option { title = "去区域二", lines = new[] { "你决定换个地方。" }, targetScene = "Shelter_2F" },
             }),
            ("物件_墙上刻痕", new Vector3(7.6f, -2.35f, 0f),
             new[] { "墙上刻着数不清的横线。" },
             new[]
             {
                 new StoryProp.Option { title = "数一数", lines = new[] { "数到三十就乱了。" } },
                 new StoryProp.Option { title = "离开", lines = new string[0], targetScene = "Shelter_L0" },
             }),
        });

        Seed("Assets/Scenes/Event_02.unity", new (string, Vector3, string[], StoryProp.Option[])[]
        {
            ("物件_水槽", new Vector3(-5.0f, -2.35f, 0f), new[] { "水槽里的水是死的。" },
             new[]
             {
                 new StoryProp.Option { title = "掬一捧", lines = new[] { "水从指缝里漏光了。" } },
                 new StoryProp.Option { title = "回第 0 层", lines = new string[0], targetScene = "Shelter_L0" },
             }),
            ("物件_铁柜", new Vector3(-1.2f, -2.35f, 0f), new[] { "柜门歪着，合不上了。" },
             new[]
             {
                 new StoryProp.Option { title = "拉开", lines = new[] { "里面挂着一件太大的衣服。" } },
                 new StoryProp.Option { title = "去区域二", lines = new string[0], targetScene = "Shelter_2F" },
             }),
            ("物件_长椅", new Vector3(3.0f, -2.35f, 0f), new[] { "长椅上留着一道坐过的凹痕。" },
             new[]
             {
                 new StoryProp.Option { title = "坐下", lines = new[] { "木板响了一声。" } },
                 new StoryProp.Option { title = "算了", lines = new string[0] },
             }),
            ("物件_排水口", new Vector3(7.2f, -2.35f, 0f), new[] { "排水口里传出风声。" },
             new[]
             {
                 new StoryProp.Option { title = "往里看", lines = new[] { "什么都看不清。" } },
                 new StoryProp.Option { title = "回第 0 层", lines = new string[0], targetScene = "Shelter_L0" },
             }),
        });

        AssetDatabase.SaveAssets();
        Debug.Log("[物件] 事件1 与 事件2 的物件已铺好");
    }

    static void Seed(string scenePath, (string name, Vector3 pos, string[] lines, StoryProp.Option[] opts)[] defs)
    {
        var scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
        foreach (var d in defs)
        {
            var old = GameObject.Find(d.name);
            if (old != null) Object.DestroyImmediate(old);

            var go = new GameObject(d.name);
            go.transform.position = d.pos;
            var sp = go.AddComponent<StoryProp>();
            sp.displayName = d.name.Replace("物件_", "");
            sp.lines = d.lines;
            sp.options = d.opts;
            sp.speaker = "";
        }
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
    }
}


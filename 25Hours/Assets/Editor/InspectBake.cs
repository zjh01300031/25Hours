using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class InspectBake
{
    [MenuItem("\u5DE5\u5177/25\u5C0F\u65F6/\u4E8B\u4EF6\u4E00\uFF1A\u653E\u4E00\u6279\u53EF\u67E5\u770B\u9759\u7269")]
    public static void Run()
    {
        var sc = EditorSceneManager.GetActiveScene();
        if (sc.path == null || !sc.path.EndsWith("Event_01.unity"))
        {
            EditorSceneManager.OpenScene("Assets/Scenes/Event_01.unity");
            sc = EditorSceneManager.GetActiveScene();
        }

        Add("查看点_吊灯",   new Vector2(-1.6f, 0.4f),  "\u540A\u706F", new[]{
            "\u4E00\u76CF\u540A\u706F\u60AC\u5728\u8D70\u5ECA\u4E0A\u65B9\uFF0C\u706F\u7F69\u88AB\u70DF\u718F\u6210\u6DE1\u9EC4\u3002",
            "\u5B83\u8FD8\u5728\u4EAE\uFF0C\u4F46\u5DF2\u7ECF\u4E0D\u77E5\u9053\u4E3A\u4EC0\u4E48\u4EAE\u7740\u4E86\u3002" });
        Add("查看点_水池",   new Vector2(-9.3f, -0.2f), "\u6C34\u6C60", new[]{
            "\u4E00\u65B9\u6D45\u6C60\uFF0C\u6C34\u9762\u6CA1\u6709\u6CE2\u7EB9\uFF0C\u4E5F\u7167\u4E0D\u51FA\u4EBA\u5F71\u3002",
            "\u6C34\u5E95\u6C89\u7740\u4E00\u5C42\u7EC6\u7EC6\u7684\u7070\u3002" });
        Add("查看点_大门",   new Vector2(-1.6f, -1.7f), "\u5927\u95E8", new[]{
            "\u4E00\u6247\u6CA1\u6709\u628A\u624B\u7684\u95E8\uFF0C\u95E8\u7F1D\u91CC\u6F0F\u51FA\u51B7\u98CE\u3002",
            "\u63A8\u4E0D\u52A8\u3002\u597D\u50CF\u4ECE\u91CC\u9762\u9501\u7740\u3002" });
        Add("查看点_侧门",   new Vector2(7.1f, -2.0f),  "\u4FA7\u95E8", new[]{
            "\u4E00\u6247\u77EE\u77EE\u7684\u4FA7\u95E8\uFF0C\u95E8\u677F\u4E0A\u7559\u7740\u51E0\u9053\u6293\u75D5\u3002",
            "\u770B\u5F97\u51FA\u6709\u4EBA\u5728\u8FD9\u91CC\u5F88\u7740\u6025\u3002" });
        Add("查看点_石堆",   new Vector2(4.5f, -2.5f),  "\u788E\u77F3", new[]{
            "\u4E00\u5806\u788E\u77F3\uFF0C\u8FB9\u89D2\u6BD4\u5176\u4ED6\u5730\u65B9\u66F4\u65B0\u3002",
            "\u5927\u6982\u662F\u4ECE\u4E0A\u9762\u6389\u4E0B\u6765\u7684\u3002" });
        Add("查看点_岩壁",   new Vector2(9.6f, -1.0f),  "\u5CA9\u58C1", new[]{
            "\u5CA9\u58C1\u4E0A\u6709\u6C34\u75D5\uFF0C\u4E00\u9053\u4E00\u9053\u7684\uFF0C\u50CF\u5E74\u8F6E\u3002",
            "\u5B83\u5728\u6162\u6162\u957F\u3002" });

        EditorSceneManager.MarkSceneDirty(sc);
        EditorSceneManager.SaveScene(sc);
        Debug.Log("[\u9759\u7269] \u5DF2\u653E\u597D\u53EF\u67E5\u770B\u9759\u7269");
    }

    static void Add(string name, Vector2 pos, string title, string[] lines)
    {
        var go = new GameObject(name);
        go.transform.position = pos;
        var ip = go.AddComponent<InspectPoint>();
        ip.displayName = title;
        ip.verb = "\u67E5\u770B";
        ip.speaker = "\u65C1\u767D";
        ip.lines = lines;
    }
}

using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>生成两个结局演出场景：Ending_01（选项）→ Ending_02（渐黑结尾）。</summary>
public static class EndingBuilder
{
    [MenuItem("工具/25小时/生成结局场景 Ending_01 / Ending_02")]
    public static void Build()
    {
        MakeEnding01();
        MakeEnding02();
        AddToBuildSettings();
        AssetDatabase.SaveAssets();
        Debug.Log("[结局] 场景生成完成");
    }

    static void MakeScene(string name, System.Action<GameObject> setup)
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        var camGo = new GameObject("Main Camera");
        var cam = camGo.AddComponent<Camera>();
        cam.orthographic = true;
        cam.orthographicSize = 5f;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = Color.black;
        camGo.tag = "MainCamera";
        camGo.transform.position = new Vector3(0f, 0f, -10f);

        var bg = new GameObject("图片_背景");
        var sr = bg.AddComponent<SpriteRenderer>();
        sr.sortingOrder = -100;
        sr.enabled = true;
        bg.transform.position = Vector3.zero;

        var dir = new GameObject("演出导演");
        dir.AddComponent<EndingDirector>();
        var d = dir.GetComponent<EndingDirector>();
        d.background = sr;
        setup(dir);

        EditorSceneManager.SaveScene(scene, "Assets/Scenes/" + name + ".unity");
    }

    static void MakeEnding01()
    {
        MakeScene("Ending_01", go =>
        {
            var d = go.GetComponent<EndingDirector>();
            d.introLines = new[]
            {
                "白发少女|游戏结束了呢",
                "你|那我可以走吧？",
                "白发少女|不要太急着离开",
                "白发少女|看见那边的祭台了吧",
                "白发少女|把那些人偶分别放上去",
                "你|你想做什么？",
                "白发少女|帮你成为完美的人"
            };
            d.choiceTitle = "你要怎么做？";
            d.choices = new[]
            {
                new EndingDirector.Choice
                {
                    text = "交给她",
                    lines = new[]
                    {
                        "你|它们……这些都是我！",
                        "旁白|祭台上摆满了世间的恶",
                        "旁白|你似乎成为了一个完美的人",
                        "你|不……",
                        "旁白|你成为了和她一样的、代表世间美意的神明",
                        "旁白|也代替她"
                    },
                    nextScene = "Ending_02"
                },
                new EndingDirector.Choice
                {
                    text = "不给她",
                    lines = new[]
                    {
                        "旁白|她收回了手",
                        "旁白|没有再问你",
                        "旁白|你不知道自己做的决定是否正确",
                        "她|看来你真的没必要留在这里",
                        "她|毕竟完美，是一种虚无缥缈的东西",
                        "她|你走吧，我等的不是你"
                    },
                    nextScene = "Ending_02"
                }
            };
        });
    }

    static void MakeEnding02()
    {
        MakeScene("Ending_02", go =>
        {
            var d = go.GetComponent<EndingDirector>();
            d.introLines = new[]
            {
                "白发少女|最后，再看一眼吧",
                "白发少女|这里的一切，都快要消失了",
                "你|……",
                "白发少女|谢谢你陪我走到这里",
                "白发少女|再见了"
            };
            d.fadeFromLine = 2;
            d.endingLines = new[]
            {
                "恭喜你完成回忆",
                "用时：？分钟"
            };
            d.menuScene = "MainMenu";
        });
    }

    static void AddToBuildSettings()
    {
        var list = new System.Collections.Generic.List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
        foreach (var name in new[] { "Assets/Scenes/Ending_01.unity", "Assets/Scenes/Ending_02.unity" })
        {
            if (list.Find(s => s.path == name) == null) list.Add(new EditorBuildSettingsScene(name, true));
        }
        EditorBuildSettings.scenes = list.ToArray();
    }
}
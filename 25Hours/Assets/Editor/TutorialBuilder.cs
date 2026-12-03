
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

public static class TutorialBuilder
{
    const string SceneDir = "Assets/Scenes";
    const string FontPath = "Assets/Fonts/SimHei.ttf";
    const string PlayerArt = "Assets/Art/Characters/player.png";

    [MenuItem("工具/25小时/生成教学关卡 01 + 02，并接到 NPC", false, 70)]
    public static void BuildAll()
    {
        BuildTutorial01();
        BuildTutorial02();
        WireNpc();
        SetupBuildSettings();
        Debug.Log("[教学] Board_Tutorial_01 / 02 已生成，NPC 已接上教学一");
    }

    static Font Font() { return AssetDatabase.LoadAssetAtPath<Font>(FontPath); }

    static Sprite PlayerSprite()
    {
        var s = AssetDatabase.LoadAssetAtPath<Sprite>(PlayerArt);
        return s;
    }

    static PuzzleController MakeBoard(string scenePath, int w, int h,
        List<PuzzleSkill> skills, string returnScene, string eventId)
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        var camGo = new GameObject("Main Camera", typeof(Camera));
        camGo.tag = "MainCamera";
        var cam = camGo.GetComponent<Camera>();
        cam.orthographic = true;
        cam.orthographicSize = 5f;
        cam.backgroundColor = new Color(0.05f, 0.055f, 0.07f);
        cam.clearFlags = CameraClearFlags.SolidColor;
        camGo.transform.position = new Vector3(0f, 0f, -10f);

        new GameObject("EventSystem", typeof(UnityEngine.EventSystems.EventSystem),
            typeof(UnityEngine.EventSystems.StandaloneInputModule));

        var go = new GameObject("棋盘");
        var board = go.AddComponent<PuzzleController>();
        board.width = w;
        board.height = h;
        board.blockedCells = new string[0];
        board.toggleCells = false;
        board.clearThreshold = 1f;
        board.skills = skills.ToArray();
        board.font = Font();
        board.returnScene = returnScene;
        board.avatarSprite = PlayerSprite();
        board.SetEventId(eventId);

        EditorSceneManager.SaveScene(scene, scenePath);
        return board;
    }


    static BoardTutorial BuildTutorialUI(BoardTutorial tut, int stepCount)
    {
        var canvasGo = new GameObject("教学UI", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        var canvas = canvasGo.GetComponent<Canvas>();
        var cam = Object.FindObjectOfType<Camera>();

        // Overlay + 更高的 sortingOrder：一定要盖在棋盘背景之上
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 70;
        var scaler = canvasGo.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        if (Object.FindObjectOfType<UnityEngine.EventSystems.EventSystem>() == null)
            new GameObject("EventSystem", typeof(UnityEngine.EventSystems.EventSystem),
                typeof(UnityEngine.EventSystems.StandaloneInputModule));

        // 顶部说明底板（把键帽和文字托在棋盘之上，避免压住格子）
        MakeRect(canvasGo.transform, "教学底板", new Vector2(1700f, 320f), new Vector2(0f, 384f),
            new Color(0.03f, 0.04f, 0.06f, 0.93f));

        // 键帽底 + 金边
        var cap = MakeRect(canvasGo.transform, "键帽底", new Vector2(150f, 150f), new Vector2(0f, 400f),
            new Color(0.10f, 0.12f, 0.16f, 0.97f));
        var border = MakeRect(canvasGo.transform, "键帽边", new Vector2(164f, 164f), new Vector2(0f, 400f),
            new Color(1f, 0.86f, 0.35f, 0.85f));
        border.SetAsFirstSibling();

        var capText = MakeText(cap, "键名", "空格", 68, new Vector2(144f, 92f), Vector2.zero,
            new Color(1f, 0.93f, 0.65f));

        // 两行说明
        var action = MakeText(canvasGo.transform, "说明", "第一行说明\n第二行说明", 40,
            new Vector2(1500f, 110f), new Vector2(0f, 288f), Color.white);

        // 底部进度
        var bar = MakeRect(canvasGo.transform, "进度底", new Vector2(700f, 66f), new Vector2(0f, -330f),
            new Color(0.06f, 0.07f, 0.09f, 0.92f));
        var progress = MakeText(bar, "进度", "第 1 / " + stepCount + " 步", 30, new Vector2(660f, 54f),
            Vector2.zero, Color.white);

        tut.keycap = cap.GetComponent<Image>();
        tut.keycapText = capText;
        tut.actionText = action;
        tut.progressText = progress;
        return tut;
    }

    static RectTransform MakeRect(Transform parent, string name, Vector2 size, Vector2 pos, Color color)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        var rect = go.GetComponent<RectTransform>();
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = size;
        rect.anchoredPosition = pos;
        var img = go.GetComponent<Image>();
        img.color = color;
        img.raycastTarget = false;
        return rect;
    }

    static Text MakeText(Transform parent, string name, string text, int size, Vector2 boxSize, Vector2 pos, Color color)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Text));
        go.transform.SetParent(parent, false);
        var rect = go.GetComponent<RectTransform>();
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = boxSize;
        rect.anchoredPosition = pos;
        var t = go.GetComponent<Text>();
        t.text = text;
        t.font = Font();
        if (t.font == null) t.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        t.fontSize = size;
        t.alignment = TextAnchor.MiddleCenter;
        t.color = color;
        t.horizontalOverflow = HorizontalWrapMode.Wrap;
        t.verticalOverflow = VerticalWrapMode.Overflow;
        t.raycastTarget = false;
        return t;
    }

    static void BuildTutorial01()
    {
        var skills = new List<PuzzleSkill>
        {
            new PuzzleSkill { name = "列三", shape = PuzzleShape.Col3, charges = 1 },
            new PuzzleSkill { name = "四方", shape = PuzzleShape.Square2, charges = 2 },
        };
        var board = MakeBoard(SceneDir + "/Board_Tutorial_01.unity", 3, 3, skills, "Board_Tutorial_02", "tut_01");

        var go = new GameObject("教学指引");
        board.guidedMode = true;
        board.startX = 0;      // 左下角出生
        board.startY = 0;
        var tut = go.AddComponent<BoardTutorial>();
        tut.board = board;
        tut.completeFlag = "tut01_done";
        tut.steps = new[]
        {
            new BoardTutorial.Step { keyLabel = "空格", key = KeyCode.Space,
                hint = "先放一个技能：按空格",
                detail = "技能 A 是「一列 3 格」，会在小人脚下往上点亮一整列" },
            new BoardTutorial.Step { keyLabel = "D", key = KeyCode.D,
                hint = "往右走一格：按 D",
                detail = "连续往同一个方向走，只花 1 次行动 —— 别换方向就行" },
            new BoardTutorial.Step { keyLabel = "D", key = KeyCode.D,
                hint = "再往右一格：还是按 D",
                detail = "走到棋盘最右边，准备放第二个技能" },
            new BoardTutorial.Step { keyLabel = "2", key = KeyCode.Alpha2,
                hint = "换成技能 C：按数字 2",
                detail = "技能 C 是「2×2 四格」，棋盘上会出现黄色预览框" },
            new BoardTutorial.Step { keyLabel = "←", key = KeyCode.LeftArrow,
                hint = "翻转技能：按 ←",
                detail = "预览框现在有一半在棋盘外面，按 ← 把它翻进来" },
            new BoardTutorial.Step { keyLabel = "空格", key = KeyCode.Space,
                hint = "放下这个方块：按空格",
                detail = "空格 = 确认释放。这一步会点亮剩下的 4 格" },
            new BoardTutorial.Step { keyLabel = "W", key = KeyCode.W,
                hint = "往上走一格：按 W",
                detail = "换方向走一步，会再花 1 次行动 —— 这是规则" },
            new BoardTutorial.Step { keyLabel = "空格", key = KeyCode.Space,
                hint = "再放一次 C：按空格",
                detail = "这次会盖到已经亮着的格子，亮着的地方不会变暗" },
        };

        BuildTutorialUI(tut, tut.steps.Length);
        BoardPreview.Build(board);
        // 让棋盘离顶部卡片远一点（运行时也会照搬这个位置）
        var prev = GameObject.Find("棋盘预览(编辑用)");
        if (prev != null)
        {
            var grid = prev.transform.Find("格子系统");
            if (grid != null) grid.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, -20f);
        }

        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());
        Debug.Log("[教学] 教学一：3×3，A×1 + C×2，8 步引导（编辑模式可见）");
    }

    static void BuildTutorial02()
    {
        var skills = new List<PuzzleSkill>
        {
            new PuzzleSkill { name = "列三", shape = PuzzleShape.Col3, charges = 2 },
            new PuzzleSkill { name = "四方", shape = PuzzleShape.Square2, charges = 2 },
            new PuzzleSkill { name = "十字", shape = PuzzleShape.Cross, charges = 1 },
        };
        var board = MakeBoard(SceneDir + "/Board_Tutorial_02.unity", 4, 4, skills, "Shelter_L0", "tut_02");

        BoardPreview.Build(board);

        var go = new GameObject("通关标记");
        var flag = go.AddComponent<SetFlagOnComplete>();
        flag.board = board;
        flag.flag = "tut_all_done";

        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());
        Debug.Log("[教学] 教学二：4×4 自由，列三×2 + 四方×2 + 十字×1");
    }

    static void WireNpc()
    {
        var scene = EditorSceneManager.OpenScene(SceneDir + "/Shelter_L0.unity");
        var npc = GameObject.Find("npc");
        if (npc == null) { Debug.LogError("[教学] 找不到 npc"); return; }
        var cn = npc.GetComponent<ChoiceNpc>();
        if (cn == null) { Debug.LogError("[教学] npc 上没有 ChoiceNpc"); return; }

        cn.tutorialScene = "Board_Tutorial_01";
        cn.rewardItemIds = new[] { "item_doll_1", "item_doll_2", "item_doll_3" };
        cn.rewardToast = "拿到了三个人偶";

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("[教学] NPC 已接教学一，三关后给三个人偶");
    }

    static void SetupBuildSettings()
    {
        var wanted = new[]
        {
            "Assets/Scenes/MainMenu.unity",
            "Assets/Scenes/Shelter_L0.unity",
            "Assets/Scenes/Shelter_2F.unity",
            "Assets/Scenes/Board_Tutorial_01.unity",
            "Assets/Scenes/Board_Tutorial_02.unity",
            "Assets/Scenes/Event_01.unity",
            "Assets/Scenes/Event_02.unity",
            "Assets/Scenes/Board_01.unity",
            "Assets/Scenes/Board_02.unity",
            "Assets/Scenes/Board_03.unity",
            "Assets/Scenes/Board_04.unity",
            "Assets/Scenes/Board_05.unity",
            "Assets/Scenes/Board_06.unity",
            "Assets/Scenes/Board_07.unity",
            "Assets/Scenes/Board_08.unity",
            "Assets/Scenes/Board_09.unity",
            "Assets/Scenes/Board_10.unity",
        };
        var list = new List<EditorBuildSettingsScene>();
        foreach (var p in wanted)
            if (System.IO.File.Exists(System.IO.Path.Combine(System.IO.Directory.GetCurrentDirectory(), p)))
                list.Add(new EditorBuildSettingsScene(p, true));
        EditorBuildSettings.scenes = list.ToArray();
        Debug.Log("[教学] Build Settings：" + list.Count + " 个场景");
    }
}

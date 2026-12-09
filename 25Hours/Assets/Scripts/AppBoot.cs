using System;
using UnityEngine;

/// <summary>
/// 启动时把帧率/物理步长统一一下：
/// - 物理步长从默认 0.02（50Hz）改成 1/60，和 60 帧对齐，避免走/跳时出现细微顿感
/// - 垂直同步跟随显示器，不额外限帧
/// 命令行带 -fps 时每秒往日志里打一行帧率（含最差一帧），方便现场确认卡不卡。
/// </summary>
public class AppBoot : MonoBehaviour
{
    bool logFps;
    float timer;
    int frames;
    float worst;

    static bool HasDiag()
    {
        return System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-diag") >= 0;
    }

    static bool sceneHook;

    void Awake()
    {
        EnsureEventDarkness();
        var bootScene = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
        Area2Bootstrap.Ensure(bootScene);
        var bg = GameObject.Find("背景图");
        if (bg != null)
        {
            var srBg = bg.GetComponent<SpriteRenderer>();
            if (srBg == null) Debug.Log("[背景诊断] 背景图没有 SpriteRenderer");
            else Debug.Log("[背景诊断] sprite=" + (srBg.sprite == null ? "NULL" : srBg.sprite.name + " " + srBg.sprite.rect.size) +
                " enabled=" + srBg.enabled + " color=" + srBg.color + " order=" + srBg.sortingOrder +
                " pos=" + bg.transform.position + " scale=" + bg.transform.localScale + " bounds=" + srBg.bounds);
        }
        else Debug.Log("[背景诊断] 场景里没有 背景图");
        if (!sceneHook)
        {
            sceneHook = true;
            PlayerPrefs.SetString("25h.curScene", UnityEngine.SceneManagement.SceneManager.GetActiveScene().name);
            UnityEngine.SceneManagement.SceneManager.sceneLoaded += (sc, mode) =>
            {
                PlayerPrefs.SetString("25h.prevScene", PlayerPrefs.GetString("25h.curScene", ""));
                PlayerPrefs.SetString("25h.curScene", sc.name);
                PlayerPrefs.Save();

                // 每次换场景都把「输入总锁」复位：从棋盘 / 对话里回来不会卡死在锁住的状态
                InputGate.Blocked = false;
                Time.timeScale = 1f;      // 棋盘通关可能把时间停住，换场景一定恢复

                // 静态的「面板开着」标记也要复位：上一场景的对话没关就切场景，标记会一直是 true
                ResetStaticFlags();
                var sp2 = UnityEngine.Object.FindObjectOfType<ShelterPlayer>();
                if (sp2 != null) sp2.InputEnabled = true;
                var tp2 = UnityEngine.Object.FindObjectOfType<TopDownPlayer>();
                if (tp2 != null) tp2.inputEnabled = true;
                Debug.Log("[AppBoot] 进入场景 " + sc.name + "，输入已复位");
            };
        }

        // 每次启动（含编辑器里按 ▶）都从干净进度开始：
        // 把上一次运行写进 PlayerPrefs 的剧情标记清掉，避免「一进来就好像已经打完教学二」
        GameProgress.ClearPersistedFlags();

        // 左上角诊断文字：只在带 -diag 启动时出现，正式版不显示
        if (HasDiag())
        {
            var diag = new GameObject("SceneDiag");
            DontDestroyOnLoad(diag);
            diag.AddComponent<SceneDiag>();
        }

        if (TutorialShot.Requested) new GameObject("TutShot").AddComponent<TutorialShot>();
        if (InteractAudit.Requested) new GameObject("InteractAudit").AddComponent<InteractAudit>();
        StartCoroutine(BootArea2());
        if (ShotRunner.Requested) ShotRunner.Spawn();
        QualitySettings.vSyncCount = 1;
        Application.targetFrameRate = -1;
        Time.fixedDeltaTime = 1f / 60f;

        logFps = Array.IndexOf(Environment.GetCommandLineArgs(), "-fps") >= 0;

        AttachPlayerAnim();
        StartCoroutine(RetryAttachAnim());
        AttachEventCamera();
        if (System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-nodark") >= 0)
        {
            foreach (var d in FindObjectsOfType<EventDarkness>()) Destroy(d.gameObject);
            Debug.Log("[暗场] 已按 -nodark 关闭");
        }
        else AttachEventDarkness();

        SanitizeGhostColliders();
        EnsureInteractables();

        // 第0层：魔方被误存成未激活，运行时打开
        var mo = GameObject.Find("魔方");
        if (mo != null && !mo.activeSelf)
        {
            mo.SetActive(true);
            Debug.Log("[兜底] 魔方之前是未激活状态，已打开");
        }

        if (Array.IndexOf(Environment.GetCommandLineArgs(), "-dlgtest") >= 0)
            StartCoroutine(DlgTest());

        // F1 调试面板：坐标 / 速度 / 踩地 / 输入状态
        if (HasDiag() && FindObjectOfType<DebugOverlay>() == null)
            new GameObject("调试面板").AddComponent<DebugOverlay>();

        // 白盒验收：-shotprobe 时截一张游戏画面
        if (ShotProbe.Requested)
        {
            new GameObject("截图探针").AddComponent<ShotProbe>();
        }

        // 走路探针：-walkprobe 时自动进二层往右走，每 0.5s 打一行
        if (WalkProbe.Requested) new GameObject("走路探针").AddComponent<WalkProbe>();

        // 白盒验收：-stairprobe 时挂一个爬楼梯探针，测完自动退出
        if (StairProbe.Requested)
        {
            var probe = new GameObject("爬楼梯探针");
            probe.AddComponent<StairProbe>();
        }
    }

    /// <summary>
    /// 兜底：场景里可能有早期白盒留下、没有渲染的「隐形墙」（墙2 / 中缝）。
    /// 这些不该存在，一进来就关掉，避免编辑器里没重载场景时还被它们挡住。
    /// </summary>
    static void SanitizeGhostColliders()
    {
        var all = UnityEngine.Object.FindObjectsOfType<Collider2D>(true);
        int killed = 0;
        foreach (var c in all)
        {
            if (c == null) continue;
            var n = c.gameObject.name;
            if (n == "\u58992" || n == "\u4e2d\u7f1d")
            {
                c.enabled = false;
                killed++;
                Debug.Log("[清障] 关掉隐形碰撞：" + n);
            }
        }
        if (killed > 0) Debug.Log("[清障] 一共关掉 " + killed + " 个隐形碰撞");
    }

    /// <summary>事件场景：黑屏 + 主角身边一圈亮。</summary>
    static void AttachEventDarkness()
    {
        string sc = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
        if (sc != "Event_01" && sc != "Event_02") return;

        // 只在场景里自己带了「事件暗场」时才生效：
        // 你在 Inspector 里删掉那个物体 = 这个场景不要暗场，绝不自动补回来。
        if (UnityEngine.Object.FindObjectOfType<EventDarkness>() != null)
            Debug.Log("[暗场] " + sc + " 使用场景里的「事件暗场」");
    }

    // 场景数据里「图」子物体被误挪到很远的 x，人物就画到画面外了；这里兜底掰回来
    static void FixSpriteOffset(GameObject player)
    {
        if (player == null) return;
        var t = player.transform.Find("图");
        if (t == null) return;
        var lp = t.localPosition;
        if (Mathf.Abs(lp.x) > 2f || Mathf.Abs(lp.y) > 3f)
        {
            t.localPosition = new Vector3(0f, -0.66f, lp.z);
            Debug.Log("[修正] 「图」子物体位置异常 " + lp + " → (0,-0.66)，已归位");
        }
    }

    // 事件二/第二层的玩家可能是运行时才生成的，隔几帧再挂一次动画
    static System.Collections.IEnumerator RetryAttachAnim()
    {
        for (int i = 0; i < 12; i++)
        {
            yield return new WaitForSeconds(0.5f);
            AttachPlayerAnim();
        }
    }

    static void AttachPlayerAnim()
    {
        var shelter = UnityEngine.Object.FindObjectOfType<ShelterPlayer>();
        if (shelter != null)
        {
            FixSpriteOffset(shelter.gameObject);
            AttachAnimTo(shelter.gameObject, "ShelterPlayer");
        }

        var topDown = UnityEngine.Object.FindObjectOfType<TopDownPlayer>();
        if (topDown != null)
        {
            FixSpriteOffset(topDown.gameObject);
            AttachAnimTo(topDown.gameObject, "TopDownPlayer");
        }
    }

    // 给任意玩家根物体挂「走路动画」（找子物体「图」）
    static void AttachAnimTo(GameObject root, string who)
    {
        if (root == null) return;
        if (root.GetComponentInChildren<PlayerAnim>(true) != null) return;

        var renderers = root.GetComponentsInChildren<SpriteRenderer>(true);
        SpriteRenderer target = null;
        foreach (var r in renderers)
            if (r.gameObject.name == "图") { target = r; break; }
        if (target == null && renderers.Length > 0) target = renderers[0];
        if (target == null) return;

        var anim = target.gameObject.AddComponent<PlayerAnim>();
        anim.target = target;
        Debug.Log("[动画] 已给 " + who + " 挂上走路动画：" + target.name +
                  "  sprite=" + (target.sprite != null ? target.sprite.name : "null") +
                  "  en=" + target.enabled +
                  "  world=" + target.transform.position +
                  "  scale=" + target.transform.lossyScale +
                  "  order=" + target.sortingOrder);
    }

    // ---------------- 输入守卫 ----------------
    // 任何流程把输入锁上以后如果没解锁（对话没弹出 / 面板异常退出），
    // 这里兜底恢复，避免出现「人站着怎么按都不动」。
    float lockTimer;

    void GuardInput()
    {
        bool panelOpen =
            ShelterDialogue.IsOpen ||
            ChoiceUI.IsOpen ||
            InventoryUI.IsOpen ||
            BoardGate.IsOpen ||
            PauseMenu.IsOpen;   // 暂停菜单也算「面板开着」：不自动解锁输入、不恢复 timeScale

        // 时间被停住（timeScale=0）也会让 FixedUpdate 停摆：人不会动、但摇杆轴照常有数
        if (Time.timeScale <= 0.001f && !panelOpen)
        {
            lockTimer += Time.unscaledDeltaTime;
            if (lockTimer > 1f)
            {
                Time.timeScale = 1f;
                Debug.LogWarning("[输入守卫] 时间被停住了（timeScale=0），已恢复");
                lockTimer = 0f;
            }
            return;
        }

        bool locked = InputGate.Blocked || (playerLocked());
        if (!locked || panelOpen) { lockTimer = 0f; return; }

        lockTimer += Time.unscaledDeltaTime;
        if (lockTimer < 1.5f) return;

        if (InputGate.Blocked)
        {
            InputGate.Blocked = false;
            Debug.LogWarning("[输入守卫] 没有面板打开却锁着输入，已解锁");
        }

        var pl = FindObjectOfType<ShelterPlayer>();
        if (pl != null && !pl.InputEnabled)
        {
            pl.InputEnabled = true;
            Debug.LogWarning("[输入守卫] 玩家输入被关着却没面板，已打开");
        }
        lockTimer = 0f;
    }

    bool playerLocked()
    {
        var pl = FindObjectOfType<ShelterPlayer>();
        return pl != null && !pl.InputEnabled;
    }

    void AttachPauseMenu()
    {
        if (PauseMenu.IsOpen) return;
        if (FindObjectOfType<PauseMenu>() != null) return;
        new GameObject("暂停菜单").AddComponent<PauseMenu>();
    }


    static void ResetStaticFlags()
    {
        var types = new System.Type[] { typeof(ShelterDialogue), typeof(ChoiceUI), typeof(InventoryUI), typeof(BoardGate), typeof(PauseMenu) };
        foreach (var t in types)
        {
            var p = t.GetProperty("IsOpen", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static);
            if (p == null) continue;
            bool before = (bool)p.GetValue(null);
            var f = t.GetField("<IsOpen>k__BackingField", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static);
            if (f == null) continue;
            if (before) Debug.Log("[AppBoot] " + t.Name + ".IsOpen 原本是 true，已强制复位");
            f.SetValue(null, false);
        }
    }

    void Update()
    {
        if (HasDiag() && Input.GetKeyDown(KeyCode.F10)) DumpCollectables();
        if (HasDiag() && Input.GetKeyDown(KeyCode.F11)) DumpFlags();
    }

    void UpdateOld()
    {
        // 任何场景里 Esc 都能呼出暂停菜单
        if (Input.GetKeyDown(KeyCode.Escape) && !PauseMenu.IsOpen)
        {
            var dlgOpen = ShelterDialogue.IsOpen;
            var invOpen = InventoryUI.IsOpen;
            var gateOpen = BoardGate.IsOpen;
            if (!dlgOpen && !invOpen && !gateOpen) PauseMenu.Toggle();
        }

        // 调试：F3 补三个测试人偶（正式流程是跟 NPC 说话拿到）
        if (Input.GetKeyDown(KeyCode.F3))
        {
            var gp = GameProgress.Ensure();
            gp.AddItem("item_doll_1", 1, "\u4EBA\u5076 1");
            gp.AddItem("item_doll_2", 1, "\u4EBA\u5076 2");
            gp.AddItem("item_doll_3", 1, "\u4EBA\u5076 3");
            if (ShelterHUD.Instance != null) ShelterHUD.Instance.Toast("\u8865\u4E86\u4E09\u4E2A\u6D4B\u8BD5\u4EBA\u5076\uFF08F3\uFF09");
            if (InventoryUI.Instance != null) InventoryUI.Instance.Refresh();
            Debug.Log("[调试] F3 已补 item_doll_1/2/3");
        }

        GuardInput();
        if (!logFps) return;

        frames++;
        float dt = Time.unscaledDeltaTime;
        if (dt > worst) worst = dt;

        timer += dt;
        if (timer >= 1f)
        {
            Debug.Log(string.Format("[FPS] {0:0.0} fps，最差一帧 {1:0.0} ms",
                frames / timer, worst * 1000f));
            frames = 0;
            timer = 0f;
            worst = 0f;
        }
    }


    // 事件关（俯视）没有跟随相机会看不到人，这里补一个
    static void AttachEventCamera()
    {
        var sc = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
        if (sc != "Event_01" && sc != "Event_02") return;
        var cam = Camera.main;
        if (cam == null) return;
        var exists = cam.GetComponent<TopDownFollow>();
        if (exists != null)
        {
            exists.fitToBackground = false;     // 不限制：相机按场景里的大小跟着人走
            return;
        }
        var f = cam.gameObject.AddComponent<TopDownFollow>();
        f.orthoSize = cam.orthographicSize > 0.01f ? cam.orthographicSize : 4.5f;   // 跟着场景里调好的大小
        f.fitToBackground = false;
        Debug.Log("[相机] 事件关已挂上跟随相机：" + sc);
    }

    // F10：把收集点/拾取物的状态打进日志，方便定位"收集不全"
    void DumpCollectables()
    {
        Debug.Log("===== 收集诊断 =====");
        foreach (var pk in FindObjectsOfType<SimplePickup>())
            Debug.Log("[收集诊断] 拾取物 " + pk.name + " id=" + pk.itemId +
                      " active=" + pk.gameObject.activeSelf + " pos=" + pk.transform.position);
        foreach (var al in FindObjectsOfType<EventAltar>())
            if (al.collectOnly)
                Debug.Log("[收集诊断] 收集点 " + al.name + " id=" + al.collectItemId +
                          " pos=" + al.transform.position + " active=" + al.gameObject.activeSelf);
    }


    // F11：把所有"已完成事件/标记"打进日志，判断门的门槛到底缺哪一条
    void DumpFlags()
    {
        var gp = GameProgress.Ensure();
        var ids = new[] { "event_01","event_02","board_01","board_02","board_03","board_04","board_05","board_06","board_07","board_08","board_09","board_10" };
        var sb = new System.Text.StringBuilder("[进度诊断] ");
        foreach (var id in ids) sb.Append(id + "=" + gp.IsEventCleared(id) + " ");
        Debug.Log(sb.ToString());
        foreach (var d in FindObjectsOfType<EventEntryDoor>())
            Debug.Log("[进度诊断] 门 " + d.name + " -> " + d.targetScene + " unlocked=" + d.IsUnlockedForDebug());
    }

    // 事件一没有「事件暗场」对象时，运行时补一个（半径/柔边可在 Inspector 里改；这里是默认值）
    static void EnsureEventDarkness()
    {
        if (UnityEngine.SceneManagement.SceneManager.GetActiveScene().name != "Event_01") return;
        if (FindObjectOfType<EventDarkness>() != null) return;
        var go = new GameObject("事件暗场");
        var d = go.AddComponent<EventDarkness>();
        d.radius = 3.2f;
        d.softness = 1.6f;
        d.darkness = 1f;
        d.sortingOrder = 120;
        Debug.Log("[暗场] Event_01 缺暗场，已运行时补上 radius=3.2");
    }

    System.Collections.IEnumerator DlgTest()
    {
        yield return new WaitForSeconds(1.2f);
        var dlg = ShelterDialogue.Instance;
        if (dlg == null) { Debug.Log("[对话测试] 场景里没有 ShelterDialogue"); yield break; }
        dlg.Show("白云少女", new string[] { "测试台词第一句：字能不能显示出来", "第二句：空格继续" });
        Debug.Log("[对话测试] 已 Show");
        yield return new WaitForSeconds(1.2f);
        string path = "D:/Unity2D/Build/shots/dlgtest.png";
        System.IO.Directory.CreateDirectory("D:/Unity2D/Build/shots");
        ScreenCapture.CaptureScreenshot(path);
        Debug.Log("[对话测试] 截图 " + path);
    }


    /// <summary>兜底：玩家没有交互器就补一个；可交互物没有碰撞体就补一个触发圈。</summary>
    static void EnsureInteractables()
    {
        var player = FindObjectOfType<ShelterPlayer>();
        if (player != null)
        {
            var inter = player.GetComponent<ShelterInteractor>();
            if (inter == null)
            {
                inter = player.gameObject.AddComponent<ShelterInteractor>();
                Debug.Log("[兜底] 给玩家补上了 ShelterInteractor");
            }

            int layer = LayerMask.NameToLayer("Interactable");
            if (layer >= 0 && (inter.interactableMask.value == 0))
            {
                inter.interactableMask = 1 << layer;
                Debug.Log("[兜底] 交互器层掩码是 0，已设为 Interactable(" + layer + ")");
            }
            if (inter.radius < 2.2f)
            {
                inter.radius = 2.2f;
                Debug.Log("[兜底] 交互半径 " + inter.radius + " 太近，已调到 2.2");
            }
        }
        else Debug.LogWarning("[兜底] 这个场景没有 ShelterPlayer，可交互物没人响应");

        foreach (var it in FindObjectsOfType<InteractableBase>(true))
        {
            if (it.GetComponentInChildren<Collider2D>() != null) continue;
            var col = it.gameObject.AddComponent<CircleCollider2D>();
            col.isTrigger = true;
            col.radius = 0.9f;
            Debug.Log("[兜底] 给 " + it.gameObject.name + " 补了碰撞体");
        }
    }


    System.Collections.IEnumerator BootArea2()
    {
        // 直接以某个场景启动时，sceneLoaded 可能早于 Area2Bootstrap 注册，这里补一次
        yield return null;
        yield return null;
        var sc = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
        Area2Bootstrap.Ensure(sc.name);
        Debug.Log("[区域二] 启动补检：" + sc.name);
    }

}

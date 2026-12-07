using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// 场景转场：先压黑 → 停一下 → 载入新场景 → 慢慢浮现。
/// 用法：SceneFade.FadeTo("Event_01");
/// 自己会建一块常驻的黑幕（DontDestroyOnLoad），不用往场景里放东西。
/// </summary>
public static class SceneFade
{
    static Fader fader;

    public static bool Busy { get { return fader != null && fader.Busy; } }

    public static void FadeTo(string sceneName, float fadeOut = 0.5f, float hold = 0.35f, float fadeIn = 0.9f)
    {
        if (string.IsNullOrEmpty(sceneName))
        {
            Debug.LogWarning("[Fade] 场景名为空，没切");
            return;
        }

        if (fader != null && fader.Busy)
        {
            Debug.LogWarning("[Fade] 正在转场中，忽略这次：" + sceneName);
            return;
        }

        fader = Fader.Ensure();
        fader.Begin(sceneName, fadeOut, hold, fadeIn);
    }

    /// <summary>强制切场景：无视"正在转场中"，用来兜底"投物后必须马上进棋盘"。</summary>
    public static void FadeToForced(string sceneName, float fadeOut = 0.15f, float hold = 0.15f, float fadeIn = 0.5f)
    {
        if (string.IsNullOrEmpty(sceneName)) return;
        fader = Fader.Ensure();
        fader.ForceBegin(sceneName, fadeOut, hold, fadeIn);
    }
}

public class Fader : MonoBehaviour
{
    static Fader instance;

    Image curtain;
    public bool Busy { get; private set; }
    float busySince;

    public static Fader Ensure()
    {
        if (instance != null) return instance;

        var go = new GameObject("场景转场黑幕");
        DontDestroyOnLoad(go);
        instance = go.AddComponent<Fader>();
        return instance;
    }

    void Awake()
    {
        instance = this;

        var canvas = gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 900;
        gameObject.AddComponent<CanvasScaler>();
        gameObject.AddComponent<GraphicRaycaster>();

        var imgGo = new GameObject("黑幕", typeof(RectTransform), typeof(Image));
        imgGo.transform.SetParent(transform, false);
        var rt = (RectTransform)imgGo.transform;
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;

        curtain = imgGo.GetComponent<Image>();
        curtain.color = new Color(0f, 0f, 0f, 0f);
        curtain.raycastTarget = true;   // 转场时挡住点击，防止连点
    }

    void OnDestroy()
    {
        if (instance == this) instance = null;
    }

    void Update()
    {
        // 兜底：万一转场协程被打断，5 秒后自动解锁，不然之后所有切场景都会静默失败
        if (Busy && Time.realtimeSinceStartup - busySince > 5f)
        {
            Debug.LogWarning("[Fade] 转场卡住了，强制复位");
            Busy = false;
            SetAlpha(0f);
            curtain.raycastTarget = false;
        }
    }

    public void Begin(string sceneName, float fadeOut, float hold, float fadeIn)
    {
        if (Busy) return;
        busySince = Time.realtimeSinceStartup;
        StartCoroutine(Run(sceneName, fadeOut, hold, fadeIn));
    }

    public void ForceBegin(string sceneName, float fadeOut, float hold, float fadeIn)
    {
        StopAllCoroutines();          // 打断上一次还没走完的淡入淡出
        Busy = false;
        busySince = Time.realtimeSinceStartup;
        StartCoroutine(Run(sceneName, fadeOut, hold, fadeIn));
    }

    IEnumerator Run(string sceneName, float fadeOut, float hold, float fadeIn)
    {
        Busy = true;
        curtain.raycastTarget = true;

        yield return FadeTo(1f, fadeOut);
        yield return new WaitForSecondsRealtime(hold);

        // 记一下「从哪个场景离开的」，剧情触发要用
        PlayerPrefs.SetString("25h.curScene", UnityEngine.SceneManagement.SceneManager.GetActiveScene().name);
        PlayerPrefs.Save();

        SceneManager.LoadScene(sceneName);
        yield return null;              // 让新场景的 Start 跑完一帧

        yield return FadeTo(0f, fadeIn);
        curtain.raycastTarget = false;
        Busy = false;

        // 转场收尾：把输入彻底放出来（黑幕期间是故意挡住的，别让它延续到新场景）
        InputGate.Blocked = false;
        foreach (var sp in Object.FindObjectsOfType<ShelterPlayer>()) sp.InputEnabled = true;
        foreach (var tp in Object.FindObjectsOfType<TopDownPlayer>()) tp.inputEnabled = true;
        Debug.Log("[Fade] 转场完成，输入已放开");
    }

    IEnumerator FadeTo(float target, float duration)
    {
        float from = curtain.color.a;
        if (duration <= 0.01f)
        {
            SetAlpha(target);
            yield break;
        }

        float t = 0f;
        while (t < duration)
        {
            t += Time.unscaledDeltaTime;
            SetAlpha(Mathf.Lerp(from, target, Mathf.Clamp01(t / duration)));
            yield return null;
        }

        SetAlpha(target);
    }

    void SetAlpha(float a)
    {
        var c = curtain.color;
        c.a = a;
        curtain.color = c;
    }
}

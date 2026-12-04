using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>命令行截图：-loadscene 场景名 -shot 输出路径</summary>
public class ShotRunner : MonoBehaviour
{
    static string Arg(string key)
    {
        var a = Environment.GetCommandLineArgs();
        for (int i = 0; i < a.Length - 1; i++) if (a[i] == key) return a[i + 1];
        return null;
    }

    static bool spawned;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        if (spawned) return;
        if (!Requested && string.IsNullOrEmpty(Arg("-loadscene"))) return;
        Spawn();
    }

    public static bool Requested { get { return !string.IsNullOrEmpty(Arg("-shot")); } }

    public static void Spawn()
    {
        spawned = true;
        var go = new GameObject("ShotRunner");
        DontDestroyOnLoad(go);
        go.AddComponent<ShotRunner>();
    }

    void Start() { StartCoroutine(Run()); }

    IEnumerator Run()
    {
        string scene = Arg("-loadscene");
        string path = Arg("-shot");

        if (!string.IsNullOrEmpty(scene))
        {
            SceneManager.LoadScene(scene);
            yield return null;
            yield return null;
        }

        if (string.IsNullOrEmpty(path)) yield break;
        Debug.Log("[截图] 启动 " + path + " scene=" + SceneManager.GetActiveScene().name);
        yield return new WaitForSeconds(1.8f);
        ScreenCapture.CaptureScreenshot(path);
        Debug.Log("[截图] " + path);
        yield return new WaitForSeconds(1.0f);
        Application.Quit();
    }
}


using System;
using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.SceneManagement;

/// 只在命令行带 -tutshot 时工作：等 1.5 秒截一张图存盘，然后退出。
/// 用来验证「教学关的键帽 / 说明到底显示没显示」。
public class TutorialShot : MonoBehaviour
{
    public static bool Requested
    {
        get
        {
            var args = Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length; i++)
                if (args[i].ToLowerInvariant() == "-tutshot") return true;
            return false;
        }
    }

    void Start()
    {
        if (!Requested) { enabled = false; return; }
        if (SceneManager.GetActiveScene().name != "Board_Tutorial_01")
            SceneManager.LoadScene("Board_Tutorial_01");
        StartCoroutine(Run());
    }

    IEnumerator Run()
    {
        yield return new WaitForSecondsRealtime(2.4f);
        yield return new WaitForEndOfFrame();

        string dir = "D:/Unity2D/Build/25Hours/preview";
        Directory.CreateDirectory(dir);
        var tex = new Texture2D(Screen.width, Screen.height, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, Screen.width, Screen.height), 0, 0);
        tex.Apply();
        File.WriteAllBytes(dir + "/tutorial-shot.png", tex.EncodeToPNG());
        Debug.Log("[TutShot] 已截图 -> tutorial-shot.png");
        yield return new WaitForSecondsRealtime(0.3f);
        Application.Quit();
    }
}

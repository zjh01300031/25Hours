using System;
using System.IO;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>命令行 -shotprobe 时使用：进入 Shelter_L0，等 1.5 秒后截一张图，写到
/// D:/Unity2D/Build/25Hours/preview/game-shot.png，然后退出。用于确认「打包后的游戏」到底长什么样。</summary>
public class ShotProbe : MonoBehaviour
{
    static bool HasArg(string key)
    {
        return Array.IndexOf(Environment.GetCommandLineArgs(), key) >= 0;
    }

    public static bool Requested { get { return HasArg("-shotprobe"); } }

    float t;
    bool shot;

    void Start()
    {
        if (SceneManager.GetActiveScene().name != "Shelter_L0")
            SceneManager.LoadScene("Shelter_L0");
    }

    void Update()
    {
        t += Time.unscaledDeltaTime;
        if (shot || t < 1.5f) return;

        shot = true;
        Directory.CreateDirectory("D:/Unity2D/Build/25Hours/preview");
        var tex = new Texture2D(Screen.width, Screen.height, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, Screen.width, Screen.height), 0, 0);
        tex.Apply();
        File.WriteAllBytes("D:/Unity2D/Build/25Hours/preview/game-shot.png", tex.EncodeToPNG());
        Debug.Log("[截图] game-shot.png " + Screen.width + "x" + Screen.height);
        Destroy(tex);
        Invoke("Quit", 0.4f);
    }

    void Quit()
    {
        Application.Quit();
    }
}

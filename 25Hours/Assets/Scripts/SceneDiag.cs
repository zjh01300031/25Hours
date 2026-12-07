using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>左上角常驻诊断：为什么动不了，一眼看到。</summary>
public class SceneDiag : MonoBehaviour
{
    GUIStyle style;

    void OnGUI()
    {
        if (style == null)
        {
            style = new GUIStyle(GUI.skin.label);
            style.fontSize = 16;
            style.normal.textColor = new Color(0.6f, 1f, 0.7f);
        }

        var tp = FindObjectOfType<TopDownPlayer>();
        var sp = FindObjectOfType<ShelterPlayer>();
        string pos = tp != null ? tp.transform.position.ToString("F2") : (sp != null ? sp.transform.position.ToString("F2") : "无");
        string pstate = tp != null ? ("俯视 inputEnabled=" + tp.inputEnabled)
                     : (sp != null ? ("侧视 InputEnabled=" + sp.InputEnabled) : "没有玩家");

        string txt =
            "场景 " + SceneManager.GetActiveScene().name +
            "　玩家 " + pos + "\n" +
            pstate + "　总锁=" + InputGate.Blocked + "　timeScale=" + Time.timeScale.ToString("F2") + "\n" +
            "对话=" + ShelterDialogue.IsOpen + "  选项=" + ChoiceUI.IsOpen +
            "  背包=" + InventoryUI.IsOpen + "  入口=" + BoardGate.IsOpen +
            "  暂停=" + PauseMenu.IsOpen;

        GUI.Label(new Rect(12, 8, 900, 70), txt, style);
    }
}

using UnityEngine;
using System.Collections;

/// 棋盘清空后写一个标记并回场景（教学二用：没有 BoardTutorial，但也要 tut02_done）
public class BoardClearFlag : MonoBehaviour
{
    public string flag = "tut02_done";
    public string returnScene = "Shelter_L0";
    public float delay = 1.2f;
    public string toast = "教学完成";

    bool fired;

    void Update()
    {
        if (fired) return;
        var pc = FindObjectOfType<PuzzleController>();
        if (pc == null || !pc.IsCleared) return;
        fired = true;
        StartCoroutine(Go());
    }

    IEnumerator Go()
    {
        GameProgress.Ensure().SetFlag(flag);
        Debug.Log("[教学] 棋盘完成，标记 " + flag);
        CenterHint.Show(toast);
        yield return new WaitForSeconds(delay);
        if (!string.IsNullOrEmpty(returnScene)) SceneFade.FadeTo(returnScene, 0.4f, 0.3f, 0.6f);
    }
}


using UnityEngine;

/// 这一关通关时打一个标记（教学关用）
public class SetFlagOnComplete : MonoBehaviour
{
    public PuzzleController board;
    public string flag = "tut_all_done";
    bool done;

    void Update()
    {
        if (done) return;
        if (board == null) board = FindObjectOfType<PuzzleController>();
        if (board == null || !board.IsCleared) return;
        done = true;
        GameProgress.Ensure().SetFlag(flag);
        Debug.Log("[教学] 通关标记 " + flag);
    }
}

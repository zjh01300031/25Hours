using System.Collections.Generic;
using UnityEngine;

/// <summary>没有 ShelterHUD 的场景（事件一/二、第二层）里，靠近可交互物就在底部显示「空格 对话 ○○」。</summary>
public class PromptWatcher : MonoBehaviour
{
    static readonly List<InteractableBase> all = new List<InteractableBase>();
    static PromptWatcher inst;
    Transform player;
    float nextFind;
    float noInteractorCheck;
    ShelterInteractor interactor;
    InteractableBase current;

    public static void Register(InteractableBase o)
    {
        if (!all.Contains(o)) all.Add(o);
        Ensure();
    }

    public static void Unregister(InteractableBase o) { all.Remove(o); }

    static void Ensure()
    {
        if (inst != null) return;
        var go = new GameObject("互动提示");
        Object.DontDestroyOnLoad(go);
        inst = go.AddComponent<PromptWatcher>();
    }

    void Update()
    {
        // 第 0 层有自己的 ShelterInteractor + HUD，这里让开，避免两套提示打架
        if (Time.time >= noInteractorCheck && interactor == null)
        {
            interactor = FindObjectOfType<ShelterInteractor>();
            noInteractorCheck = Time.time + 1f;
        }
        if (interactor != null) { if (current != null) { current = null; PromptBar.Hide(); } return; }

        if (player == null && Time.time >= nextFind)
        {
            nextFind = Time.time + 0.5f;
            var p = FindObjectOfType<ShelterPlayer>();
            if (p != null) player = p.transform;
            else { var t = FindObjectOfType<TopDownPlayer>(); if (t != null) player = t.transform; }
        }
        if (player == null) return;

        InteractableBase best = null; float bestD = float.MaxValue;
        for (int i = all.Count - 1; i >= 0; i--)
        {
            var o = all[i];
            if (o == null) { all.RemoveAt(i); continue; }
            if (!o.isActiveAndEnabled || !o.CanShowPrompt) continue;
            if (o.GetType().Name == "EventAltar") continue;      // 祭台有自己的浮字
            float d = Vector2.Distance(o.transform.position, player.position);
            if (d < 2.2f && d < bestD) { bestD = d; best = o; }
        }

        if (best != current)
        {
            current = best;
            if (best == null) PromptBar.Hide();
            else PromptBar.Show("空格　" + best.PromptText);
        }
    }
}

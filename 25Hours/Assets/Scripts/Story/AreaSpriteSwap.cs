using UnityEngine;

/// <summary>
/// 某块棋盘通关后，把「这块区域」的图换掉（完成前 / 完成后两张图）。
/// 挂在一个空物体上，把要变的 SpriteRenderer 拖进 Entries，各填 Before / After。
/// </summary>
public class AreaSpriteSwap : MonoBehaviour
{
    [System.Serializable]
    public class Entry
    {
        public SpriteRenderer target;
        public Sprite before;
        public Sprite after;
    }

    [Tooltip("这块区域对应哪块棋盘（如 board_01）。留空则只看 Require Event Id。")]
    public string boardEventId = "";

    [Tooltip("也可以填任意事件 id（如 event_01、tut02_done 的 flag 不算）")]
    public string requireEventId = "";

    [Tooltip("进入场景时先套用一次（没通关就用 Before）")]
    public bool applyOnStart = true;

    public Entry[] entries = new Entry[0];

    bool applied;

    void Start()
    {
        if (applyOnStart) Apply();
        GameProgress.EventCleared += OnEventCleared;
    }

    void OnDestroy()
    {
        GameProgress.EventCleared -= OnEventCleared;
    }

    bool Cleared()
    {
        var gp = GameProgress.Ensure();
        if (!string.IsNullOrEmpty(boardEventId) && gp.IsEventCleared(boardEventId)) return true;
        if (!string.IsNullOrEmpty(requireEventId) && gp.IsEventCleared(requireEventId)) return true;
        return false;
    }

    void OnEventCleared(string id)
    {
        Apply();
    }

    public void Apply()
    {
        if (entries == null) return;
        bool done = Cleared();
        int changed = 0;
        for (int i = 0; i < entries.Length; i++)
        {
            var e = entries[i];
            if (e == null || e.target == null) continue;
            var want = done ? e.after : e.before;
            if (want == null) continue;
            if (e.target.sprite != want) { e.target.sprite = want; changed++; }
        }
        if (changed > 0 || !applied)
        {
            applied = true;
            Debug.Log("[区域图] " + name + " 已按「" + (done ? "完成后" : "完成前") + "」套用，换了 " + changed + " 张");
        }
    }
}

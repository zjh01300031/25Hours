using UnityEngine;

/// <summary>事件二：不可见出口，走近按空格回第 0 层。</summary>
public static class EventExitBootstrap
{
    public static void Ensure(string scene)
    {
        if (scene != "Event_02") return;
        if (GameObject.Find("回第0层") != null) return;

        var go = new GameObject("回第0层");
        go.transform.position = new Vector3(9.0f, -2.1f, 0f);

        var col = go.AddComponent<BoxCollider2D>();
        col.isTrigger = true;
        col.size = new Vector2(1.6f, 3.0f);

        var door = go.AddComponent<EventEntryDoor>();
        door.targetScene = "Shelter_L0";
        door.requiredEventId = "";
        door.unlockIfBoardCleared = "";
        door.requireItems = new string[0];
        door.lockedLines = new string[0];
        door.openSpeaker = "旁白";
        door.openLines = new[] { "背后传来一阵风。", "来时的路，已经能回去了。" };
        Debug.Log("[出口] 事件二已放置不可见出口 @ (9.0, -2.1)");
    }
}

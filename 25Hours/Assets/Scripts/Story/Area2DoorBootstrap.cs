using UnityEngine;

/// <summary>第 0 层「区域二的门」：保证一定存在且可用（场景里那份脚本引用可能丢）。</summary>
public static class Area2DoorBootstrap
{
    public static void Ensure(string scene)
    {
        if (scene != "Shelter_L0") return;
        foreach (var d in Object.FindObjectsOfType<EventEntryDoor>())
            if (d.targetScene == "Shelter_2F") return;      // 已经有一扇能去区域二的门

        var go = new GameObject("区域二的门");
        go.transform.position = new Vector3(6.55f, 1.2f, 0f);
        var col = go.AddComponent<BoxCollider2D>();
        col.isTrigger = true;
        col.size = new Vector2(1.6f, 3.0f);

        var door = go.AddComponent<EventEntryDoor>();
        door.targetScene = "Shelter_2F";
        door.requiredEventId = "";
        door.unlockIfBoardCleared = "";
        door.requireItems = new string[0];
        door.lockedLines = new string[0];
        door.openSpeaker = "旁白";
        door.openLines = new[] { "门里有风，风是暖的。", "往里走，是一段向下的台阶。" };
        Debug.Log("[门] 运行时补建 区域二的门 -> Shelter_2F");
    }
}

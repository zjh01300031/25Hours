using UnityEngine;

/// <summary>事件一的静物查看点：运行时补齐，避免场景里脚本引用丢失。</summary>
public static class InspectPointsBootstrap
{
    public static void Ensure(Transform parent)
    {
        if (Object.FindObjectOfType<InspectPoint>() != null) return;   // 场景里已有就不重复建

        Make(parent, "查看点_吊灯", new Vector2(-1.6f, 0.4f), "吊灯", new[]{
            "一盏吊灯悬在走廊上方，灯罩被烟熏成淡黄。",
            "它还在亮，但已经不知道为什么亮着了。" });
        Make(parent, "查看点_水池", new Vector2(-9.3f, -0.2f), "水池", new[]{
            "一方浅池，水面没有波纹，也照不出人影。",
            "水底沉着一层细细的灰。" });
        Make(parent, "查看点_大门", new Vector2(-1.6f, -1.7f), "大门", new[]{
            "一扇没有把手的门，门缝里漏出冷风。",
            "推不动。好像从里面锁着。" });
        Make(parent, "查看点_侧门", new Vector2(7.1f, -2.0f), "侧门", new[]{
            "一扇矮矮的侧门，门板上留着几道抓痕。",
            "看得出来有人在这里很着急。" });
        Make(parent, "查看点_石堆", new Vector2(4.5f, -2.5f), "碎石", new[]{
            "一堆碎石，边角比其他地方更新。",
            "大概是从上面掉下来的。" });
        Make(parent, "查看点_岩壁", new Vector2(9.6f, -1.0f), "岩壁", new[]{
            "岩壁上有水痕，一道一道的，像年轮。",
            "它在慢慢长。" });
        Debug.Log("[静物] 已补齐 6 个查看点");
    }

    static void Make(Transform parent, string name, Vector2 pos, string title, string[] lines)
    {
        var go = new GameObject(name);
        if (parent != null) go.transform.SetParent(parent, false);
        go.transform.position = pos;
        var ip = go.AddComponent<InspectPoint>();
        ip.displayName = title;
        ip.verb = "查看";
        ip.speaker = "旁白";
        ip.lines = lines;
    }
}

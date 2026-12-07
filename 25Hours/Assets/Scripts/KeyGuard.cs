using UnityEngine;

/// <summary>同一帧只让一个交互吃到空格，避免"收集点"和旁边的祭台/号角抢键。</summary>
public static class KeyGuard
{
    static int spaceFrame = -1;
    static int enterFrame = -1;

    public static bool SpaceFree => Time.frameCount != spaceFrame;
    public static bool EnterFree => Time.frameCount != enterFrame;

    /// <summary>抢到返回 true（并锁住本帧），被别人抢过返回 false。</summary>
    public static bool TakeSpace()
    {
        if (spaceFrame == Time.frameCount) return false;
        spaceFrame = Time.frameCount;
        return true;
    }

    public static bool TakeEnter()
    {
        if (enterFrame == Time.frameCount) return false;
        enterFrame = Time.frameCount;
        return true;
    }

    public static void ResetAll()
    {
        spaceFrame = -1;
        enterFrame = -1;
    }
}

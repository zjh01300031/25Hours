using UnityEngine;

/// <summary>
/// 玩家走路动画：站着时用第一帧，移动时按 fps 循环 Resources/Player/walk_* 。
/// AppBoot 在启动时自动挂到玩家的「图」上，不需要手动摆预制体。
/// </summary>
[DisallowMultipleComponent]
public class PlayerAnim : MonoBehaviour
{
    public SpriteRenderer target;
    public Sprite[] frames;
    public float fps = 9f;
    public float moveThreshold = 0.05f;

    Rigidbody2D body;
    int index;
    float timer;

    void Start()
    {
        if (target == null) target = GetComponent<SpriteRenderer>();
        if (body == null) body = GetComponentInParent<Rigidbody2D>();

        if (frames == null || frames.Length == 0)
        {
            var all = Resources.LoadAll<Sprite>("Player");
            if (all != null && all.Length > 0)
            {
                System.Array.Sort(all, (a, b) => string.CompareOrdinal(a.name, b.name));
                frames = all;
            }
        }

        if (target != null && (frames != null && frames.Length > 0))
            target.sprite = frames[0];
    }

    void Update()
    {
        if (target == null || frames == null || frames.Length < 2) return;

        float vx = body != null ? body.velocity.x : 0f;
        bool moving = Mathf.Abs(vx) > moveThreshold;

        if (!moving)
        {
            index = 0;
            timer = 0f;
            if (target.sprite != frames[0]) target.sprite = frames[0];
            return;
        }

        timer += Time.deltaTime * fps;
        if (timer >= 1f)
        {
            timer -= 1f;
            index = (index + 1) % frames.Length;
            target.sprite = frames[index];
        }
    }
}

using System;
using UnityEngine;

/// <summary>
/// 按名字播放逐帧动作。主角、伪人和真人共用，动作名与策划案的文件名一致。
/// </summary>
[RequireComponent(typeof(SpriteRenderer))]
public class ActorAnimator : MonoBehaviour
{
    [Serializable]
    public struct Clip
    {
        public string name;
        public Sprite[] frames;
        public float fps;
        public bool loop;
        public float stride; // 走路和跑步：一个循环前进几格，帧数跟着实际走过的距离走，脚不打滑；0 表示按 fps 播放
    }

    [SerializeField] private Clip[] clips;
    [SerializeField] private string playOnStart;

    private SpriteRenderer spriteRenderer;
    private int current = -1;
    private float time;
    private bool scrubbing;
    private Vector2 lastPosition;

    public SpriteRenderer Renderer => spriteRenderer ? spriteRenderer : spriteRenderer = GetComponent<SpriteRenderer>();
    public string Current => current < 0 ? "" : clips[current].name;
    public bool Finished => current < 0 || (!clips[current].loop && time * clips[current].fps >= clips[current].frames.Length);

    private void OnEnable()
    {
        if (current < 0 && !string.IsNullOrEmpty(playOnStart)) Play(playOnStart);
    }

    public bool Has(string clip) => Find(clip) >= 0;

    public void Play(string clip, bool restart = false)
    {
        int index = Find(clip);
        if (index < 0) return;
        if (index != current || restart) time = 0f;
        current = index;
        scrubbing = false;
        Show();
    }

    /// <summary>按进度（0 到 1）显示，动画长度跟着逻辑时间走。</summary>
    public void Scrub(string clip, float progress)
    {
        int index = Find(clip);
        if (index < 0) return;
        current = index;
        scrubbing = true;
        Sprite[] frames = clips[index].frames;
        Renderer.sprite = frames[Mathf.Clamp((int)(progress * frames.Length), 0, frames.Length - 1)];
    }

    public Clip GetClip(string clip)
    {
        int index = Find(clip);
        return index < 0 ? default : clips[index];
    }

    private void Update()
    {
        Vector2 position = transform.position;
        float moved = (position - lastPosition).magnitude;
        lastPosition = position;
        if (current < 0 || scrubbing) return;

        Clip clip = clips[current];
        float step = Time.deltaTime;
        // 被墙挡住时也慢慢动，不会定在半步上；传送时不跳帧。
        if (clip.stride > 0f) step = Mathf.Clamp(moved / clip.stride * clip.frames.Length / clip.fps, step * 0.3f, step * 2.5f);
        time += step;
        Show();
    }

    private void Show()
    {
        Clip clip = clips[current];
        if (clip.frames.Length == 0) return;
        int frame = (int)(time * clip.fps);
        Renderer.sprite = clip.frames[clip.loop ? frame % clip.frames.Length : Mathf.Min(frame, clip.frames.Length - 1)];
    }

    private int Find(string clip)
    {
        for (int i = 0; i < clips.Length; i++)
        {
            if (clips[i].name == clip) return i;
        }
        return -1;
    }
}

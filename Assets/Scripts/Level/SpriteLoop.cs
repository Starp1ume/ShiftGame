using UnityEngine;

/// <summary>
/// 逐帧播放一组 Sprite；不循环时播完自动销毁。
/// </summary>
[RequireComponent(typeof(SpriteRenderer))]
public class SpriteLoop : MonoBehaviour
{
    [SerializeField] private Sprite[] frames;
    [SerializeField] private float framesPerSecond = 6f;
    [SerializeField] private bool loop = true;

    private SpriteRenderer spriteRenderer;
    private float time;

    private void Awake() => spriteRenderer = GetComponent<SpriteRenderer>();

    public void PlayOnce(Sprite[] newFrames, float fps)
    {
        frames = newFrames;
        framesPerSecond = fps;
        loop = false;
        time = 0f;
        spriteRenderer.sprite = frames[0];
    }

    private void Update()
    {
        if (frames == null || frames.Length == 0) return;

        time += Time.deltaTime;
        int index = (int)(time * framesPerSecond);

        if (!loop && index >= frames.Length)
        {
            Destroy(gameObject);
            return;
        }
        spriteRenderer.sprite = frames[index % frames.Length];
    }
}

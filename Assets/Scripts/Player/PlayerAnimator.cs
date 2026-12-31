using UnityEngine;

/// <summary>
/// 根据玩家状态播放待机、跑、跳、切换动画，死亡时在原地留下一次性特效。
/// </summary>
[RequireComponent(typeof(SpriteRenderer), typeof(PlayerController), typeof(Rigidbody2D))]
public class PlayerAnimator : MonoBehaviour
{
    [SerializeField] private Sprite[] idle, run, jump, shift, death;
    [SerializeField] private float idleFps = 6f, runFps = 12f, shiftFps = 16f, deathFps = 10f;

    private SpriteRenderer spriteRenderer;
    private PlayerController controller;
    private Rigidbody2D body;
    private GameManager manager;

    private Sprite[] current;
    private float time;
    private float shiftLeft;

    private void Awake()
    {
        spriteRenderer = GetComponent<SpriteRenderer>();
        controller = GetComponent<PlayerController>();
        body = GetComponent<Rigidbody2D>();
    }

    private void Start()
    {
        manager = GameManager.Current;
        if (manager == null) return;
        manager.Phase.OnWorldSwitched += PlayShift;
        manager.OnPlayerDied += PlayDeath;
    }

    private void OnDestroy()
    {
        if (manager == null) return;
        if (manager.Phase) manager.Phase.OnWorldSwitched -= PlayShift;
        manager.OnPlayerDied -= PlayDeath;
    }

    private void Update()
    {
        float move = controller.MoveInput;
        if (move != 0f) spriteRenderer.flipX = move < 0f;

        if (shiftLeft > 0f)
        {
            shiftLeft -= Time.deltaTime;
            Play(shift, shiftFps);
        }
        else if (!controller.IsOnGround)
        {
            // 起跳、滞空、下落各一帧，按竖直速度选。
            float speed = body.linearVelocityY;
            current = jump;
            spriteRenderer.sprite = jump[speed > 4f ? 0 : (speed > -4f ? 1 : 2)];
        }
        else if (move != 0f)
        {
            Play(run, runFps);
        }
        else
        {
            Play(idle, idleFps);
        }
    }

    private void Play(Sprite[] clip, float fps)
    {
        if (current != clip)
        {
            current = clip;
            time = 0f;
        }
        spriteRenderer.sprite = clip[(int)(time * fps) % clip.Length];
        time += Time.deltaTime;
    }

    private void PlayShift(WorldPhase phase)
    {
        shiftLeft = shift.Length / shiftFps;
        current = null;
    }

    private void PlayDeath(Vector2 position)
    {
        var effect = new GameObject("Death Effect", typeof(SpriteRenderer), typeof(SpriteLoop));
        effect.transform.position = position;

        var effectRenderer = effect.GetComponent<SpriteRenderer>();
        effectRenderer.sharedMaterial = spriteRenderer.sharedMaterial;
        effectRenderer.sortingOrder = spriteRenderer.sortingOrder;
        effectRenderer.flipX = spriteRenderer.flipX;
        effect.GetComponent<SpriteLoop>().PlayOnce(death, deathFps);
    }
}

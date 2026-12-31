using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 场景里的伪人：把 MimicBrain 的规则接到物理、动作和声音上。
/// 不放进暖/冷世界，两个世界里是同一个。
/// </summary>
public class Mimic : MonoBehaviour, IMimicTerrain
{
    private static readonly List<Mimic> All = new List<Mimic>();

    [SerializeField] private MimicSpec spec;
    [SerializeField] private float patrolLeft, patrolRight; // 相对出生点的活动范围
    [SerializeField] private bool faceLeft;
    [SerializeField] private float tellInterval = 4f; // 每隔几秒露一次破绽
    [SerializeField] private LayerMask groundLayer;

    [Header("表现")]
    [SerializeField] private ActorAnimator body;
    [SerializeField] private AudioSource speaker;
    [SerializeField] private AudioClip tell, reveal, attack, disguise;

    private MimicSpec active;
    private MimicMemory memory;
    private Vector2 home;
    private float tellLeft, visualY;
    private GameManager manager;

    public MimicMemory Memory => memory;
    public MimicSpec Spec => spec;

    /// <summary>主角附近有没有伪人，用来切换紧张待机。</summary>
    public static bool AnyWithin(Vector2 point, float distance)
    {
        foreach (Mimic mimic in All)
        {
            if (Vector2.Distance(point, new Vector2(mimic.memory.x, mimic.memory.y)) <= distance) return true;
        }
        return false;
    }

    private void Awake()
    {
        home = transform.position;
        ResetState();
    }

    private void OnEnable() => All.Add(this);
    private void OnDisable() => All.Remove(this);

    private void Start()
    {
        manager = GameManager.Current;
        manager.OnPlayerRespawned += ResetState;
    }

    private void OnDestroy()
    {
        if (manager) manager.OnPlayerRespawned -= ResetState;
    }

    private void ResetState()
    {
        active = SaveData.Assist ? spec.WithAssist() : spec;
        memory = new MimicMemory { x = home.x, y = home.y, facing = faceLeft ? -1 : 1 };
        tellLeft = tellInterval;
        visualY = home.y;
    }

    private void FixedUpdate()
    {
        if (manager.IsDead) return;

        Vector2 player = manager.Player.Body.position; // 主角轴心在脚底中点
        if (Mathf.Abs(home.x - player.x) > MimicBrain.WakeDistance) return;
        bool warm = manager.Phase.CurrentPhase == WorldPhase.Warm;
        MimicState before = memory.state;

        MimicBrain.Step(ref memory, active, home.x + patrolLeft, home.x + patrolRight,
            player.x, player.y, warm, Time.fixedDeltaTime, this);

        if (memory.state != before) PlayStateSound(memory.state);
        if (MimicBrain.Catches(memory, active, player.x, player.y)) manager.Kill(DeathCause.Caught);
    }

    private void Update()
    {
        // 上下台阶时画面跟得慢一点，不跳动。
        visualY = Mathf.MoveTowards(visualY, memory.y, 6f * Time.deltaTime);
        transform.position = new Vector3(memory.x, visualY, transform.position.z);
        body.Renderer.flipX = memory.facing < 0;

        switch (memory.state)
        {
            case MimicState.Disguised: PlayDisguised(); break;
            case MimicState.Reveal: body.Scrub("Reveal", memory.timer / active.revealTime); break;
            case MimicState.Hunt: body.Play("Move"); break;
            case MimicState.Windup: body.Scrub("Attack", 0.6f * memory.timer / active.windup); break;
            case MimicState.Strike: body.Scrub("Attack", 0.8f); break;
            case MimicState.Recover: body.Scrub("Attack", 0.95f); break;
            case MimicState.Disguise:
                // 动作播完后保持人形，等计时结束。
                body.Play("Disguise");
                break;
        }
    }

    private void PlayDisguised()
    {
        tellLeft -= Time.deltaTime;
        if (tellLeft <= 0f)
        {
            tellLeft = tellInterval;
            body.Play("Tell", true);
            Sound(tell);
        }
        if (body.Current == "Tell" && !body.Finished) return;
        body.Play(active.walkSpeed > 0f && patrolRight > patrolLeft ? "Walk" : "Idle");
    }

    private void PlayStateSound(MimicState state)
    {
        switch (state)
        {
            case MimicState.Reveal: Sound(reveal); break;
            case MimicState.Windup: Sound(attack); break;
            case MimicState.Disguise: Sound(disguise); break;
        }
    }

    private void Sound(AudioClip clip)
    {
        if (clip && speaker) speaker.PlayOneShot(clip);
    }

    bool IMimicTerrain.FindGround(float x, float feetY, float above, out float groundY)
    {
        RaycastHit2D hit = Physics2D.Raycast(new Vector2(x, feetY + above), Vector2.down, above + 1.2f, groundLayer);
        groundY = hit.point.y;
        return hit && hit.distance > 0f; // 起点在墙里时距离为 0
    }

    float IMimicTerrain.FreeDistance(float x, float y, int direction, float max)
    {
        RaycastHit2D hit = Physics2D.Raycast(new Vector2(x, y), new Vector2(direction, 0f), max, groundLayer);
        return hit ? hit.distance : max;
    }

    private void OnDrawGizmosSelected()
    {
        Vector3 center = Application.isPlaying ? (Vector3)home : transform.position;
        Gizmos.color = Color.yellow;
        Gizmos.DrawLine(center + Vector3.right * patrolLeft, center + Vector3.right * patrolRight);
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, spec.revealCold);
    }
}

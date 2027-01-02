using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 场景里的伪人：把 MimicBrain 的规则接到物理、机关和声音上。画面在 MimicView 里。
/// 不放进暖/冷世界，两个世界里是同一个。
/// </summary>
[DefaultExecutionOrder(20)] // 在主角和 PlayerTrace 之后
public class Mimic : MonoBehaviour, IMimicTerrain
{
    private static readonly List<Mimic> All = new List<Mimic>();

    [SerializeField] private MimicSpec spec;
    [SerializeField] private float patrolLeft, patrolRight; // 相对出生点的活动范围
    [SerializeField] private bool faceLeft;
    [SerializeField] private LayerMask groundLayer;

    [Header("声音")]
    [SerializeField] private AudioSource speaker;
    [SerializeField] private AudioClip tell, reveal, attack, disguise, burn;

    private MimicSpec active;
    private MimicMemory memory;
    private Vector2 home;
    private GameManager manager;

    public MimicMemory Memory => memory;
    public MimicSpec Spec => spec;
    public MimicSpec ActiveSpec => active;
    public bool Patrols => active.walkSpeed > 0f && patrolRight > patrolLeft;

    /// <summary>主角附近有没有伪人，用来切换紧张待机。</summary>
    public static bool AnyWithin(Vector2 point, float distance)
    {
        foreach (Mimic mimic in All)
        {
            if (mimic.memory.state != MimicState.Burned && Vector2.Distance(point, new Vector2(mimic.memory.x, mimic.memory.y)) <= distance) return true;
        }
        return false;
    }

    /// <summary>主角附近有没有已经现形、会抓人的伪人。</summary>
    public static bool AnyThreat(Vector2 point, float distance)
    {
        foreach (Mimic mimic in All)
        {
            if (mimic.spec.kind != MimicKind.Follower && mimic.memory.Exposed && Vector2.Distance(point, new Vector2(mimic.memory.x, mimic.memory.y)) <= distance) return true;
        }
        return false;
    }

    /// <summary>有没有伪人的脚踩在给定范围里。</summary>
    public static bool AnyStanding(Func<Vector2, bool> area)
    {
        foreach (Mimic mimic in All)
        {
            if (mimic.memory.state != MimicState.Burned && area(new Vector2(mimic.memory.x, mimic.memory.y))) return true;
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
        before = home;
        if (TryGetComponent(out MimicView view)) view.Snap();
    }

    /// <summary>画面上的位置：在前后两个物理帧之间取中间值，走路不会一顿一顿。</summary>
    public Vector2 Shown => Vector2.Lerp(before, new Vector2(memory.x, memory.y), (Time.time - Time.fixedTime) / Time.fixedDeltaTime);
    private Vector2 before;

    private void FixedUpdate()
    {
        before = new Vector2(memory.x, memory.y);
        if (manager.IsDead) return;

        Vector2 player = manager.Player.Body.position; // 主角轴心在脚底中点
        if (MimicBrain.Asleep(active, home.x, player.x)) return;

        var senses = new MimicSenses
        {
            x = player.x, feet = player.y, facing = manager.Player.Facing,
            warm = manager.Phase.CurrentPhase == WorldPhase.Warm,
            noise = PlayerTrace.Current.Noise,
            lit = memory.state != MimicState.Burned && active.kind < MimicKind.Zero
                && UVLamp.AnyLights(new Vector2(memory.x, memory.y + Mathf.Min(0.9f, active.height * 0.5f)))
        };
        if (active.kind == MimicKind.Echo && PlayerTrace.Current.TryGetTrail(out Vector2 trail))
        {
            senses.hasTrail = true;
            senses.trailX = trail.x;
            senses.trailFeet = trail.y;
        }

        MimicState last = memory.state;
        bool exposed = memory.Exposed;
        MimicBrain.Step(ref memory, active, home.x + patrolLeft, home.x + patrolRight, senses, Time.fixedDeltaTime, this);

        if (memory.state != last) PlayStateSound(memory.state);
        if (memory.Exposed && !exposed) Record();
        if (MimicBrain.Slams(memory, active)) WeakWall.Shake(memory.x - active.strikeRange, memory.x + active.strikeRange);
        if (MimicBrain.Catches(memory, active, player.x, player.y)) manager.Kill(DeathCause.Caught);
    }

    public bool InsideGround(Vector2 point) => Physics2D.OverlapPoint(point, groundLayer);

    public void PlayTell() => Sound(tell);

    // 第一次看到它现形，图鉴就多一页。
    private void Record()
    {
        MimicKind kind = spec.kind == MimicKind.ZeroClimb ? MimicKind.Zero : spec.kind;
        if (kind != MimicKind.Follower && SaveData.Meet(kind) && StoryUI.Current) StoryUI.Current.ShowNote("图鉴已更新", 3f);
    }

    private void PlayStateSound(MimicState state)
    {
        switch (state)
        {
            case MimicState.Reveal: Sound(reveal); break;
            case MimicState.Windup: Sound(attack); break;
            case MimicState.Disguise: Sound(disguise); break;
            case MimicState.Burned: Sound(burn); break;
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

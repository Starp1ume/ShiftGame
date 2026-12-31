using UnityEngine;

/// <summary>
/// 记录主角留给伪人的线索：最近 2 秒走过的位置（回声用）和这一帧发出的声音（聆听者用）。
/// </summary>
[DefaultExecutionOrder(10)] // 在 PlayerController 之后、伪人之前
[RequireComponent(typeof(PlayerController))]
public class PlayerTrace : MonoBehaviour
{
    public static PlayerTrace Current { get; private set; }

    private readonly Vector2[] trail = new Vector2[MimicBrain.TrailTicks + 1];
    private int recorded;
    private float pendingNoise;
    private PlayerController player;
    private GameManager manager;

    /// <summary>这一物理帧的声音能传多远，0 为无声。</summary>
    public float Noise { get; private set; }

    private void Awake()
    {
        Current = this;
        player = GetComponent<PlayerController>();
    }

    private void Start()
    {
        manager = GameManager.Current;
        player.OnLanded += OnLanded;
        manager.Phase.OnWorldSwitched += OnShift;
        manager.OnPlayerRespawned += ResetTrail;
    }

    private void OnDestroy()
    {
        if (Current == this) Current = null;
        if (!manager) return;
        if (manager.Phase) manager.Phase.OnWorldSwitched -= OnShift;
        manager.OnPlayerRespawned -= ResetTrail;
    }

    private void FixedUpdate()
    {
        if (manager.IsDead) return;
        Noise = pendingNoise;
        pendingNoise = 0f;
        trail[recorded++ % trail.Length] = player.Body.position;
    }

    /// <summary>2 秒前的位置；进关或重生不满 2 秒时没有。</summary>
    public bool TryGetTrail(out Vector2 position)
    {
        position = recorded < trail.Length ? default : trail[recorded % trail.Length];
        return recorded >= trail.Length;
    }

    private void OnLanded(float height)
    {
        if (height >= MimicBrain.NoisyFall) pendingNoise = Mathf.Max(pendingNoise, MimicBrain.LandNoise);
    }

    private void OnShift(WorldPhase phase) => pendingNoise = MimicBrain.ShiftNoise;

    private void ResetTrail()
    {
        recorded = 0;
        pendingNoise = Noise = 0f;
    }
}

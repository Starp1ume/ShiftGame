using System;
using UnityEngine;

public enum GroundSurface { Dirt, Concrete, Tile, Wood, Metal }

/// <summary>
/// 新版主角的声音：按地面材质的脚步、跳跃落地、切换世界、死亡和随感染变化的呼吸。
/// </summary>
[RequireComponent(typeof(PlayerController))]
public class PlayerAudio : MonoBehaviour
{
    [Serializable]
    public struct Steps
    {
        public AudioClip[] clips;
    }

    [SerializeField] private Steps[] steps; // 顺序与 GroundSurface 一致
    [SerializeField] private AudioClip[] jumps, softLandings, hardLandings;
    [SerializeField] private AudioClip toWarm, toCold, shiftFail, interact, caught, spiked, burned;
    [SerializeField] private AudioClip breath; // 每章按感染程度换一条
    [SerializeField] private float stride = 1.25f; // 每一步走几格
    [SerializeField] private float hardLandHeight = 3f;
    [SerializeField] private LayerMask groundLayer;

    private PlayerController player;
    private GameManager manager;
    private AudioSource speaker, breathing;
    private float walked, effort;
    private int lastStep = -1, lastJump = -1, lastSoft = -1, lastHard = -1;

    private void Awake()
    {
        player = GetComponent<PlayerController>();
        speaker = Sound.Add(gameObject, null, false, 0.8f);
        breathing = Sound.Add(gameObject, breath, true, 0f);
        if (breath) breathing.Play();
    }

    private void Start()
    {
        manager = GameManager.Current;
        manager.Phase.OnWorldSwitched += OnShift;
        manager.Phase.OnSwitchFailed += OnShiftFail;
        manager.OnPlayerDied += OnDied;
        player.OnJumped += OnJumped;
        player.OnLanded += OnLanded;
    }

    private void OnDestroy()
    {
        if (!manager) return;
        manager.OnPlayerDied -= OnDied;
        if (!manager.Phase) return;
        manager.Phase.OnWorldSwitched -= OnShift;
        manager.Phase.OnSwitchFailed -= OnShiftFail;
    }

    private void FixedUpdate()
    {
        if (manager.IsDead) return;
        float speed = Mathf.Abs(player.Body.linearVelocityX);
        bool running = player.IsOnGround && player.PlungeSpeed <= 0f && speed > 0.2f;
        walked = running ? walked + speed * Time.fixedDeltaTime : stride * 0.6f; // 起步很快就有第一声
        if (walked < stride) return;
        walked -= stride;
        int surface = (int)SurfaceBelow();
        if (surface < steps.Length) Play(Sound.Pick(steps[surface].clips, ref lastStep), 0.6f);
    }

    private void Update()
    {
        // 跑动和靠近伪人时喘得更重，站一会儿慢慢平复
        bool tense = player.MoveInput != 0f || !player.IsOnGround;
        effort = Mathf.MoveTowards(effort, tense ? 1f : 0f, Time.deltaTime / (tense ? 8f : 4f));
        breathing.volume = manager.IsDead ? 0f : Mathf.Lerp(0.12f, 0.45f, effort);
    }

    public void PlayInteract() => Play(interact, 0.8f);

    private GroundSurface SurfaceBelow()
    {
        RaycastHit2D hit = Physics2D.Raycast(player.Body.position + Vector2.up * 0.2f, Vector2.down, 0.6f, groundLayer);
        var tiles = hit ? hit.collider.GetComponentInParent<WorldTiles>() : null;
        return tiles ? tiles.Surface : GroundSurface.Metal; // 升降台等机关都是金属
    }

    private void OnJumped() => Play(Sound.Pick(jumps, ref lastJump), 0.7f);

    private void OnLanded(float height)
    {
        if (height < 0.2f) return;
        if (height > hardLandHeight) Play(Sound.Pick(hardLandings, ref lastHard), 0.9f);
        else Play(Sound.Pick(softLandings, ref lastSoft), 0.7f);
    }

    private void OnShift(WorldPhase phase) => Play(phase == WorldPhase.Warm ? toWarm : toCold, 0.9f);

    private void OnShiftFail() => Play(shiftFail, 0.8f);

    private void OnDied(Vector2 position) =>
        Play(manager.LastCause == DeathCause.Caught ? caught : manager.LastCause == DeathCause.Burn ? burned : spiked, 1f);

    private void Play(AudioClip clip, float volume)
    {
        if (clip) speaker.PlayOneShot(clip, volume);
    }
}

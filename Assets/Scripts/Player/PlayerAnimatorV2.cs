using UnityEngine;

/// <summary>
/// 新版主角的动作选择。动作名与策划案“主角动作清单”的文件名一致。
/// </summary>
[RequireComponent(typeof(ActorAnimator), typeof(PlayerController))]
public class PlayerAnimatorV2 : MonoBehaviour
{
    [SerializeField] private string variant = "_Human"; // 感染阶段：_Human、_Steady、_Mimic
    [SerializeField] private bool noJacket; // 1-1 捡到夹克之前
    [SerializeField] private float tenseDistance = 5f;
    [SerializeField] private float hardLandHeight = 3f;

    private ActorAnimator actor;
    private PlayerController player;
    private GameManager manager;

    private string oneShot;
    private bool cancelOnMove;
    private float lastMove, idleTime;
    private bool facingLeft;
    private FuseCarrier carrier;

    private bool Carrying => carrier && carrier.IsCarrying;

    private void Awake()
    {
        actor = GetComponent<ActorAnimator>();
        player = GetComponent<PlayerController>();
        carrier = GetComponent<FuseCarrier>();
    }

    private void Start()
    {
        manager = GameManager.Current;
        manager.Phase.OnWorldSwitched += OnShift;
        manager.Phase.OnSwitchFailed += OnShiftFail;
        manager.OnPlayerDied += OnDied;
        manager.OnPlayerRespawned += OnRespawned;
        player.OnLanded += OnLanded;
        player.OnJumped += OnJumped;
    }

    private void OnDestroy()
    {
        if (!manager) return;
        if (manager.Phase)
        {
            manager.Phase.OnWorldSwitched -= OnShift;
            manager.Phase.OnSwitchFailed -= OnShiftFail;
        }
        manager.OnPlayerDied -= OnDied;
        manager.OnPlayerRespawned -= OnRespawned;
    }

    public void PutOnJacket() => noJacket = false;

    /// <summary>剧情动作，例如 Interact、Inspect。</summary>
    public void PlayOnce(string clip, bool canCancel = true) => Begin(clip, canCancel);

    private void Update()
    {
        float move = player.MoveInput;
        if (move != 0f && move < 0f != facingLeft)
        {
            facingLeft = move < 0f;
            if (lastMove != 0f && player.IsOnGround && !Carrying) Begin("Turn" + variant, false);
        }
        actor.Renderer.flipX = facingLeft;

        if (oneShot != null && (actor.Finished || (cancelOnMove && move != 0f))) oneShot = null;

        if (player.PlungeSpeed > 0f) UpdatePlunge(move);
        else if (!player.IsOnGround) UpdateAir();
        else if (Carrying && oneShot == null) Show(move != 0f ? "FuseRun" : "FuseIdle");
        else if (move != 0f) UpdateRun();
        else UpdateIdle();
        lastMove = move;
    }

    private void UpdatePlunge(float move)
    {
        if (oneShot == null) Show(move != 0f ? "PlungeSteer" : "Plunge");
    }

    private void UpdateAir()
    {
        idleTime = 0f;
        if (oneShot != null) return;
        float speed = player.Body.linearVelocityY;
        Show(speed > 4f ? "Rise" : speed > -4f ? "Apex" : "Fall");
    }

    private void UpdateRun()
    {
        idleTime = 0f;
        if (lastMove == 0f && oneShot == null) Begin("RunStart" + variant, false);
        if (oneShot == null) Show((player.SpeedScale < 0.7f ? "Walk" : "Run") + variant);
    }

    private void UpdateIdle()
    {
        if (lastMove != 0f && oneShot == null) Begin("RunStop" + variant, true);
        if (oneShot != null) return;

        if (Mimic.AnyWithin(player.Body.position, tenseDistance))
        {
            idleTime = 0f;
            Show("IdleTense");
            return;
        }
        idleTime += Time.deltaTime;
        if (idleTime > 8f)
        {
            idleTime = 0f;
            Begin("CheckWrist", true);
        }
        else
        {
            Show("Idle" + variant);
        }
    }

    // 没穿夹克时只有一部分动作，缺的用最接近的代替。
    private string Resolve(string clip)
    {
        if (!noJacket) return clip;
        string bare = "NoJacket/" + clip.Replace(variant, "");
        if (actor.Has(bare)) return bare;
        return clip.StartsWith("Run") ? "NoJacket/Run" : clip == "Shift" ? clip : null;
    }

    private void Show(string clip) => actor.Play(Resolve(clip) ?? "NoJacket/Idle");

    private void Begin(string clip, bool canCancel)
    {
        clip = Resolve(clip);
        if (clip == null || !actor.Has(clip) || actor.GetClip(clip).loop) return;
        oneShot = clip;
        cancelOnMove = canCancel;
        actor.Play(clip, true);
    }

    private void OnJumped() => Begin("JumpStart", false);
    // 这两个是站姿，只在地面站定时播放；跑动、空中和坠落时靠画面闪色和声音提示。
    private void OnShift(WorldPhase phase)
    {
        if (player.IsOnGround && player.PlungeSpeed <= 0f) Begin("Shift", true);
    }

    private void OnShiftFail()
    {
        if (player.IsOnGround && player.PlungeSpeed <= 0f) Begin("ShiftFail", true);
    }

    private void OnLanded(float height) => Begin(height > hardLandHeight ? "LandHard" : "LandSoft", true);

    private void OnDied(Vector2 position)
    {
        ActorAnimator.Clip clip = actor.GetClip(manager.LastCause switch
        {
            DeathCause.Caught => "DeathCaught",
            DeathCause.Burn => "DeathBurn",
            _ => "DeathSpike"
        });
        actor.Renderer.enabled = false;
        if (clip.frames == null) return;

        var effect = new GameObject("Death Effect", typeof(SpriteRenderer), typeof(SpriteLoop));
        effect.transform.position = position;
        var effectRenderer = effect.GetComponent<SpriteRenderer>();
        effectRenderer.sharedMaterial = actor.Renderer.sharedMaterial;
        effectRenderer.sortingOrder = actor.Renderer.sortingOrder;
        effectRenderer.flipX = facingLeft;
        effect.GetComponent<SpriteLoop>().PlayOnce(clip.frames, clip.fps);
    }

    private void OnRespawned()
    {
        oneShot = null;
        actor.Renderer.enabled = true;
    }
}

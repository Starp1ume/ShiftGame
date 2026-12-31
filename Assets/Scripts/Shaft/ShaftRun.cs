using UnityEngine;

/// <summary>
/// 5-4 日核竖井：主角越过井口后一坠到底，速度由深度决定。镜头随速度拉远，风声随速度变大。
/// 这个物体放在井口左上角。
/// </summary>
[DefaultExecutionOrder(-10)] // 先算好速度，再轮到 PlayerController
public class ShaftRun : MonoBehaviour
{
    [SerializeField] private float width = 9f;
    [SerializeField] private CameraFollow follow;
    [SerializeField] private AudioSource wind;

    private ShaftObstacle[] obstacles;
    private GameManager manager;
    private bool falling;

    private const float NearSize = 5f, FarSize = 8f; // 画面高度的一半：10 格到 16 格

    private void Awake() => obstacles = GetComponentsInChildren<ShaftObstacle>();

    private void Start()
    {
        manager = GameManager.Current;
        manager.OnPlayerRespawned += OnRespawned;
        foreach (ShaftObstacle obstacle in obstacles) obstacle.SetTimeLeft(float.MaxValue, WorldPhase.Cold);
    }

    private void OnDestroy()
    {
        if (manager) manager.OnPlayerRespawned -= OnRespawned;
    }

    private void FixedUpdate()
    {
        if (manager.IsDead) return;

        Vector2 player = manager.Player.Body.position; // 主角轴心在脚底中点
        float depth = transform.position.y - player.y;
        bool inside = depth > 0.1f && player.x > transform.position.x && player.x < transform.position.x + width;
        if (inside != falling) SetFalling(inside);
        if (!falling) return;

        UpdateSpeed(depth);

        WorldPhase phase = manager.Phase.CurrentPhase;
        var body = new Rect(player.x - MimicBrain.PlayerHalfWidth, player.y, 2f * MimicBrain.PlayerHalfWidth, MimicBrain.PlayerHeight);
        foreach (ShaftObstacle obstacle in obstacles)
        {
            obstacle.SetTimeLeft(ShaftMath.TimeTo(depth, transform.position.y - obstacle.TopY), phase);
            if (obstacle.Hits(body, phase))
            {
                manager.Kill(obstacle.IsArm ? DeathCause.Caught : DeathCause.Spike);
                return;
            }
        }
    }

    private void Update()
    {
        if (!wind) return;
        float target = falling ? Mathf.InverseLerp(0f, ShaftMath.EndSpeed, manager.Player.PlungeSpeed) : 0f;
        wind.volume = Mathf.MoveTowards(wind.volume, target * 0.8f, Time.deltaTime * 2f);
        wind.pitch = 0.8f + target * 0.7f;
    }

    private void UpdateSpeed(float depth)
    {
        float speed = ShaftMath.SpeedAt(depth);
        manager.Player.SetPlunge(speed, ShaftMath.SteerSpeed);

        // 主角保持在画面上方，下面留出反应时间。
        float size = Mathf.Lerp(NearSize, FarSize, Mathf.InverseLerp(ShaftMath.StartSpeed, ShaftMath.EndSpeed, speed));
        follow.SetView(size, new Vector2(0f, -0.5f * size - 1.5f));
    }

    private void SetFalling(bool on)
    {
        falling = on;
        follow.SetShaftMode(on, transform.position.x + width * 0.5f);
        if (!on) manager.Player.SetPlunge(0f, 0f);
    }

    private void OnRespawned()
    {
        // 在光环重生时，直接按当前深度的速度继续坠落。
        float depth = transform.position.y - manager.Player.Body.position.y;
        SetFalling(depth > 0.1f);
        if (falling) UpdateSpeed(depth);
        follow.Snap();
    }
}

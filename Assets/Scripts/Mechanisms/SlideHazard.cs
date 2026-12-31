using UnityEngine;

/// <summary>来回滑动、碰到就死的机关，例如手术区头顶的担架。节奏从主角第一次走近时开始。</summary>
public class SlideHazard : MonoBehaviour
{
    [SerializeField] private Vector2 size = new Vector2(2f, 0.6f); // 从左下角算起
    [SerializeField] private float amplitude = 3f, period = 2.4f;

    private GameManager manager;
    private float homeX;
    private int ticks = -1;

    private void Awake() => homeX = transform.position.x;

    private void Start()
    {
        manager = GameManager.Current;
        manager.OnPlayerRespawned += ResetState;
    }

    private void OnDestroy()
    {
        if (manager) manager.OnPlayerRespawned -= ResetState;
    }

    private void FixedUpdate()
    {
        if (manager.IsDead) return;
        Vector2 player = manager.Player.Body.position;
        if (ticks >= 0) ticks++;
        else if (Mathf.Abs(homeX - player.x) < MechanismMath.WakeDistance) ticks = 0;

        float x = homeX + MechanismMath.SlideOffset(amplitude, period, Mathf.Max(0, ticks) * Time.fixedDeltaTime), y = transform.position.y;
        transform.position = new Vector3(x, y, 0f);
        if (player.x + MimicBrain.PlayerHalfWidth > x && player.x - MimicBrain.PlayerHalfWidth < x + size.x
            && player.y < y + size.y && player.y + MimicBrain.PlayerHeight > y) manager.Kill(DeathCause.Spike);
    }

    private void ResetState() => ticks = -1;
}

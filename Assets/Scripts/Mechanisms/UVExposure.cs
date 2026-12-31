using UnityEngine;

/// <summary>
/// 紫外灯照在主角身上的后果，挂在主角上。limit 是照死需要的秒数，逐章缩短；0 表示没有反应。
/// </summary>
[DefaultExecutionOrder(15)]
public class UVExposure : MonoBehaviour
{
    [SerializeField] private float limit;
    [SerializeField] private AudioClip burnSound;
    [SerializeField] private Color burning = new Color(1f, 0.62f, 0.5f);

    private GameManager manager;
    private SpriteRenderer view;
    private float time, burnLeft;

    /// <summary>0 没事，1 烧死。</summary>
    public float Progress => limit > 0f ? time / limit : 0f;

    private void Start()
    {
        manager = GameManager.Current;
        view = GetComponent<SpriteRenderer>();
        manager.OnPlayerRespawned += ResetState;
    }

    private void OnDestroy()
    {
        if (manager) manager.OnPlayerRespawned -= ResetState;
    }

    private void FixedUpdate()
    {
        if (limit <= 0f || manager.IsDead) return;
        Vector2 center = manager.Player.Body.position + Vector2.up * (MimicBrain.PlayerHeight * 0.5f);
        bool lit = UVLamp.AnyLights(center);
        // 一直照着时每 0.6 秒响一次，时长和音效相同
        burnLeft -= Time.fixedDeltaTime;
        if (lit && burnLeft <= 0f)
        {
            burnLeft = 0.6f;
            manager.PlayClip(burnSound);
        }
        time = MechanismMath.Expose(time, lit, Time.fixedDeltaTime);
        if (time >= limit) manager.Kill(DeathCause.Burn);
    }

    private void Update()
    {
        if (limit <= 0f) return;
        // 占位表现：越接近烧死，身体越亮，闪得越快。
        float flicker = 0.75f + 0.25f * Mathf.Sin(Time.time * (10f + 30f * Progress));
        view.color = Color.Lerp(Color.white, burning, Progress * flicker);
    }

    private void ResetState()
    {
        time = 0f;
        view.color = Color.white;
    }
}

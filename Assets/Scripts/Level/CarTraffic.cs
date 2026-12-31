using UnityEngine;

/// <summary>
/// 2-1 的车流：只在暖色世界里撞人，冷色世界里显示成很淡的影子，提醒玩家切过去会遇到车。
/// 物体放在道路左端，车从右往左开。
/// </summary>
public class CarTraffic : MonoBehaviour
{
    [SerializeField] private float length = 30f;
    [SerializeField] private float speed = 9f;
    [SerializeField] private float spacing = 10f;
    [SerializeField] private Vector2 carSize = new Vector2(4f, 1.3f);
    [SerializeField] private SpriteRenderer template;
    [SerializeField] private Sprite[] cars;

    private SpriteRenderer[] views;

    private void Awake()
    {
        views = new SpriteRenderer[Mathf.Max(1, Mathf.FloorToInt(length / spacing))];
        for (int i = 0; i < views.Length; i++)
        {
            views[i] = i == 0 ? template : Instantiate(template, transform);
            views[i].sprite = cars[i % cars.Length];
        }
    }

    // 车头的 x；到左端后回到右端。
    private float Front(int index, float time) =>
        transform.position.x + length - Mathf.Repeat(time * speed + index * length / views.Length, length);

    private void FixedUpdate()
    {
        GameManager manager = GameManager.Current;
        if (manager.IsDead || manager.Phase.CurrentPhase != WorldPhase.Warm) return;

        Vector2 player = manager.Player.Body.position;
        if (player.y > transform.position.y + carSize.y || player.y < transform.position.y - 1f) return;
        for (int i = 0; i < views.Length; i++)
        {
            float front = Front(i, Time.fixedTime);
            float right = Mathf.Min(front + carSize.x, transform.position.x + length);
            if (player.x + 0.3f > front && player.x - 0.3f < right)
            {
                manager.Kill(DeathCause.Spike);
                return;
            }
        }
    }

    private void Update()
    {
        bool warm = GameManager.Current.Phase.CurrentPhase == WorldPhase.Warm;
        for (int i = 0; i < views.Length; i++)
        {
            float x = Front(i, Time.time);
            views[i].transform.position = new Vector3(x + carSize.x * 0.5f, transform.position.y, 0f);
            // 两端淡入淡出，看起来是从隔音墙后面开出来的。
            float edge = Mathf.Min(x - transform.position.x, transform.position.x + length - x - carSize.x);
            float alpha = Mathf.Clamp01((edge + carSize.x) / carSize.x);
            views[i].color = new Color(1f, 1f, 1f, alpha * (warm ? 1f : 0.14f));
        }
    }
}

using UnityEngine;

/// <summary>5-2 升降台：主角站上去就开始上升，中途不停。头顶撞上隔板会被压住，算死亡。</summary>
[RequireComponent(typeof(Rigidbody2D), typeof(BoxCollider2D))]
public class Lift : MonoBehaviour
{
    [SerializeField] private float topY = 30f; // 台面最后停下的高度
    [SerializeField] private float speed = 1.5f;
    [SerializeField] private LayerMask groundLayer;
    [SerializeField] private AudioClip moveSound;

    private Rigidbody2D body;
    private BoxCollider2D box;
    private GameManager manager;
    private Vector2 home;
    private bool moving;

    private void Awake()
    {
        body = GetComponent<Rigidbody2D>();
        box = GetComponent<BoxCollider2D>();
        home = transform.position; // 台面中点
    }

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
        bool riding = Mathf.Abs(player.x - body.position.x) < box.size.x * 0.5f + 0.35f && Mathf.Abs(player.y - body.position.y) < 0.12f;
        if (riding && !moving)
        {
            moving = true;
            manager.PlayClip(moveSound);
        }
        if (!moving) return;

        float y = Mathf.Min(topY, body.position.y + speed * Time.fixedDeltaTime);
        if (riding && Blocked(player)) manager.Kill(DeathCause.Spike);
        else body.MovePosition(new Vector2(home.x, y));
    }

    private bool Blocked(Vector2 player)
    {
        foreach (Collider2D hit in Physics2D.OverlapBoxAll(player + Vector2.up * 0.95f, new Vector2(0.7f, 1.74f), 0f, groundLayer))
        {
            if (hit != box && !hit.isTrigger) return true;
        }
        return false;
    }

    private void ResetState()
    {
        moving = false;
        body.position = home;
        transform.position = home;
    }
}

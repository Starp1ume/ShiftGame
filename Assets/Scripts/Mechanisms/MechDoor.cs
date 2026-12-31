using UnityEngine;

/// <summary>
/// 开关、踏板或配电柜控制的门。逻辑放在两个世界之外，门板放进它所在的世界。
/// </summary>
[DefaultExecutionOrder(30)] // 开关、踏板和伪人都算完之后
public class MechDoor : MonoBehaviour
{
    [SerializeField] private bool startsOpen;
    [SerializeField] private Collider2D panel;
    [SerializeField] private SpriteRenderer view;
    [SerializeField] private Sprite[] frames; // 从关到开
    [SerializeField] private float openSeconds = 0.35f;
    [SerializeField] private AudioClip openSound, closeSound;

    private bool wanted;
    private float shown; // 0 关，1 开
    private GameManager manager;

    /// <summary>门板已经不挡路。</summary>
    public bool IsOpen { get; private set; }
    public Collider2D Panel => panel;

    private void Start()
    {
        manager = GameManager.Current;
        manager.OnPlayerRespawned += ResetState;
        ResetState();
    }

    private void OnDestroy()
    {
        if (manager) manager.OnPlayerRespawned -= ResetState;
    }

    public void Toggle() => SetOpen(!wanted);

    public void SetOpen(bool open)
    {
        if (open == wanted) return;
        wanted = open;
        if (open) Apply(true);
        manager.PlayClip(open ? openSound : closeSound);
    }

    private void FixedUpdate()
    {
        // 主角还站在门里时先不关上。
        if (!wanted && IsOpen && !PlayerInside()) Apply(false);
    }

    private void Update()
    {
        shown = Mathf.MoveTowards(shown, IsOpen ? 1f : 0f, Time.deltaTime / openSeconds);
        view.sprite = frames[Mathf.RoundToInt(shown * (frames.Length - 1))];
    }

    private void ResetState()
    {
        wanted = startsOpen;
        shown = startsOpen ? 1f : 0f;
        Apply(startsOpen);
    }

    private void Apply(bool open)
    {
        IsOpen = open;
        panel.enabled = !open;
    }

    private bool PlayerInside()
    {
        Vector2 feet = manager.Player.Body.position;
        Vector2 center = panel.transform.TransformPoint(panel.offset), half = 0.5f * ((BoxCollider2D)panel).size;
        return Mathf.Abs(feet.x - center.x) < half.x + MimicBrain.PlayerHalfWidth
            && feet.y < center.y + half.y && feet.y + MimicBrain.PlayerHeight > center.y - half.y;
    }
}

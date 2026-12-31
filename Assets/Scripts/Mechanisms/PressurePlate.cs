using UnityEngine;

/// <summary>踏板：主角或伪人站在上面时，连着的门才开着。</summary>
[DefaultExecutionOrder(25)] // 伪人这一帧的位置算好之后
public class PressurePlate : MonoBehaviour
{
    [SerializeField] private float width = 3f; // 从物体位置向右
    [SerializeField] private MechDoor[] doors;
    [SerializeField] private SpriteRenderer view;
    [SerializeField] private Sprite up, down;
    [SerializeField] private AudioClip downSound, upSound;

    private bool pressed;

    private void FixedUpdate()
    {
        GameManager manager = GameManager.Current;
        if (manager.IsDead) return;
        bool now = Covers(manager.Player.Body.position) || Mimic.AnyStanding(Covers);
        if (now == pressed) return;
        pressed = now;
        view.sprite = now ? down : up;
        manager.PlayClip(now ? downSound : upSound);
        foreach (MechDoor door in doors) door.SetOpen(now);
    }

    private bool Covers(Vector2 feet) =>
        feet.x > transform.position.x && feet.x < transform.position.x + width && Mathf.Abs(feet.y - transform.position.y) < 0.2f;
}

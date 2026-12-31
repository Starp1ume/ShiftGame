using UnityEngine;

/// <summary>长颈伸出的脖子和头：颈椎段沿着咬的方向重复拼接，头在最前面。</summary>
[DefaultExecutionOrder(22)]
public class NeckView : MonoBehaviour
{
    [SerializeField] private Mimic owner;
    [SerializeField] private SpriteRenderer neck; // 平铺模式，图块竖直向上
    [SerializeField] private SpriteRenderer head;

    private void LateUpdate()
    {
        MimicMemory m = owner.Memory;
        bool biting = m.state == MimicState.Strike || (m.state == MimicState.Recover && m.reach > 0.05f);
        // 现形后脖子先升高一截，看得出它在找人。
        float length = biting ? m.reach : m.state == MimicState.Hunt || m.state == MimicState.Windup || m.state == MimicState.Recover ? 0.8f : 0f;
        neck.enabled = head.enabled = length > 0f;
        if (length <= 0f) return;

        Vector2 from = new Vector2(m.x, m.y + MimicBrain.NeckBase);
        Vector2 direction = biting || m.state == MimicState.Windup ? new Vector2(m.aimX, m.aimY) : Vector2.up;
        neck.size = new Vector2(neck.size.x, length);
        neck.transform.SetPositionAndRotation(from + direction * (length * 0.5f), Quaternion.FromToRotation(Vector3.up, direction));
        head.transform.position = from + direction * length;
        head.flipX = m.facing < 0;
    }
}

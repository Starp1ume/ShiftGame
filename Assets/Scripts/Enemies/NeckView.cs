using UnityEngine;

/// <summary>长颈伸出的脖子和头：颈椎段沿着咬的方向重复拼接，头在最前面。</summary>
[DefaultExecutionOrder(22)]
public class NeckView : MonoBehaviour
{
    [SerializeField] private Mimic owner;
    [SerializeField] private SpriteRenderer neck; // 平铺模式，图块竖直向上
    [SerializeField] private SpriteRenderer head;

    private const float RestLength = 0.8f, MoveSpeed = 6f, BiteSpeed = 40f, CollarOffset = 0.1f;
    private Vector2 shown; // 头相对颈根的位置

    private void LateUpdate()
    {
        MimicMemory m = owner.Memory;
        bool biting = m.state == MimicState.Strike || (m.state == MimicState.Recover && m.reach > 0.05f);
        bool raised = biting || m.state == MimicState.Hunt || m.state == MimicState.Windup || m.state == MimicState.Recover;
        neck.enabled = head.enabled = raised;
        if (!raised)
        {
            shown = Vector2.up * 0.1f;
            return;
        }

        // 现形后脖子先升高一截，看得出它在找人；咬之前往后仰，再弹出去。
        var aim = new Vector2(m.aimX, m.aimY);
        Vector2 target = Vector2.up * RestLength;
        if (biting) target = aim * Mathf.Max(m.reach, RestLength);
        else if (m.state == MimicState.Windup) target = (Vector2.up - aim * 0.6f).normalized * RestLength;
        shown = Vector2.MoveTowards(shown, target, (biting ? BiteSpeed : MoveSpeed) * Time.deltaTime);

        Vector2 from = new Vector2(owner.Shown.x + CollarOffset * m.facing, owner.Shown.y + MimicBrain.NeckBase - 0.1f); // 从领口里伸出来
        float length = Mathf.Max(0.05f, shown.magnitude);
        Vector2 direction = shown / length;
        neck.size = new Vector2(neck.size.x, length);
        neck.transform.SetPositionAndRotation(from + direction * (length * 0.5f), Quaternion.FromToRotation(Vector3.up, direction));
        head.transform.position = from + direction * length;
        head.flipX = m.facing < 0;
    }
}

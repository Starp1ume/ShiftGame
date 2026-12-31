using UnityEngine;

public enum ShaftObstacleKind { WarmPanel, ColdPanel, BothPanel, ArmFromLeft, ArmFromRight }

/// <summary>
/// 竖井里的一个障碍。隔板提前 0.8 秒闪光，另一个世界的隔板显示成半透明轮廓。
/// </summary>
public class ShaftObstacle : MonoBehaviour
{
    [SerializeField] private ShaftObstacleKind kind;
    [SerializeField] private Vector2 size = new Vector2(9f, 1f); // 从左上角（手臂为井壁一侧的上角）算起
    [SerializeField] private SpriteRenderer view;

    private const float WarnTime = 0.8f, Thickness = 1f;
    private float reach;

    public bool IsArm => kind == ShaftObstacleKind.ArmFromLeft || kind == ShaftObstacleKind.ArmFromRight;
    public float TopY => transform.position.y;

    /// <summary>当前占据的范围。</summary>
    public Rect Area
    {
        get
        {
            Vector2 corner = transform.position;
            float width = IsArm ? size.x * reach : size.x;
            float left = kind == ShaftObstacleKind.ArmFromRight ? corner.x - width : corner.x;
            return new Rect(left, corner.y - size.y, width, size.y);
        }
    }

    public bool Hits(Rect player, WorldPhase phase)
    {
        if (kind == ShaftObstacleKind.WarmPanel && phase != WorldPhase.Warm) return false;
        if (kind == ShaftObstacleKind.ColdPanel && phase != WorldPhase.Cold) return false;
        return (!IsArm || reach > 0f) && Area.Overlaps(player);
    }

    /// <summary>每个物理帧由 ShaftRun 按剩余时间更新。</summary>
    public void SetTimeLeft(float seconds, WorldPhase phase)
    {
        reach = IsArm ? ShaftMath.ArmReach(seconds) : 1f;

        bool solid = kind != ShaftObstacleKind.WarmPanel && kind != ShaftObstacleKind.ColdPanel
            || (kind == ShaftObstacleKind.WarmPanel) == (phase == WorldPhase.Warm);
        bool warn = seconds > 0f && seconds < WarnTime && (int)(seconds * 12f) % 2 == 0;

        Rect area = Area;
        view.enabled = area.width > 0f;
        if (IsArm)
        {
            // 整条手臂从井壁后面滑出来，指尖对齐碰撞范围的前端，没伸出的部分被井壁挡住。
            float half = view.sprite.bounds.extents.x;
            bool fromRight = kind == ShaftObstacleKind.ArmFromRight;
            view.flipX = fromRight;
            view.transform.position = new Vector3(fromRight ? area.xMin + half : area.xMax - half, area.center.y, 0f);
        }
        else
        {
            view.size = new Vector2(area.width, Thickness * size.y);
            view.transform.position = area.center;
        }
        Color color = solid ? Color.white : new Color(1f, 1f, 1f, 0.28f);
        view.color = warn ? Color.Lerp(color, new Color(1f, 0.35f, 0.3f, 1f), solid ? 0.6f : 0.25f) : color;
    }
}

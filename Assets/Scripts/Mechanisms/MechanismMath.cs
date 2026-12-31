using System;

/// <summary>
/// 紫外灯和摆动机关的规则。不依赖 Unity，求解器也编译这份文件。
/// </summary>
public static class MechanismMath
{
    public const float WakeDistance = 20f; // 主角第一次离得这么近时开始计时，之后节奏固定
    public const float LampRecess = 0.3f;  // 光从灯体前面一点发出，不会被灯座所在的墙挡住

    /// <summary>灯此刻的角度。swing 为 0 不动，360 匀速旋转，其余是左右摆动的幅度。0 度朝右，90 度朝上。</summary>
    public static float LampAngle(float start, float swing, float period, float seconds)
    {
        if (swing == 0f || period <= 0f) return start;
        if (swing >= 360f) return start + 360f * seconds / period;
        return start + swing * MathF.Sin(2f * MathF.PI * seconds / period);
    }

    /// <summary>(dx, dy) 是从灯指向目标的向量，不管中间有没有墙。</summary>
    public static bool InCone(float dx, float dy, float angle, float halfAngle, float range)
    {
        if (dx * dx + dy * dy > range * range) return false;
        float off = (MathF.Atan2(dy, dx) * 180f / MathF.PI - angle) % 360f;
        if (off > 180f) off -= 360f;
        if (off < -180f) off += 360f;
        return MathF.Abs(off) <= halfAngle;
    }

    /// <summary>来回滑动的机关偏离中点多远。</summary>
    public static float SlideOffset(float amplitude, float period, float seconds) => amplitude * MathF.Sin(2f * MathF.PI * seconds / period);

    /// <summary>照射时间：照着就累加，离开后按同样的速度消退。</summary>
    public static float Expose(float current, bool lit, float dt) => lit ? current + dt : MathF.Max(0f, current - dt);
}

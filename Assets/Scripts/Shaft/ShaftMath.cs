using System;

/// <summary>
/// 5-4 坠落的速度规则：只跟深度有关，每次尝试节奏完全相同。求解器也编译这份文件。
/// </summary>
public static class ShaftMath
{
    public const float StartSpeed = 6f, EndSpeed = 24f, Acceleration = 0.4f;
    public const float SteerSpeed = 7f;

    public static float SpeedAt(float depth) =>
        MathF.Min(EndSpeed, MathF.Sqrt(StartSpeed * StartSpeed + 2f * Acceleration * MathF.Max(0f, depth)));

    /// <summary>坠落 seconds 秒时的深度。</summary>
    public static float DepthAt(float seconds) => StartSpeed * seconds + 0.5f * Acceleration * seconds * seconds;

    /// <summary>离目标深度还有几秒。</summary>
    public static float TimeTo(float depth, float target) => (SpeedAt(target) - SpeedAt(depth)) / Acceleration;

    /// <summary>手臂伸出的比例：到达前 0.9 秒开始伸，前 0.45 秒完全伸直。</summary>
    public static float ArmReach(float secondsLeft) => MathF.Min(1f, MathF.Max(0f, (0.9f - secondsLeft) / 0.45f));
}

using System;

// 伪人的行为规则。只做计算，不依赖 Unity，关卡求解器直接编译这份文件，
// 所以改这里的数值后，求解器和游戏里的表现始终一致。

public enum MimicKind : byte { SplitMouth, Tendril }

public enum MimicState : byte
{
    Disguised, // 伪装
    Reveal,    // 现形，玩家的反应时间
    Hunt,      // 原形，追击
    Windup,    // 攻击前摇
    Strike,    // 攻击
    Recover,   // 攻击后的停顿
    Disguise   // 装回去
}

[Serializable]
public struct MimicSpec
{
    public MimicKind kind;
    public float revealCold;     // 冷色世界的现形距离，逐章缩短
    public float revealTime;
    public float walkSpeed, huntSpeed;
    public float windup, strikeSpeed, strikeRange, strikeHold, recover;

    // 所有伪人共用的规则
    public const float RevealWarm = 1.5f, WarmDwell = 1f;
    public const float StillTime = 0.2f;     // 变形前先静止，这段时间碰到也不会死
    public const float LoseTime = 3f, Sight = 8f;
    public const float WarmDisguiseTime = 2f, DisguiseTime = 0.5f;
    public const float BodyHalfWidth = 0.3f, BodyHeight = 1.5f;

    public MimicSpec WithAssist()
    {
        MimicSpec s = this;
        s.walkSpeed *= 0.8f;
        s.huntSpeed *= 0.8f;
        s.strikeSpeed *= 0.8f;
        s.revealTime *= 1.5f;
        return s;
    }

    public static MimicSpec SplitMouth(float revealCold) => new MimicSpec
    {
        kind = MimicKind.SplitMouth, revealCold = revealCold, revealTime = 0.6f,
        walkSpeed = 1.5f, huntSpeed = 4.2f,
        windup = 0.4f, strikeSpeed = 10f, strikeRange = 2f, strikeHold = 0f, recover = 0.6f
    };

    public static MimicSpec Tendril(float revealCold) => new MimicSpec
    {
        kind = MimicKind.Tendril, revealCold = revealCold, revealTime = 0.6f,
        walkSpeed = 0f, huntSpeed = 0f,
        windup = 0.3f, strikeSpeed = 8f, strikeRange = 4f, strikeHold = 1f, recover = 0.6f
    };
}

public struct MimicMemory
{
    public MimicState state;
    public float x, y;         // 脚底中点
    public int facing;         // 1 朝右，-1 朝左
    public float timer;        // 当前状态已过的时间；装回去时为剩余时间
    public float lost, dwell;  // 找不到主角的时间；暖色世界里被靠近的时间
    public float reach;        // 扑咬已经前进的距离，或触手长度
    public bool wasWarm;

    public bool Exposed => state != MimicState.Disguised && state != MimicState.Disguise;
}

/// <summary>伪人对地形的两种询问，游戏里用物理射线，求解器里用格子。</summary>
public interface IMimicTerrain
{
    /// <summary>从脚底上方 above 处往下找落脚点，最低到脚底下 1.2 格；起点在墙里或没有地面就返回 false。</summary>
    bool FindGround(float x, float feetY, float above, out float groundY);

    /// <summary>从 (x, y) 向 direction 方向，碰到墙之前最多能走多远。</summary>
    float FreeDistance(float x, float y, int direction, float max);
}

public static class MimicBrain
{
    public const float PlayerHalfWidth = 0.4f, PlayerHeight = 1.8f;
    public const float WakeDistance = 30f; // 主角离出生点这么近才开始走动，每次来到面前的节奏大致相同
    private const float RevealHeight = 3.2f, StrikeHeight = 1.2f, SightHeight = 3.5f;

    public static void Step(ref MimicMemory m, in MimicSpec s, float minX, float maxX,
        float playerX, float playerFeet, bool warm, float dt, IMimicTerrain terrain)
    {
        bool turnedWarm = warm && !m.wasWarm;
        m.wasWarm = warm;

        // 主角切到暖色世界，它必须先装回人形。
        if (turnedWarm && m.Exposed) Enter(ref m, MimicState.Disguise, MimicSpec.WarmDisguiseTime);

        float dx = playerX - m.x, dy = playerFeet - m.y;
        float distance = Math.Abs(dx), height = Math.Abs(dy);

        switch (m.state)
        {
            case MimicState.Disguised:
                bool near = distance <= (warm ? MimicSpec.RevealWarm : s.revealCold) && height <= RevealHeight;
                m.dwell = near ? m.dwell + dt : 0f;
                if (near && (!warm || m.dwell >= MimicSpec.WarmDwell))
                {
                    Face(ref m, dx);
                    Enter(ref m, MimicState.Reveal, 0f);
                }
                else if (s.walkSpeed > 0f && maxX > minX)
                {
                    if (!Walk(ref m, s.walkSpeed * dt, minX, maxX, terrain))
                    {
                        // 两边都走不动时原地站着，不来回转身。
                        m.facing = -m.facing;
                        if (!Walk(ref m, s.walkSpeed * dt, minX, maxX, terrain)) m.facing = -m.facing;
                    }
                }
                break;

            case MimicState.Reveal:
                m.timer += dt;
                if (m.timer >= s.revealTime) Enter(ref m, MimicState.Hunt, 0f);
                break;

            case MimicState.Hunt:
                m.lost = distance <= MimicSpec.Sight && height <= SightHeight ? 0f : m.lost + dt;
                if (m.lost >= MimicSpec.LoseTime)
                {
                    Enter(ref m, MimicState.Disguise, MimicSpec.DisguiseTime);
                    break;
                }
                if (distance > 0.1f) Face(ref m, dx);
                if (distance <= s.strikeRange + 0.3f && height <= StrikeHeight) Enter(ref m, MimicState.Windup, 0f);
                else if (s.huntSpeed > 0f && distance > 0.1f) Walk(ref m, s.huntSpeed * dt, minX, maxX, terrain);
                break;

            case MimicState.Windup:
                m.timer += dt;
                if (m.timer >= s.windup) Enter(ref m, MimicState.Strike, 0f);
                break;

            case MimicState.Strike:
                if (s.kind == MimicKind.SplitMouth)
                {
                    float step = s.strikeSpeed * dt;
                    m.reach += step;
                    if (!Walk(ref m, step, minX, maxX, terrain) || m.reach >= s.strikeRange) Enter(ref m, MimicState.Recover, 0f);
                }
                else
                {
                    float free = terrain.FreeDistance(m.x, m.y + 0.25f, m.facing, s.strikeRange);
                    m.reach = Math.Min(m.reach + s.strikeSpeed * dt, free);
                    if (m.reach >= free) m.timer += dt;
                    if (m.timer >= s.strikeHold)
                    {
                        float kept = m.reach;
                        Enter(ref m, MimicState.Recover, 0f);
                        m.reach = kept;
                    }
                }
                break;

            case MimicState.Recover:
                m.timer += dt;
                m.reach = Math.Max(0f, m.reach - 12f * dt);
                if (m.timer >= s.recover) Enter(ref m, MimicState.Hunt, 0f);
                break;

            case MimicState.Disguise:
                m.timer -= dt;
                if (m.timer <= 0f) Enter(ref m, MimicState.Disguised, 0f);
                break;
        }
    }

    /// <summary>主角此刻是否被抓到。</summary>
    public static bool Catches(in MimicMemory m, in MimicSpec s, float playerX, float playerFeet, float inflate = 0f)
    {
        if (!m.Exposed || (m.state == MimicState.Reveal && m.timer < MimicSpec.StillTime)) return false;

        float left = playerX - PlayerHalfWidth - inflate, right = playerX + PlayerHalfWidth + inflate;
        float bottom = playerFeet - inflate, top = playerFeet + PlayerHeight + inflate;
        if (top <= m.y) return false;

        if (right > m.x - MimicSpec.BodyHalfWidth && left < m.x + MimicSpec.BodyHalfWidth && bottom < m.y + MimicSpec.BodyHeight)
            return true;

        // 裂口扑咬时身体前伸；触手贴地。
        float front = 0f, frontHeight = 0f;
        if (s.kind == MimicKind.SplitMouth && m.state == MimicState.Strike) { front = 0.7f; frontHeight = 1.2f; }
        else if (s.kind == MimicKind.Tendril) { front = m.reach; frontHeight = 0.4f; }
        if (front <= 0f || bottom >= m.y + frontHeight) return false;

        float a = m.facing > 0 ? m.x : m.x - front, b = m.facing > 0 ? m.x + front : m.x;
        return right > a && left < b;
    }

    private static void Enter(ref MimicMemory m, MimicState state, float timer)
    {
        m.state = state;
        m.timer = timer;
        m.lost = m.dwell = m.reach = 0f;
    }

    private static void Face(ref MimicMemory m, float dx)
    {
        if (dx != 0f) m.facing = dx > 0f ? 1 : -1;
    }

    private static bool Walk(ref MimicMemory m, float step, float minX, float maxX, IMimicTerrain terrain)
    {
        float x = m.x + step * m.facing;
        if (x < minX || x > maxX) return false;
        // 先按能上一级台阶找；切换世界后头顶可能多出一块矮平台，这时从低处找，继续从下面走过去。
        if (!terrain.FindGround(x, m.y, 1.2f, out float ground) && !terrain.FindGround(x, m.y, 0.5f, out ground)) return false;
        m.x = x;
        m.y = ground;
        return true;
    }
}

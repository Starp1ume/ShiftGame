using System;

// 伪人的行为规则。只做计算，不依赖 Unity，关卡求解器直接编译这份文件，
// 所以改这里的规则后，求解器和游戏里的表现始终一致。各种伪人的数值写在预制体里。

public enum MimicKind : byte
{
    SplitMouth, Tendril, Mannequin, LongNeck, Bloater, Listener, Echo, GroupPhoto, Climber, WhiteCoat,
    Zero,       // 零号：不伪装，主角越过 minX 后开始追，到 maxX 停下
    ZeroClimb,  // 零号沿升降井向上爬
    Follower    // 5-3 起不再攻击、只会跟随的伪人
}

public enum MimicState : byte
{
    Disguised, // 伪装；零号是还没出现，跟随者是平常状态
    Reveal,    // 现形，玩家的反应时间
    Hunt,      // 原形，追击
    Windup,    // 攻击前摇；零号是撞墙
    Strike,    // 攻击
    Recover,   // 攻击后的停顿
    Disguise,  // 装回去
    Return,    // 攀附者爬回天花板
    Burned     // 被紫外灯烧成灰，重生后才复原
}

[Serializable]
public struct MimicSpec
{
    public MimicKind kind;
    public float revealCold;     // 冷色世界的现形距离，逐章缩短；0 表示永不现形
    public float revealTime;
    public float walkSpeed, huntSpeed;
    public float windup, strikeSpeed, strikeRange, strikeHold, recover;
    public float halfWidth, height; // 碰到就会被抓的身体范围

    // 所有伪人共用的规则
    public const float RevealWarm = 1.5f, WarmDwell = 0.35f;
    public const float NoticeStart = 1.5f, NoticeSpeed = 1f, NoticeMax = 4.5f, NoticeSight = 9f; // 暖色世界里待在它附近越久，它认出主角的距离越远
    public const float StillTime = 0.2f;     // 变形前先静止，这段时间碰到也不会死
    public const float LoseTime = 3f, Sight = 8f;
    public const float WarmDisguiseTime = 2f, DisguiseTime = 0.5f;
    public const float BurnTime = 0.6f;      // 紫外灯照满这么久就烧成灰

    public MimicSpec WithAssist()
    {
        MimicSpec s = this;
        if (kind == MimicKind.Echo) return s; // 回声重走主角的路线，速度就是主角的速度
        s.walkSpeed *= 0.8f;
        s.huntSpeed *= 0.8f;
        s.strikeSpeed *= 0.8f;
        s.revealTime *= 1.5f;
        return s;
    }
}

public struct MimicMemory
{
    public MimicState state;
    public float x, y;         // 脚底中点；攀附者倒挂时是身体最低处
    public int facing;         // 1 朝右，-1 朝左
    public float timer;        // 当前状态已过的时间；装回去时为剩余时间
    public float lost, dwell;  // 找不到主角的时间；暖色世界里被靠近的时间
    public float reach;        // 扑咬已经前进的距离，触手或脖子的长度；零号穿墙的剩余距离
    public float aimX, aimY;   // 长颈的方向，聆听者和跟随者的目标，攀附者的地面高度
    public float burn;         // 被紫外灯照到的时间
    public float notice;       // 主角在暖色世界里连续待在附近的时间，切到冷色就清零
    public bool wasWarm, started;

    public bool Exposed => state != MimicState.Disguised && state != MimicState.Disguise && state != MimicState.Burned;
}

/// <summary>伪人这一帧能感觉到的东西。</summary>
public struct MimicSenses
{
    public float x, feet;      // 主角脚底中点
    public int facing;         // 主角面朝的方向
    public bool warm;
    public float noise;        // 这一帧主角发出的声音能传多远，0 为无声
    public bool lit;           // 自己正被紫外灯照着
    public bool hasTrail;      // 回声用：主角 2 秒前的位置
    public float trailX, trailFeet;
}

/// <summary>伪人对地形的询问，游戏里用物理射线，求解器里用格子。</summary>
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
    public const float LandNoise = 6f, ShiftNoise = 8f, NoisyFall = 0.5f; // 落地、切换的声音能传多远；落差低于 0.5 格不算
    public const int TrailTicks = 100;     // 回声晚 2 秒
    public const float SlamHeight = 0.5f, WallHitTime = 1.5f, RestTime = 0.8f;
    public const float NeckBase = 1.5f, HeadRadius = 0.4f;
    /// <summary>离出生点太远时先不动；零号一旦追起来就不停。</summary>
    public static bool Asleep(in MimicSpec s, float homeX, float playerX) => Math.Abs(homeX - playerX) > WakeDistance && s.kind != MimicKind.Zero && s.kind != MimicKind.ZeroClimb;

    /// <summary>暖色世界的现形距离。</summary>
    public static float WarmReach(in MimicMemory m) => Math.Min(MimicSpec.NoticeMax, MimicSpec.RevealWarm + Math.Max(0f, m.notice - MimicSpec.NoticeStart) * MimicSpec.NoticeSpeed);
    /// <summary>它已经停下来盯着主角，再待下去就会现形。</summary>
    public static bool Alert(in MimicMemory m) => m.state == MimicState.Disguised && m.notice >= MimicSpec.NoticeStart;

    private const float RevealHeight = 3.2f, StrikeHeight = 1.2f, SightHeight = 3.5f;

    public static void Step(ref MimicMemory m, in MimicSpec s, float minX, float maxX, in MimicSenses p, float dt, IMimicTerrain terrain)
    {
        if (m.state == MimicState.Burned) return;
        m.burn = p.lit ? m.burn + dt : Math.Max(0f, m.burn - dt);
        if (m.burn >= MimicSpec.BurnTime)
        {
            Enter(ref m, MimicState.Burned, 0f);
            return;
        }

        bool turnedWarm = p.warm && !m.wasWarm;
        m.wasWarm = p.warm;
        if (!p.warm || turnedWarm) m.notice = 0f;

        switch (s.kind)
        {
            case MimicKind.Zero: Chase(ref m, s, minX, maxX, p, dt, terrain); return;
            case MimicKind.ZeroClimb: Climb(ref m, s, minX, maxX, p, dt); return;
            case MimicKind.Follower: Follow(ref m, s, minX, maxX, p, dt, terrain); return;
        }

        // 主角切到暖色世界，它必须先装回人形。白大褂没有这个弱点。
        if (turnedWarm && m.Exposed && s.kind != MimicKind.WhiteCoat)
        {
            if (s.kind == MimicKind.Climber) m.y = m.aimY;
            Enter(ref m, MimicState.Disguise, MimicSpec.WarmDisguiseTime);
        }

        if (s.kind == MimicKind.Echo) Replay(ref m, minX, maxX, p, terrain);
        if (s.kind == MimicKind.Listener && p.noise > 0f && Listen(ref m, minX, maxX, p, turnedWarm)) return;

        float dx = p.x - m.x, dy = p.feet - m.y;
        float distance = Math.Abs(dx), height = Math.Abs(dy);
        bool watched = s.kind == MimicKind.Mannequin && (dx > 0f ? -1 : 1) == p.facing; // 主角正面朝着它

        switch (m.state)
        {
            case MimicState.Disguised:
                if (p.warm && s.revealCold > 0f && s.kind != MimicKind.Listener && distance <= MimicSpec.NoticeSight && height <= SightHeight) m.notice += dt;
                bool near = s.kind != MimicKind.Listener && s.revealCold > 0f && (s.kind != MimicKind.Echo || m.started)
                    && distance - (s.kind == MimicKind.GroupPhoto ? s.halfWidth : 0f) <= (p.warm ? WarmReach(m) : s.revealCold)
                    && height <= (s.kind == MimicKind.LongNeck ? s.strikeRange + NeckBase : RevealHeight);
                m.dwell = near ? m.dwell + dt : 0f;
                if (near && (!p.warm || m.dwell >= MimicSpec.WarmDwell))
                {
                    if (s.kind == MimicKind.Climber) m.aimY = m.y;
                    Face(ref m, dx);
                    Enter(ref m, MimicState.Reveal, 0f);
                }
                else if (Alert(m) && s.kind != MimicKind.Echo) Face(ref m, dx);
                else if (s.walkSpeed > 0f && maxX > minX && s.kind != MimicKind.Echo && s.kind != MimicKind.Listener && s.kind != MimicKind.Climber)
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
                if (m.timer < s.revealTime) break;
                Enter(ref m, s.kind == MimicKind.Climber ? MimicState.Return : MimicState.Hunt, 0f);
                break;

            case MimicState.Hunt:
                Hunt(ref m, s, minX, maxX, p, dt, terrain, dx, dy, watched);
                break;

            case MimicState.Windup:
                if (watched)
                {
                    Enter(ref m, MimicState.Hunt, 0f);
                    break;
                }
                m.timer += dt;
                if (m.timer >= s.windup) Enter(ref m, MimicState.Strike, 0f);
                break;

            case MimicState.Strike:
                Strike(ref m, s, minX, maxX, dt, terrain);
                break;

            case MimicState.Recover:
                m.timer += dt;
                m.reach = Math.Max(0f, m.reach - 12f * dt);
                if (m.timer < s.recover) break;
                if (s.kind == MimicKind.Listener) Enter(ref m, MimicState.Disguise, MimicSpec.DisguiseTime);
                else Enter(ref m, s.kind == MimicKind.Climber ? MimicState.Return : MimicState.Hunt, 0f);
                break;

            case MimicState.Return:
                m.y = Math.Min(m.aimY + s.strikeRange, m.y + s.walkSpeed * dt);
                if (m.y >= m.aimY + s.strikeRange) Enter(ref m, MimicState.Hunt, 0f);
                break;

            case MimicState.Disguise:
                m.timer -= dt;
                if (m.timer <= 0f) Enter(ref m, MimicState.Disguised, 0f);
                break;
        }
    }

    private static void Hunt(ref MimicMemory m, in MimicSpec s, float minX, float maxX, in MimicSenses p, float dt, IMimicTerrain terrain, float dx, float dy, bool watched)
    {
        float distance = Math.Abs(dx), height = Math.Abs(dy);
        if (s.kind == MimicKind.Listener)
        {
            // 冲到声音传来的地方，停下来继续听。
            Face(ref m, m.aimX - m.x);
            if (Math.Abs(m.aimX - m.x) <= s.huntSpeed * dt || !Walk(ref m, s.huntSpeed * dt, minX, maxX, terrain)) Enter(ref m, MimicState.Recover, 0f);
            return;
        }

        float sightHeight = s.kind == MimicKind.LongNeck || s.kind == MimicKind.Climber ? 7f : SightHeight;
        m.lost = distance <= MimicSpec.Sight && height <= sightHeight ? 0f : m.lost + dt;
        if (m.lost >= MimicSpec.LoseTime && s.kind != MimicKind.WhiteCoat)
        {
            if (s.kind == MimicKind.Climber) m.y = m.aimY;
            Enter(ref m, MimicState.Disguise, MimicSpec.DisguiseTime);
            return;
        }
        if (watched) return;
        if (distance > 0.1f) Face(ref m, dx);

        switch (s.kind)
        {
            case MimicKind.Echo:
                return;

            case MimicKind.LongNeck:
                // 脚下 1.5 格以内够不着。前摇开始时就定好方向，移动可以躲开。
                float up = dy + PlayerHeight * 0.5f - NeckBase, length = MathF.Sqrt(dx * dx + up * up);
                if (dy < NeckBase || length > s.strikeRange) return;
                m.aimX = dx / length;
                m.aimY = up / length;
                Enter(ref m, MimicState.Windup, 0f);
                return;

            case MimicKind.Climber:
                if (distance <= 1f) Enter(ref m, MimicState.Windup, 0f);
                else m.x = Math.Clamp(m.x + s.huntSpeed * dt * m.facing, minX, maxX);
                return;
        }

        if (s.strikeRange > 0f && distance <= Trigger(s) && height <= StrikeHeight) Enter(ref m, MimicState.Windup, 0f);
        else if (s.huntSpeed > 0f && distance > 0.1f) Walk(ref m, s.huntSpeed * dt, minX, maxX, terrain);
    }

    // 膨胀者贴近了才砸，这样站在弱墙前就能引它把墙震碎。
    private static float Trigger(in MimicSpec s) => s.kind == MimicKind.Bloater ? 1.8f : s.strikeRange + 0.3f;

    private static void Strike(ref MimicMemory m, in MimicSpec s, float minX, float maxX, float dt, IMimicTerrain terrain)
    {
        float step = s.strikeSpeed * dt;
        switch (s.kind)
        {
            case MimicKind.Tendril:
                float free = terrain.FreeDistance(m.x, m.y + 0.25f, m.facing, s.strikeRange);
                m.reach = Math.Min(m.reach + step, free);
                if (m.reach >= free) m.timer += dt;
                if (m.timer >= s.strikeHold) RecoverFrom(ref m);
                break;

            case MimicKind.LongNeck:
                m.reach = Math.Min(m.reach + step, s.strikeRange);
                if (m.reach >= s.strikeRange) m.timer += dt;
                if (m.timer >= s.strikeHold) RecoverFrom(ref m);
                break;

            case MimicKind.Bloater:
                m.timer += dt;
                if (m.timer >= s.strikeHold) Enter(ref m, MimicState.Recover, 0f);
                break;

            case MimicKind.Climber:
                m.y = Math.Max(m.aimY, m.y - step);
                if (m.y <= m.aimY) Enter(ref m, MimicState.Recover, 0f);
                break;

            default:
                m.reach += step;
                if (!Walk(ref m, step, minX, maxX, terrain) || m.reach >= s.strikeRange) Enter(ref m, MimicState.Recover, 0f);
                break;
        }
    }

    private static void RecoverFrom(ref MimicMemory m)
    {
        float kept = m.reach;
        Enter(ref m, MimicState.Recover, 0f);
        m.reach = kept;
    }

    /// <summary>聆听者：声音传到就转向声源。切到暖色的那一声不算，它正忙着装回人形。</summary>
    private static bool Listen(ref MimicMemory m, float minX, float maxX, in MimicSenses p, bool turnedWarm)
    {
        if (m.state == MimicState.Disguise || m.state == MimicState.Reveal || turnedWarm && m.Exposed) return false;
        float dx = p.x - m.x, dy = p.feet - m.y;
        if (dx * dx + dy * dy > p.noise * p.noise) return false;
        Face(ref m, dx);
        Enter(ref m, m.state == MimicState.Disguised ? MimicState.Reveal : MimicState.Hunt, 0f);
        m.aimX = Math.Clamp(p.x, minX, maxX);
        return true;
    }

    /// <summary>回声：主角经过它身边 2 秒后，从那里开始重走主角的路线。前面被挡住或到了边界就停下，不再动。</summary>
    private static void Replay(ref MimicMemory m, float minX, float maxX, in MimicSenses p, IMimicTerrain terrain)
    {
        if (!p.hasTrail || m.aimX > 0f) return; // aimX 记着“已经跟丢”
        if (!m.started)
        {
            if (Math.Abs(p.trailX - m.x) > 0.15f || Math.Abs(p.trailFeet - m.y) > 0.3f) return;
            m.started = true;
        }
        if (p.trailX < minX || p.trailX > maxX || terrain.FreeDistance(p.trailX, p.trailFeet + 0.9f, 1, 0.1f) <= 0f)
        {
            m.aimX = 1f;
            return;
        }
        Face(ref m, p.trailX - m.x);
        m.x = p.trailX;
        m.y = p.trailFeet;
    }

    private static void Chase(ref MimicMemory m, in MimicSpec s, float minX, float maxX, in MimicSenses p, float dt, IMimicTerrain terrain)
    {
        if (m.state == MimicState.Disguised)
        {
            if (p.x < minX) return;
            m.facing = 1;
            Enter(ref m, MimicState.Hunt, 0f);
        }
        if (m.state == MimicState.Windup)
        {
            m.timer += dt;
            if (m.timer < WallHitTime) return;
            Enter(ref m, MimicState.Hunt, 0f);
            m.reach = 2.5f; // 撞开这堵墙，直接穿过去
        }
        if (m.state == MimicState.Recover || m.x >= maxX)
        {
            if (m.state != MimicState.Recover) Enter(ref m, MimicState.Recover, 0f);
            return;
        }

        float step = (p.x - m.x > 8f ? s.strikeSpeed : s.huntSpeed) * dt;
        float ahead = s.halfWidth + step;
        if (m.reach > 0f) m.reach -= step;
        // Mono 会用双精度算浮点表达式，留一点余量，免得没有墙也判成撞墙。
        else if (terrain.FreeDistance(m.x, m.y + 2.4f, 1, ahead) < ahead - 0.001f)
        {
            Enter(ref m, MimicState.Windup, 0f);
            return;
        }
        m.x += step;
        // 手臂很长：矮的东西直接跨上去，遇到坑就撑着两边的墙过去。
        if (terrain.FindGround(m.x, m.y, 2.2f, out float ground)) m.y = ground;
        else if (m.reach <= 0f && p.feet < m.y) m.y = Math.Max(p.feet, m.y - 4f * dt);
    }

    private static void Climb(ref MimicMemory m, in MimicSpec s, float minX, float maxX, in MimicSenses p, float dt)
    {
        if (m.state == MimicState.Disguised)
        {
            if (p.x < minX || p.feet < m.y) return;
            Enter(ref m, MimicState.Hunt, 0f);
        }
        if (m.y >= maxX) return; // 升降井里 maxX 是能爬到的高度
        m.y += (p.feet - m.y > 8f ? s.strikeSpeed : s.huntSpeed) * dt;
        float dx = p.x - m.x;
        if (Math.Abs(dx) > 0.1f) { Face(ref m, dx); m.x += m.facing * s.walkSpeed * dt; }
    }

    /// <summary>跟随者：走到主角最近一次站定的地方，在那里站着，直到主角在别处站定。</summary>
    private static void Follow(ref MimicMemory m, in MimicSpec s, float minX, float maxX, in MimicSenses p, float dt, IMimicTerrain terrain)
    {
        m.dwell = Math.Abs(p.x - m.aimY) < 0.01f && Math.Abs(p.feet - m.y) <= RevealHeight ? m.dwell + dt : 0f;
        m.aimY = p.x;
        // 只记房间里的位置。主角在门外站定时它不动，否则会离开踏板，把主角关在外面。
        if (m.dwell >= RestTime && p.x >= minX && p.x <= maxX)
        {
            m.aimX = p.x;
            m.started = true;
        }
        if (!m.started) return;
        float dx = m.aimX - m.x;
        // 主角还站在那里时，停在一步之外。
        float stop = Math.Abs(p.x - m.aimX) < 1.2f ? 1.2f : 0.05f;
        m.timer = 0f;
        if (Math.Abs(dx) <= stop) return;
        Face(ref m, dx);
        if (Walk(ref m, Math.Min(s.walkSpeed * dt, Math.Abs(dx)), minX, maxX, terrain)) m.timer = 1f; // 正在走
    }

    /// <summary>主角此刻是否被抓到。</summary>
    public static bool Catches(in MimicMemory m, in MimicSpec s, float playerX, float playerFeet, float inflate = 0f)
    {
        if (!m.Exposed || s.kind == MimicKind.Follower || (m.state == MimicState.Reveal && m.timer < MimicSpec.StillTime)) return false;

        float left = playerX - PlayerHalfWidth - inflate, right = playerX + PlayerHalfWidth + inflate;
        float bottom = playerFeet - inflate, top = playerFeet + PlayerHeight + inflate;

        if (s.kind == MimicKind.LongNeck)
        {
            // 身体不伤人，只有伸出去的头会咬到。
            if (m.state != MimicState.Strike) return false;
            float headX = m.x + m.aimX * m.reach, headY = m.y + NeckBase + m.aimY * m.reach;
            float nx = headX - Math.Clamp(headX, left, right), ny = headY - Math.Clamp(headY, bottom, top);
            return nx * nx + ny * ny < HeadRadius * HeadRadius;
        }
        if (top <= m.y) return false;

        float half = s.kind == MimicKind.Climber && m.state == MimicState.Strike ? 1f : s.halfWidth;
        if (right > m.x - half && left < m.x + half && bottom < m.y + s.height) return true;

        if (s.kind == MimicKind.Bloater)
            return m.state == MimicState.Strike && right > m.x - s.strikeRange && left < m.x + s.strikeRange && bottom < m.y + SlamHeight;

        // 扑咬时身体前伸；触手贴地。
        float front = 0f, frontHeight = 0f;
        if (s.kind == MimicKind.SplitMouth && m.state == MimicState.Strike) { front = 0.7f; frontHeight = 1.2f; }
        else if (s.kind == MimicKind.Tendril) { front = m.reach; frontHeight = 0.4f; }
        if (front <= 0f || bottom >= m.y + frontHeight) return false;

        float a = m.facing > 0 ? m.x : m.x - front, b = m.facing > 0 ? m.x + front : m.x;
        return right > a && left < b;
    }

    /// <summary>膨胀者这一帧是否在砸地，能震碎左右 strikeRange 格内的弱墙。</summary>
    public static bool Slams(in MimicMemory m, in MimicSpec s) => s.kind == MimicKind.Bloater && m.state == MimicState.Strike;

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

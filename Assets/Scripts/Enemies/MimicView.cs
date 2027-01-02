using UnityEngine;

/// <summary>
/// 伪人的画面：按 Mimic 的状态选动作。动作名与策划案“敌人动作清单”一致，某种伪人没有的动作会自动跳过。
/// </summary>
[DefaultExecutionOrder(21)]
public class MimicView : MonoBehaviour
{
    [SerializeField] private Mimic owner;
    [SerializeField] private ActorAnimator body;
    [SerializeField] private float tellInterval = 4f; // 每隔几秒露一次破绽

    private const int PoseCount = 8, BodyOrder = 4, HiddenOrder = -1;
    private const float HangLift = -0.5f; // 顶板下面只有 0.9 格，往下放一点才看得到脸
    private float tellLeft, shownY, lastX, stateTime, still, lift;
    private bool wasAlert;
    private MimicState lastState;
    private int pose;

    private MimicKind Kind => owner.Spec.kind;

    /// <summary>重生后立刻回到原位，不从死亡时的位置滑过去。</summary>
    public void Snap()
    {
        tellLeft = tellInterval;
        shownY = owner.Memory.y;
        lastX = owner.Memory.x;
        lastState = owner.Memory.state;
        stateTime = still = lift = 0f;
        body.Renderer.color = Color.white;
        body.Renderer.enabled = Kind != MimicKind.Zero && Kind != MimicKind.ZeroClimb;
    }

    private void Update()
    {
        MimicMemory m = owner.Memory;
        Vector2 at = owner.Shown;
        stateTime = m.state == lastState ? stateTime + Time.deltaTime : 0f;
        lastState = m.state;

        // 上下台阶时画面跟得慢一点，不跳动；下扑、攀爬和重走路线的要紧跟。
        bool follows = Kind == MimicKind.Climber || Kind == MimicKind.Echo || Kind == MimicKind.ZeroClimb;
        shownY = follows ? at.y : Mathf.MoveTowards(shownY, at.y, (Kind == MimicKind.Zero ? 12f : 6f) * Time.deltaTime);
        float moved = Mathf.Abs(at.x - lastX);
        still = moved > 0.001f ? 0f : still + Time.deltaTime;
        // 攀附者吊着的时候手脚伸进顶板里：画面往下放一截，伸进顶板的部分画到后面去。
        bool hanging = Kind == MimicKind.Climber && (m.state == MimicState.Return || m.state == MimicState.Hunt || m.state == MimicState.Windup);
        float raised = hanging ? Mathf.Clamp01((m.y - m.aimY) / owner.Spec.strikeRange) : 0f;
        lift = Mathf.MoveTowards(lift, raised * HangLift, 8f * Time.deltaTime);
        transform.position = new Vector3(at.x, shownY + lift, transform.position.z);
        body.Renderer.flipX = m.facing < 0;

        // 伪装时它站的地方在另一个世界可能是墙，画到墙后面去。
        bool behindWall = raised > 0.3f || (m.state == MimicState.Disguised && owner.InsideGround(new Vector2(m.x, m.y + 0.9f)));
        body.Renderer.sortingOrder = behindWall ? HiddenOrder : BodyOrder;

        switch (Kind)
        {
            case MimicKind.Zero:
            case MimicKind.ZeroClimb: ShowZero(m); break;
            case MimicKind.Echo: ShowEcho(m); break;
            case MimicKind.Follower: body.Play(m.timer > 0f ? "Walk" : "Idle"); break;
            default: ShowMimic(m, moved); break;
        }
        lastX = at.x;
    }

    private void ShowMimic(in MimicMemory m, float moved)
    {
        MimicSpec spec = owner.ActiveSpec;
        switch (m.state)
        {
            case MimicState.Disguised:
                ShowDisguised();
                break;
            case MimicState.Reveal:
                body.Scrub("Reveal", m.timer / spec.revealTime);
                break;
            case MimicState.Hunt:
                if (Kind != MimicKind.Mannequin) body.Play("Move");
                else if (moved > 0.001f && still <= 0f) ShowNextPose();
                break;
            case MimicState.Return:
                body.Play("Move");
                break;
            case MimicState.Windup:
                body.Scrub("Attack", 0.6f * m.timer / spec.windup);
                break;
            case MimicState.Strike:
                body.Scrub("Attack", 0.8f);
                break;
            case MimicState.Recover:
                body.Scrub("Attack", 0.95f);
                break;
            case MimicState.Disguise:
                // 动作播完后保持人形，等计时结束。橱窗人不装回去，定在原地。
                body.Play("Disguise");
                break;
            case MimicState.Burned:
                body.Play("Burn");
                body.Renderer.enabled = !body.Finished || body.Current != "Burn";
                break;
        }
    }

    // 橱窗人没有过渡动作，走一段换一个姿势。
    private void ShowNextPose()
    {
        tellLeft -= Time.deltaTime;
        if (tellLeft > 0f) return;
        tellLeft = 0.12f;
        pose = (pose + 3) % PoseCount;
        body.Scrub("Poses", (pose + 0.5f) / PoseCount);
    }

    private void ShowDisguised()
    {
        tellLeft -= Time.deltaTime;
        bool alert = MimicBrain.Alert(owner.Memory);
        if (alert && !wasAlert) tellLeft = 0f; // 它认出主角之前，先停下来露一次破绽
        wasAlert = alert;
        if (tellLeft <= 0f)
        {
            tellLeft = alert ? 1.2f : tellInterval;
            body.Play("Tell", true);
            owner.PlayTell();
        }
        if (body.Current == "Tell" && !body.Finished) return;
        // 被挡住走不动时站着，不原地踏步
        body.Play(owner.Patrols && !alert && still < 0.2f && body.Has("Walk") ? "Walk" : "Idle");
    }

    // 回声用主角的动作，靠近后脸被抹平。
    private void ShowEcho(in MimicMemory m)
    {
        if (m.state == MimicState.Reveal) body.Scrub("Reveal", m.timer / owner.ActiveSpec.revealTime);
        else if (m.state == MimicState.Disguise && stateTime < 0.5f) body.Play("Disguise");
        else if (m.state == MimicState.Burned) { body.Play("Burn"); body.Renderer.enabled = !body.Finished; }
        else if (Mathf.Abs(m.y - Mathf.Round(m.y)) > 0.02f) body.Play("Apex");
        else body.Play(still < 0.06f ? "Run" : "Idle");
        body.Renderer.color = m.Exposed ? new Color(0.72f, 0.7f, 0.72f) : Color.white;
    }

    private void ShowZero(in MimicMemory m)
    {
        // 追完这一段就退回黑暗里。
        body.Renderer.enabled = m.state != MimicState.Disguised && !(m.state == MimicState.Recover && stateTime > 2f);
        if (Kind == MimicKind.ZeroClimb) body.Play("Climb");
        else if (m.state == MimicState.Windup) body.Scrub("WallHit", m.timer / MimicBrain.WallHitTime);
        else if (m.state == MimicState.Recover) body.Play("Stop");
        else body.Play("Run");
    }
}

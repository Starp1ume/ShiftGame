using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerController : MonoBehaviour
{
    [SerializeField] LayerMask groundLayer;
    [SerializeField] private PhaseManager phaseManager;

    private Rigidbody2D playerBody;
    private Collider2D playerCollider;


    [SerializeField] private float moveSpeed = 5f;
    private float moveInput;

    [SerializeField] private float jumpSpeed = 8f;
    [SerializeField] private float maxFallSpeed = 12f; // 下落限速，保证长距离下坠时来得及反应
    private bool jumpRequested;
    private bool shiftRequested;
    private bool wasGrounded = true;
    private float airTopY; // 本次离地后到过的最高点
    private float defaultGravity;

    /* 供动画读取 */
    public float MoveInput => moveInput;
    public bool IsOnGround => wasGrounded;
    public int Facing { get; private set; } = 1; // 1 朝右，-1 朝左
    public event System.Action<float> OnLanded; // 落地（返回下落高度）
    public event System.Action OnJumped;

    public Rigidbody2D Body => playerBody;

    /// <summary>剧情和死亡时锁住操作，重力照常。</summary>
    public bool ControlLocked { get; set; }

    /// <summary>1-1 学会切换之前为 false。</summary>
    public bool ShiftEnabled { get; set; } = true;

    /// <summary>尾声里只能慢慢向前走。</summary>
    public float SpeedScale { get; set; } = 1f;
    public bool JumpEnabled { get; set; } = true;

    /// <summary>竖井坠落：大于 0 时按这个速度匀速下坠，不能跳跃。</summary>
    public float PlungeSpeed { get; private set; }
    private float plungeSteer;

    private void Awake()
    {
        if (groundLayer == default)
        {
            Debug.LogError("Ground 层级错误！", this);
        }
        if (phaseManager == null)
        {
            Debug.LogError("phaseManager 未绑定 世界管理器！", this);
        }

        playerBody = GetComponent<Rigidbody2D>();
        playerCollider = GetComponent<Collider2D>();
        defaultGravity = playerBody.gravityScale;
        airTopY = playerBody.position.y;
    }

    public void SetPlunge(float speed, float steer)
    {
        PlungeSpeed = speed;
        plungeSteer = steer;
        playerBody.gravityScale = speed > 0f ? 0f : defaultGravity;
    }

    /// <summary>重生后清掉死亡前的按键和下落记录。</summary>
    public void ResetMotion(Vector2 position)
    {
        jumpRequested = shiftRequested = false;
        wasGrounded = true;
        Facing = 1;
        airTopY = position.y;
    }

    private void Update()
    {
        moveInput = 0f;

        if (Keyboard.current == null || ControlLocked)
        {
            return;
        }

        if (Keyboard.current.spaceKey.wasPressedThisFrame)
        {
            jumpRequested = true;
        }
        
        if (Keyboard.current.shiftKey.wasPressedThisFrame)
        {
            shiftRequested = true;
        }

        if (Keyboard.current.aKey.isPressed
            || Keyboard.current.leftArrowKey.isPressed)
        {
            moveInput -= 1f;
        }

        if (Keyboard.current.dKey.isPressed
            || Keyboard.current.rightArrowKey.isPressed)
        {
            moveInput += 1f;
        }
    }

    private void FixedUpdate()
    {
        if (GameManager.Current && GameManager.Current.IsDead) return;

        if (PlungeSpeed > 0f)
        {
            Plunge();
            return;
        }

        playerBody.linearVelocityX = moveInput * moveSpeed * SpeedScale;
        if (moveInput != 0f) Facing = moveInput > 0f ? 1 : -1;

        bool grounded = IsGrounded();
        if (grounded && !wasGrounded && playerBody.linearVelocityY <= 0.01f)
        {
            GameManager.Current?.PlayLand();
            OnLanded?.Invoke(airTopY - playerBody.position.y);
        }
        airTopY = grounded ? playerBody.position.y : Mathf.Max(airTopY, playerBody.position.y);
        wasGrounded = grounded;

        if (jumpRequested)
        {
            jumpRequested = false;

            if (grounded && JumpEnabled)
            {
                playerBody.linearVelocityY = jumpSpeed;
                GameManager.Current?.PlayJump();
                OnJumped?.Invoke();
            }
        }

        if (playerBody.linearVelocityY < -maxFallSpeed)
        {
            playerBody.linearVelocityY = -maxFallSpeed;
        }

        TryShift();
    }

    private void Plunge()
    {
        wasGrounded = false;
        jumpRequested = false;
        playerBody.linearVelocity = new Vector2(moveInput * plungeSteer, -PlungeSpeed);
        TryShift();
    }

    private void TryShift()
    {
        if (!shiftRequested) return;
        shiftRequested = false;
        if (ShiftEnabled) phaseManager.TrySwitchWorld(playerCollider);
    }

    private bool IsGrounded()
    {
        Bounds bounds = playerCollider.bounds;

        Vector2 checkCenter = new Vector2(
            bounds.center.x,
            bounds.min.y - 0.03f
            );

        Vector2 checkSize = new Vector2(
            bounds.size.x * 0.9f,
            0.1f
            );

        return Physics2D.OverlapBox(
            checkCenter,
            checkSize,
            0f,
            groundLayer
            ) != null;
    }
}
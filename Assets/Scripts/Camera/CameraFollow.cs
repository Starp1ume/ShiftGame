using UnityEngine;

public class CameraFollow : MonoBehaviour
{
    [SerializeField] private Transform target;
    [SerializeField] private float smoothTime = 0.15f;
    [SerializeField] private Vector2 offset = new Vector2(0f, 1f);
    [SerializeField] private float lookAhead; // 镜头往主角面朝的方向多让出几格
    [SerializeField] private float lookDown;  // 下落时往下多看几格
    [Header("Level bounds")]
    [SerializeField] private bool useBounds;
    [SerializeField] private Vector2 boundsMin;
    [SerializeField] private Vector2 boundsMax;
    private Camera cam;
    private Vector3 currentVelocity;
    private Rigidbody2D targetBody;
    private Vector2 look;

    /* 定格画面和竖井用的临时视野 */
    private float defaultSize;
    private float targetSize;
    private Vector2 extraOffset, targetExtraOffset;
    private bool lockVertical; // 竖井里紧跟主角，不能有滞后
    private float? fixedX;

    private void Awake()
    {
        cam = GetComponent<Camera>();
        defaultSize = targetSize = cam.orthographicSize;
        if (target) targetBody = target.GetComponentInParent<Rigidbody2D>();
        if (target == null)
        {
            Debug.LogError("摄像机未绑定玩家！", this);
        }
    }

    private void Start()
    {
        // 开场直接对准玩家，不从场景里的摆放位置滑过来。
        if (target != null)
        {
            transform.position = GetTargetPosition();
        }
        if (GameManager.Current && GameManager.Current.RestartAtCheckpoint)
        {
            GameManager.Current.OnPlayerRespawned += Snap;
        }
    }

    private void LateUpdate()
    {
        if (target == null)
        {
            return;
        }

        float blend = 1f - Mathf.Exp(-3f * Time.deltaTime);
        cam.orthographicSize = Mathf.Lerp(cam.orthographicSize, targetSize, blend);
        extraOffset = Vector2.Lerp(extraOffset, targetExtraOffset, blend);

        UpdateLook();
        Vector3 goal = GetTargetPosition();
        Vector3 next = Vector3.SmoothDamp(transform.position, goal, ref currentVelocity, smoothTime);
        if (lockVertical) next.y = goal.y;
        transform.position = next;
    }

    // 慢慢偏过去，左右来回小步走时镜头不跟着晃。
    private void UpdateLook()
    {
        if (!targetBody || lockVertical)
        {
            look = Vector2.zero;
            return;
        }
        Vector2 speed = targetBody.linearVelocity;
        float wantX = Mathf.Abs(speed.x) > 1f ? Mathf.Sign(speed.x) * lookAhead : look.x;
        float wantY = speed.y < -9f ? -lookDown : 0f;
        look.x = Mathf.MoveTowards(look.x, wantX, lookAhead * 1.6f * Time.deltaTime);
        look.y = Mathf.Lerp(look.y, wantY, 1f - Mathf.Exp(-4f * Time.deltaTime));
    }

    /// <summary>平滑改变画面高度的一半，并附加偏移。</summary>
    public void SetView(float size, Vector2 offsetToAdd)
    {
        targetSize = size;
        targetExtraOffset = offsetToAdd;
    }

    public void ResetView() => SetView(defaultSize, Vector2.zero);

    public void SetShaftMode(bool on, float centerX)
    {
        lockVertical = on;
        fixedX = on ? centerX : (float?)null;
        if (!on) ResetView();
    }

    /// <summary>重生时直接切到主角身边。</summary>
    public void Snap()
    {
        cam.orthographicSize = targetSize;
        extraOffset = targetExtraOffset;
        currentVelocity = Vector3.zero;
        look = Vector2.zero;
        transform.position = GetTargetPosition();
    }

    private Vector3 GetTargetPosition()
    {
        float x = fixedX ?? target.position.x + offset.x + extraOffset.x + look.x;
        float y = target.position.y + offset.y + extraOffset.y + look.y;

        if (useBounds)
        {
            float halfHeight = cam.orthographicSize;
            float halfWidth = halfHeight * cam.aspect;
            x = ClampAxis(x, boundsMin.x, boundsMax.x, halfWidth);
            y = ClampAxis(y, boundsMin.y, boundsMax.y, halfHeight);
        }

        return new Vector3(x, y, transform.position.z);
    }

    // 关卡比画面小时居中显示。
    private static float ClampAxis(float value, float min, float max, float halfView)
    {
        return max - min <= halfView * 2f
            ? (min + max) * 0.5f
            : Mathf.Clamp(value, min + halfView, max - halfView);
    }
}

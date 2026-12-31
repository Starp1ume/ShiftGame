using UnityEngine;

public class CameraFollow : MonoBehaviour
{
    [SerializeField] private Transform target;
    [SerializeField] private float smoothTime = 0.15f;
    [SerializeField] private Vector2 offset = new Vector2(0f, 1f);
    [Header("Level bounds")]
    [SerializeField] private bool useBounds;
    [SerializeField] private Vector2 boundsMin;
    [SerializeField] private Vector2 boundsMax;
    private Camera cam;
    private Vector3 currentVelocity;

    private void Awake()
    {
        cam = GetComponent<Camera>();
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
    }

    private void LateUpdate()
    {
        if (target == null)
        {
            return;
        }

        transform.position = Vector3.SmoothDamp(
            transform.position,
            GetTargetPosition(),
            ref currentVelocity,
            smoothTime
            );
    }

    private Vector3 GetTargetPosition()
    {
        float x = target.position.x + offset.x;
        float y = target.position.y + offset.y;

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

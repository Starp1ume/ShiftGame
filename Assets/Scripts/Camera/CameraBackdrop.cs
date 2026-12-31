using UnityEngine;

/// <summary>
/// 远景跟着镜头走，始终铺满画面。
/// </summary>
[DefaultExecutionOrder(100)] // 等 CameraFollow 移动完再对齐
public class CameraBackdrop : MonoBehaviour
{
    private Camera cam;
    private Vector2 spriteSize;

    private void Awake()
    {
        cam = Camera.main;
        spriteSize = GetComponent<SpriteRenderer>().sprite.bounds.size;
    }

    private void LateUpdate()
    {
        if (cam == null) return;

        float height = cam.orthographicSize * 2f;
        float scale = Mathf.Max(height / spriteSize.y, height * cam.aspect / spriteSize.x);
        transform.localScale = new Vector3(scale, scale, 1f);

        Vector3 center = cam.transform.position;
        transform.position = new Vector3(center.x, center.y, transform.position.z);
    }
}

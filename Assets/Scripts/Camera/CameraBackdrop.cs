using UnityEngine;

/// <summary>
/// 远景跟着镜头走，始终铺满画面。factor 大于 0 时按倍率慢慢平移，左右用镜像图接上。
/// </summary>
[DefaultExecutionOrder(100)] // 等 CameraFollow 移动完再对齐
public class CameraBackdrop : MonoBehaviour
{
    [SerializeField] private float factor; // 0 固定在画面里

    private Camera cam;
    private Vector2 spriteSize;

    private void Awake()
    {
        cam = Camera.main;
        var view = GetComponent<SpriteRenderer>();
        spriteSize = view.sprite.bounds.size;
        if (factor <= 0f) return;

        // 原图在中间，左右各一张镜像，接缝两边是同一列像素。
        for (int side = -1; side <= 1; side += 2)
        {
            var copy = new GameObject("Mirror").AddComponent<SpriteRenderer>();
            copy.transform.SetParent(transform, false);
            copy.transform.localPosition = new Vector3(side * spriteSize.x, 0f, 0f);
            copy.sprite = view.sprite;
            copy.flipX = true;
            copy.sharedMaterial = view.sharedMaterial;
            copy.color = view.color;
            copy.sortingLayerID = view.sortingLayerID;
            copy.sortingOrder = view.sortingOrder;
        }
    }

    private void LateUpdate()
    {
        if (cam == null) return;

        float height = cam.orthographicSize * 2f;
        float scale = Mathf.Max(height / spriteSize.y, height * cam.aspect / spriteSize.x);
        transform.localScale = new Vector3(scale, scale, 1f);

        // 原图加一张镜像是一个完整周期，超过半个周期就换到另一边。
        Vector3 center = cam.transform.position;
        float width = spriteSize.x * scale;
        float shift = factor > 0f ? Mathf.Repeat(center.x * factor + width, width * 2f) - width : 0f;
        transform.position = new Vector3(center.x - shift, center.y, transform.position.z);
    }
}

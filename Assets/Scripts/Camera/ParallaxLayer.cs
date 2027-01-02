using UnityEngine;

/// <summary>
/// 视差背景层：左右无缝的图横向平铺，按倍率跟随镜头，始终盖满画面。
/// 图片高 10 格；镜头拉远时按比例放大。
/// </summary>
[DefaultExecutionOrder(100)] // 等 CameraFollow 移动完再对齐
[RequireComponent(typeof(SpriteRenderer))]
public class ParallaxLayer : MonoBehaviour
{
    [SerializeField] private float factor = 0.5f; // 0 不动，1 和玩法层一起移动
    [SerializeField] private float minScale = 1f; // 镜头近的关卡把背景也缩小，人和房子的比例才对

    private Camera cam;
    private SpriteRenderer view;
    private Vector2 tile;

    private void Awake()
    {
        cam = Camera.main;
        view = GetComponent<SpriteRenderer>();
        tile = view.sprite.bounds.size;
        view.drawMode = SpriteDrawMode.Tiled;
        view.tileMode = SpriteTileMode.Continuous;
    }

    private void LateUpdate()
    {
        if (!cam) return;
        float height = cam.orthographicSize * 2f;
        float scale = Mathf.Max(minScale, height / tile.y);
        float step = tile.x * scale;
        int copies = Mathf.CeilToInt(height * cam.aspect / step) + 2;

        // 奇数份时图块以中心对齐，移动一个图块宽度后画面不变。
        if (copies % 2 == 0) copies++;
        view.size = new Vector2(tile.x * copies, tile.y);
        transform.localScale = new Vector3(scale, scale, 1f);

        Vector3 center = cam.transform.position;
        transform.position = new Vector3(center.x - Mathf.Repeat(center.x * factor, step), center.y, transform.position.z);
    }
}

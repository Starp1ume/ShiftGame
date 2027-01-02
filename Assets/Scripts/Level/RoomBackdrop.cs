using UnityEngine;

/// <summary>
/// 一个房间的后墙：把房间的图按高度缩放，地板线对齐脚下，左右镜像接着铺，再裁到房间的宽度。
/// 后墙和房间一起固定不动，所以走动时能看出自己在房间的哪个位置。很高的房间一层一层叠上去。
/// </summary>
public class RoomBackdrop : MonoBehaviour
{
    [SerializeField] private Sprite[] layers;    // 从后到前
    [SerializeField] private Vector2 size;       // 房间的宽和高，物体放在左下角
    [SerializeField] private float pictureHeight; // 整张图（地板线以上）放成多高，比房间高的部分裁掉
    [SerializeField] private float floor = 0.17f; // 图里地板线以下占整张图的多少
    [SerializeField] private float left, right = 1f; // 图的左右两边各裁掉多少，只用中间这段
    [SerializeField] private float start;        // 从图的哪个位置开始铺
    [SerializeField] private Color tint = Color.white;
    [SerializeField] private int order = -16;

    private void Awake()
    {
        for (int i = 0; i < layers.Length; i++) BuildPicture(layers[i], order + i);
    }

    private void BuildPicture(Sprite picture, int sorting)
    {
        Rect r = picture.rect;
        float scale = pictureHeight / (r.height * (1f - floor)); // 图里一个像素等于几格
        // 取整到像素：小数误差会让裁剪框超出贴图一点点，Unity 会直接报错。
        float edge = Mathf.Ceil(r.width * left), bottom = Mathf.Ceil(r.height * floor);
        float used = Mathf.Floor(r.width * right) - edge;
        float skip = Mathf.Floor(start * used);
        float tall = Mathf.Min(Mathf.Floor(size.y / scale), r.height - bottom);
        bool flip = false;
        for (float x = 0f; x < size.x - 0.01f;)
        {
            float width = Mathf.Min(used - skip, Mathf.Ceil((size.x - x) / scale));
            float from = flip ? used - skip - width : skip;
            var piece = new GameObject("Wall", typeof(SpriteRenderer)).GetComponent<SpriteRenderer>();
            piece.transform.SetParent(transform, false);
            piece.transform.localPosition = new Vector3(x, 0f, 0f);
            piece.transform.localScale = new Vector3(scale, scale, 1f);
            piece.sprite = Sprite.Create(picture.texture, new Rect(r.x + edge + from, r.y + bottom, width, tall),
                new Vector2(flip ? 1f : 0f, 0f), 1f, 0, SpriteMeshType.FullRect);
            piece.flipX = flip;
            piece.color = tint;
            piece.sortingOrder = sorting;
            x += width * scale;
            skip = 0f;
            flip = !flip;
        }
    }
}

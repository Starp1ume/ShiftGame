using UnityEngine;
using UnityEngine.Tilemaps;
using System.Collections.Generic;

/// <summary>
/// 挂在 WarmWorld / ColdWorld 上，开场时按 Ground 碰撞块自动铺瓦片。
/// 改地形只需要增删或拉伸 Ground 块（对齐整数格），不用再画一遍瓦片。
/// </summary>
public class WorldTiles : MonoBehaviour
{
    // 顺序与 Tileset_Warm / Tileset_Cold 的切片编号一致
    [SerializeField] private Sprite[] tiles;
    [SerializeField] private LayerMask groundLayer;
    [SerializeField] private GroundSurface surface; // 新版主角的脚步声用
    [SerializeField] private bool strips; // 新版地块：0–3 号是连着画的一条地面，其余是土层

    public GroundSurface Surface => surface;

    private readonly HashSet<Vector2Int> cells = new HashSet<Vector2Int>();

    private void Awake()
    {
        SpriteRenderer sample = null;

        foreach (Transform child in transform)
        {
            if ((groundLayer.value & (1 << child.gameObject.layer)) == 0
                || !child.TryGetComponent(out BoxCollider2D box))
            {
                continue;
            }

            Vector2 size = Vector2.Scale(box.size, child.lossyScale);
            Vector2 min = (Vector2)child.TransformPoint(box.offset) - size * 0.5f;
            Vector2Int from = Vector2Int.RoundToInt(min);
            Vector2Int to = Vector2Int.RoundToInt(min + size);

            for (int x = from.x; x < to.x; x++)
            {
                for (int y = from.y; y < to.y; y++)
                {
                    cells.Add(new Vector2Int(x, y));
                }
            }

            // 色块只在编辑器里看，运行时由瓦片代替；切换失败的轮廓仍会读取它。
            if (child.TryGetComponent(out SpriteRenderer block))
            {
                sample = block;
                block.enabled = false;
            }
        }

        if (sample != null)
        {
            Build(sample);
        }
    }

    private void Build(SpriteRenderer sample)
    {
        var grid = new GameObject("Tiles", typeof(Grid)).transform;
        grid.SetParent(transform, false);
        var map = new GameObject("Tilemap", typeof(Tilemap), typeof(TilemapRenderer)).GetComponent<Tilemap>();
        map.transform.SetParent(grid, false);

        var mapRenderer = map.GetComponent<TilemapRenderer>();
        mapRenderer.sharedMaterial = sample.sharedMaterial;
        mapRenderer.sortingLayerID = sample.sortingLayerID;
        mapRenderer.sortingOrder = sample.sortingOrder;

        if (strips)
        {
            BuildStrips(map);
            return;
        }

        var tileAssets = new Tile[tiles.Length];
        for (int i = 0; i < tiles.Length; i++)
        {
            tileAssets[i] = ScriptableObject.CreateInstance<Tile>();
            tileAssets[i].sprite = WithoutBleeding(tiles[i]);
            tileAssets[i].colliderType = Tile.ColliderType.None;
        }

        var positions = new Vector3Int[cells.Count];
        var chosen = new TileBase[cells.Count];
        int next = 0;
        foreach (Vector2Int cell in cells)
        {
            positions[next] = (Vector3Int)cell;
            chosen[next] = tileAssets[PickTile(cell.x, cell.y)];
            next++;
        }
        map.SetTiles(positions, chosen);
    }

    private static readonly int[] Fill = { 4, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14, 15, 22, 23 };
    private static readonly float[] DepthShade = { 1f, 0.85f, 0.65f, 0.5f };

    /// <summary>
    /// 地面按 0 1 2 3 3 2 1 0 来回镜像铺，接缝两边总是同一列像素；下面的土层越深越暗。
    /// </summary>
    private void BuildStrips(Tilemap map)
    {
        var sprites = new Sprite[tiles.Length];
        for (int i = 0; i < tiles.Length; i++) sprites[i] = WithoutBleeding(tiles[i]);

        var made = new Dictionary<(int index, bool flip, int depth), Tile>();
        foreach (Vector2Int cell in cells)
        {
            int depth = 0;
            while (depth < DepthShade.Length - 1 && Has(cell.x, cell.y + depth + 1)) depth++;

            int index;
            bool flip;
            if (depth == 0)
            {
                int step = (cell.x + cell.y * 3) & 7;
                flip = step > 3;
                index = flip ? 7 - step : step;
            }
            else
            {
                int variant = ((cell.x * 73856093) ^ (cell.y * 19349663)) & 0x7fffffff;
                flip = (variant / Fill.Length & 1) == 1;
                index = Fill[variant % Fill.Length];
            }

            if (!made.TryGetValue((index, flip, depth), out Tile tile))
            {
                float shade = DepthShade[depth];
                tile = ScriptableObject.CreateInstance<Tile>();
                tile.sprite = sprites[index];
                tile.color = new Color(shade, shade, shade, 1f);
                tile.transform = Matrix4x4.Scale(new Vector3(flip ? -1f : 1f, 1f, 1f));
                tile.colliderType = Tile.ColliderType.None;
                made.Add((index, flip, depth), tile);
            }
            map.SetTile((Vector3Int)cell, tile);
        }
    }

    // 线性过滤的瓦片图会采到相邻切片的颜色，接缝处出现细线。四边各收 1 像素，显示大小不变。
    private static Sprite WithoutBleeding(Sprite source)
    {
        if (!source || source.texture.filterMode == FilterMode.Point) return source;
        Rect r = source.rect;
        float unitsWide = r.width / source.pixelsPerUnit;
        return Sprite.Create(source.texture, new Rect(r.x + 1f, r.y + 1f, r.width - 2f, r.height - 2f),
            new Vector2(0.5f, 0.5f), (r.width - 2f) / unitsWide, 0, SpriteMeshType.FullRect);
    }

    private bool Has(int x, int y) => cells.Contains(new Vector2Int(x, y));

    private int PickTile(int x, int y)
    {
        bool up = Has(x, y + 1), down = Has(x, y - 1), left = Has(x - 1, y), right = Has(x + 1, y);
        int variant = ((x * 73856093) ^ (y * 19349663)) & 0x7fffffff;

        if (!up && !down) return left ? (right ? 19 : 20) : (right ? 18 : 21); // 单层平台
        if (!left && !right) return !up ? 3 : (!down ? 15 : 9);                // 单列柱子
        if (!up) return !left ? 0 : (!right ? 2 : (variant % 6 == 0 ? 16 : variant % 6 == 1 ? 17 : 1));
        if (!down) return !left ? 12 : (!right ? 14 : 13);
        if (!left) return 6;
        if (!right) return 8;

        if (!Has(x - 1, y + 1)) return 4; // 内角
        if (!Has(x + 1, y + 1)) return 5;
        if (!Has(x - 1, y - 1)) return 10;
        if (!Has(x + 1, y - 1)) return 11;
        return variant % 23 == 0 ? 22 : (variant % 23 == 1 ? 23 : 7);
    }
}

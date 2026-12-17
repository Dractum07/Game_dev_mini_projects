using UnityEngine;

/// <summary>
/// A dumb "screen" made of width x height beveled square sprites.
/// It knows nothing about Tetris: the game tells it which cell gets which color.
/// The cell sprite is generated in code (white bevel that is tinted per cell), so you need no art assets.
/// Cell (0,0) sits at this object's position; cells grow right (x) and up (y).
/// Use GridView.Create(...) to build one from code; scene-placed ones still work as before.
/// </summary>
public class GridView : MonoBehaviour
{
    public int width = 10;
    public int height = 20;
    public float cellSize = 1f;
    public int sortingOrder = 0;
    public Color emptyColor = new Color(1f, 1f, 1f, 0.07f);

    SpriteRenderer[,] cells;
    static Sprite cellSprite;

    /// <summary>Makes a grid from code. The object starts inactive so Awake sees the values below.</summary>
    public static GridView Create(string name, Transform parent, int w, int h, float cell, Color empty, int order)
    {
        var go = new GameObject(name);
        go.SetActive(false);
        go.transform.SetParent(parent, false);
        var gv = go.AddComponent<GridView>();
        gv.width = w;
        gv.height = h;
        gv.cellSize = cell;
        gv.emptyColor = empty;
        gv.sortingOrder = order;
        go.SetActive(true);                 // Awake runs now, with the values above
        return gv;
    }

    void Awake()
    {
        cells = new SpriteRenderer[width, height];
        Sprite sprite = GetCellSprite();

        for (int x = 0; x < width; x++)
        {
            for (int y = 0; y < height; y++)
            {
                var go = new GameObject("cell_" + x + "_" + y);
                go.transform.SetParent(transform, false);
                go.transform.localPosition = new Vector3(x * cellSize, y * cellSize, 0f);
                go.transform.localScale = Vector3.one * cellSize;

                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = sprite;
                sr.color = emptyColor;
                sr.sortingOrder = sortingOrder;
                cells[x, y] = sr;
            }
        }
    }

    public void Clear()
    {
        for (int x = 0; x < width; x++)
            for (int y = 0; y < height; y++)
                cells[x, y].color = emptyColor;
    }

    public void SetCell(int x, int y, Color color)
    {
        if (x < 0 || x >= width || y < 0 || y >= height) return; // e.g. spawn area above the board
        cells[x, y].color = color;
    }

    static Sprite GetCellSprite()
    {
        if (cellSprite != null) return cellSprite;

        const int size = 32;
        const int inset = 2;               // transparent border = visible gap between blocks
        const int radius = 5;              // rounded corners
        const int bevel = 4;
        int s = size - 2 * inset;

        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Point;

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                int ix = x - inset, iy = y - inset;
                if (ix < 0 || iy < 0 || ix >= s || iy >= s) { tex.SetPixel(x, y, Color.clear); continue; }

                int cx = Mathf.Min(ix, s - 1 - ix), cy = Mathf.Min(iy, s - 1 - iy);
                if (cx < radius && cy < radius)
                {
                    int dx = radius - cx, dy = radius - cy;
                    if (dx * dx + dy * dy > radius * radius) { tex.SetPixel(x, y, Color.clear); continue; }
                }

                // Grey levels get multiplied by the cell colour: light top/left, dark bottom/right.
                float v = 0.86f;
                if (iy >= s - bevel) v = 1f;
                else if (ix < bevel) v = 0.96f;
                if (iy < bevel) v = 0.58f;
                else if (ix >= s - bevel) v = 0.68f;
                if (ix >= bevel + 1 && ix < bevel + 6 && iy >= s - bevel - 6 && iy < s - bevel - 1) v = 1f; // gloss spot

                tex.SetPixel(x, y, new Color(v, v, v, 1f));
            }
        }
        tex.Apply();

        // pixelsPerUnit == size  ->  the sprite is exactly 1 world unit wide
        cellSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
        return cellSprite;
    }
}

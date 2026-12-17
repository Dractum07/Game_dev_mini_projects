using UnityEngine;

/// <summary>
/// Pure data: the seven tetrominoes. No MonoBehaviour, no prefabs.
/// Each shape is 4 cell offsets around a pivot cell at (0,0).
/// Y points UP (row 0 is the bottom of the board).
/// </summary>
public static class TetrominoDefs
{
    public struct Shape
    {
        public string name;
        public Color color;
        public bool canRotate;
        public Vector2Int[] cells;
    }

    static Vector2Int V(int x, int y) { return new Vector2Int(x, y); }

    // Own palette (not the classic cyan/yellow/purple set)
    public static readonly Shape[] All =
    {
        new Shape { name = "I", color = new Color32(0x4F, 0xD1, 0xC5, 255), canRotate = true,
                    cells = new[] { V(-1, 0), V(0, 0), V(1, 0), V(2, 0) } },
        new Shape { name = "O", color = new Color32(0xF2, 0xC9, 0x4C, 255), canRotate = false,
                    cells = new[] { V(0, 0), V(1, 0), V(0, 1), V(1, 1) } },
        new Shape { name = "T", color = new Color32(0xB5, 0x8B, 0xE8, 255), canRotate = true,
                    cells = new[] { V(-1, 0), V(0, 0), V(1, 0), V(0, 1) } },
        new Shape { name = "S", color = new Color32(0x7B, 0xD3, 0x89, 255), canRotate = true,
                    cells = new[] { V(-1, 0), V(0, 0), V(0, 1), V(1, 1) } },
        new Shape { name = "Z", color = new Color32(0xF0, 0x6A, 0x6A, 255), canRotate = true,
                    cells = new[] { V(-1, 1), V(0, 1), V(0, 0), V(1, 0) } },
        new Shape { name = "J", color = new Color32(0x5B, 0x8D, 0xEF, 255), canRotate = true,
                    cells = new[] { V(-1, 1), V(-1, 0), V(0, 0), V(1, 0) } },
        new Shape { name = "L", color = new Color32(0xF2, 0x94, 0x4C, 255), canRotate = true,
                    cells = new[] { V(1, 1), V(-1, 0), V(0, 0), V(1, 0) } },
    };
}
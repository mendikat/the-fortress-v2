using UnityEngine;

/// <summary>Qué celdas del mapa se pueden ver desde donde está la cámara, para no dibujar el resto. Mira solo la planta (las
/// alturas no cuentan),
/// así que nunca se queda corto; las puertas cerradas tapan.</summary>
public sealed class Sight
{
    public const int Block = 16; // lado de los trozos en que se parte la malla del nivel
    readonly World w;
    readonly int[] cell,
        block;
    int mark,
        atX = -1,
        atY = -1;
    public readonly int Wide,
        High;
    const int Rays = 720,
        Far = 200;
    static Vector2[] dir;

    public Sight(World world)
    {
        w = world;
        cell = new int[w.W * w.H];
        Wide = (w.W + Block - 1) / Block;
        High = (w.H + Block - 1) / Block;
        block = new int[Wide * High];
        if (dir == null)
        {
            dir = new Vector2[Rays];
            for (int i = 0; i < Rays; i++)
            {
                float a = (i + 0.37f) * 2 * Mathf.PI / Rays;
                dir[i] = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
            }
        }
    }

    public bool Cell(int cx, int cy) => cx < 0 || cy < 0 || cx >= w.W || cy >= w.H || cell[cy * w.W + cx] == mark;

    public bool Chunk(int b) => block[b] == mark;

    /// <summary>changed: se ha movido una puerta.</summary>
    public void Update(Vector3 eye, bool changed)
    {
        int cx = Mathf.FloorToInt(eye.x),
            cy = Mathf.FloorToInt(-eye.z);
        if (!changed && cx == atX && cy == atY)
            return;
        atX = cx;
        atY = cy;
        mark++;
        for (int k = 0; k < 5; k++)
        {
            float x0 =
                    cx
                    + (
                        k == 0 ? 0.5f
                        : k < 3 ? 0.03f
                        : 0.97f
                    ),
                y0 =
                    cy
                    + (
                        k == 0 ? 0.5f
                        : k % 2 == 1 ? 0.03f
                        : 0.97f
                    );
            foreach (var d in dir)
            {
                int x = cx,
                    y = cy,
                    sx = d.x > 0 ? 1 : -1,
                    sy = d.y > 0 ? 1 : -1;
                float ax = Mathf.Abs(1 / d.x),
                    ay = Mathf.Abs(1 / d.y),
                    tx = (d.x > 0 ? x + 1 - x0 : x0 - x) * ax,
                    ty = (d.y > 0 ? y + 1 - y0 : y0 - y) * ay;
                while (true)
                {
                    if (x < 0 || y < 0 || x >= w.W || y >= w.H)
                        break;
                    int i = y * w.W + x;
                    if (cell[i] != mark)
                        See(x, y);
                    int s = w.CellSect(x, y);
                    if (s < 0 || w.Sectors[s].Moves && w.Sectors[s].Ceil >= w.Sectors[s].Floor && (x != cx || y != cy))
                        break;
                    if (tx < ty)
                    {
                        if (tx > Far)
                            break;
                        x += sx;
                        tx += ax;
                    }
                    else
                    {
                        if (ty > Far)
                            break;
                        y += sy;
                        ty += ay;
                    }
                }
            }
        }
    }

    void See(int x, int y) // y las de alrededor, que los objetos asoman de su celda
    {
        for (int b = -1; b <= 1; b++)
        for (int a = -1; a <= 1; a++)
        {
            int X = x + a,
                Y = y + b;
            if (X < 0 || Y < 0 || X >= w.W || Y >= w.H)
                continue;
            if (a == 0 && b == 0)
                cell[Y * w.W + X] = mark;
            else if (cell[Y * w.W + X] != mark)
                near[Y * w.W + X] = mark;
            block[Y / Block * Wide + X / Block] = mark;
        }
    }

    int[] nearV;
    int[] near => nearV ??= new int[w.W * w.H];

    /// <summary>¿Se ve lo que haya en esa celda o asomando de ella?</summary>
    public bool Around(int cx, int cy) =>
        cx < 0 || cy < 0 || cx >= w.W || cy >= w.H || cell[cy * w.W + cx] == mark || near[cy * w.W + cx] == mark;
}

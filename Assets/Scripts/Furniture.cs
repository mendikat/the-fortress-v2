using UnityEngine;

/// <summary>Los modelos de los muebles que no estaban en el juego de DOS: cada uno, del oficio de su sala. Miden lo que dice T.Own.</summary>
public static partial class Decor3D
{
    /// <summary>La silueta del modelo visto de frente, en la textura t: con ella se hace la sombra.</summary>
    public static void Outline(int pic, Texture2D t)
    {
        const int R = 2;
        int w = BuildData.Tiles[pic].W * R,
            h = BuildData.Tiles[pic].H * R;
        var px = new Color32[w * h];
        var mesh = Get(pic);
        if (mesh != null)
        {
            var v = mesh.vertices;
            var q = mesh.triangles;
            for (int i = 0; i < q.Length; i += 3)
            {
                Vector2 At(int k) => new Vector2(v[q[k]].x * R + w / 2f, v[q[k]].y * R);
                Vector2 a = At(i),
                    b = At(i + 1),
                    c = At(i + 2);
                float area = (b.x - a.x) * (c.y - a.y) - (b.y - a.y) * (c.x - a.x);
                if (Mathf.Abs(area) < 0.01f)
                    continue;
                int x0 = Mathf.Max(0, Mathf.FloorToInt(Mathf.Min(a.x, Mathf.Min(b.x, c.x)))),
                    x1 = Mathf.Min(w - 1, Mathf.CeilToInt(Mathf.Max(a.x, Mathf.Max(b.x, c.x)))),
                    y0 = Mathf.Max(0, Mathf.FloorToInt(Mathf.Min(a.y, Mathf.Min(b.y, c.y)))),
                    y1 = Mathf.Min(h - 1, Mathf.CeilToInt(Mathf.Max(a.y, Mathf.Max(b.y, c.y))));
                for (int y = y0; y <= y1; y++)
                for (int x = x0; x <= x1; x++)
                {
                    float X = x + 0.5f,
                        Y = y + 0.5f,
                        e = ((b.x - a.x) * (Y - a.y) - (b.y - a.y) * (X - a.x)) / area,
                        f = ((c.x - b.x) * (Y - b.y) - (c.y - b.y) * (X - b.x)) / area,
                        g = ((a.x - c.x) * (Y - c.y) - (a.y - c.y) * (X - c.x)) / area;
                    if (e >= 0 && f >= 0 && g >= 0)
                        px[y * w + x] = new Color32(255, 255, 255, 255);
                }
            }
        }
        t.Reinitialize(w, h);
        t.SetPixels32(px);
        t.Apply();
    }

    static readonly Color32[] cBooks =
    {
        C(122, 34, 30),
        C(38, 66, 52),
        C(40, 52, 92),
        C(128, 88, 40),
        C(84, 48, 32),
        C(92, 40, 74),
        C(150, 132, 96),
        C(52, 50, 54),
    };
    static readonly Color32 cBrick = C(128, 74, 56),
        cPaper = C(222, 210, 178),
        cClay = C(150, 98, 64),
        cCopper = C(184, 104, 58),
        cLeaf = C(70, 112, 48),
        cGlass = C(104, 156, 126);

    /// <summary>Una fila de libros de x0 a x1 sobre la balda y, con el lomo en z (dir: hacia dónde mira).</summary>
    static void Books(Kit b, float x0, float x1, float y, float z, int dir, float high, int seed)
    {
        float x = x0;
        for (int i = 0; x < x1 - 1.6f; i++)
        {
            float k = seed * 17.3f + i,
                w = Mathf.Min(1.7f + 1.9f * Rnd(k), x1 - x),
                h = high * (0.68f + 0.3f * Rnd(k + 0.37f)),
                deep = 6.5f + 1.5f * Rnd(k + 0.71f);
            if (Rnd(k + 0.13f) < 0.07f) // un hueco, o uno tumbado
            {
                b.Block(x + 2.6f, y, z - dir * 4, 5, 2, 7.4f, cBooks[(int)(Rnd(k) * 7.99f)]);
                x += 5.6f;
                continue;
            }
            var c = Mul(cBooks[(int)(Rnd(k + 0.57f) * 7.99f)], 0.8f + 0.4f * Rnd(k + 0.91f));
            b.Block(x + w / 2, y, z - dir * deep / 2, w * 0.94f, h, deep, c);
            if (w > 2.2f)
                b.Block(x + w / 2, y + h * 0.74f, z, w * 0.94f, 0.7f, 0.3f, cGold, Iron);
            x += w;
        }
    }

    static void Legs(Kit b, float x, float z, float h, float w, Color32 c)
    {
        foreach (int i in new[] { -1, 1 })
        foreach (int j in new[] { -1, 1 })
            b.Box(i * x, 0, j * z, w, h, w, c, Wood);
    }

    static void Planks(Kit b, float y, float w, float d, int n, float thick = 2.6f)
    {
        for (int i = 0; i < n; i++)
            b.Box(0, y, (i + 0.5f) * d / n - d / 2, w, thick, d / n - 0.3f, Mul(cWood, 0.9f + 0.18f * Rnd(i + w)), Wood);
    }

    static void Plate(Kit b, float x, float y, float z, float r, Color32 c) =>
        b.Lathe(P(x, y, z), c, Iron, 14, 0, 0.1f, r * 0.7f, 0.1f, r, 0.9f, r * 0.85f, 0.9f, 0, 0.5f);

    static void Goblet(Kit b, float x, float y, float z, Color32 c) =>
        b.Lathe(P(x, y, z), c, Iron, 10, 0, 0, 1.7f, 0, 0.5f, 0.7f, 0.4f, 2.4f, 1.6f, 3.6f, 1.9f, 5.6f, 1.5f, 5.6f, 0, 4.4f);

    static void Jar(Kit b, float x, float y, float z, float r, float h, Color32 c, int kind = Plain) =>
        b.Lathe(P(x, y, z), c, kind, 12, 0, 0, r * 0.8f, 0, r, h * 0.3f, r * 0.9f, h * 0.65f, r * 0.45f, h * 0.84f, r * 0.55f, h, 0, h);

    static void Loaf(Kit b, float x, float y, float z, float s = 1) =>
        b.Ball(P(x, y + 2 * s, z), 5 * s, 2.6f * s, 3.2f * s, C(190, 128, 64), Plain);

    static void Open(Kit b, Vector3 at, Quaternion q, float s = 1) // un libro abierto
    {
        foreach (int k in new[] { -1, 1 })
        {
            var t = q * Quaternion.Euler(0, 0, -k * 7);
            b.Box(at + q * P(k * 4.2f, 0, 0) * s, P(8.4f, 0.7f, 11.4f) * s, cBooks[0], Plain, t);
            b.Box(at + q * P(k * 4, 0.9f, 0) * s, P(7.6f, 1.2f, 10.4f) * s, cPaper, Plain, t);
            for (int i = 0; i < 6; i++)
                b.Box(at + q * P(k * 4, 1.62f, -3.9f + i * 1.5f) * s, P(5.6f, 0.1f, 0.4f) * s, C(70, 56, 48), Plain, t);
        }
    }

    /// <summary>Un tonel tumbado, con la tapa hacia el frente.</summary>
    static void Cask(Kit b, float x, float y, float r, float deep, int seed)
    {
        var c = Mul(cWood, 0.85f + 0.2f * Rnd(seed));
        float h = deep / 2;
        b.Rod(P(x, y, -h), P(x, y, 0), r * 0.84f, r, c, Wood, 18);
        b.Rod(P(x, y, 0), P(x, y, h), r, r * 0.84f, c, Wood, 18);
        foreach (var (z, k) in new[] { (-h * 0.8f, 0.9f), (-h * 0.3f, 0.98f), (h * 0.3f, 0.98f), (h * 0.86f, 0.89f) })
            b.Rod(P(x, y, z - 0.9f), P(x, y, z + 0.9f), r * k + 0.3f, r * k + 0.3f, cIron, Iron, 18);
        b.Rod(P(x, y, h), P(x, y, h + 0.3f), r * 0.72f, r * 0.72f, cDark, Wood, 18);
        b.Rod(P(x, y - r * 0.5f, h), P(x, y - r * 0.5f, h + 3), 0.9f, 0.7f, cWood, Wood, 7);
        b.Rod(P(x, y - r * 0.5f + 1.8f, h + 2), P(x, y - r * 0.5f - 1, h + 2), 0.5f, 0.5f, cDark, Wood, 6);
    }

    /// <summary>La lumbre: leños cruzados y llamas.</summary>
    static void Logs(Kit b, float x, float y, float z, float s)
    {
        for (int i = 0; i < 4; i++)
            b.Rod(
                P(x + (i - 1.5f) * 4 * s, y + 1.4f, z + 4 * s),
                P(x + (1.5f - i) * 3 * s, y + 3 * s, z - 4 * s),
                1.7f * s,
                1.5f * s,
                Mul(cDark, 0.6f),
                Wood,
                8
            );
        b.Box(x, y, z, 16 * s, 1.2f, 9 * s, C(230, 84, 24), Glow);
        for (int i = 0; i < 5; i++)
            b.Flame(x + (i - 2) * 3.1f * s, y + 2 * s, z + (i % 2) * 2 * s, (1.3f + 0.7f * Rnd(i + 3)) * s);
    }

    static void Bricks(Kit b, float x0, float x1, float y0, float y1, float z, float d)
    {
        const float H = 5;
        int row = 0;
        for (float y = y0; y < y1 - 0.5f; y += H, row++)
        {
            float h = Mathf.Min(H, y1 - y),
                x = x0;
            for (int i = 0; x < x1 - 0.5f; i++)
            {
                float w = Mathf.Min(i == 0 && row % 2 == 1 ? 5.5f : 11, x1 - x);
                b.Block(x + w / 2, y, z, w - 0.5f, h - 0.5f, d, Mul(cBrick, 0.8f + 0.36f * Rnd(i * 3.7f + row * 9.1f + x0)), Stone);
                x += w;
            }
        }
        b.Block((x0 + x1) / 2, y0, z, x1 - x0 - 0.4f, y1 - y0 - 0.4f, d - 1, C(92, 86, 80), Stone);
    }

    static void Furniture(Kit b, int pic)
    {
        switch (pic)
        {
            case T.D_BOOKCASE:
                b.Box(0, 0, -6, 59, 90, 1.6f, Mul(cDark, 0.7f), Wood);
                foreach (int x in new[] { -1, 1 })
                    b.Box(x * 28.6f, 0, 0, 2.6f, 88, 13, cDark, Wood);
                b.Box(0, 0, 0, 56, 4, 13, cDark, Wood);
                b.Box(0, 87, 0, 60, 3, 14, cWood, Wood);
                b.Box(0, 90, 0, 56, 2, 12, cDark, Wood);
                for (int i = 0; i < 5; i++)
                {
                    if (i > 0)
                        b.Box(0, 2.2f + i * 16.8f, 0, 55, 1.8f, 12.4f, cWood, Wood);
                    Books(b, -27, 27, 4 + i * 16.8f, 4.6f, 1, 13.6f, i + 1);
                }
                break;
            case T.D_BOOKROW:
                b.Box(0, 0, 0, 58, 72, 1.4f, Mul(cDark, 0.7f), Wood);
                foreach (int x in new[] { -1, 1 })
                    b.Box(x * 28.6f, 0, 0, 2.6f, 71, 23, cDark, Wood);
                b.Box(0, 0, 0, 56, 4, 23, cDark, Wood);
                b.Box(0, 71, 0, 60, 3, 24, cWood, Wood);
                for (int i = 0; i < 4; i++)
                {
                    if (i > 0)
                        b.Box(0, 2.2f + i * 16.8f, 0, 55, 1.8f, 22, cWood, Wood);
                    foreach (int k in new[] { -1, 1 })
                        Books(b, -27, 27, 4 + i * 16.8f, k * 9.6f, k, 13.6f, i * 2 + k + 20);
                }
                break;
            case T.D_DESK:
                foreach (int x in new[] { -1, 1 })
                {
                    b.Box(x * 18, 0, 0, 13, 22, 23, cDark, Wood);
                    for (int i = 0; i < 3; i++)
                    {
                        b.Box(x * 18, 1.6f + i * 6.8f, 11.6f, 11, 5.8f, 0.9f, cWood, Wood);
                        b.Ball(P(x * 18, 4.6f + i * 6.8f, 12.6f), 0.9f, 0.9f, 0.9f, cGold, Iron, 0, 8);
                    }
                }
                Planks(b, 22, 52, 26, 3, 2.4f);
                Open(b, P(0, 25, 1), Quaternion.identity);
                b.Lathe(P(13, 24.4f, -6), cInk, Plain, 10, 0, 0, 1.9f, 0, 2, 2, 1, 2.6f, 0.9f, 3.4f, 0, 3.4f);
                b.Blade(P(13, 27, -6), 0.8f, 9, 30, 3, cPaper);
                b.Lathe(P(-15, 24.4f, -5), cGold, Iron, 12, 3.2f, 0, 3.2f, 0.7f, 1.2f, 1);
                b.Candle(-15, 25, -5, 9);
                for (int i = 0; i < 3; i++)
                    b.Box(19, 24.4f + i * 2.2f, 4, 8.5f - i * 0.6f, 2, 6.5f, cBooks[i + 1], Plain, i * 14);
                b.Rod(P(-20, 25.4f, 6), P(-11, 25.4f, 8), 1.1f, 1.1f, cPaper, Plain, 9);
                break;
            case T.D_LECTERN:
                b.Box(0, 0, 0, 18, 3, 16, cDark, Wood);
                b.Lathe(P(0, 3, 0), cWood, Wood, 12, 3.4f, 0, 2, 3, 2, 12, 3.2f, 15, 2, 18, 2.2f, 30);
                b.Box(P(0, 35, 1), P(21, 1.8f, 15), cWood, Wood, Quaternion.Euler(24, 0, 0));
                b.Box(P(0, 32.8f, 8.4f), P(21, 2.6f, 1.4f), cDark, Wood, Quaternion.Euler(24, 0, 0));
                Open(b, P(0, 36.6f, 1), Quaternion.Euler(24, 0, 0));
                break;
            case T.D_GLOBE:
                for (int i = 0; i < 3; i++)
                {
                    float a = i * 2.094f;
                    b.Rod(P(Mathf.Cos(a) * 3, 11, Mathf.Sin(a) * 3), P(Mathf.Cos(a) * 9, 0, Mathf.Sin(a) * 9), 1.2f, 1, cDark, Wood, 8);
                }
                b.Rod(P(0, 9, 0), P(0, 17, 0), 2, 1.4f, cDark, Wood, 10);
                b.Ball(P(0, 28, 0), 10, 10, 10, C(74, 112, 128), Plain, 0, 20);
                foreach (
                    var (x, y, z, r) in new[]
                    {
                        (5f, 32f, 6f, 4.4f),
                        (-6f, 28f, 6f, 4f),
                        (2f, 22f, 7f, 3.4f),
                        (4f, 30f, -7f, 5f),
                        (-6f, 24f, -6f, 4f),
                    }
                )
                    b.Ball(P(x, y, z), r, r * 0.9f, r, C(158, 140, 84), Plain, 0.3f, 10, x);
                b.Ring(P(0, 28, 0), P(0.35f, 0, 1).normalized, 11.2f, 0.6f, cGold, Iron, 22);
                b.Ring(P(0, 28, 0), Vector3.up, 11.4f, 0.8f, cDark, Wood, 22);
                b.Ball(P(0, 40.4f, 0), 1.2f, 1.2f, 1.2f, cGold, Iron, 0, 8);
                break;
            case T.D_BOOKPILE:
                for (int i = 0; i < 6; i++)
                    b.Box(
                        P(-2 + Rnd(i) * 1.6f, 1.5f + i * 2.7f, Rnd(i + 5) * 1.6f - 1),
                        P(13 - i * 0.7f, 2.5f, 9.5f - i * 0.4f),
                        cBooks[i],
                        Plain,
                        Quaternion.Euler(0, Rnd(i + 9) * 60 - 30, 0)
                    );
                b.Box(P(7.4f, 1.3f, 5), P(10, 2.4f, 7.4f), cBooks[6], Plain, Quaternion.Euler(0, 52, 0));
                b.Box(P(7, 3.7f, 4.6f), P(9, 2.2f, 7), cBooks[2], Plain, Quaternion.Euler(0, 20, 0));
                break;
            case T.D_STOVE:
                Bricks(b, -31, -17, 0, 30, 0, 24);
                Bricks(b, 17, 31, 0, 30, 0, 24);
                Bricks(b, -17, 17, 0, 6, 0, 24);
                Bricks(b, -17, 17, 24, 30, 0, 24);
                b.Box(0, 6, -11, 34, 18, 2, cInk, Plain);
                Logs(b, 0, 6, 1, 1.1f);
                b.Box(0, 30, 0, 62, 2.4f, 26, cBlack, Iron);
                // los pucheros
                b.Lathe(P(-18, 32.4f, 2), cCopper, Iron, 18, 0, 0, 7.4f, 0, 8, 2, 8, 9, 7.2f, 9, 7, 2, 0, 1.6f);
                b.Disk(P(-18, 39.6f, 2), Vector3.right, Vector3.forward, 7.2f, Vector3.up, C(156, 84, 40), Plain, 16);
                b.Rod(P(-25, 40, 2), P(-31, 41, 4), 0.8f, 0.8f, cIron, Iron, 7);
                b.Lathe(P(3, 32.4f, 0), cBlack, Iron, 18, 0, 0, 6, 0.4f, 9, 4, 9, 8, 7, 12, 7.8f, 12.6f, 0, 14);
                b.Ball(P(3, 46.6f, 0), 1.2f, 1.2f, 1.2f, cIron, Iron, 0, 8);
                b.Lathe(P(21, 32.4f, 2), cIron, Iron, 16, 0, 0, 7, 0, 8.4f, 2, 7.6f, 2, 0, 1);
                b.Rod(P(21, 34, 10), P(21, 35, 15), 0.8f, 0.7f, cIron, Iron, 7);
                foreach (float x in new[] { -3f, 1.5f })
                    b.Ball(P(21 + x, 34, 2), 2.4f, 1, 2.2f, C(232, 214, 150), Plain, 0, 9);
                // la campana y el tiro, con el cazo y las ollas colgados
                for (int i = 0; i < 6; i++)
                    Bricks(b, -30 + i * 2.6f, 30 - i * 2.6f, 62 + i * 5, 67 + i * 5, -2 - i * 0.9f, 22 - i * 1.8f);
                foreach (int x in new[] { -1, 1 })
                    b.Box(x * 29, 32, -9, 4, 30, 6, cDark, Wood);
                b.Box(0, 59.6f, 9.6f, 62, 3.4f, 3.4f, cDark, Wood);
                foreach (var (x, r) in new[] { (-20f, 4f), (-8f, 3.2f), (14f, 3.6f), (24f, 2.8f) })
                {
                    b.Rod(P(x, 59, 11.4f), P(x, 52, 11.4f), 0.5f, 0.5f, cIron, Iron, 6);
                    b.Ball(P(x, 50, 11.4f), r, r * 0.9f, 1.4f, cCopper, Iron, 0, 12);
                }
                break;
            case T.D_COUNTER:
                Legs(b, 27, 9, 24, 4, cDark);
                b.Box(0, 7, 0, 54, 2, 19, cWood, Wood);
                Planks(b, 24, 60, 24, 3, 3);
                // debajo, ollas; encima, la tabla con el cuchillo, el pan, las verduras y el queso
                Jar(b, -16, 9, 0, 6, 12, cClay);
                Jar(b, -2, 9, 1, 5, 9, Mul(cClay, 0.7f));
                b.Lathe(P(14, 9, 0), cCopper, Iron, 16, 0, 0, 7, 0, 7.6f, 8, 6.8f, 8, 0, 6);
                b.Box(-9, 27, 1, 20, 1.4f, 14, Mul(cWood, 1.25f), Wood);
                b.Box(P(-3, 28.8f, 5), P(9, 0.4f, 2), Mul(cIron, 1.5f), Iron, Quaternion.Euler(0, 24, 0));
                b.Rod(P(2, 28.9f, 3), P(5.4f, 28.9f, 1.4f), 0.8f, 0.8f, cDark, Wood, 7);
                for (int i = 0; i < 4; i++)
                    b.Rod(P(-15 + i * 2.6f, 29.2f, -3), P(-14 + i * 2.6f, 29, 3.4f), 1.2f, 0.2f, C(216, 110, 36), Plain, 8);
                Loaf(b, -23, 27, 3);
                Loaf(b, -23, 27, -6, 0.9f);
                b.Ball(P(10, 31, -4), 4.4f, 4, 4.4f, C(112, 158, 74), Plain, 0.18f, 12);
                b.Ball(P(17, 30.4f, -5), 3.8f, 3.5f, 3.8f, C(126, 168, 82), Plain, 0.18f, 12, 4);
                foreach (var (x, z) in new[] { (10f, 5f), (13.6f, 6f), (12f, 2f) })
                    b.Ball(P(x, 28.8f, z), 1.9f, 1.8f, 1.9f, C(190, 46, 32), Plain, 0, 9);
                b.Rod(P(23, 27, 3), P(23, 31.4f, 3), 5, 5, C(226, 180, 74), Plain, 16);
                b.Box(P(26, 29.3f, 6), P(3.4f, 4.6f, 3.4f), C(240, 206, 112), Plain, Quaternion.Euler(0, 40, 0));
                break;
            case T.D_DRESSER:
                b.Box(0, 0, 0, 55, 28, 15, cDark, Wood);
                foreach (int x in new[] { -1, 1 })
                {
                    b.Box(x * 13.4f, 3, 7.4f, 24, 18, 1.2f, cWood, Wood);
                    b.Ball(P(x * 3.4f, 12, 8.6f), 1, 1, 1, cGold, Iron, 0, 8);
                    b.Box(x * 13.4f, 22, 7.4f, 24, 5, 1.2f, cWood, Wood);
                    b.Ball(P(x * 13.4f, 24.5f, 8.6f), 0.9f, 0.9f, 0.9f, cGold, Iron, 0, 8);
                    b.Box(x * 26, 30, -2.6f, 2.4f, 54, 10, cDark, Wood);
                }
                b.Box(0, 28, 0, 56, 2.2f, 16, cWood, Wood);
                b.Box(0, 30, -7, 52, 54, 1.4f, Mul(cDark, 0.75f), Wood);
                b.Box(0, 84, -2, 56, 3.4f, 12, cWood, Wood);
                for (int i = 0; i < 3; i++)
                {
                    float y = 31 + i * 17;
                    if (i > 0)
                        b.Box(0, y - 1.6f, -2.6f, 50, 1.6f, 10, cWood, Wood);
                    for (int k = 0; k < 4; k++) // los platos, de pie
                        b.Rod(
                            P(-18 + k * 12, y + 5.6f, -5),
                            P(-18 + k * 12, y + 5.9f, -4.3f),
                            5.2f,
                            5.2f,
                            (i + k) % 3 == 0 ? C(92, 122, 156) : C(206, 200, 184),
                            Plain,
                            16
                        );
                    for (int k = 0; k < 3; k++)
                        Jar(
                            b,
                            -12 + k * 12,
                            y,
                            0.4f,
                            2.4f,
                            6 + 2 * Rnd(i * 5 + k),
                            k % 2 == 0 ? cClay : cCopper,
                            k % 2 == 0 ? Plain : Iron
                        );
                }
                Jar(b, -18, 30.2f, 3, 4.4f, 12, cClay);
                break;
            case T.D_SINK:
                foreach (int x in new[] { -1, 1 })
                    b.Box(x * 17, 0, 0, 8, 18, 18, cStone, Stone);
                b.Box(0, 18, 0, 48, 3, 22, cStone, Stone);
                foreach (int k in new[] { -1, 1 })
                {
                    b.Box(k * 22.4f, 21, 0, 3.2f, 8, 22, cStone, Stone);
                    b.Box(0, 21, k * 9.4f, 42, 8, 3.2f, cStone, Stone);
                }
                b.Box(0, 21, 0, 42, 5, 16, C(60, 96, 112), Glow);
                b.Rod(P(12, 29, -9), P(12, 39, -9), 1.3f, 1.3f, cCopper, Iron, 9);
                b.Rod(P(12, 38.4f, -9), P(12, 36, -1), 1.2f, 1, cCopper, Iron, 9);
                Plate(b, -10, 26, 2, 5, C(206, 200, 184));
                // el cubo
                b.Lathe(P(0, 0, 2), cWood, Wood, 14, 0, 0.5f, 5, 0.5f, 6.4f, 12, 5.6f, 12, 4.6f, 2, 0, 2);
                b.Ring(P(0, 9, 2), Vector3.up, 6.2f, 0.5f, cIron, Iron, 14);
                break;
            case T.D_BASKET:
                b.Lathe(P(0, 0, 0), C(168, 126, 70), Grass, 16, 0, 0.3f, 7.4f, 0.3f, 10, 9, 10.6f, 9.4f, 9.4f, 9.6f, 8.6f, 7, 0, 7);
                foreach (float y in new[] { 3f, 6f, 9.2f })
                    b.Ring(P(0, y, 0), Vector3.up, 7.4f + y * 0.33f, 0.6f, C(132, 92, 48), Cloth, 16);
                for (int i = 0; i < 11; i++)
                {
                    float a = i * 2.4f,
                        r = 7 * Mathf.Sqrt(i / 11f);
                    var c =
                        i % 3 == 0 ? C(188, 44, 34)
                        : i % 3 == 1 ? C(206, 150, 52)
                        : C(120, 150, 60);
                    b.Ball(P(Mathf.Cos(a) * r, 11 - r * 0.25f, Mathf.Sin(a) * r), 2.6f, 2.5f, 2.6f, c, Plain, 0, 9);
                }
                for (int i = 0; i < 6; i++)
                    b.Rod(
                        P(Mathf.Cos(i * 0.628f) * 10, 9 + Mathf.Sin(i * 0.628f) * 10, 0),
                        P(Mathf.Cos(i * 0.628f + 0.628f) * 10, 9 + Mathf.Sin(i * 0.628f + 0.628f) * 10, 0),
                        0.8f,
                        0.8f,
                        C(132, 92, 48),
                        Cloth,
                        6
                    );
                break;
            case T.D_CASKS:
                foreach (int z in new[] { -1, 1 })
                {
                    b.Box(0, 0, z * 9, 64, 4, 3.4f, cDark, Wood);
                    b.Box(0, 29, z * 9, 40, 2, 3, cDark, Wood);
                }
                Cask(b, -16, 18, 14.6f, 28, 1);
                Cask(b, 15.6f, 18, 14.6f, 28, 2);
                Cask(b, 0, 44, 14, 28, 3);
                break;
            case T.D_WINERACK:
                foreach (int x in new[] { -1, 1 })
                    b.Box(x * 27.6f, 0, 0, 2.6f, 70, 15, cDark, Wood);
                b.Box(0, 0, -7, 56, 68, 1, Mul(cDark, 0.6f), Wood);
                for (int i = 0; i < 7; i++)
                {
                    b.Box(0, 2 + i * 10.8f, 0, 54, 1.4f, 14, cWood, Wood);
                    for (int k = 0; k < 7 && i < 6; k++)
                        if (Rnd(i * 7 + k) > 0.14f)
                        {
                            float x = -22.5f + k * 7.5f,
                                y = 6 + i * 10.8f;
                            var c = Rnd(i * 3 + k * 5) > 0.5f ? C(38, 66, 46) : C(72, 30, 32);
                            b.Rod(P(x, y, -6), P(x, y, 3.4f), 2.6f, 2.6f, c, Iron, 10);
                            b.Rod(P(x, y, 3.4f), P(x, y, 5), 2.6f, 1, c, Iron, 10);
                            b.Rod(P(x, y, 5), P(x, y, 8), 0.9f, 0.9f, cWax, Plain, 7);
                        }
                }
                break;
            case T.D_HEARTH:
                foreach (int x in new[] { -1, 1 })
                {
                    b.Box(x * 29, 0, 0, 13, 40, 17, cStone, Stone);
                    b.Rod(P(x * 29, 2, 8), P(x * 29, 38, 8), 3, 2.6f, Mul(cStone, 1.1f), Stone, 12);
                }
                b.Box(0, 0, 0, 72, 3, 18, Mul(cStone, 0.85f), Stone);
                b.Box(0, 3, -7.4f, 46, 38, 2, cInk, Plain);
                b.Box(0, 40, 0, 72, 9, 18, cStone, Stone);
                b.Box(0, 49, 0.4f, 72, 3, 18, Mul(cStone, 1.15f), Stone);
                b.Box(0, 52, -3, 54, 32, 11, Mul(cStone, 0.92f), Stone);
                Logs(b, 0, 3, 0, 1.5f);
                foreach (int x in new[] { -1, 1 })
                {
                    b.Rod(P(x * 14, 3, 6), P(x * 14, 13, 6), 1, 0.8f, cBlack, Iron, 8);
                    b.Ball(P(x * 14, 14, 6), 1.8f, 1.8f, 1.8f, cBlack, Iron, 0, 8);
                    b.Lathe(P(x * 30, 52, 3), cGold, Iron, 10, 2.6f, 0, 2.4f, 0.8f, 1.2f, 1);
                    b.Candle(x * 30, 52.6f, 3, 8);
                }
                // el blasón, con dos espadas
                b.Lathe(P(0, 60, 2.6f), cRed, Cloth, 4, 0, 0, 7, 8, 7.4f, 15, 0, 15.6f);
                b.Box(0, 64, 9.4f, 2, 9, 0.6f, cGold, Iron);
                foreach (int x in new[] { -1, 1 })
                    b.Box(P(x * 2, 68, 3.4f), P(1.6f, 36, 0.6f), Mul(cIron, 1.4f), Iron, Quaternion.Euler(0, 0, x * 48));
                break;
            case T.D_CANOPY:
                foreach (int x in new[] { -1, 1 })
                foreach (int z in new[] { -1, 1 })
                {
                    b.Rod(P(x * 27, 0, z * 20.6f), P(x * 27, 78, z * 20.6f), 2, 1.5f, cDark, Wood, 10);
                    b.Ball(P(x * 27, 30, z * 20.6f), 2.6f, 2.4f, 2.6f, cWood, Wood, 0, 10);
                    for (int i = 0; i < 4; i++) // las cortinas, recogidas
                        b.Rod(
                            P(x * (26 - i * 1.9f), 77, z * 20.6f),
                            P(x * (26 - i * 0.6f), 16, z * 21),
                            1.8f,
                            1.4f,
                            Mul(C(104, 24, 34), 0.8f + 0.1f * i),
                            Cloth,
                            7
                        );
                }
                b.Box(0, 76, 0, 60, 3, 46, cDark, Wood);
                b.Box(0, 79, 0, 56, 3, 42, C(104, 24, 34), Cloth);
                foreach (int z in new[] { -1, 1 })
                    for (int i = 0; i < 9; i++)
                        b.Box(-25 + i * 6.3f, 70 + (i % 2), z * 22, 6, 7, 0.9f, Mul(C(124, 32, 40), 0.85f + 0.2f * (i % 2)), Cloth);
                b.Box(0, 8, 0, 54, 7, 40, cWood, Wood);
                b.Box(0, 15, 0, 52, 7, 38, C(208, 200, 180), Cloth);
                b.Box(-26.4f, 14, 0, 2.4f, 34, 38, cWood, Wood);
                b.Box(6, 17, 0, 42, 6.4f, 41.6f, C(118, 28, 38), Cloth);
                b.Box(-14, 20.6f, 0, 6, 3.6f, 41.8f, cGold, Cloth);
                foreach (int z in new[] { -1, 1 })
                    b.Ball(P(-20, 25, z * 9), 4.6f, 3.2f, 8, C(226, 220, 204), Cloth);
                break;
            case T.D_WARDROBE:
                b.Box(0, 4, 0, 46, 74, 18, cDark, Wood);
                b.Box(0, 0, 0, 48, 5, 20, cWood, Wood);
                b.Box(0, 77, 0, 48, 3.4f, 20, cWood, Wood);
                b.Box(0, 80.4f, 0, 34, 3, 16, cDark, Wood);
                foreach (int x in new[] { -1, 1 })
                {
                    b.Box(x * 11, 7, 9, 20.6f, 68, 1.4f, cWood, Wood);
                    foreach (var (y, h) in new[] { (10f, 26f), (40f, 32f) })
                        b.Box(x * 11, y, 9.8f, 14, h, 1, Mul(cDark, 1.1f), Wood);
                    b.Ring(P(x * 2.8f, 38, 10.4f), Vector3.forward, 1.5f, 0.4f, cGold, Iron, 9);
                }
                break;
            case T.D_VANITY:
                Legs(b, 19, 6.6f, 24, 2.6f, cDark);
                b.Box(0, 18, 0, 42, 6, 16, cWood, Wood);
                b.Box(0, 24, 0, 44, 2, 18, cDark, Wood);
                foreach (int x in new[] { -1, 1 })
                {
                    b.Ball(P(x * 10, 21, 8.8f), 0.9f, 0.9f, 0.9f, cGold, Iron, 0, 8);
                    b.Rod(P(x * 12.6f, 26, -6), P(x * 12.6f, 58, -6), 1.2f, 1, cDark, Wood, 8);
                }
                b.Rod(P(0, 46, -7), P(0, 46, -5.6f), 13, 13, cGold, Iron, 24);
                b.Rod(P(0, 46, -5.6f), P(0, 46, -5), 11.4f, 11.4f, C(168, 184, 196), Iron, 24);
                b.Lathe(P(-10, 26, 2), C(206, 200, 184), Plain, 16, 0, 0, 3, 0, 7, 4.4f, 6.4f, 4.4f, 2.6f, 1.2f, 0, 1.2f);
                Jar(b, 5, 26, -1, 3.4f, 10, C(206, 200, 184));
                Jar(b, 13, 26, 2, 1.8f, 5, cGlass, Glow);
                Jar(b, 17, 26, -1, 1.5f, 4, C(160, 76, 96), Glow);
                break;
            case T.D_CHAIR:
                Legs(b, 6.4f, 6.4f, 15, 1.9f, cDark);
                foreach (int x in new[] { -1, 1 })
                {
                    b.Box(x * 6.4f, 15, -6.8f, 2, 26, 2, cDark, Wood);
                    b.Ball(P(x * 6.4f, 41.4f, -6.8f), 1.2f, 1.1f, 1.2f, cWood, Wood, 0, 8);
                    b.Box(x * 6.4f, 5, 0, 1.3f, 1.6f, 12, cDark, Wood);
                }
                b.Box(0, 15, 0, 15.6f, 2, 15.4f, cWood, Wood);
                b.Box(0, 17, 0.6f, 12.6f, 1.6f, 12.4f, cRed, Cloth);
                foreach (float y in new[] { 22f, 28f, 35f })
                    b.Box(0, y, -6.8f, 11.4f, 3.4f, 1.2f, cWood, Wood);
                break;
            case T.D_BENCH:
                foreach (int x in new[] { -1, 1 })
                    b.Box(x * 20, 0, 0, 3, 13, 10, cDark, Wood);
                b.Box(0, 5, 0, 40, 2, 2, cDark, Wood);
                b.Box(0, 13, 0, 52, 2.6f, 12, cWood, Wood);
                break;
            case T.D_BANQUET:
                foreach (int x in new[] { -38, 0, 38 })
                {
                    b.Box(x, 0, 0, 4, 21, 18, cDark, Wood);
                    b.Box(x, 0, 0, 5, 3, 24, cDark, Wood);
                }
                Planks(b, 21, 94, 30, 4, 3);
                b.Box(0, 24, 0, 90, 0.5f, 16, cRed, Cloth);
                for (int i = 0; i < 4; i++)
                    foreach (int z in new[] { -1, 1 })
                    {
                        float x = -34 + i * 22.6f;
                        Plate(b, x, 24.3f, z * 10.4f, 4.6f, Mul(cIron, 1.4f));
                        Goblet(b, x + 6.6f, 24, z * 9, cGold);
                        if ((i + z) % 2 == 0)
                            b.Ball(P(x, 26.4f, z * 10.4f), 2.8f, 1.8f, 2.2f, C(150, 76, 48), Plain, 0, 10);
                    }
                // el asado, el frutero y los candelabros
                b.Lathe(P(0, 24.5f, 0), cGold, Iron, 18, 0, 0, 9, 0.3f, 11, 1.4f, 9, 1.4f, 0, 0.8f);
                b.Ball(P(0, 29, 0), 8, 4.4f, 5.4f, C(164, 86, 44), Plain);
                foreach (int z in new[] { -1, 1 })
                    b.Bone(P(7, 29, z * 2.4f), P(12, 31, z * 3.4f), 0.7f);
                b.Lathe(P(22, 24.5f, 0), cGold, Iron, 14, 0, 0, 3, 0, 1, 1.4f, 1, 4, 6.4f, 7, 5.8f, 7, 0, 5);
                for (int i = 0; i < 7; i++)
                    b.Ball(
                        P(22 + Mathf.Cos(i * 1.05f) * (i < 6 ? 3.4f : 0), i < 6 ? 32.4f : 34.6f, Mathf.Sin(i * 1.05f) * (i < 6 ? 3.4f : 0)),
                        2,
                        2,
                        2,
                        i % 2 == 0 ? C(176, 40, 36) : C(128, 156, 60),
                        Plain,
                        0,
                        8
                    );
                Loaf(b, -12.6f, 24.5f, 0, 0.9f);
                foreach (int x in new[] { -25, 37 })
                {
                    b.Lathe(P(x, 24.5f, 0), cGold, Iron, 10, 3.4f, 0, 3, 1, 0.9f, 2, 0.8f, 7, 2, 8);
                    b.Rod(P(x - 5, 31, 0), P(x + 5, 31, 0), 0.6f, 0.6f, cGold, Iron, 7);
                    b.Candle(x, 32.4f, 0, 6);
                    b.Candle(x - 5, 31, 0, 5.4f);
                    b.Candle(x + 5, 31, 0, 5.4f);
                }
                break;
            case T.D_ARMOR:
                b.Box(0, 0, 0, 22, 3, 18, cDark, Wood);
                foreach (int x in new[] { -1, 1 })
                {
                    b.Ball(P(x * 4.6f, 4.4f, 2.6f), 2.6f, 1.8f, 4.6f, cIron, Iron);
                    b.Rod(P(x * 4.6f, 4, 0), P(x * 4.6f, 17, 0), 2.4f, 3, cIron, Iron, 10);
                    b.Ball(P(x * 4.6f, 18, 0.8f), 3.2f, 3, 3.2f, Mul(cIron, 1.2f), Iron);
                    b.Rod(P(x * 4.6f, 18, 0), P(x * 3.8f, 31, 0), 3.2f, 3.8f, cIron, Iron, 10);
                    b.Ball(P(x * 9.8f, 47, 0), 4.6f, 4, 4.6f, Mul(cIron, 1.2f), Iron);
                    b.Rod(P(x * 10.4f, 46, 0), P(x * 10.6f, 36, 1), 2.4f, 2.2f, cIron, Iron, 9);
                    b.Rod(P(x * 10.6f, 36, 1), P(x * 2, 31, 8.4f), 2.3f, 1.9f, cIron, Iron, 9);
                    b.Ball(P(x * 1.6f, 31, 8.8f), 2.1f, 2.1f, 2.1f, cIron, Iron, 0, 8);
                }
                b.Lathe(P(0, 28, 0), Mul(cIron, 1.1f), Iron, 16, 9, 0, 7.4f, 4, 6.6f, 8, 8.4f, 14, 8.6f, 19, 5, 23, 3, 24);
                b.Ball(P(0, 56.4f, 0), 5, 6, 5.4f, Mul(cIron, 1.15f), Iron, 0, 14);
                b.Box(0, 56.6f, 4.8f, 6.6f, 1.2f, 1.4f, cInk, Plain);
                b.Blade(P(0, 61, -1), 1.6f, 7, 0, -6, C(150, 30, 28));
                b.Box(0, 4, 9, 2, 27, 0.8f, Mul(cIron, 1.4f), Iron);
                b.Box(0, 29.6f, 9, 9, 1.6f, 1.6f, cGold, Iron);
                b.Rod(P(0, 31, 9), P(0, 37, 9), 0.8f, 0.8f, cDark, Wood, 7);
                break;
            case T.D_SPEARS:
                foreach (int x in new[] { -1, 1 })
                    b.Box(x * 26, 0, 0, 3, 44, 12, cDark, Wood);
                foreach (float y in new[] { 4f, 36f })
                    b.Box(0, y, -2, 52, 3, 4, cWood, Wood);
                b.Box(0, 0, 0, 52, 3, 12, cWood, Wood);
                for (int i = 0; i < 9; i++)
                {
                    float x = -21 + i * 5.3f,
                        h = 52 + 5 * Rnd(i);
                    if (i % 3 == 1) // una espada, apoyada en la punta
                    {
                        b.Box(x, 4, 2.4f, 2, 32, 0.7f, Mul(cIron, 1.45f), Iron);
                        b.Box(x, 36, 2.4f, 8, 1.4f, 1.6f, cGold, Iron);
                        b.Rod(P(x, 37, 2.4f), P(x, 43, 2.4f), 0.8f, 0.8f, cDark, Wood, 7);
                        b.Ball(P(x, 44, 2.4f), 1.3f, 1.3f, 1.3f, cGold, Iron, 0, 8);
                        continue;
                    }
                    b.Rod(P(x, 3, 1), P(x, h, 1), 0.8f, 0.7f, cWood, Wood, 7);
                    if (i % 3 == 0)
                        b.Lathe(P(x, h, 1), Mul(cIron, 1.3f), Iron, 6, 0.9f, 0, 2, 3, 0, 9);
                    else
                    {
                        b.Box(x + 2.4f, h - 6, 1, 5, 8, 0.8f, Mul(cIron, 1.2f), Iron);
                        b.Lathe(P(x, h, 1), cIron, Iron, 6, 0.9f, 0, 0, 6);
                    }
                }
                break;
            case T.D_FORGE:
                Bricks(b, -28, 28, 0, 24, 0, 30);
                b.Box(0, 24, 0, 58, 2.4f, 30, cStone, Stone);
                foreach (int x in new[] { -1, 1 })
                    b.Box(x * 26, 26.4f, 0, 5, 4, 28, cStone, Stone);
                b.Box(0, 26, 0, 46, 2, 24, C(232, 82, 22), Glow);
                for (int i = 0; i < 26; i++)
                    b.Ball(
                        P((Rnd(i) - 0.5f) * 40, 28.4f, (Rnd(i + 40) - 0.5f) * 20),
                        2.4f,
                        1.8f,
                        2.3f,
                        i % 3 == 0 ? C(255, 120, 40) : C(56, 46, 44),
                        i % 3 == 0 ? Glow : Stone,
                        0.4f,
                        7,
                        i
                    );
                for (int i = 0; i < 5; i++)
                    b.Flame(-10 + i * 5, 28, -4 + 3 * (i % 2), 1.5f);
                b.Box(P(6, 31, 7), P(3, 1, 20), C(255, 150, 60), Glow, Quaternion.Euler(8, 18, 0));
                for (int i = 0; i < 6; i++)
                    b.Box(0, 62 + i * 5.6f, -4 - i, 56 - i * 6, 5.8f, 22 - i * 2, cBlack, Iron);
                foreach (int x in new[] { -1, 1 })
                    b.Box(x * 26, 30, -11, 3, 33, 3, cIron, Iron);
                break;
            case T.D_WORKBENCH:
                Legs(b, 26, 8, 24, 4.6f, cDark);
                b.Box(0, 6, 0, 52, 2, 17, cDark, Wood);
                Planks(b, 24, 60, 22, 3, 3.6f);
                b.Box(0, 27, -10, 60, 22, 1.4f, cDark, Wood);
                // las herramientas del tablero
                for (int i = 0; i < 5; i++)
                {
                    float x = -22 + i * 8;
                    b.Rod(P(x, 31, -8.6f), P(x, 40, -8.6f), 0.9f, 0.8f, cWood, Wood, 7);
                    if (i % 2 == 0)
                        b.Box(x, 40, -8.6f, 6, 3, 2, cIron, Iron);
                    else
                        b.Box(x, 40, -8.6f, 1.8f, 6, 0.6f, Mul(cIron, 1.4f), Iron);
                }
                b.Box(P(20, 39, -8.6f), P(14, 5, 0.6f), Mul(cIron, 1.3f), Iron, Quaternion.Euler(0, 0, -20));
                // el tornillo, una tabla a medio serrar y las virutas
                b.Box(25, 27.6f, 7, 7, 6, 4, cBlack, Iron);
                b.Box(25, 27.6f, 12, 7, 6, 2, cIron, Iron);
                b.Rod(P(25, 30, 11), P(25, 30, 15), 0.8f, 0.8f, cIron, Iron, 8);
                b.Box(-6, 27.6f, 3, 34, 1.8f, 6, Mul(cWood, 1.3f), Wood, 7);
                b.Box(2, 29.4f, 3, 9, 3.4f, 4, cDark, Wood, 7);
                for (int i = 0; i < 12; i++)
                    b.Ring(P((Rnd(i) - 0.5f) * 44, 28.4f, Rnd(i + 20) * 14 - 5), P(Rnd(i), 0.3f, 1).normalized, 1, 0.25f, cStraw, Plain, 6);
                b.Box(-14, 8, 0, 18, 6, 12, Mul(cWood, 0.8f), Wood);
                b.Rod(P(4, 9.6f, 0), P(24, 9.6f, 2), 1.7f, 1.7f, cWood, Wood, 8);
                break;
            case T.D_GRINDER:
                foreach (int z in new[] { -1, 1 })
                foreach (int x in new[] { -1, 1 })
                    b.Rod(P(x * 12, 0, z * 8), P(x * 3, 20, z * 6), 1.7f, 1.5f, cDark, Wood, 8);
                b.Rod(P(0, 20, -3), P(0, 20, 3), 13, 13, cStone, Stone, 24);
                b.Rod(P(0, 20, -10), P(0, 20, 10), 1, 1, cIron, Iron, 8);
                b.Rod(P(0, 20, 10), P(0, 13, 10), 0.9f, 0.9f, cIron, Iron, 7);
                b.Rod(P(0, 13, 10), P(0, 13, 13), 1.1f, 1.1f, cWood, Wood, 8);
                b.Box(0, 5, 0, 20, 4, 9, cWood, Wood);
                break;
            case T.D_FONT:
                b.Lathe(
                    P(0, 0, 0),
                    cStone,
                    Stone,
                    8,
                    0,
                    0,
                    12,
                    0,
                    12,
                    3,
                    7,
                    6,
                    5,
                    10,
                    5,
                    19,
                    8,
                    23,
                    12.6f,
                    27,
                    13,
                    34,
                    10.6f,
                    34,
                    9.4f,
                    29,
                    0,
                    28
                );
                b.Disk(P(0, 32, 0), Vector3.right, Vector3.forward, 10.6f, Vector3.up, C(70, 112, 130), Glow, 16);
                b.Ring(P(0, 34, 0), Vector3.up, 11.8f, 0.7f, cGold, Iron, 8);
                break;
            case T.D_ORGAN:
                b.Box(0, 0, -3, 66, 34, 15, cDark, Wood);
                b.Box(0, 34, -4, 68, 3, 15, cWood, Wood);
                b.Box(0, 23, 6, 44, 3, 10, cWood, Wood);
                for (int i = 0; i < 25; i++)
                    b.Block(-18 + i * 1.5f, 26, 7, 1.3f, 0.9f, 7, cBone);
                for (int i = 0; i < 24; i++)
                    if (i % 7 != 2 && i % 7 != 6)
                        b.Block(-17.2f + i * 1.5f, 26.9f, 5.4f, 0.8f, 0.8f, 4, cInk);
                b.Box(P(0, 33, 4.6f), P(16, 9, 0.6f), cPaper, Plain, Quaternion.Euler(-14, 0, 0));
                for (int i = 0; i < 15; i++)
                {
                    float x = -28 + i * 4,
                        k = Mathf.Abs(i - 7) / 7f,
                        h = 62 - 26 * k + (i % 2) * 4;
                    b.Rod(P(x, 37, -3), P(x, 42, -3), 0.6f, 1.8f, C(178, 172, 158), Iron, 10);
                    b.Rod(P(x, 42, -3), P(x, 40 + h, -3), 1.8f, 1.8f, C(190, 184, 168), Iron, 10);
                    b.Box(x, 45, -1.3f, 2, 1.8f, 0.6f, cInk, Plain);
                }
                foreach (int x in new[] { -1, 1 })
                    b.Box(x * 32, 37, -4, 4, 50, 8, cDark, Wood);
                b.Box(0, 56, -6, 60, 3, 2, cWood, Wood);
                b.Box(0, 0, 8.4f, 26, 3, 4, cDark, Wood);
                break;
            case T.D_ALCHEMY:
                Legs(b, 25, 9, 24, 4, cDark);
                Planks(b, 24, 58, 24, 3, 3);
                // el alambique
                b.Lathe(P(-16, 27, 0), cCopper, Iron, 16, 0, 0, 3, 0, 7, 4, 7.6f, 9, 5, 14, 2, 17, 4, 20, 3, 24, 0, 25);
                b.Rod(P(-14, 49, 0), P(-2, 45, 2), 1.1f, 0.8f, cCopper, Iron, 8);
                b.Rod(P(-2, 45, 2), P(1, 36, 2), 0.8f, 0.6f, cCopper, Iron, 8);
                foreach (
                    var (x, z, s, c) in new[]
                    {
                        (1f, 2f, 1.1f, C(88, 214, 110)),
                        (10f, -4f, 0.9f, C(214, 84, 170)),
                        (15f, 4f, 1.2f, C(84, 150, 226)),
                        (23f, -3f, 0.8f, C(232, 168, 60)),
                    }
                )
                {
                    b.Ball(P(x, 27 + 3.6f * s, z), 3.9f * s, 3.7f * s, 3.9f * s, c, Glow, 0, 12);
                    b.Rod(P(x, 27 + 6.6f * s, z), P(x, 27 + 11.6f * s, z), 1.2f * s, 1.1f * s, cGlass, Glow, 9);
                    b.Rod(P(x, 27 + 11.4f * s, z), P(x, 27 + 12.8f * s, z), 1.3f * s, 1.3f * s, cWood, Plain, 8);
                }
                Open(b, P(-2, 27.6f, -6), Quaternion.Euler(0, 14, 0), 0.8f);
                b.Skull(24, 27, 6, 0.9f, 20);
                b.Lathe(P(8, 27, 7), cStone, Stone, 12, 0, 0, 2.4f, 0, 3.4f, 4, 2.8f, 4, 0, 1.4f);
                b.Rod(P(8, 29, 7), P(10.4f, 34, 6), 0.9f, 0.6f, cStone, Stone, 7);
                break;
            case T.D_JARS:
                b.Box(0, 0, -6, 47, 78, 1.4f, Mul(cDark, 0.7f), Wood);
                foreach (int x in new[] { -1, 1 })
                    b.Box(x * 22.8f, 0, 0, 2.4f, 78, 13, cDark, Wood);
                b.Box(0, 77, 0, 48, 3, 14, cWood, Wood);
                for (int i = 0; i < 5; i++)
                {
                    float y = 2 + i * 15.4f;
                    b.Box(0, y, 0, 44, 1.8f, 12.4f, cWood, Wood);
                    for (int k = 0; k < 6; k++)
                    {
                        float q = Rnd(i * 6 + k),
                            x = -18 + k * 7.2f;
                        var c =
                            q < 0.25f ? cClay
                            : q < 0.45f ? C(96, 196, 104)
                            : q < 0.6f ? C(196, 92, 160)
                            : q < 0.8f ? C(206, 200, 184)
                            : C(86, 142, 206);
                        bool lit = q >= 0.25f && q < 0.6f || q >= 0.8f;
                        if (i == 2 && k == 4)
                            b.Skull(x, y + 1.8f, 1, 0.85f);
                        else
                            Jar(b, x, y + 1.8f, 1.6f, 2.7f, 7 + 4 * Rnd(q * 50), c, lit ? Glow : Plain);
                    }
                }
                break;
            case T.D_TUB:
                b.Lathe(P(0, 0, 0), cWood, Wood, 22, 0, 1, 15, 1, 17, 24, 15.6f, 24, 14, 4, 0, 4);
                foreach (float y in new[] { 5f, 18f })
                    b.Ring(P(0, y, 0), Vector3.up, 15.4f + y * 0.08f, 0.9f, cIron, Iron, 24);
                b.Disk(P(0, 20, 0), Vector3.right, Vector3.forward, 15.6f, Vector3.up, C(120, 160, 172), Glow, 22);
                for (int i = 0; i < 12; i++)
                    b.Ball(P(Mathf.Cos(i * 1.9f) * 9, 20.3f, Mathf.Sin(i * 1.9f) * 10), 2.4f, 1.4f, 2.4f, C(226, 232, 232), Plain, 0, 8);
                b.Box(P(16, 20, 0), P(2, 12, 11), C(214, 206, 188), Cloth);
                break;
            case T.D_THRONE:
                b.Box(0, 0, 0, 34, 5, 30, cStone, Stone);
                b.Box(0, 5, -1, 26, 16, 22, cDark, Wood);
                b.Box(0, 21, 0, 23, 3, 20, cRed, Cloth);
                b.Box(0, 21, -11, 26, 46, 4, cDark, Wood);
                b.Box(0, 26, -8.6f, 19, 36, 1.4f, cRed, Cloth);
                foreach (int x in new[] { -1, 1 })
                {
                    b.Box(x * 13.6f, 21, 0, 4, 12, 21, cDark, Wood);
                    b.Rod(P(x * 13.6f, 34, -8), P(x * 13.6f, 34, 11), 2.3f, 2.3f, cGold, Iron, 10);
                    b.Ball(P(x * 13.6f, 34, 11.6f), 3, 3, 3, cGold, Iron);
                    b.Box(x * 12.6f, 21, -10.6f, 3, 50, 5, cGold, Iron);
                    b.Lathe(P(x * 12.6f, 71, -10.6f), cGold, Iron, 8, 2.4f, 0, 2.6f, 2, 0, 7);
                }
                b.Box(0, 66, -11, 24, 5, 4, cGold, Iron);
                b.Ball(P(0, 72, -10.6f), 3.6f, 3.6f, 2, C(176, 30, 40), Glow, 0, 12);
                break;
            case T.D_HARP:
                b.Box(0, 0, 0, 20, 4, 12, cWood, Wood);
                b.Rod(P(-10, 4, 0), P(8, 52, 0), 3.4f, 1.8f, cWood, Wood, 10);
                b.Rod(P(12, 3, 0), P(13, 50, 0), 1.6f, 1.4f, cGold, Iron, 10);
                b.Rod(P(8, 52, 0), P(0, 57, 0), 1.8f, 1.8f, cGold, Iron, 9);
                b.Rod(P(0, 57, 0), P(13, 51, 0), 1.8f, 1.8f, cGold, Iron, 9);
                b.Ball(P(13, 53, 0), 2.6f, 2.6f, 2.6f, cGold, Iron);
                for (int i = 0; i < 9; i++)
                {
                    float t = (i + 1) / 10f;
                    b.Rod(P(-10 + 18 * t, 4 + 48 * t, 0), P(-10 + 18 * t + (1 - t) * 20, 6 + 46 * t, 0), 0.22f, 0.22f, cBone, Iron, 4);
                }
                break;
            case T.D_GAMES:
                b.Lathe(P(0, 0, 0), cDark, Wood, 14, 0, 0, 9, 0, 8, 2, 2.6f, 5, 2.2f, 16, 5, 21, 0, 21);
                b.Rod(P(0, 21, 0), P(0, 23.6f, 0), 16, 16, cWood, Wood, 24);
                b.Box(0, 23.6f, 0, 18, 1, 18, cDark, Wood);
                for (int i = 0; i < 64; i++)
                    b.Block(-7 + i % 8 * 2, 24.6f, -7 + i / 8 * 2, 2, 0.12f, 2, (i / 8 + i) % 2 == 0 ? cBone : C(70, 40, 30));
                for (int i = 0; i < 20; i++)
                {
                    int q = (int)(Rnd(i * 3.1f) * 63.9f);
                    b.Lathe(
                        P(-7 + q % 8 * 2, 24.7f, -7 + q / 8 * 2),
                        i % 2 == 0 ? C(232, 222, 196) : C(48, 34, 32),
                        Plain,
                        7,
                        0.8f,
                        0,
                        0.4f,
                        0.8f,
                        0.4f,
                        1.6f + i % 3 * 0.5f,
                        0.6f,
                        2.2f + i % 3 * 0.5f,
                        0,
                        2.9f + i % 3 * 0.5f
                    );
                }
                Goblet(b, 11.6f, 23.6f, 6, cGold);
                Goblet(b, -11.6f, 23.6f, -6, cGold);
                break;
            case T.D_PLANTER:
                b.Lathe(P(0, 0, 0), cClay, Plain, 16, 0, 0, 7, 0, 7.4f, 2, 10, 14, 11.4f, 14.4f, 11.4f, 17, 9.6f, 17, 9, 14, 0, 14);
                b.Disk(P(0, 15, 0), Vector3.right, Vector3.forward, 9.4f, Vector3.up, C(66, 48, 34), Grass, 14);
                b.Rod(P(0, 14, 0), P(1, 32, 0), 1.3f, 0.8f, cDark, Wood, 7);
                for (int i = 0; i < 46; i++)
                    b.Blade(
                        P((Rnd(i) - 0.5f) * 5, 15 + 17 * Rnd(i + 60), (Rnd(i + 20) - 0.5f) * 5),
                        1.5f + Rnd(i + 2),
                        10 + 9 * Rnd(i + 33),
                        Rnd(i + 77) * 360,
                        7 + 6 * Rnd(i + 11),
                        Mul(cLeaf, 0.75f + 0.6f * Rnd(i + 5))
                    );
                for (int i = 0; i < 6; i++)
                    b.Ball(P(Mathf.Cos(i) * 7, 32 + 9 * Rnd(i), Mathf.Sin(i) * 7), 1.5f, 1.4f, 1.5f, C(206, 64, 74), Plain, 0, 8);
                break;
            case T.D_COINS:
                b.Lathe(P(0, 0, 0), cGold, Iron, 18, 16.5f, 0, 14, 3, 9, 7, 4, 10, 0, 11);
                for (int i = 0; i < 90; i++)
                {
                    float a = i * 2.4f,
                        r = 15.5f * Mathf.Sqrt(i / 90f);
                    var at = P(Mathf.Cos(a) * r, 10.8f * (1 - r / 16.4f) + 0.4f, Mathf.Sin(a) * r * 0.9f);
                    var n = Quaternion.Euler(Rnd(i) * 50 - 25, 0, Rnd(i + 7) * 50 - 25) * Vector3.up;
                    b.Rod(at, at + n * 0.6f, 1.7f, 1.7f, Mul(cGold, 0.9f + 0.3f * Rnd(i + 3)), Iron, 8);
                }
                Goblet(b, 4, 9, 3, cGold);
                b.Lathe(P(-4, 9.4f, 1), cGold, Iron, 10, 4.2f, 0, 4.4f, 3, 4.2f, 3, 4, 0.4f);
                for (int i = 0; i < 5; i++)
                    b.Lathe(P(-4 + Mathf.Cos(i * 1.257f) * 4.3f, 12.2f, 1 + Mathf.Sin(i * 1.257f) * 4.3f), cGold, Iron, 5, 0.9f, 0, 0, 3);
                foreach (var (x, z, c) in new[] { (9f, -4f, C(196, 36, 48)), (-9f, 7f, C(48, 150, 92)), (1f, 10f, C(64, 92, 210)) })
                    b.Ball(P(x, 6.4f - Mathf.Abs(z) * 0.1f, z), 1.7f, 1.6f, 1.7f, c, Glow, 0.3f, 7);
                break;
            case T.D_LOOM:
                foreach (int x in new[] { -1, 1 })
                {
                    foreach (int z in new[] { -1, 1 })
                        b.Box(x * 22.6f, 0, z * 13, 3.6f, z < 0 ? 60 : 34, 3.6f, cDark, Wood);
                    b.Box(x * 22.6f, 30, 0, 2.6f, 3.4f, 26, cDark, Wood);
                    b.Box(x * 22.6f, 5, 0, 2.6f, 3.4f, 26, cDark, Wood);
                }
                b.Rod(P(-23, 57, -13), P(23, 57, -13), 2.4f, 2.4f, cWood, Wood, 12);
                b.Rod(P(-23, 27, 13), P(23, 27, 13), 2.8f, 2.8f, cWood, Wood, 12);
                for (int i = 0; i < 26; i++)
                    b.Rod(P(-18.8f + i * 1.5f, 57, -11), P(-18.8f + i * 1.5f, 36, 2), 0.25f, 0.25f, cBone, Cloth, 4);
                for (int i = 0; i < 8; i++) // lo ya tejido, a rayas
                    b.Box(
                        P(0, 36 - i * 1.1f, 2.6f + i * 1.3f),
                        P(39, 0.6f, 1.9f),
                        i % 3 == 0 ? cGold
                            : i % 3 == 1 ? cRed
                            : C(44, 66, 110),
                        Cloth,
                        Quaternion.Euler(40, 0, 0)
                    );
                b.Box(0, 38, -1, 44, 3, 2, cWood, Wood);
                b.Box(0, 12, 20 - 7, 42, 2, 3, cDark, Wood);
                foreach (var (x, c) in new[] { (-10f, cRed), (-2f, cGold), (7f, C(44, 66, 110)) })
                    b.Ball(P(x, 3, 2), 3.4f, 3, 3.4f, c, Cloth, 0, 10);
                break;
            case T.D_MAPTABLE:
                foreach (int x in new[] { -1, 1 })
                {
                    b.Box(x * 21, 0, 0, 6, 22, 28, cDark, Wood);
                    b.Box(x * 21, 0, 0, 8, 3, 34, cDark, Wood);
                }
                Planks(b, 22, 62, 40, 4, 3);
                b.Box(0, 25, 0, 50, 0.5f, 31, cPaper, Plain);
                foreach (var (x, z, r) in new[] { (-10f, -4f, 8f), (8f, 5f, 9f), (14f, -8f, 5f) })
                    b.Lathe(P(x, 25.5f, z), C(150, 142, 92), Plain, 9, r, 0, r * 0.9f, 0.2f, 0, 0.3f);
                for (int i = 0; i < 8; i++)
                    b.Box(
                        P(-20 + i * 5.6f, 25.7f, 11 - 2.4f * Mathf.Sin(i)),
                        P(5.6f, 0.2f, 1.2f),
                        C(72, 108, 128),
                        Plain,
                        Quaternion.Euler(0, 24 * Mathf.Cos(i), 0)
                    );
                foreach (
                    var (x, z, c) in new[]
                    {
                        (-12f, -5f, cRed),
                        (-7f, 0f, cRed),
                        (6f, 3f, C(44, 66, 110)),
                        (12f, 8f, C(44, 66, 110)),
                        (15f, -8f, cGold),
                    }
                )
                {
                    b.Lathe(P(x, 25.6f, z), Mul(cWood, 1.2f), Wood, 8, 1.6f, 0, 0.9f, 1.4f, 0.8f, 4, 1.2f, 5, 0, 6);
                    b.Box(x + 1.8f, 30, z, 3, 2.4f, 0.3f, c, Cloth);
                }
                b.Rod(P(-28, 26.2f, -12), P(-28, 26.2f, 10), 1.3f, 1.3f, cPaper, Plain, 9);
                b.Box(P(25, 25.8f, 13), P(8, 0.5f, 1.4f), Mul(cIron, 1.4f), Iron, Quaternion.Euler(0, 40, 0));
                b.Lathe(P(-26, 25, 15), cGold, Iron, 10, 2.8f, 0, 2.6f, 0.8f, 1.2f, 1);
                b.Candle(-26, 25.6f, 15, 7);
                break;
            case T.D_TROPHY:
                b.Ball(P(0, 9, 0.6f), 9, 9, 1.6f, cDark, Wood, 0, 16);
                b.Rod(P(0, 7, 1), P(0, 13, 9), 5.4f, 3.8f, C(122, 84, 54), Cloth, 12);
                b.Ball(P(0, 14, 10), 4, 4, 5, C(132, 92, 60), Cloth);
                b.Rod(P(0, 13, 12), P(0, 11, 18), 2.8f, 1.9f, C(140, 102, 70), Cloth, 10);
                b.Ball(P(0, 11.2f, 18.4f), 1.5f, 1.2f, 0.9f, cInk, Plain, 0, 8);
                foreach (int x in new[] { -1, 1 })
                {
                    b.Ball(P(x * 3, 15.4f, 13), 0.8f, 0.8f, 0.8f, cInk, Plain, 0, 8);
                    b.Ball(P(x * 5.4f, 16.6f, 8.4f), 2.6f, 1.2f, 1, C(122, 84, 54), Cloth, 0, 8);
                    Vector3 p0 = P(x * 2, 17, 9),
                        p1 = P(x * 8, 23, 7),
                        p2 = P(x * 11, 31, 8);
                    b.Rod(p0, p1, 1, 0.8f, cBone, Plain, 7);
                    b.Rod(p1, p2, 0.8f, 0.2f, cBone, Plain, 7);
                    b.Rod(p1, P(x * 13, 25, 11), 0.7f, 0.2f, cBone, Plain, 6);
                    b.Rod((p0 + p1) / 2, P(x * 3.6f, 25, 11), 0.7f, 0.2f, cBone, Plain, 6);
                    b.Rod((p1 + p2) / 2, P(x * 6.4f, 31, 10), 0.6f, 0.2f, cBone, Plain, 6);
                }
                break;
        }
    }
}

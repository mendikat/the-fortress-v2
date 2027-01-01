namespace Forge;

/// <summary>Texturas de pared, suelo y techo: 128x128 y periódicas (empalman por los cuatro lados).</summary>
public static class Textures
{
    const int S = 128;

    static (double, double, double) Mix((double r, double g, double b) a, (double r, double g, double b) b, double t) =>
        (a.r + (b.r - a.r) * t, a.g + (b.g - a.g) * t, a.b + (b.b - a.b) * t);

    static (double, double, double) Mul((double r, double g, double b) a, double k) => (a.r * k, a.g * k, a.b * k);

    /// <summary>Sillares: hiladas de bloques con llagas y un bisel de luz arriba a la izquierda.</summary>
    public static Img Ashlar(
        int seed,
        (double, double, double) baseCol,
        int rowH = 32,
        int minW = 40,
        int maxW = 72,
        double mortar = 0.35,
        bool moss = false
    )
    {
        var img = new Img(S, S);
        int rows = S / rowH;
        // id de bloque por píxel
        var id = new int[S * S];
        var bx0 = new Dictionary<int, (int x0, int x1, int y0, int y1)>();
        int next = 0;
        for (int r = 0; r < rows; r++)
        {
            // cortes de la hilada, periódicos en x
            var cuts = new List<int>();
            int x = (int)(Noise.Rand(r, 0, seed) * maxW);
            int start = x;
            while (true)
            {
                cuts.Add(x % S);
                x += minW + (int)(Noise.Rand(r, cuts.Count, seed + 7) * (maxW - minW));
                if (x - start >= S - minW / 2)
                    break;
            }
            cuts.Sort();
            for (int c = 0; c < cuts.Count; c++)
            {
                int a = cuts[c],
                    b = c + 1 < cuts.Count ? cuts[c + 1] : cuts[0] + S;
                int bid = next++;
                bx0[bid] = (a, b, r * rowH, r * rowH + rowH);
                for (int yy = r * rowH; yy < r * rowH + rowH; yy++)
                for (int xx = a; xx < b; xx++)
                    id[yy * S + (xx % S)] = bid;
            }
        }
        for (int y = 0; y < S; y++)
        for (int x = 0; x < S; x++)
        {
            int bid = id[y * S + x];
            var bb = bx0[bid];
            int lx = x,
                w = bb.x1 - bb.x0;
            if (lx < bb.x0)
                lx += S;
            double px = lx - bb.x0,
                py = y - bb.y0;
            double tint = 0.82 + Noise.Rand(bid, 3, seed) * 0.3;
            double n = Noise.Fbm(x / (double)S, y / (double)S, 8, 4, seed + 11);
            double fine = Noise.Fbm(x / (double)S, y / (double)S, 32, 2, seed + 21);
            var c = Mul(baseCol, tint * (0.78 + 0.35 * n + 0.15 * (fine - 0.5)));
            // llagas (juntas): 2 px oscuros a la derecha y abajo del bloque
            double edgeR = w - px,
                edgeB = rowH - py;
            if (edgeR <= 2 || edgeB <= 2)
                c = Mul(baseCol, mortar * (0.8 + 0.4 * fine));
            else
            {
                // bisel: luz arriba/izquierda, sombra abajo/derecha
                if (px < 2 || py < 2)
                    c = Mul(c, 1.22);
                else if (edgeR < 4 || edgeB < 4)
                    c = Mul(c, 0.72);
                // bordes redondeados y desgastados
                double wear = Noise.Fbm(x / (double)S, y / (double)S, 16, 2, seed + 41);
                if ((px < 4 || py < 4 || edgeR < 5 || edgeB < 5) && wear > 0.62)
                    c = Mul(baseCol, mortar * 1.3);
            }
            // grietas finas
            double crack = Math.Abs(Noise.Fbm(x / (double)S, y / (double)S, 6, 3, seed + 77) - 0.5);
            if (crack < 0.012)
                c = Mul(c, 0.55);
            if (moss)
            {
                double m = Noise.Fbm(x / (double)S, y / (double)S, 4, 4, seed + 91) + (y / (double)S - 0.5) * 0.5;
                if (m > 0.62)
                    c = Mix(c, (40, 66, 26), Math.Min(1, (m - 0.62) * 5));
            }
            img.Set(x, y, c.Item1, c.Item2, c.Item3);
        }
        return img;
    }

    /// <summary>Mampostería irregular (piedras redondeadas, tipo celda de Voronoi): mazmorras y catacumbas.</summary>
    public static Img Rubble(int seed, (double, double, double) baseCol, int cells = 5, bool moss = true)
    {
        var img = new Img(S, S);
        var pts = new List<(double x, double y, int id)>();
        for (int j = 0; j < cells; j++)
        for (int i = 0; i < cells; i++)
        {
            double px = (i + 0.2 + 0.6 * Noise.Rand(i, j, seed)) * S / cells,
                py = (j + 0.2 + 0.6 * Noise.Rand(i, j, seed + 1)) * S / cells;
            for (int oy = -1; oy <= 1; oy++)
            for (int ox = -1; ox <= 1; ox++)
                pts.Add((px + ox * S, py + oy * S, j * cells + i));
        }
        for (int y = 0; y < S; y++)
        for (int x = 0; x < S; x++)
        {
            double d1 = 1e9,
                d2 = 1e9;
            int id = 0;
            double cx = 0,
                cy = 0;
            foreach (var p in pts)
            {
                double dx = x - p.x,
                    dy = y - p.y,
                    d = Math.Sqrt(dx * dx * 0.7 + dy * dy * 1.3);
                if (d < d1)
                {
                    d2 = d1;
                    d1 = d;
                    id = p.id;
                    cx = p.x;
                    cy = p.y;
                }
                else if (d < d2)
                    d2 = d;
            }
            double edge = d2 - d1;
            double n = Noise.Fbm(x / (double)S, y / (double)S, 8, 4, seed + 5);
            double tint = 0.75 + 0.4 * Noise.Rand(id, 9, seed);
            var c = Mul(baseCol, tint * (0.8 + 0.4 * n));
            // relieve: más claro hacia arriba-izquierda del centro de la piedra
            double lit = ((cx - x) + (cy - y)) / (S / (double)cells);
            c = Mul(c, 1 + 0.25 * Math.Clamp(lit, -1, 1));
            if (edge < 2.2)
                c = Mul(baseCol, 0.25 + 0.1 * n);
            else if (edge < 3.5)
                c = Mul(c, 0.7);
            if (moss)
            {
                double m = Noise.Fbm(x / (double)S, y / (double)S, 4, 3, seed + 33);
                if (m > 0.6 && edge < 6)
                    c = Mix(c, (34, 60, 22), 0.7);
            }
            img.Set(x, y, c.Item1, c.Item2, c.Item3);
        }
        return img;
    }

    public static Img Brick(int seed)
    {
        var img = new Img(S, S);
        const int bh = 16,
            bw = 32;
        for (int y = 0; y < S; y++)
        for (int x = 0; x < S; x++)
        {
            int row = y / bh;
            int off = (row & 1) * bw / 2;
            int col = ((x + off) % S) / bw;
            double px = (x + off) % bw,
                py = y % bh;
            double n = Noise.Fbm(x / (double)S, y / (double)S, 16, 3, seed);
            double tint = 0.8 + 0.35 * Noise.Rand(col, row, seed);
            (double, double, double) c = Mul((140, 64, 44), tint * (0.85 + 0.3 * n));
            if (px < 2 || py < 2)
                c = Mul((70, 62, 54), 0.8 + 0.4 * n);
            else if (py < 4)
                c = Mul(c, 1.15);
            else if (py > bh - 3)
                c = Mul(c, 0.8);
            double soot = Noise.Fbm(x / (double)S, y / (double)S, 3, 3, seed + 3);
            c = Mul(c, 1 - Math.Max(0, soot - 0.55) * 1.2);
            img.Set(x, y, c.Item1, c.Item2, c.Item3);
        }
        return img;
    }

    /// <summary>Losas grandes de suelo, irregulares y gastadas.</summary>
    public static Img Flagstones(int seed, (double, double, double) baseCol)
    {
        var img = new Img(S, S);
        // rejilla 2x2 con cortes desplazados
        int cy = 56 + (int)(Noise.Rand(1, 1, seed) * 16);
        int[] cx = { 40 + (int)(Noise.Rand(2, 1, seed) * 40), 30 + (int)(Noise.Rand(3, 1, seed) * 60) };
        for (int y = 0; y < S; y++)
        for (int x = 0; x < S; x++)
        {
            int r = y < cy ? 0 : 1;
            int c = x < cx[r] ? 0 : 1;
            double y0 = r == 0 ? 0 : cy,
                y1 = r == 0 ? cy : S,
                x0 = c == 0 ? 0 : cx[r],
                x1 = c == 0 ? cx[r] : S;
            double ex = Math.Min(x - x0, x1 - x),
                ey = Math.Min(y - y0, y1 - y);
            double n = Noise.Fbm(x / (double)S, y / (double)S, 8, 4, seed + r * 3 + c);
            double tint = 0.8 + 0.3 * Noise.Rand(r, c, seed + 9);
            var col = Mul(baseCol, tint * (0.75 + 0.45 * n));
            double e = Math.Min(ex, ey) + (Noise.Fbm(x / (double)S, y / (double)S, 16, 2, seed + 55) - 0.5) * 3;
            if (e < 1.5)
                col = Mul(baseCol, 0.3);
            else if (e < 3)
                col = Mul(col, 0.75);
            double stain = Noise.Fbm(x / (double)S, y / (double)S, 2, 4, seed + 61);
            col = Mul(col, 1 - Math.Max(0, stain - 0.6));
            img.Set(x, y, col.Item1, col.Item2, col.Item3);
        }
        return img;
    }

    public static Img Dirt(int seed)
    {
        var img = new Img(S, S);
        for (int y = 0; y < S; y++)
        for (int x = 0; x < S; x++)
        {
            double n = Noise.Fbm(x / (double)S, y / (double)S, 8, 5, seed);
            (double, double, double) c = Mul((92, 70, 46), 0.7 + 0.5 * n);
            double p = Noise.Rand(x, y, seed + 3);
            if (p > 0.985)
                c = Mul((150, 140, 120), 0.7 + 0.6 * Noise.Rand(x, y, seed + 4));
            else if (p < 0.02)
                c = Mul(c, 0.6);
            double wet = Noise.Fbm(x / (double)S, y / (double)S, 3, 3, seed + 8);
            if (wet > 0.6)
                c = Mul(c, 0.8);
            img.Set(x, y, c.Item1, c.Item2, c.Item3);
        }
        return img;
    }

    public static Img Planks(int seed, bool vertical, (double, double, double) baseCol, int width = 16)
    {
        var img = new Img(S, S);
        for (int y = 0; y < S; y++)
        for (int x = 0; x < S; x++)
        {
            int u = vertical ? x : y,
                v = vertical ? y : x;
            int plank = u / width;
            double pu = u % width;
            int seg = (int)((v + Noise.Rand(plank, 0, seed) * S) % S) / 64;
            double grain = Math.Sin((pu + Noise.Fbm(u / (double)S, v / (double)S, 2, 3, seed + plank) * 18) * 1.3) * 0.5 + 0.5;
            double n = Noise.Fbm(u / (double)S * 4, v / (double)S / 2, 4, 3, seed + 5 + plank);
            double tint = 0.8 + 0.35 * Noise.Rand(plank, seg, seed + 2);
            var c = Mul(baseCol, tint * (0.72 + 0.22 * grain + 0.22 * n));
            if (pu < 1.5)
                c = Mul(baseCol, 0.25);
            else if (pu < 3)
                c = Mul(c, 1.15);
            else if (pu > width - 3)
                c = Mul(c, 0.8);
            double vv = (v + Noise.Rand(plank, 0, seed) * S) % 64;
            if (vv < 1.2)
                c = Mul(baseCol, 0.3);
            // clavos
            if ((vv > 4 && vv < 7) && (Math.Abs(pu - width / 2.0) < 1.6))
                c = (60, 58, 56);
            img.Set(vertical ? u : v, vertical ? v : u, c.Item1, c.Item2, c.Item3);
        }
        return img;
    }

    /// <summary>Puerta de tablones con bandas de hierro, remaches y una argolla.</summary>
    public static Img Door(int seed, bool big = false, bool glow = false)
    {
        var img = Planks(seed, true, big ? (88, 54, 30) : (120, 78, 44), big ? 21 : 16);
        (double, double, double) iron = (78, 82, 88);
        int[] bands = big ? new[] { 14, 60, 104 } : new[] { 18, 98 };
        foreach (int by in bands)
            for (int y = by; y < by + 9; y++)
            for (int x = 0; x < S; x++)
            {
                double n = Noise.Fbm(x / (double)S, y / (double)S, 16, 2, seed + 70);
                var c = Mul(iron, 0.75 + 0.4 * n);
                if (y == by)
                    c = Mul(c, 1.35);
                else if (y == by + 8)
                    c = Mul(c, 0.55);
                double rust = Noise.Fbm(x / (double)S, y / (double)S, 8, 3, seed + 71);
                if (rust > 0.62)
                    c = Mix(c, (120, 60, 30), 0.6);
                if (x % 21 == 10 && y == by + 4)
                    c = (200, 200, 196);
                img.Set(x, y, c.Item1, c.Item2, c.Item3);
                if (x % 21 == 10 && (y == by + 3 || y == by + 5))
                    img.Shade(x, y, 1.6);
            }
        // marco oscuro a los lados
        for (int y = 0; y < S; y++)
        {
            for (int x = 0; x < 3; x++)
                img.Shade(x, y, 0.45);
            for (int x = S - 3; x < S; x++)
                img.Shade(x, y, 0.45);
        }
        if (big)
        {
            // juntura central y sello: rojo cerrado, verde cuando ya se puede abrir
            for (int y = 0; y < S; y++)
            {
                img.Shade(63, y, 0.3);
                img.Shade(64, y, 0.4);
            }
            (double, double, double) seal = glow ? (90, 255, 140) : (190, 30, 24);
            img.Ellipse(64, 72, 13, 13, (dx, dy) => Mul(seal, 0.55 + 0.6 * (1 - (dx + dy) * 0.35)));
            img.Ellipse(64, 72, 8, 8, (dx, dy) => Mul(seal, glow ? 1.2 : 0.8));
            for (int k = 0; k < 4; k++)
            {
                double a = k * Math.PI / 2 + Math.PI / 4;
                img.Line(
                    64 + Math.Cos(a) * 3,
                    72 + Math.Sin(a) * 3,
                    64 + Math.Cos(a) * 10,
                    72 + Math.Sin(a) * 10,
                    glow ? 220 : 90,
                    glow ? 255 : 14,
                    glow ? 220 : 10
                );
            }
            if (glow)
                for (int y = 0; y < S; y++)
                for (int x = 0; x < S; x++)
                {
                    double d = Math.Sqrt((x - 64) * (x - 64) + (y - 72) * (y - 72));
                    if (d > 13 && d < 40)
                    {
                        var c = img.Get(x, y);
                        img.Set(x, y, c.r, c.g, c.b);
                        img.Set(x, y, 60, 230, 120, 0.25 * (1 - (d - 13) / 27));
                    }
                }
        }
        else
        {
            img.Ellipse(100, 64, 7, 7, (dx, dy) => (70, 70, 74));
            img.Ellipse(100, 64, 4.5, 4.5, (dx, dy) => (img.Get(100, 50).r, img.Get(100, 50).g, img.Get(100, 50).b));
            img.Ellipse(100, 58, 3, 3, (dx, dy) => (150, 150, 150));
        }
        return img;
    }

    /// <summary>Reja de hierro (pared con transparencia).</summary>
    public static Img Bars(int seed)
    {
        var img = new Img(S, S, false);
        for (int y = 0; y < S; y++)
        for (int x = 0; x < S; x++)
        {
            int bx = x % 16;
            bool bar = bx >= 6 && bx <= 9;
            bool cross = (y % 64) >= 28 && (y % 64) <= 33;
            if (!bar && !cross)
                continue;
            double shade =
                bar && !cross
                    ? (
                        bx == 6 ? 1.3
                        : bx == 9 ? 0.6
                        : 1.0
                    )
                    : (
                        (y % 64) == 28 ? 1.3
                        : (y % 64) == 33 ? 0.6
                        : 1.0
                    );
            double n = Noise.Fbm(x / (double)S, y / (double)S, 16, 2, seed);
            (double, double, double) c = Mul((70, 72, 78), shade * (0.7 + 0.5 * n));
            if (Noise.Fbm(x / (double)S, y / (double)S, 8, 3, seed + 4) > 0.64)
                c = Mix(c, (110, 58, 30), 0.6);
            img.Set(x, y, c.Item1, c.Item2, c.Item3);
        }
        return img;
    }

    /// <summary>Bóveda: dovelas pequeñas y oscuras.</summary>
    public static Img Vault(int seed) => Ashlar(seed, (96, 94, 92), 16, 24, 40, 0.3);

    public static Img Beams(int seed)
    {
        var img = Planks(seed, false, (70, 46, 26), 32);
        for (int y = 0; y < S; y++)
        for (int x = 0; x < S; x++)
            if (y % 32 > 24)
                img.Shade(x, y, 0.45);
        return img;
    }

    /// <summary>Hierba oscura de noche, con matas y alguna piedra.</summary>
    public static Img Grass(int seed)
    {
        var img = new Img(S, S);
        for (int y = 0; y < S; y++)
        for (int x = 0; x < S; x++)
        {
            double n = Noise.Fbm(x / (double)S, y / (double)S, 4, 5, seed);
            double blade = Noise.Fbm(x / (double)S, y / (double)S, 32, 2, seed + 7);
            (double, double, double) c = Mix((34, 52, 26), (70, 92, 44), n);
            c = Mul(c, 0.75 + 0.5 * blade);
            double bare = Noise.Fbm(x / (double)S, y / (double)S, 3, 3, seed + 21);
            if (bare > 0.62)
                c = Mix(c, (78, 64, 44), Math.Min(1, (bare - 0.62) * 6));
            double p = Noise.Rand(x, y, seed + 3);
            if (p > 0.992)
                c = (120, 118, 110);
            img.Set(x, y, c.Item1, c.Item2, c.Item3);
        }
        return img;
    }

    /// <summary>Barro del foso: oscuro, con charcos que brillan un poco.</summary>
    public static Img Mud(int seed)
    {
        var img = new Img(S, S);
        for (int y = 0; y < S; y++)
        for (int x = 0; x < S; x++)
        {
            double n = Noise.Fbm(x / (double)S, y / (double)S, 6, 5, seed);
            (double, double, double) c = Mul((60, 50, 36), 0.6 + 0.5 * n);
            double pool = Noise.Fbm(x / (double)S, y / (double)S, 3, 4, seed + 5);
            if (pool > 0.58)
                c = Mix(
                    (34, 40, 48),
                    (80, 92, 104),
                    Math.Min(1, (pool - 0.58) * 3) * (0.5 + 0.5 * Noise.Fbm(x / (double)S, y / (double)S, 16, 2, seed + 9))
                );
            img.Set(x, y, c.Item1, c.Item2, c.Item3);
        }
        return img;
    }

    /// <summary>Ladera: tierra y hierba con rocas (paredes de los bancales del valle).</summary>
    public static Img Hill(int seed)
    {
        var img = Grass(seed);
        for (int y = 0; y < S; y++)
        for (int x = 0; x < S; x++)
        {
            double r = Noise.Fbm(x / (double)S, y / (double)S, 5, 4, seed + 40);
            if (r > 0.55)
            {
                var k = 0.7 + 0.6 * Noise.Fbm(x / (double)S, y / (double)S, 20, 2, seed + 41);
                img.Set(x, y, 90 * k, 88 * k, 84 * k);
            }
        }
        return img;
    }

    /// <summary>Osario: hileras de calaveras con las cuencas negras y huesos largos cruzados entre ellas, sobre tierra oscura.</summary>
    public static Img Bones(int seed)
    {
        var img = new Img(S, S);
        for (int y = 0; y < S; y++)
        for (int x = 0; x < S; x++)
        {
            double k = 0.5 + 0.5 * Noise.Fbm(x / (double)S, y / (double)S, 8, 3, seed);
            img.Set(x, y, 30 * k, 24 * k, 18 * k);
        }
        var rng = new Random(seed);
        int rows = 4,
            cols = 5;
        for (int r = 0; r < rows; r++)
        {
            double cy = (r + 0.5) * S / rows;
            if (r % 2 == 1) // una hilera de huesos largos
            {
                for (int k = 0; k < 7; k++)
                {
                    double yy = cy - 10 + k * 3 + rng.NextDouble() * 2;
                    double c = 150 + rng.NextDouble() * 50;
                    img.Line(0, yy, S, yy + rng.NextDouble() * 4 - 2, c, c * 0.92, c * 0.76, 2.4);
                    img.Ellipse(rng.Next(S), yy, 3.5, 2.5, (a, b) => (c, c * 0.9, c * 0.74));
                }
                continue;
            }
            for (int c = 0; c < cols; c++)
            {
                double cx = (c + 0.5 + (r % 4 == 2 ? 0.5 : 0)) * S / cols % S;
                double v = 0.75 + rng.NextDouble() * 0.35;
                foreach (double ox in new[] { 0.0, -S, S })
                {
                    double X = cx + ox;
                    img.Ellipse(X, cy - 2, 10, 11, (a, b) =>
                    {
                        double l = v * (0.75 + 0.35 * Math.Clamp(-a * 0.5 - b * 0.7, -1, 1));
                        return (196 * l, 182 * l, 150 * l);
                    });
                    img.Rect(X - 6, cy + 6, X + 6, cy + 11, 160 * v, 148 * v, 120 * v); // mandíbula
                    // cuencas
                    img.Ellipse(X - 4, cy - 1, 3, 3.5, (a, b) => (10, 8, 6));
                    img.Ellipse(X + 4, cy - 1, 3, 3.5, (a, b) => (10, 8, 6));
                    img.Ellipse(X, cy + 4, 1.5, 2, (a, b) => (20, 14, 10)); // nariz
                    for (int t = -2; t <= 2; t++)
                        img.Rect(X + t * 2.2 - 0.6, cy + 8, X + t * 2.2 + 0.6, cy + 10, 60, 50, 40); // dientes
                }
            }
        }
        return img;
    }

    /// <summary>Roca viva de mina: vetas, grietas y algún brillo de mineral de hierro.</summary>
    public static Img Cave(int seed)
    {
        var img = new Img(S, S);
        for (int y = 0; y < S; y++)
        for (int x = 0; x < S; x++)
        {
            double u = x / (double)S,
                v = y / (double)S;
            double n = Noise.Fbm(u, v, 4, 5, seed),
                r = Noise.Fbm(u, v, 12, 3, seed + 1);
            double k = 0.45 + 0.7 * n;
            double vein = Math.Abs(Math.Sin((v * 9 + n * 3) * Math.PI));
            var c = (78 * k, 70 * k, 64 * k);
            if (vein < 0.06)
                c = (24, 20, 18); // grieta
            else if (r > 0.72)
                c = (130 * k, 72 * k, 44 * k); // óxido de hierro
            if (Noise.Fbm(u, v, 30, 1, seed + 2) > 0.86)
                c = (170, 160, 150); // brillo
            img.Set(x, y, c.Item1, c.Item2, c.Item3);
        }
        return img;
    }
}

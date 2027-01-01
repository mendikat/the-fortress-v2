namespace Forge;

/// <summary>
/// Las superficies otra vez, a 512x512 y con relieve: el mismo dibujo que Textures.cs (las mismas semillas) calculado
/// a cuatro puntos por píxel y con más detalle fino. El relieve (0 hondo, 1 saliente) va en el canal alfa.
/// </summary>
public static class TexHD
{
    const int S = 128,
        K = 4,
        N = S * K;

    static double F(double x, double y, int cells, int oct, int seed) => Noise.Fbm(x / S, y / S, cells, oct, seed);

    static double Smooth(double a, double b, double x)
    {
        double t = Math.Clamp((x - a) / (b - a), 0, 1);
        return t * t * (3 - 2 * t);
    }

    static V3 Mix(V3 a, V3 b, double t) => a + (b - a) * Math.Clamp(t, 0, 1);

    public static Img Make(Func<double, double, (V3 c, double h)> f)
    {
        var img = new Img(N, N);
        Parallel.For(0, N, Y =>
        {
            for (int X = 0; X < N; X++)
            {
                var (c, h) = f((X + 0.5) / K, (Y + 0.5) / K);
                int i = Y * N + X;
                img.R[i] = (float)Math.Clamp(c.X, 0, 255);
                img.G[i] = (float)Math.Clamp(c.Y, 0, 255);
                img.B[i] = (float)Math.Clamp(c.Z, 0, 255);
                img.A[i] = (float)Math.Clamp(h, 0.004, 1);
            }
        });
        return img;
    }

    /// <summary>Puntos sueltos (guijarros): 0 fuera, hasta 1 en el centro; id para darles color.</summary>
    static double Dots(double x, double y, int cells, double density, double size, int seed, out double id)
    {
        double gx = x * cells / S,
            gy = y * cells / S,
            best = 0;
        id = 0;
        int ix = (int)Math.Floor(gx),
            iy = (int)Math.Floor(gy);
        for (int j = -1; j <= 1; j++)
        for (int i = -1; i <= 1; i++)
        {
            int cx = ((ix + i) % cells + cells) % cells,
                cy = ((iy + j) % cells + cells) % cells;
            if (Noise.Rand(cx, cy, seed) > density)
                continue;
            double px = ix + i + 0.2 + 0.6 * Noise.Rand(cx, cy, seed + 1),
                py = iy + j + 0.2 + 0.6 * Noise.Rand(cx, cy, seed + 2),
                r = size * (0.5 + 0.5 * Noise.Rand(cx, cy, seed + 3));
            double d = 1 - Math.Sqrt((gx - px) * (gx - px) + (gy - py) * (gy - py) * 1.3) / r;
            if (d > best)
            {
                best = d;
                id = Noise.Rand(cx, cy, seed + 4);
            }
        }
        return best;
    }

    public static Img Ashlar(int seed, V3 col, int rowH = 32, int minW = 40, int maxW = 72, double mortar = 0.35, bool moss = false)
    {
        int rows = S / rowH,
            next = 0;
        var id = new int[rows, S];
        var bb = new List<(int a, int b)>();
        for (int r = 0; r < rows; r++)
        {
            var cuts = new List<int>();
            int x = (int)(Noise.Rand(r, 0, seed) * maxW),
                start = x;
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
                bb.Add((a, b));
                for (int xx = a; xx < b; xx++)
                    id[r, xx % S] = next;
                next++;
            }
        }
        return Make(
            (x, y) =>
            {
                int r = (int)(y / rowH),
                    b = id[r, (int)x];
                var (a0, a1) = bb[b];
                double lx = x < a0 ? x + S : x,
                    px = lx - a0,
                    py = y - r * rowH;
                double n = F(x, y, 8, 6, seed + 11),
                    fine = F(x, y, 32, 4, seed + 21),
                    wear = F(x, y, 16, 3, seed + 41);
                // los bordes, comidos
                double e = Math.Min(Math.Min(px, a1 - a0 - 2 - px), Math.Min(py, rowH - 2 - py)) + (wear - 0.55) * 4 + (fine - 0.5) * 1.2;
                double tint = 0.82 + Noise.Rand(b, 3, seed) * 0.3;
                V3 c;
                double h;
                if (e < 0)
                {
                    c = col * (mortar * (0.8 + 0.5 * fine));
                    h = 0.12 + 0.16 * fine;
                }
                else
                {
                    double k = Smooth(0, 3.5, e);
                    h = 0.3 + 0.38 * k + 0.32 * (n - 0.5) + 0.2 * (fine - 0.5) + 0.1 * (Noise.Rand(b, 5, seed) - 0.5);
                    c = col * (tint * (0.78 + 0.35 * n + 0.3 * (fine - 0.5)) * (0.72 + 0.28 * k));
                    c = Mix(c, new V3(c.X * 1.08, c.Y, c.Z * 0.9), Noise.Rand(b, 8, seed)); // unas piedras, más cálidas
                    // picaduras del cincel
                    double pit = Dots(x, y, 48, 0.07, 0.34, seed + 60, out _);
                    h -= 0.12 * pit;
                    c *= 1 - 0.22 * pit;
                }
                double crack = Math.Abs(F(x, y, 6, 5, seed + 77) - 0.5);
                double veins = Smooth(0.5, 0.62, F(x, y, 3, 3, seed + 79));
                if (crack < 0.009 && veins > 0)
                {
                    double q = (1 - crack / 0.009) * veins;
                    c *= 1 - 0.55 * q;
                    h -= 0.25 * q;
                }
                double drip = F(x, y, 5, 4, seed + 83);
                c *= 1 - 0.5 * Math.Max(0, drip - 0.55);
                if (moss)
                {
                    double m = F(x, y, 4, 6, seed + 91) + (y / S - 0.5) * 0.5;
                    double q = Math.Min(1, (m - 0.62) * 6);
                    if (q > 0)
                    {
                        c = Mix(c, new V3(40, 66, 26) * (0.6 + 0.9 * fine), q);
                        h += 0.14 * q * (0.4 + fine);
                    }
                }
                return (c, h);
            }
        );
    }

    public static Img Rubble(int seed, V3 col, int cells, bool moss)
    {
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
        return Make(
            (x, y) =>
            {
                double wx = x + (F(x, y, 12, 3, seed + 50) - 0.5) * 5,
                    wy = y + (F(x, y, 12, 3, seed + 51) - 0.5) * 5,
                    d1 = 1e9,
                    d2 = 1e9;
                int id = 0;
                foreach (var p in pts)
                {
                    double dx = wx - p.x,
                        dy = wy - p.y,
                        d = Math.Sqrt(dx * dx * 0.7 + dy * dy * 1.3);
                    if (d < d1)
                    {
                        d2 = d1;
                        d1 = d;
                        id = p.id;
                    }
                    else if (d < d2)
                        d2 = d;
                }
                double edge = d2 - d1,
                    n = F(x, y, 8, 6, seed + 5),
                    fine = F(x, y, 40, 3, seed + 6),
                    dome = Smooth(1.2, 9, edge);
                var c = col * ((0.75 + 0.4 * Noise.Rand(id, 9, seed)) * (0.8 + 0.4 * n + 0.3 * (fine - 0.5)) * (0.6 + 0.45 * dome));
                c = Mix(c, new V3(c.X * 1.12, c.Y, c.Z * 0.86), Noise.Rand(id, 4, seed) * 0.8);
                double h = 0.2 + 0.52 * Math.Sqrt(dome) + 0.3 * (n - 0.5) + 0.16 * (fine - 0.5);
                if (edge < 2.2)
                {
                    double q = Smooth(2.2, 1, edge);
                    c = Mix(c, col * (0.22 + 0.2 * fine), q);
                    h -= 0.14 * q * (1 - fine);
                }
                if (moss)
                {
                    double m = F(x, y, 4, 5, seed + 33),
                        q = Smooth(0.56, 0.64, m) * Smooth(8, 4, edge);
                    c = Mix(c, new V3(38, 66, 24) * (0.55 + 0.9 * fine), 0.85 * q);
                    h += 0.12 * q * fine;
                }
                return (c, h);
            }
        );
    }

    public static Img Brick(int seed) =>
        Make(
            (x, y) =>
            {
                const int bh = 16,
                    bw = 32;
                int row = (int)(y / bh),
                    off = (row & 1) * bw / 2,
                    id = (int)((x + off) % S) / bw;
                double px = (x + off) % bw,
                    py = y % bh;
                double n = F(x, y, 16, 5, seed),
                    fine = F(x, y, 40, 3, seed + 12),
                    e = Math.Min(Math.Min(px - 2, bw - px), Math.Min(py - 2, bh - py)) + (F(x, y, 20, 2, seed + 13) - 0.55) * 2.5,
                    k = Smooth(0, 2.2, e);
                double tint = 0.8 + 0.35 * Noise.Rand(id, row, seed);
                var clay = Mix(new V3(126, 70, 52), new V3(98, 60, 52), Noise.Rand(id, row, seed + 20));
                var c = Mix(new V3(70, 62, 54) * (0.7 + 0.6 * fine), clay * (tint * (0.82 + 0.3 * n + 0.25 * (fine - 0.5))), k);
                c *= 1 - Math.Max(0, F(x, y, 3, 4, seed + 3) - 0.55) * 1.4;
                return (c, 0.16 + 0.14 * fine + k * (0.4 + 0.3 * (n - 0.5) + 0.14 * Noise.Rand(id, row, seed + 21)));
            }
        );

    public static Img Flagstones(int seed, V3 col)
    {
        int cy = 56 + (int)(Noise.Rand(1, 1, seed) * 16);
        int[] cx = { 40 + (int)(Noise.Rand(2, 1, seed) * 40), 30 + (int)(Noise.Rand(3, 1, seed) * 60) };
        return Make(
            (x, y) =>
            {
                int r = y < cy ? 0 : 1,
                    c0 = x < cx[r] ? 0 : 1;
                double y0 = r == 0 ? 0 : cy,
                    y1 = r == 0 ? cy : S,
                    x0 = c0 == 0 ? 0 : cx[r],
                    x1 = c0 == 0 ? cx[r] : S;
                double n = F(x, y, 8, 6, seed + r * 3 + c0),
                    fine = F(x, y, 36, 3, seed + 70),
                    e = Math.Min(Math.Min(x - x0, x1 - x), Math.Min(y - y0, y1 - y)) + (F(x, y, 16, 3, seed + 55) - 0.5) * 3;
                double k = Smooth(1, 4, e);
                var c = col * ((0.8 + 0.3 * Noise.Rand(r, c0, seed + 9)) * (0.75 + 0.45 * n + 0.25 * (fine - 0.5)));
                c = Mix(col * (0.22 + 0.15 * fine), c * (0.8 + 0.2 * k), k);
                c *= 1 - Math.Max(0, F(x, y, 2, 5, seed + 61) - 0.6) * 1.2;
                double h = 0.14 + 0.1 * fine + k * (0.46 + 0.3 * (n - 0.5) + 0.1 * (fine - 0.5)),
                    cr = Math.Abs(F(x, y, 5, 5, seed + 80) - 0.5);
                if (cr < 0.008)
                {
                    double q = 1 - cr / 0.008;
                    c *= 1 - 0.5 * q;
                    h -= 0.2 * q;
                }
                return (c, h);
            }
        );
    }

    public static Img Dirt(int seed) =>
        Make(
            (x, y) =>
            {
                double n = F(x, y, 8, 7, seed),
                    wet = F(x, y, 3, 4, seed + 8),
                    fine = F(x, y, 48, 3, seed + 15);
                var c = new V3(92, 70, 46) * (0.62 + 0.5 * n + 0.35 * (fine - 0.4));
                double h = 0.25 + 0.5 * n + 0.2 * (fine - 0.5);
                if (wet > 0.56)
                    c *= 1 - 0.3 * Smooth(0.56, 0.66, wet);
                double p = Dots(x, y, 40, 0.3 * Smooth(0.4, 0.65, F(x, y, 5, 3, seed + 19)), 0.42, seed + 3, out double id);
                if (p > 0)
                {
                    double q = Smooth(0, 0.3, p);
                    c = Mix(c, new V3(150, 140, 120) * (0.45 + 0.6 * id), q);
                    h += 0.3 * Math.Sqrt(p);
                }
                return (c, h);
            }
        );

    static (V3 c, double h) Plank(double u, double v, int seed, V3 col, int width) // u: a lo ancho del tablón
    {
        int plank = (int)(u / width);
        double pu = u % width,
            r = Noise.Rand(plank, 0, seed) * S,
            vv = (v + r) % 64;
        int seg = (int)((v + r) % S) / 64;
        double grain = Math.Sin((pu + F(u, v, 2, 4, seed + plank) * 18) * 1.3) * 0.5 + 0.5,
            fiber = Noise.Fbm(u / S * 8, v / S, 8, 4, seed + 25 + plank),
            n = Noise.Fbm(u / S * 4, v / S / 2, 4, 4, seed + 5 + plank);
        double tint = 0.8 + 0.35 * Noise.Rand(plank, seg, seed + 2),
            e = Math.Min(Math.Min(pu - 1.2, width - pu), Math.Min(vv - 1, 64 - vv)),
            k = Smooth(0, 2, e);
        var c = col * (tint * (0.62 + 0.22 * grain + 0.22 * n + 0.28 * fiber));
        double h = 0.45 + 0.14 * grain + 0.2 * (fiber - 0.5) + 0.06 * Noise.Rand(plank, seg, seed + 6);
        c = Mix(col * 0.18, c, k);
        h = 0.08 + (h - 0.08) * k;
        double nail = Math.Sqrt((vv - 5.5) * (vv - 5.5) + (pu - width / 2.0) * (pu - width / 2.0));
        if (nail < 1.7)
        {
            c = new V3(74, 70, 68);
            h = 0.62 + 0.12 * (1 - nail / 1.7);
        }
        else if (nail < 2.6)
            c *= 0.6;
        return (c, h);
    }

    public static Img Planks(int seed, V3 col, int width = 16) => Make((x, y) => Plank(y, x, seed, col, width));

    public static Img Beams(int seed) =>
        Make(
            (x, y) =>
            {
                // vigas gordas, con el entablado hundido entre ellas
                var (c, h) = Plank(y, x, seed, new V3(70, 46, 26), 32);
                double q = y % 32;
                double k = Smooth(23, 25.5, q) * Smooth(32, 31, q);
                return (c * (1 - 0.6 * k), h * (1 - 0.75 * k) + 0.3 * (1 - k) * Math.Sin(Math.Min(q / 24, 1) * Math.PI));
            }
        );

    public static Img Door(int seed, bool big, bool glow) =>
        Make(
            (x, y) =>
            {
                var (c, h) = Plank(x, y, seed, big ? new V3(88, 54, 30) : new V3(120, 78, 44), big ? 21 : 16);
                h *= 0.7;
                foreach (int by in big ? new[] { 14, 60, 104 } : new[] { 18, 98 })
                {
                    double t = y - by;
                    if (t < -1.5 || t > 9)
                        continue;
                    if (t < 0)
                    {
                        c *= 0.5;
                        continue;
                    }
                    double n = F(x, y, 16, 4, seed + 70),
                        rust = F(x, y, 8, 5, seed + 71),
                        k = Smooth(0, 1.2, Math.Min(t, 9 - t));
                    c = new V3(78, 82, 88) * ((0.65 + 0.45 * n) * (0.7 + 0.3 * k));
                    h = 0.62 + 0.14 * k + 0.1 * (n - 0.5);
                    c = Mix(c, new V3(120, 60, 30), 0.75 * Smooth(0.56, 0.66, rust));
                    double rx = x % 21 - 10.5,
                        d = Math.Sqrt(rx * rx + (t - 4.5) * (t - 4.5));
                    if (d < 2.4)
                    {
                        c = new V3(150, 152, 152) * (0.7 + 0.3 * n);
                        h = 0.8 + 0.2 * Math.Sqrt(Math.Max(0, 1 - d * d / 5.8));
                    }
                    else if (d < 3.2)
                        c *= 0.6;
                }
                double side = Math.Min(x, S - x);
                if (side < 3)
                {
                    c *= 0.45;
                    h *= 0.6;
                }
                if (big)
                {
                    double mid = Math.Abs(x - 64);
                    if (mid < 1.2)
                    {
                        c *= 0.3;
                        h *= 0.3;
                    }
                    var seal = glow ? new V3(90, 255, 140) : new V3(190, 30, 24);
                    double dx = x - 64,
                        dy = y - 72,
                        d = Math.Sqrt(dx * dx + dy * dy);
                    if (d < 13)
                    {
                        double a = Math.Atan2(dy, dx),
                            arm = Math.Abs(Math.Sin(2 * a));
                        c = seal * (0.62 + 0.25 * (1 - d / 13));
                        h = 0.8 + 0.18 * Math.Sqrt(1 - d * d / 169);
                        if (d is > 8 and < 9.2)
                        {
                            c *= 0.5;
                            h -= 0.12;
                        }
                        if (d is > 2 and < 8 && arm > 0.93)
                        {
                            c = glow ? new V3(225, 255, 225) : new V3(80, 12, 9);
                            h -= 0.1;
                        }
                    }
                    else if (d < 14.5)
                        c *= 0.4;
                    else if (glow && d < 40)
                        c = Mix(c, new V3(60, 230, 120), 0.3 * (1 - (d - 13) / 27));
                }
                else
                {
                    double d = Math.Sqrt((x - 100) * (x - 100) + (y - 64) * (y - 64)),
                        p = Math.Sqrt((x - 100) * (x - 100) + (y - 58) * (y - 58));
                    if (Math.Abs(d - 5.8) < 1.5)
                    {
                        double q = 1 - Math.Abs(d - 5.8) / 1.5;
                        c = new V3(92, 92, 98) * (0.6 + 0.6 * q);
                        h = 0.72 + 0.25 * Math.Sqrt(q);
                    }
                    else if (d is > 7.3 and < 9)
                        c *= 0.7;
                    if (p < 3)
                    {
                        c = new V3(150, 150, 150) * (0.7 + 0.3 * (1 - p / 3));
                        h = 0.85 + 0.15 * Math.Sqrt(1 - p * p / 9);
                    }
                }
                return (c, h);
            }
        );

    /// <summary>La reja: aquí el alfa es transparencia, y el volumen de los barrotes va pintado.</summary>
    public static Img Bars(int seed) =>
        Make(
            (x, y) =>
            {
                double bx = Math.Abs(x % 16 - 8) / 2.1,
                    by = Math.Abs(y % 64 - 31) / 3,
                    n = F(x, y, 16, 4, seed),
                    rust = F(x, y, 8, 5, seed + 4),
                    a = 0,
                    l = 0;
                if (by < 1)
                {
                    a = 1;
                    l = 0.5 + 0.6 * Math.Sqrt(1 - by * by) - 0.25 * (y % 64 - 31) / 3;
                }
                if (bx < 1)
                {
                    a = 1;
                    double q = 0.4 + 0.75 * Math.Sqrt(1 - bx * bx) - 0.3 * (x % 16 - 8) / 2.1;
                    l = by < 1 ? Math.Max(l * 0.8, q) : q;
                }
                return (Mix(new V3(84, 87, 95), new V3(118, 62, 34), 0.8 * Smooth(0.56, 0.68, rust)) * (l * (0.7 + 0.5 * n)), a);
            }
        );

    static (V3 c, double h) GrassAt(double x, double y, int seed)
    {
        double n = F(x, y, 4, 7, seed),
            blade = Noise.Fbm(x / S * 3, y / S, 32, 3, seed + 7),
            tuft = F(x, y, 20, 3, seed + 8),
            bare = F(x, y, 3, 5, seed + 21);
        var c = Mix(new V3(30, 48, 22), new V3(74, 98, 44), n) * (0.45 + 0.7 * blade + 0.4 * tuft);
        double h = 0.2 + 0.45 * blade + 0.35 * tuft,
            q = Smooth(0.58, 0.72, bare);
        c = Mix(c, new V3(78, 64, 44) * (0.6 + 0.7 * n), q);
        h = h * (1 - q) + q * (0.2 + 0.3 * n);
        double p = Dots(x, y, 24, 0.07, 0.32, seed + 3, out double id);
        if (p > 0)
        {
            c = Mix(c, new V3(120, 118, 110) * (0.6 + 0.5 * id), Smooth(0, 0.3, p));
            h += 0.35 * Math.Sqrt(p);
        }
        return (c, h);
    }

    public static Img Grass(int seed) => Make((x, y) => GrassAt(x, y, seed));

    public static Img Hill(int seed) =>
        Make(
            (x, y) =>
            {
                var (c, h) = GrassAt(x, y, seed);
                double r = F(x, y, 5, 6, seed + 40),
                    q = Smooth(0.52, 0.57, r),
                    k = 0.5 + 0.5 * F(x, y, 20, 4, seed + 41) + 0.4 * F(x, y, 7, 5, seed + 42);
                return (Mix(c, new V3(90, 88, 84) * k, q), h * 0.6 * (1 - q) + q * (0.25 + 0.6 * k * Smooth(0.52, 0.66, r) + 0.15));
            }
        );

    public static Img Mud(int seed) =>
        Make(
            (x, y) =>
            {
                double n = F(x, y, 6, 7, seed),
                    pool = F(x, y, 3, 5, seed + 5),
                    q = Smooth(0.55, 0.61, pool);
                var c = new V3(60, 50, 36) * (0.5 + 0.7 * n);
                // los charcos, lisos: el brillo lo pone la luz
                return (Mix(c, new V3(30, 36, 42) * (0.8 + 0.4 * n), q), (0.3 + 0.6 * n) * (1 - q) + 0.3 * q);
            }
        );

    public static Img Cave(int seed) =>
        Make(
            (x, y) =>
            {
                double n = F(x, y, 4, 7, seed),
                    r = F(x, y, 12, 5, seed + 1),
                    k = 0.42 + 0.72 * n,
                    vein = Math.Abs(Math.Sin((y / S * 9 + n * 3) * Math.PI)),
                    rock = 1 - Math.Abs(F(x, y, 7, 5, seed + 9) * 2 - 1),
                    fine = F(x, y, 48, 3, seed + 11);
                var c = new V3(78, 70, 64) * (k * (0.6 + 0.4 * rock + 0.4 * (fine - 0.5)));
                double h = 0.55 * n + 0.45 * rock * rock + 0.12 * (fine - 0.5),
                    q = Smooth(0.09, 0.02, vein);
                c = Mix(c, new V3(20, 17, 15), q * 0.9);
                h -= 0.25 * q;
                c = Mix(c, new V3(130, 72, 44) * k, 0.85 * Smooth(0.6, 0.72, r));
                double p = Dots(x, y, 36, 0.03, 0.28, seed + 2, out _);
                if (p > 0)
                    c = Mix(c, new V3(190, 176, 160), Smooth(0, 0.4, p));
                return (c, h);
            }
        );

    /// <summary>El osario: calaveras y huesos con volumen de verdad.</summary>
    public static Img Bones(int seed)
    {
        var rng = new Random(seed);
        var bones = new List<(double y, double tilt, double r, double c, double knob)>();
        var skulls = new List<(double x, double y, double v)>();
        for (int r = 0; r < 4; r++)
        {
            double cy = (r + 0.5) * S / 4;
            if (r % 2 == 1)
            {
                for (int k = 0; k < 7; k++)
                {
                    double yy = cy - 10 + k * 3 + rng.NextDouble() * 2,
                        c = 150 + rng.NextDouble() * 50;
                    bones.Add((yy, (rng.NextDouble() - 0.5) * 2, 1.9, c, rng.Next(S)));
                }
                continue;
            }
            for (int c = 0; c < 5; c++)
                skulls.Add(((c + 0.5 + (r % 4 == 2 ? 0.5 : 0)) * S / 5 % S, cy, 0.75 + rng.NextDouble() * 0.35));
        }
        return Make(
            (x, y) =>
            {
                double fine = F(x, y, 32, 4, seed + 1),
                    n = F(x, y, 8, 4, seed);
                var c = new V3(30, 24, 18) * (0.5 + 0.7 * n);
                double h = 0.1 + 0.12 * fine;
                var bone = new V3(196, 182, 150);
                foreach (var b in bones)
                {
                    double yy = b.y + b.tilt * Math.Sin(x / S * 2 * Math.PI),
                        kx = Math.Abs(x - b.knob);
                    kx = Math.Min(kx, S - kx);
                    double rr = b.r + 1.4 * Smooth(5, 1, kx),
                        d = Math.Abs(y - yy) / rr;
                    if (d < 1)
                    {
                        double z = Math.Sqrt(1 - d * d),
                            hh = 0.3 + 0.3 * z;
                        if (hh > h)
                        {
                            h = hh;
                            c = bone * (b.c / 196 * (0.35 + 0.6 * z) * (0.8 + 0.35 * fine));
                            if (kx < 0.7)
                                c *= 0.4;
                        }
                    }
                }
                foreach (var s in skulls)
                {
                    double dx = x - s.x;
                    if (dx > S / 2)
                        dx -= S;
                    if (dx < -S / 2)
                        dx += S;
                    double dy = y - s.y;
                    double e = dx * dx / 100 + (dy + 2) * (dy + 2) / 121,
                        jaw = Math.Max(Math.Abs(dx) / 6.2, Math.Abs(dy - 8) / 4.2);
                    bool J = jaw < 1;
                    if (e >= 1 && !J)
                        continue;
                    double z = Math.Max(e < 1 ? Math.Sqrt(1 - e) : 0, J ? 0.62 * Math.Sqrt(1 - Math.Pow(jaw, 6)) : 0);
                    h = 0.3 + 0.65 * z;
                    c = bone * (s.v * (0.4 + 0.6 * z) * (0.78 + 0.4 * fine));
                    double eye = Math.Min(Math.Pow((dx - 4) / 3.1, 2), Math.Pow((dx + 4) / 3.1, 2)) + Math.Pow((dy + 1) / 3.5, 2),
                        nose = Math.Pow(dx / 1.6, 2) + Math.Pow((dy - 4) / 2.1, 2);
                    if (eye < 1.25)
                    {
                        double q = Smooth(1.25, 0.8, eye);
                        c = Mix(c, new V3(9, 7, 5), q);
                        h -= 0.4 * q;
                    }
                    if (nose < 1.2)
                    {
                        double q = Smooth(1.2, 0.7, nose);
                        c = Mix(c, new V3(16, 11, 8), q);
                        h -= 0.3 * q;
                    }
                    if (dy is > 7 and < 11 && Math.Abs(dx) < 5.6)
                    {
                        double t = Math.Abs((dx + 110) % 2.2 - 1.1);
                        if (t > 0.75)
                        {
                            c *= 0.35;
                            h -= 0.12;
                        }
                        if (Math.Abs(dy - 9) < 0.35)
                            c *= 0.4;
                    }
                }
                return (c, h);
            }
        );
    }
}

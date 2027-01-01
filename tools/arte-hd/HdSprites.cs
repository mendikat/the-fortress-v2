namespace Forge;

/// <summary>
/// Lo que de verdad gana dibujado de nuevo: el fuego, el humo, la sangre, los barriles, las piezas del sello y las letras.
/// </summary>
public static class HdSprites
{
    static double Sm(double a, double b, double x)
    {
        double t = Math.Clamp((x - a) / (b - a), 0, 1);
        return t * t * (3 - 2 * t);
    }

    static V3 Mix(V3 a, V3 b, double t) => a + (b - a) * Math.Clamp(t, 0, 1);

    static V3 Fire(double h) =>
        h < 0.35 ? Mix(new V3(150, 26, 4), new V3(236, 96, 14), h / 0.35)
        : h < 0.7 ? Mix(new V3(236, 96, 14), new V3(255, 196, 70), (h - 0.35) / 0.35)
        : Mix(new V3(255, 196, 70), new V3(255, 252, 220), (h - 0.7) / 0.3);

    static double N(double x, double y, int cells, int oct, int seed) => Noise.Fbm(x / 64, y / 64, cells, oct, seed);

    /// <summary>f recibe (x, y) en píxeles de la tesela normal; k puntos por píxel.</summary>
    static Img Draw(int w, int h, int k, Func<double, double, (V3 c, double a)> f)
    {
        var o = new Img(w * k, h * k, false);
        for (int Y = 0; Y < o.H; Y++)
        for (int X = 0; X < o.W; X++)
        {
            double r = 0,
                g = 0,
                b = 0,
                a = 0;
            for (int s = 0; s < 4; s++)
            {
                var (c, q) = f((X + 0.25 + (s & 1) * 0.5) / k, (Y + 0.25 + (s >> 1) * 0.5) / k);
                q = Math.Clamp(q, 0, 1);
                r += c.X * q;
                g += c.Y * q;
                b += c.Z * q;
                a += q;
            }
            if (a <= 0)
                continue;
            int i = Y * o.W + X;
            o.R[i] = (float)Math.Clamp(r / a, 0, 255);
            o.G[i] = (float)Math.Clamp(g / a, 0, 255);
            o.B[i] = (float)Math.Clamp(b / a, 0, 255);
            o.A[i] = (float)(a / 4);
        }
        return o;
    }

    public static Img? Make(string n)
    {
        if (n == "TORCH")
            return Torch(0);
        if (n.StartsWith("TORCH"))
            return Torch(n[5] - '0');
        if (n.StartsWith("EXPLO"))
            return Explosion(n[5] - '0');
        if (n.StartsWith("PUFF"))
            return Puff(n[4] - '0');
        if (n.StartsWith("BLOOD"))
            return Blood(n[5] - '0');
        if (n == "END_SKY")
            return Ending.SkyBig();
        if (n.StartsWith("END_CLOUD"))
            return Ending.CloudsBig(n.EndsWith("A"));
        if (n == "MENUSPARK")
            return Draw(2, 2, 16, (x, y) =>
            {
                double d = Math.Sqrt((x - 1) * (x - 1) + (y - 1) * (y - 1));
                return (Fire(1.05 - d * 0.7), Sm(1, 0.2, d));
            });
        if (n == "ROCKET")
            return Ball(24);
        if (n == "PIECE")
            return Piece(false);
        if (n == "PIECE_OFF")
            return Piece(true);
        if (n == "BARREL")
            return Barrel();
        if (n == "BANNER")
            return Banner();
        if (n == "CROSSHAIR")
            return null;
        if (n is "FONT" or "FONTW")
            return null;
        if (n.StartsWith("FONTW_"))
            return Glyph(Ui.FontChars[int.Parse(n[6..])], true);
        if (n.StartsWith("FONT_"))
            return Glyph(Ui.FontChars[int.Parse(n[5..])], false);
        return null;
    }

    static Img Torch(int f) => Draw(16, 44, 8, (x, y) =>
        {
            V3 c = new(0, 0, 0);
            double a = 0;
            if (y > 18 && Math.Abs(x - 8) < 2.1 - (y - 18) * 0.012)
            {
                double u = (x - 8) / 2;
                a = 1;
                c = new V3(112, 70, 36) * ((0.75 - 0.35 * u) * (0.7 + 0.6 * N(x * 6, y * 0.8, 8, 4, 3)));
            }
            if (y is > 29.5 and < 33.5)
            {
                double w = y < 31.5 ? 3 : 4,
                    u = (x - 8) / w;
                if (Math.Abs(u) < 1)
                {
                    a = 1;
                    c = new V3(92, 94, 100) * (1.05 - 0.55 * u - 0.12 * (y - 29.5));
                }
            }
            if (y is > 15 and < 20.5)
            {
                double w = 3.4 - Math.Abs(y - 17.5) * 0.25,
                    u = (x - 8) / w;
                if (Math.Abs(u) < 1)
                {
                    a = 1;
                    c = new V3(74, 48, 28) * (0.9 - 0.4 * u) * (0.7 + 0.5 * Math.Sin(y * 5) * 0.3 + 0.3);
                }
            }
            double t = y / 18.5;
            if (t < 1)
            {
                double wob = (N(x * 1.3 + 7, y * 1.6 + f * 16, 8, 4, 21) - 0.5) * 7 * (1.15 - t),
                    sway = Math.Sin(f * Math.PI / 2 + y * 0.28) * 1.5 * (1 - t);
                double w = 0.4 + 5.6 * Math.Pow(Math.Sin(Math.PI * Math.Pow(t, 0.72)), 0.9) * (1 - 0.15 * t),
                    d = Math.Abs(x - 8 - sway - wob) / w,
                    heat = (1 - d) * (0.35 + 0.95 * t) + 0.1,
                    q = Sm(1, 0.72, d) * Sm(0, 0.12, t);
                if (q > 0)
                {
                    c = Mix(c, Fire(heat), a > 0 ? q : 1);
                    a = Math.Max(a, q);
                }
            }
            return (c, a);
        });

    static Img Explosion(int f) // de la bola blanca al humo negro
    {
        double r0 = new[] { 0.3, 0.56, 0.78, 0.9, 0.95, 1.0 }[f],
            hot = new[] { 1.25, 1.12, 0.92, 0.64, 0.3, 0.06 }[f],
            solid = new[] { 1, 1, 1, 0.96, 0.72, 0.42 }[f];
        return Draw(64, 64, 6, (x, y) =>
        {
            double dx = (x - 32) / 32,
                dy = (y - 32) / 32,
                d = Math.Sqrt(dx * dx + dy * dy),
                s = 1 + f * 0.12;
            double n = N((dx / s + 1) * 32, (dy / s + 1) * 32 + f * 1.5, 6, 6, 41),
                m = 1 - Math.Abs(N((dx / s + 1) * 32 + 9, (dy / s + 1) * 32, 8, 5, 47) * 2 - 1),
                e = d / r0 + (n - 0.5) * 1.35;
            double a = Sm(0.98, 0.74, e) * Sm(1, 0.86, d) * solid,
                heat = hot * (1.15 - e * 0.75) * (0.55 + 0.75 * m) + (n - 0.5) * 0.5;
            var smoke = new V3(58, 50, 46) * (0.45 + 1.1 * n * m + 0.2 * (-dx - dy));
            return (heat > 0.14 ? Mix(smoke, Fire(heat), Sm(0.14, 0.36, heat)) : smoke, a);
        });
    }

    static Img Puff(int f) => Draw(16, 16, 10, (x, y) =>
        {
            double dx = (x - 8) / 8,
                dy = (y - 8) / 8,
                d = Math.Sqrt(dx * dx + dy * dy),
                r = 0.3 + f * 0.21,
                n = Noise.Fbm(x / 16 + f * 0.13, y / 16, 4, 5, 71),
                e = d / r + (n - 0.5) * 1.2;
            return (new V3(188, 178, 160) * (0.55 + 0.7 * n - 0.15 * (dx + dy)), Sm(1, 0.35, e) * Sm(1, 0.8, d) * (0.95 - f * 0.2));
        });

    static Img Blood(int f)
    {
        var p = new List<(double x, double y, double r)>();
        for (int k = 0; k < 26; k++)
        {
            double a = Noise.Rand(k, 1, 81) * 6.283,
                v = 0.15 + 0.85 * Noise.Rand(k, 2, 81),
                d = v * (1.2 + f * 2.1);
            p.Add(
                (
                    8 + Math.Cos(a) * d,
                    8 + Math.Sin(a) * d * 0.9 + f * f * 0.25,
                    (1 - v * 0.75) * (2.2 - f * 0.42) * (0.6 + 0.6 * Noise.Rand(k, 3, 81))
                )
            );
        }
        return Draw(16, 16, 10, (x, y) =>
        {
            double s = 0;
            foreach (var q in p)
            {
                double d = ((x - q.x) * (x - q.x) + (y - q.y) * (y - q.y)) / (q.r * q.r + 0.02);
                s += Math.Exp(-d * 1.6);
            }
            return (Mix(new V3(96, 2, 2), new V3(190, 14, 12), s - 0.4), Sm(0.36, 0.5, s));
        });
    }

    static Img Ball(int n) => Draw(BuildSize("ROCKET").w, BuildSize("ROCKET").h, 8, (x, y) =>
        {
            var (w, h) = BuildSize("ROCKET");
            double dx = (x - w / 2.0) / (w / 2.0),
                dy = (y - h / 2.0) / (h / 2.0),
                d = Math.Sqrt(dx * dx + dy * dy),
                q = Noise.Fbm(x / w, y / h, 5, 5, 91),
                e = d + (q - 0.5) * 0.7;
            return (Fire(1.25 - e * 1.1), Sm(0.95, 0.5, e) * Sm(1, 0.85, d));
        });

    public static Func<string, (int w, int h)> BuildSize = _ => (16, 16);

    static Img Piece(bool off) => Draw(BuildSize("PIECE").w, BuildSize("PIECE").h, 8, (x, y) =>
        {
            double c = BuildSize("PIECE").w / 2.0,
                r = c - 0.8,
                dx = (x - c) / r,
                dy = (y - c) / r,
                d = Math.Sqrt(dx * dx + dy * dy);
            if (d > 1)
                return (new V3(0, 0, 0), 0);
            double nx = 0,
                ny = 0;
            void Ring(double at, double w, double s)
            {
                double q = (d - at) / w;
                if (Math.Abs(q) < 1)
                {
                    nx += dx / Math.Max(d, 0.01) * q * s;
                    ny += dy / Math.Max(d, 0.01) * q * s;
                }
            }
            Ring(0.92, 0.08, 1.2);
            Ring(0.55, 0.06, 1);
            Ring(0.16, 0.12, 0.8);
            double arm = Math.Min(Math.Abs(dx), Math.Abs(dy));
            bool cross = arm < 0.055 && d < 0.88;
            double lit = 0.82 - 0.3 * (nx * 0.6 + ny * 0.8) - 0.22 * (dx + dy);
            var col = off ? new V3(34, 29, 24) : new V3(236, 184, 66);
            if (off && d > 0.86)
                col = new V3(98, 86, 64);
            if (!off && !(dx > -0.03 && dy < 0.03))
                col = col * 0.36;
            if (cross)
                col = col * 0.6;
            double spec = off ? 0 : Math.Pow(Math.Clamp(lit, 0, 1.2) / 1.2, 8) * 90;
            return (col * lit + new V3(spec, spec, spec * 0.7), Sm(1, 0.97, d));
        });

    static Img Barrel() => Draw(36, 48, 8, (x, y) =>
        {
            double t = (y - 24) / 24,
                half = 15 + 3 * (1 - t * t),
                u = (x - 18) / half;
            if (Math.Abs(u) > 1)
                return (new V3(0, 0, 0), 0);
            double an = Math.Asin(u) / Math.PI + 0.5,
                st = an * 9,
                f = st - Math.Floor(st),
                id = Math.Floor(st),
                nz = Math.Sqrt(1 - u * u),
                lit = 0.28 + 0.8 * Math.Max(0, nz * 0.72 - u * 0.5);
            double g = N(an * 220 + id * 9, y * 0.8, 8, 5, 31),
                k = (0.72 + 0.28 * Noise.Rand((int)id, 1, 33)) * (0.62 + 0.7 * g) * (0.5 + 0.5 * Sm(0, 0.09, Math.Min(f, 1 - f)));
            var c = new V3(146, 92, 48) * k;
            foreach (double b in new[] { 3.0, 13.5, 34.5, 45.0 })
            {
                double q = Math.Abs(y - b) / 1.9;
                if (q < 1)
                {
                    double rust = N(an * 90, y + b, 8, 4, 35);
                    c =
                        Mix(new V3(104, 108, 116), new V3(120, 66, 36), Sm(0.5, 0.65, rust))
                        * (0.8 + 0.35 * Math.Sqrt(1 - q * q) - 0.2 * (y - b) / 1.9);
                }
                else if (q < 1.35)
                    c = c * 0.6;
            }
            return (c * (lit * 1.15), Sm(1, 0.975, Math.Abs(u)));
        });

    static Img Banner() => Draw(48, 96, 6, (x, y) =>
        {
            if (y > 80 && Math.Abs(x - 24) < (y - 80) * 1.5)
                return (new V3(0, 0, 0), 0);
            double fold = 0.78 + 0.27 * Math.Sin(x * 0.45 + y * 0.012),
                weave = 0.93 + 0.07 * Math.Sin(x * 8) * Math.Sin(y * 8) + 0.12 * (N(x, y, 16, 3, 51) - 0.5),
                wear = N(x, y * 0.6, 6, 4, 53);
            var c = new V3(156, 22, 20);
            var gold = new V3(214, 172, 62);
            double edge = Math.Min(x, 48 - x);
            double vee = y > 80 ? (Math.Abs(x - 24) - (y - 80) * 1.5) / 1.8 : 99;
            if (edge < 3 || (vee < 2.6 && y > 78))
                c = gold * (0.85 + 0.15 * Math.Sin(y * 3));
            else if (edge < 3.6)
                c = c * 0.6;
            bool In(double ax, double ay, double bx, double by) => x >= ax && x < bx && y >= ay && y < by;
            bool tower = In(18, 30, 30, 59) || In(16, 24, 32, 31) || (y is >= 20 and < 24.5 && x is >= 16 and < 32 && (x - 16) % 4.7 < 2.7);
            double dx = x - 24,
                door = y > 50 ? Math.Abs(dx) - 2.4 : Math.Sqrt(dx * dx + (y - 50) * (y - 50)) - 2.4;
            if (tower && door > 0)
                c = gold * (1.05 - 0.02 * (x - 16) - (Math.Abs(y - 31) < 0.4 ? 0.3 : 0));
            else if (tower)
                c = c * 0.55;
            if (y < 4)
            {
                double q = (y - 2) / 2;
                c = new V3(120, 78, 36) * (1 - 0.4 * q);
                fold = 1;
            }
            return (c * (fold * weave * (1.05 - 0.35 * Sm(0.5, 0.8, wear))), 1);
        });

    /// <summary>Una letra de 7x9 con trazo redondo: une los cuadros vecinos de la letra de 5x7.</summary>
    static Img Glyph(char ch, bool white)
    {
        var g = Ui.Grid(ch);
        bool P(int x, int y) => x >= 0 && y >= 0 && x < 5 && y < 7 && g[y][x] == '#';
        var seg = new List<(double ax, double ay, double bx, double by)>();
        for (int y = 0; y < 7; y++)
        for (int x = 0; x < 5; x++)
        {
            if (!P(x, y))
                continue;
            double a = x + 1.5,
                b = y + 1.5;
            seg.Add((a, b, a, b));
            if (P(x + 1, y))
                seg.Add((a, b, a + 1, b));
            if (P(x, y + 1))
                seg.Add((a, b, a, b + 1));
            if (P(x + 1, y + 1) && !P(x + 1, y) && !P(x, y + 1))
                seg.Add((a, b, a + 1, b + 1));
            if (P(x - 1, y + 1) && !P(x - 1, y) && !P(x, y + 1))
                seg.Add((a, b, a - 1, b + 1));
        }
        double Dist(double x, double y)
        {
            double m = 99;
            foreach (var s in seg)
            {
                double dx = s.bx - s.ax,
                    dy = s.by - s.ay,
                    l = dx * dx + dy * dy,
                    t = l > 0 ? Math.Clamp(((x - s.ax) * dx + (y - s.ay) * dy) / l, 0, 1) : 0,
                    ex = x - s.ax - t * dx,
                    ey = y - s.ay - t * dy;
                m = Math.Min(m, Math.Sqrt(ex * ex + ey * ey));
            }
            return m;
        }
        return Draw(7, 9, 12, (x, y) =>
        {
            double d = Dist(x, y),
                e = Dist(x - 0.45, y - 0.45),
                q = Sm(0.58, 0.48, d),
                t = Math.Clamp((y - 1) / 7, 0, 1),
                sh = Math.Max(Sm(0.95, 0.75, e), Sm(0.9, 0.7, d)) * 0.92,
                bev = Dist(x + 0.12, y + 0.18) - d;
            var c = (white ? new V3(255, 252, 244) * (1 - 0.26 * t) : new V3(255 - 34 * t, 238 - 106 * t, 150 - 112 * t)) * (1 + 0.5 * bev);
            return (Mix(new V3(10, 7, 4), c, q), Math.Max(q, sh));
        });
    }
}

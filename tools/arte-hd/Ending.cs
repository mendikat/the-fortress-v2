namespace Forge;

/// <summary>
/// El final del juego: noche de luna llena sobre el mar; el protagonista sube a una barca en el muelle y se
/// aleja remando de la fortaleza. Aquí se dibujan las capas; FORT.C (ending) las mueve y pone los créditos.
/// </summary>
public static class Ending
{
    public const int Horizon = 112,
        MoonX = 232,
        MoonY = 34,
        MoonR = 17,
        SeaFrames = 24,
        RowFrames = 8,
        WalkFrames = 6;
    const double Focal = 170;
    static readonly double Tau = Math.PI * 2;

    static double Smooth(double a, double b, double x)
    {
        double t = Math.Clamp((x - a) / (b - a), 0, 1);
        return t * t * (3 - 2 * t);
    }

    static V3 Mix(V3 a, V3 b, double t) => a + (b - a) * t;

    public static void Build(Art art, string outDir)
    {
        art.Add("END_SKY", SkyImg(), dither: 4);
        art.Add("END_CLOUDA", Clouds(1201, 0.50, new V3(66, 72, 96)), dither: 4);
        art.Add("END_CLOUDB", Clouds(1301, 0.54, new V3(40, 44, 64)), dither: 4);
        art.Add("END_LAND", Land(), dither: 4);
        art.Add("END_PIER", Pier(), dither: 4);
        for (int f = 0; f < SeaFrames; f++)
            art.Add(f == 0 ? "END_SEA" : "END_SEA" + f, Sea(f / (double)SeaFrames), dither: 5);
        art.Add("END_BOAT", Boat(-1, 1));
        for (int f = 0; f < RowFrames; f++)
            art.Add("END_ROWL" + f, Boat(f / (double)RowFrames, 1));
        for (int f = 0; f < RowFrames; f++)
            art.Add("END_ROWM" + f, Boat(f / (double)RowFrames, 0.5));
        for (int f = 0; f < RowFrames; f++)
            art.Add("END_ROWS" + f, Boat(f / (double)RowFrames, 0.25));
        for (int f = 0; f < WalkFrames; f++)
            art.Add("END_WALK" + f, Walk(f / (double)WalkFrames));

        var sub = new Art();
        foreach (
            var t in art.Tiles.Where(t =>
                t.Name.StartsWith("END_") && (!t.Name.StartsWith("END_SEA") || t.Name is "END_SEA" or "END_SEA12")
            )
        )
            sub.Tiles.Add(t);
        sub.Sheet(Path.Combine(outDir, "final.png"), 700);
    }

    // ------------------------------------------------------------------ cielo
    static V3 SkyColor(double x, double y) // píxeles de pantalla; y por encima del horizonte
    {
        double h = Math.Clamp(y / Horizon, 0, 1);
        var c = Mix(new V3(5, 7, 20), new V3(40, 50, 82), Math.Pow(h, 1.8));
        double dm = Math.Sqrt((x - MoonX) * (x - MoonX) + (y - MoonY) * (y - MoonY));
        return c
            + new V3(74, 80, 96) * Math.Exp(-Math.Max(0, dm - MoonR) / 16.0)
            + new V3(22, 25, 32) * Math.Exp(-Math.Max(0, dm - MoonR) / 60.0);
    }

    static Img SkyImg()
    {
        const int ss = 3;
        var img = new Img(320, Horizon);
        for (int y = 0; y < Horizon; y++)
        for (int x = 0; x < 320; x++)
        {
            var sum = new V3(0, 0, 0);
            for (int j = 0; j < ss; j++)
            for (int i = 0; i < ss; i++)
            {
                double px = x + (i + 0.5) / ss,
                    py = y + (j + 0.5) / ss;
                var c = SkyColor(px, py);
                double a = (px - MoonX) / MoonR,
                    b = (py - MoonY) / MoonR,
                    r = Math.Sqrt(a * a + b * b);
                if (r < 1)
                {
                    double mare = Noise.Fbm(a * 0.21 + 0.5, b * 0.21 + 0.4, 6, 4, 1100);
                    double k = (0.86 + 0.14 * Math.Sqrt(1 - r * r)) * (1 - 0.30 * Smooth(0.50, 0.66, mare));
                    c = new V3(250, 246, 226) * k;
                }
                sum += c;
            }
            sum *= 1.0 / (ss * ss);
            double st = Noise.Rand(x, y, 1111),
                far = Math.Sqrt((x - MoonX) * (x - MoonX) + (y - MoonY) * (y - MoonY));
            if (st > 0.9935 && far > 42)
                sum += new V3(190, 195, 210) * ((st - 0.9935) / 0.0065 * (1 - Math.Pow(y / (double)Horizon, 2)));
            img.Set(x, y, sum.X, sum.Y, sum.Z);
        }
        return img;
    }

    // ------------------------------------------------------------------ lo mismo a x4, para los gráficos mejorados
    public static Img SkyBig()
    {
        const int K = 4;
        var o = new Img(320 * K, Horizon * K);
        Parallel.For(0, o.H, Y =>
        {
            for (int X = 0; X < o.W; X++)
            {
                double x = (X + 0.5) / K,
                    y = (Y + 0.5) / K,
                    a = (x - MoonX) / MoonR,
                    b = (y - MoonY) / MoonR,
                    r = Math.Sqrt(a * a + b * b);
                var c = SkyColor(x, y);
                double mare = Noise.Fbm(a * 0.21 + 0.5, b * 0.21 + 0.4, 6, 7, 1100),
                    pits = Noise.Fbm(a * 0.21 + 0.5, b * 0.21 + 0.4, 40, 3, 1101),
                    k = (0.86 + 0.14 * Math.Sqrt(Math.Max(0, 1 - r * r))) * (1 - 0.3 * Smooth(0.5, 0.66, mare)) * (0.9 + 0.2 * pits);
                c = Mix(c, new V3(250, 246, 226) * k, Smooth(1.015, 0.985, r) * (r < 1.02 ? 1 : 0));
                int i = Y * o.W + X;
                o.R[i] = (float)c.X;
                o.G[i] = (float)c.Y;
                o.B[i] = (float)c.Z;
            }
        });
        for (int y = 0; y < Horizon; y++)
        for (int x = 0; x < 320; x++)
        {
            double st = Noise.Rand(x, y, 1111),
                far = Math.Sqrt((x - MoonX) * (x - MoonX) + (y - MoonY) * (y - MoonY));
            if (st <= 0.9935 || far <= 42)
                continue;
            double k = 320 * (st - 0.9935) / 0.0065 * (1 - Math.Pow(y / (double)Horizon, 2));
            int cx = x * K + (int)(Noise.Rand(x, y, 7) * K),
                cy = y * K + (int)(Noise.Rand(x, y, 8) * K);
            for (int j = -2; j <= 2; j++)
            for (int i = -2; i <= 2; i++)
            {
                int X = cx + i,
                    Y = cy + j;
                if ((uint)X >= o.W || (uint)Y >= o.H)
                    continue;
                double q = k * Math.Exp(-(i * i + j * j) * 1.1);
                int n = Y * o.W + X;
                o.R[n] += (float)(q * 0.9);
                o.G[n] += (float)(q * 0.93);
                o.B[n] += (float)q;
            }
        }
        return o;
    }

    public static Img CloudsBig(bool near)
    {
        const int W = 512,
            H = 72,
            K = 4;
        int seed = near ? 1201 : 1301;
        double cover = near ? 0.5 : 0.54;
        var body = near ? new V3(66, 72, 96) : new V3(40, 44, 64);
        var o = new Img(W * K, H * K);
        double Dens(double x, double y) =>
            Smooth(cover - 0.03, cover + 0.2, Noise.Fbm(x / W, y / 210, 5, 9, seed)) * Smooth(0, 14, y) * (1 - Smooth(H - 18, H - 2, y));
        Parallel.For(0, o.H, Y =>
        {
            for (int X = 0; X < o.W; X++)
            {
                double x = (X + 0.5) / K,
                    y = (Y + 0.5) / K,
                    d = Dens(x, y),
                    rim = Math.Clamp((d - Dens(x, y - 3)) * 1.3, 0, 1);
                var c = Mix(body, new V3(178, 184, 206), rim * 0.8) * (0.8 + 0.4 * Noise.Fbm(x / W, y / 100, 24, 5, seed + 50));
                int i = Y * o.W + X;
                o.R[i] = (float)c.X;
                o.G[i] = (float)c.Y;
                o.B[i] = (float)c.Z;
                o.A[i] = (float)d;
            }
        });
        return o;
    }

    /// <summary>Banda de nubes de 512x72 que empalma consigo misma; el juego la dibuja translúcida y la desplaza.</summary>
    static Img Clouds(int seed, double cover, V3 body)
    {
        const int W = 512,
            H = 72;
        int[,] bayer =
        {
            { 0, 8, 2, 10 },
            { 12, 4, 14, 6 },
            { 3, 11, 1, 9 },
            { 15, 7, 13, 5 },
        };
        double Dens(double x, double y) =>
            Smooth(cover, cover + 0.17, Noise.Fbm(x / W, y / 210.0, 5, 6, seed)) * Smooth(0, 14, y) * (1 - Smooth(H - 18, H - 2, y));
        var img = new Img(W, H, false);
        for (int y = 0; y < H; y++)
        for (int x = 0; x < W; x++)
        {
            double d = Dens(x, y);
            if (d * 16 <= bayer[y & 3, x & 3] + 0.5)
                continue;
            double rim = Math.Clamp((d - Dens(x, y - 3)) * 1.6, 0, 1); // borde de arriba, plateado
            var c = Mix(body, new V3(178, 184, 206), rim * 0.8) * (0.85 + 0.3 * Noise.Fbm(x / (double)W, y / 100.0, 24, 3, seed + 50));
            img.Set(x, y, c.X, c.Y, c.Z);
        }
        return img;
    }

    // ------------------------------------------------------------------ la fortaleza en el cabo
    static Img Land()
    {
        const int W = 132,
            H = 74,
            ss = 4; // en pantalla, desde (0, Horizon-H+2)
        var big = new Img(W * ss, H * ss, false);
        double S = ss;
        double Cliff(double x) // altura del cabo sobre el mar, en píxeles
        {
            double h = 30 * (1 - Smooth(84, 126, x)) + 5 * (Noise.Fbm(x / 160.0, 0.3, 9, 4, 1400) - 0.5) * (1 - Smooth(110, 130, x));
            return Math.Max(0, h);
        }
        for (int X = 0; X < big.W; X++)
        {
            double x = X / S,
                top = H - 2 - Cliff(x);
            for (int Y = 0; Y < big.H; Y++)
            {
                double y = Y / S;
                if (y < top || Cliff(x) < 0.6)
                    continue;
                double rock = Noise.Fbm(x / 60.0, y / 140.0, 10, 4, 1410);
                double lit = Smooth(0.5, 0.7, rock) * (0.4 + 0.6 * Smooth(50, 120, x)) + (y - top < 1.2 ? 0.8 : 0);
                var c = Mix(new V3(11, 13, 21), new V3(62, 70, 94), lit * 0.75);
                big.Set(X, Y, c.X, c.Y, c.Z);
            }
        }
        // piezas del castillo: sombra a la izquierda, luz de luna a la derecha
        void Block(double x0, double x1, double y0, double y1, bool crenel, double bright = 1)
        {
            for (int Y = (int)(y0 * S); Y < y1 * S; Y++)
            for (int X = (int)(x0 * S); X < x1 * S; X++)
            {
                double x = X / S,
                    y = Y / S,
                    u = (x - x0) / (x1 - x0);
                if (crenel && y < y0 + 2 && ((x - x0) % 3.2) > 1.8)
                    continue;
                double joint = Noise.Rand((int)(x / 1.6 + ((int)(y / 1.2) & 1) * 0.5), (int)(y / 1.2), 1420);
                var c = Mix(new V3(17, 19, 29), new V3(104, 112, 138), Math.Pow(u, 2.2) * bright) * (0.86 + 0.28 * joint);
                big.Set(X, Y, c.X, c.Y, c.Z);
            }
        }
        void Roof(double cx, double hw, double y0, double y1)
        {
            for (int Y = (int)(y0 * S); Y < y1 * S; Y++)
            {
                double w = hw * (Y / S - y0) / (y1 - y0);
                for (int X = (int)((cx - w) * S); X < (cx + w) * S; X++)
                {
                    double u = (X / S - cx + w) / Math.Max(2 * w, 0.01);
                    var c = Mix(new V3(13, 14, 24), new V3(74, 80, 108), u * u);
                    big.Set(X, Y, c.X, c.Y, c.Z);
                }
            }
        }
        void Window(double x, double y, double w = 1.0, double h = 1.9)
        {
            for (int Y = (int)(y * S); Y < (y + h) * S; Y++)
            for (int X = (int)(x * S); X < (x + w) * S; X++)
                big.Set(X, Y, 255, 176, 84);
        }
        Block(34, 58, 13, 46, true); // torre del homenaje
        // torreón
        Block(52, 60, 7, 40, true);
        Roof(56, 5.2, -3 + 4, 8);
        Block(12, 82, 32, 48, true, 0.6); // muralla
        Block(8, 18, 24, 48, true);
        Roof(13, 6.4, 13, 25);
        Block(76, 86, 24, 50, true);
        Roof(81, 6.4, 13, 25);
        Block(26, 33, 27, 48, true, 0.8);
        Block(62, 69, 27, 48, true, 0.8);
        Window(40, 20);
        Window(46, 20);
        Window(46, 26);
        Window(55.5, 12);
        Window(80.5, 30);
        Window(12.5, 31);
        Window(65, 34);
        Window(22, 38);

        return Down(big, ss);
    }

    static Img Down(Img big, int ss)
    {
        var img = new Img(big.W / ss, big.H / ss, false);
        for (int y = 0; y < img.H; y++)
        for (int x = 0; x < img.W; x++)
        {
            double r = 0,
                g = 0,
                b = 0,
                a = 0;
            for (int j = 0; j < ss; j++)
            for (int i = 0; i < ss; i++)
            {
                int k = (y * ss + j) * big.W + x * ss + i;
                if (big.A[k] <= 0)
                    continue;
                r += big.R[k];
                g += big.G[k];
                b += big.B[k];
                a++;
            }
            if (a >= ss * ss * 0.45)
                img.Set(x, y, r / a, g / a, b / a);
        }
        if (ss == 4)
            img.Hi = Up.Soften(big); // el dibujo grande es justo la versión a x4
        return img;
    }

    // ------------------------------------------------------------------ el muelle (abajo a la izquierda)
    static Img Pier()
    {
        const int W = 132,
            H = 52,
            ss = 4; // en pantalla, desde (0, 148); se anda por y = 157
        var big = new Img(W * ss, H * ss, false);
        void Rect(double x0, double y0, double x1, double y1, V3 lo, V3 hi, int seed, bool vertical)
        {
            for (int Y = (int)(y0 * ss); Y < y1 * ss; Y++)
            for (int X = (int)(x0 * ss); X < x1 * ss; X++)
            {
                double x = X / (double)ss,
                    y = Y / (double)ss;
                double grain = vertical ? Noise.Fbm(x / 12, y / 80, 8, 3, seed) : Noise.Fbm(x / 80, y / 12, 8, 3, seed);
                double u = vertical ? (x - x0) / (x1 - x0) : 0.5;
                var c = Mix(lo, hi, Math.Clamp(grain * 0.7 + u * 0.4, 0, 1));
                big.Set(X, Y, c.X, c.Y, c.Z);
            }
        }
        V3 dark = new(12, 11, 15),
            mid = new(74, 66, 66),
            topLo = new(62, 60, 70),
            topHi = new(158, 156, 168);
        foreach (double px in new[] { 22.0, 58, 94, 122 })
            Rect(px + 3, 8, px + 7, 34, dark, mid * 0.6, 1500 + (int)px, true); // pilotes de atrás
        // tablones de la cubierta, en perspectiva: juntas inclinadas
        for (int Y = 5 * ss; Y < 15 * ss; Y++)
        for (int X = 0; X < 128 * ss; X++)
        {
            double x = X / (double)ss,
                y = Y / (double)ss,
                u = x + (y - 5) * 0.5;
            if (x > 128 - (y - 5) * 0.25)
                continue;
            int plank = (int)Math.Floor(u / 6);
            bool gap = u / 6 - plank < 0.1;
            var c = gap ? dark : Mix(topLo, topHi, Noise.Fbm(u / 50, y / 60, 9, 3, 1520) * 0.7 + 0.3 * Noise.Rand(plank, 1, 1521));
            c *= 0.72 + 0.28 * Smooth(0, 110, x);
            big.Set(X, Y, c.X, c.Y, c.Z);
        }
        Rect(0, 15, 126, 19, dark, mid, 1530, false); // larguero
        foreach (double px in new[] { 8.0, 44, 80, 116 })
        {
            Rect(px, 15, px + 6, 48, dark, mid, 1540 + (int)px, true);
        }
        Rect(116, 0, 121, 16, dark, topHi, 1560, true); // noray
        // rocas de la orilla
        for (int X = 0; X < big.W; X++)
        {
            double x = X / (double)ss,
                top = 52 - 30 * (1 - Smooth(4, 60, x)) * (0.6 + 0.8 * Noise.Fbm(x / 64, 0.2, 7, 3, 1570)) - 4 * (1 - Smooth(40, 78, x));
            for (int Y = Math.Max(0, (int)(top * ss)); Y < big.H; Y++)
            {
                double y = Y / (double)ss;
                double k = Smooth(0.45, 0.7, Noise.Fbm(x / 64, y / 64, 9, 4, 1571)) * 0.6 + (y - top < 1 ? 0.5 : 0);
                var c = Mix(new V3(8, 9, 14), new V3(66, 74, 96), k);
                big.Set(X, Y, c.X, c.Y, c.Z);
            }
        }
        return Down(big, ss);
    }

    // ------------------------------------------------------------------ el mar
    // olas: dirección, longitud (m), pendiente máxima y vueltas enteras por ciclo, para que el bucle empalme
    static readonly (double kx, double kz, double slope, int turns, double ph)[] Waves = MakeWaves();

    static (double, double, double, int, double)[] MakeWaves()
    {
        var w = new List<(double, double, double, int, double)>();
        double len = 9;
        for (int i = 0; i < 16; i++, len *= 0.80)
        {
            double a = -Math.PI / 2 + (Noise.Rand(i, 1, 1600) - 0.5) * 2.1,
                k = Tau / len;
            w.Add(
                (
                    Math.Cos(a) * k,
                    Math.Sin(a) * k,
                    0.085,
                    len > 3 ? 1
                    : len > 1 ? 2
                    : 3,
                    Noise.Rand(i, 2, 1600) * Tau
                )
            );
        }
        return w.ToArray();
    }

    static Img Sea(double t)
    {
        const int W = 320,
            H = 200 - Horizon,
            ss = 3;
        var img = new Img(W, H);
        double camH = 3.2;
        var moon = new V3((MoonX - 160) / Focal, (Horizon - MoonY) / Focal, 1).Norm;
        Parallel.For(0, H, y =>
        {
            for (int x = 0; x < W; x++)
            {
                var sum = new V3(0, 0, 0);
                for (int j = 0; j < ss; j++)
                for (int i = 0; i < ss; i++)
                {
                    double sy = y + (j + 0.5) / ss,
                        sx = x + (i + 0.5) / ss;
                    double z = camH * Focal / sy,
                        wx = (sx - 160) / Focal * z;
                    double foot = z / sy / ss,
                        footX = z / Focal / ss; // lo que abarca cada muestra
                    double dx = 0,
                        dz = 0,
                        lost = 0;
                    foreach (var (kx, kz, s, turns, ph) in Waves)
                    {
                        double att = Math.Exp(-0.5 * (Math.Pow(kz * foot, 2) + Math.Pow(kx * footX, 2)));
                        double c = Math.Cos(kx * wx + kz * z + ph + Tau * turns * t) * s;
                        double kk = Math.Sqrt(kx * kx + kz * kz);
                        dx += c * att * kx / kk;
                        dz += c * att * kz / kk;
                        lost += s * s * 0.5 * (1 - att * att);
                    }
                    var n = new V3(-dx, 1, -dz).Norm;
                    var v = new V3((sx - 160) / Focal, -sy / Focal, 1).Norm;
                    var r = v - n * (2 * v.Dot(n));
                    double ry = Math.Max(r.Y, 0.02),
                        rz = Math.Max(r.Z, 0.15);
                    var sky = SkyColor(160, Math.Clamp(Horizon - ry / rz * Focal, 0, Horizon));
                    double fres = 0.10 + 0.90 * Math.Pow(1 - Math.Clamp(-v.Dot(n), 0, 1), 4);
                    var col = Mix(new V3(5, 12, 26), sky * 0.85, fres);
                    // el reguero de la luna: con las olas que no se ven, más ancho y más suave
                    double sig = 0.0035 + lost * 0.35,
                        dev = 1 - r.Dot(moon);
                    double spec =
                        Math.Exp(-dev / sig)
                        * (
                            0.75
                            + 0.7
                                * Noise.Rand((int)(sx * 0.7) + (int)(sy * 2) * 977, (int)(t * SeaFrames) / 2, 1650)
                                * Smooth(0.0, 0.02, lost)
                        );
                    col += new V3(250, 244, 214) * Math.Min(1.1, spec * 1.5);
                    col = Mix(col, SkyColor(sx, Horizon) * 0.8, Math.Exp(-sy / 1.6) * 0.7);
                    sum += new V3(Math.Min(col.X, 255), Math.Min(col.Y, 255), Math.Min(col.Z, 255));
                }
                sum *= 1.0 / (ss * ss);
                img.Set(x, y, sum.X, sum.Y, sum.Z);
            }
        });
        return img;
    }

    // ------------------------------------------------------------------ la barca y el protagonista (SDF)
    const int Plank = 0,
        Inside = 1,
        Cloak = 2,
        Skin = 3,
        Lamp = 4,
        Iron = 5,
        Leg = 6,
        Oar = 7;
    static readonly V3 LampAt = new(0.0, 0.98, -1.78);

    static double HalfWidth(double z)
    {
        double t = Math.Clamp((z + 0.5) / 2.6, 0, 1);
        return 0.74 * (1 - t * t) * (0.86 + 0.14 * Smooth(-2, -0.6, z));
    }

    static double Gunwale(double z) => 0.50 + 0.05 * z * z * (z > 0 ? 1.3 : 0.6);

    static double Hull(V3 p)
    {
        double y = Math.Clamp(p.Y / 0.5, -0.4, 1.2);
        double side = Math.Abs(p.X) - HalfWidth(p.Z) * (0.66 + 0.34 * y);
        double outer = Math.Max(Math.Max(side, -1.95 - p.Z), Math.Max(p.Y - Gunwale(p.Z), -0.3 - p.Y));
        double inner = Math.Max(Math.Max(side + 0.075, -1.87 - p.Z), 0.10 - p.Y);
        return Math.Max(outer, -inner) * 0.7;
    }

    static Img Boat(double phase, double scale)
    {
        var s = new Sdf();
        s.Add(Hull, Plank);
        s.Box(new V3(0, 0.34, 0.25), new V3(0.62, 0.025, 0.14), Inside); // bancadas
        s.Box(new V3(0, 0.34, -1.35), new V3(0.55, 0.025, 0.16), Inside);
        s.Capsule(new V3(0, 0.45, -1.88), new V3(0, 1.24, -1.88), 0.022, Iron); // farol de popa
        s.Capsule(new V3(0, 1.24, -1.88), new V3(0, 1.22, -1.78), 0.018, Iron);
        s.Box(LampAt, new V3(0.07, 0.10, 0.07), Lamp);
        s.Box(LampAt + new V3(0, 0.13, 0), new V3(0.09, 0.025, 0.09), Iron);
        if (phase < 0)
        {
            s.Capsule(new V3(-0.3, 0.45, -1.3), new V3(-0.2, 0.52, 1.2), 0.028, Oar);
            s.Capsule(new V3(0.3, 0.45, -1.3), new V3(0.2, 0.52, 1.2), 0.028, Oar);
        }
        else
        {
            double a = phase * Tau,
                lean = -0.13 * Math.Cos(a); // mira hacia popa: se echa adelante y tira
            V3 hip = new(0, 0.46, 0.25),
                neck = new(0, 1.06, 0.20 + lean * 1.3);
            s.Capsule(hip, neck, 0.19, Cloak);
            s.Ellipsoid(new V3(0, 0.95, neck.Z), new V3(0.29, 0.20, 0.19), Cloak);
            s.Sphere(neck + new V3(0, 0.22, 0.02), 0.165, Cloak); // capucha
            s.Sphere(neck + new V3(0, 0.20, -0.085), 0.115, Skin);
            foreach (int sg in new[] { -1, 1 })
            {
                V3 pivot = new(sg * 0.72, 0.60, -0.15),
                    hand = new(sg * 0.20, 0.80 + 0.12 * Math.Sin(a), -0.32 - 0.22 * Math.Cos(a));
                var dir = (pivot - hand).Norm;
                var blade = pivot + dir * 1.25;
                s.Capsule(hand - dir * 0.08, blade, 0.028, Oar);
                s.Capsule(blade, blade + dir * 0.42, 0.07, Oar);
                V3 sh = new(sg * 0.25, 1.0, neck.Z),
                    el = Mix(sh, hand, 0.5) + new V3(sg * 0.12, -0.10, 0);
                s.Capsule(sh, el, 0.085, Cloak);
                s.Capsule(el, hand, 0.065, Cloak);
                s.Sphere(hand, 0.06, Skin);
                s.Capsule(new V3(sg * 0.13, 0.45, 0.15), new V3(sg * 0.16, 0.48, -0.32), 0.09, Leg);
                s.Capsule(new V3(sg * 0.16, 0.48, -0.32), new V3(sg * 0.16, 0.16, -0.55), 0.075, Leg);
            }
        }
        return Render(s, (int)(112 * scale), (int)(60 * scale), 22 * scale, 0.5, 42.0 / 60, 0.40, water: true);
    }

    static Img Walk(double phase)
    {
        var s = new Sdf();
        double a = phase * Tau,
            bob = 0.03 * Math.Abs(Math.Cos(a));
        V3 hip = new(0, 0.88 + bob, 0),
            neck = new(0.07, 1.42 + bob, 0);
        foreach (int sg in new[] { -1, 1 })
        {
            double sw = Math.Sin(a) * sg,
                lift = Math.Max(0, Math.Cos(a) * sg) * 0.14;
            V3 foot = new(sw * 0.32, 0.07 + lift, sg * 0.10),
                knee = Mix(hip, foot, 0.5) + new V3(0.07 + lift * 0.5, 0, sg * 0.05);
            s.Capsule(hip + new V3(0, 0, sg * 0.09), knee, 0.085, Leg);
            s.Capsule(knee, foot, 0.07, Leg);
            s.Capsule(foot, foot + new V3(0.14, -0.01, 0), 0.055, Leg);
            V3 sh = neck + new V3(0, -0.08, sg * 0.24),
                hand = new(neck.X - sw * 0.26, 0.92 + bob, sg * 0.28);
            s.Capsule(sh, Mix(sh, hand, 0.5) + new V3(-0.05, 0, 0), 0.075, Cloak);
            s.Capsule(Mix(sh, hand, 0.5) + new V3(-0.05, 0, 0), hand, 0.06, Cloak);
            s.Sphere(hand, 0.055, Skin);
        }
        s.Capsule(hip, neck - new V3(0, 0.1, 0), 0.19, Cloak);
        s.Capsule(neck - new V3(0.12, 0.1, 0), new V3(-0.24 - 0.05 * Math.Sin(a * 2), 0.50 + bob, 0), 0.15, Cloak); // la capa
        s.Sphere(neck + new V3(0, 0.20, 0), 0.165, Cloak);
        s.Sphere(neck + new V3(0.085, 0.19, 0), 0.115, Skin);
        return Render(s, 30, 46, 22, 0.5, 42.0 / 46, 0.10, water: false);
    }

    /// <summary>Proyección paralela mirando mar adentro; con agua, corta en y = 0,1 y pinta debajo el reflejo a cuadros.</summary>
    static Img Render(Sdf s, int w, int h, double ppm, double cx, double cy, double pitch, bool water)
    {
        const int ss = 4;
        double cp = Math.Cos(pitch),
            sp = Math.Sin(pitch);
        var fw = new V3(0, -sp, cp);
        var up = new V3(0, cp, sp);
        var moon = new V3(0.45, 0.62, 0.55).Norm;
        var big = new Img(w * ss, h * ss, false);
        Parallel.For(0, big.H, Y =>
        {
            for (int X = 0; X < big.W; X++)
            {
                double u = (X + 0.5) / ss - w * cx,
                    v = h * cy - (Y + 0.5) / ss;
                var ro = new V3(u / ppm, 0, 0) + up * (v / ppm) - fw * 6;
                double t = 0;
                int m = -1;
                V3 p = ro;
                for (int i = 0; i < 160 && t < 12; i++)
                {
                    p = ro + fw * t;
                    if (water && p.Y < 0.1)
                        break;
                    var (d, mm) = s.Eval(p);
                    if (d < 0.004)
                    {
                        m = mm;
                        break;
                    }
                    t += Math.Max(d * 0.85, 0.003);
                }
                if (m < 0)
                    continue;
                const double e = 0.006;
                double F(V3 q) => s.Eval(q).d;
                var n = new V3(
                    F(p + new V3(e, 0, 0)) - F(p - new V3(e, 0, 0)),
                    F(p + new V3(0, e, 0)) - F(p - new V3(0, e, 0)),
                    F(p + new V3(0, 0, e)) - F(p - new V3(0, 0, e))
                ).Norm;
                if (m == Lamp)
                {
                    big.Set(X, Y, 255, 226, 140);
                    continue;
                }
                V3 alb = m switch
                {
                    Plank => new V3(150, 100, 62) * ((p.Y / 0.14 - Math.Floor(p.Y / 0.14)) < 0.16 && Math.Abs(n.Y) < 0.6 ? 0.5 : 1),
                    Inside => new V3(130, 90, 58),
                    Cloak => new V3(128, 116, 122),
                    Skin => new V3(236, 184, 148),
                    Iron => new V3(70, 72, 80),
                    Leg => new V3(66, 56, 52),
                    _ => new V3(190, 146, 96),
                };
                double dif = Math.Max(0, n.Dot(moon)),
                    rim = Math.Pow(1 - Math.Max(0, -n.Dot(fw)), 2.5);
                var light = new V3(0.17, 0.20, 0.31) * (0.7 + 0.3 * n.Y) + new V3(0.62, 0.68, 0.84) * dif + new V3(0.35, 0.40, 0.55) * rim;
                if (water)
                {
                    var tl = LampAt - p;
                    double r2 = tl.Dot(tl);
                    light += new V3(1.25, 0.78, 0.34) * (Math.Max(0.12, n.Dot(tl.Norm)) / (0.25 + r2 * 0.55));
                }
                else
                    light = light * 1.5 + new V3(0.14, 0.15, 0.19);
                big.Set(X, Y, Math.Min(255, alb.X * light.X), Math.Min(255, alb.Y * light.Y), Math.Min(255, alb.Z * light.Z));
            }
        });
        var img = Down(big, ss);
        if (!water)
            return img;
        // reflejo en el agua: lo de encima, reflejado, más oscuro y a cuadros, con las ondas moviéndolo
        var o = img.Clone();
        int wl = (int)(h * cy) + (int)Math.Round(2 * ppm / 22);
        for (int x = 0; x < w; x++)
        {
            int low = -1;
            for (int y = h - 1; y >= 0; y--)
                if (img.A[y * w + x] > 0)
                {
                    low = y;
                    break;
                }
            if (low < 0 || low < wl - 14 * ppm / 22)
                continue;
            for (int y = low + 1; y < h; y++)
            {
                int sy = low - (y - low) * 3 / 2,
                    sx = Math.Clamp(x + (int)Math.Round(Math.Sin(y * 1.7) * 1.2 * ppm / 22), 0, w - 1);
                if (sy < 0 || ((x + y) & 1) == 0 || img.A[sy * w + sx] <= 0)
                    continue;
                var (r, g, b) = img.Get(sx, sy);
                o.Set(x, y, r * 0.5, g * 0.5, b * 0.6 + 6);
            }
        }
        return o;
    }
}

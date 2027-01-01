namespace Forge;

/// <summary>El mismo cielo que Sky.cs (la misma luna, las mismas montañas), entero y calculado a tres puntos por píxel.</summary>
public static class SkyHD
{
    static double Sm(double a, double b, double x)
    {
        double t = Math.Clamp((x - a) / (b - a), 0, 1);
        return t * t * (3 - 2 * t);
    }

    static V3 Mix(V3 a, V3 b, double t) => a + (b - a) * Math.Clamp(t, 0, 1);

    public static Img Render(int k = 3)
    {
        const int W = Sky.W,
            H = Sky.H,
            Hor = Sky.Horizon;
        const double MU = 380,
            MV = 62,
            MR = 15;
        int w = W * k,
            h = H * k;
        var o = new Img(w, h);
        var far = new double[w];
        var near = new double[w];
        for (int X = 0; X < w; X++)
        {
            double t = X / (double)w;
            far[X] = Hor - 8 - 150 * Math.Max(0, Noise.Fbm(t, 0.31, 5, 10, 901) - 0.4);
            far[X] -= (Hor - 8 - far[X]) * 0.55 * (1 - 2 * Math.Abs(Noise.Fbm(t, 0.13, 26, 6, 903) - 0.5) - 0.62);
            near[X] = Hor + 2 - 22 * Noise.Fbm(t, 0.77, 10, 5, 902);
            double best = 0; // abetos: conos de varias alturas
            for (int s = 0; s < 3; s++)
            {
                int cells = 420 + s * 190;
                double q = t * cells,
                    f = q - Math.Floor(q) - 0.5;
                int id = (int)q;
                double hh = (2.5 + 7 * Noise.Rand(id, s, 941)) * (Noise.Rand(id, s, 942) > 0.35 ? 1 : 0);
                best = Math.Max(best, hh * (1 - Math.Abs(f) * 2.3) + 0.5 * Math.Sin(f * 60));
            }
            near[X] -= Math.Max(0, best);
        }
        var stars = new List<(double u, double v, double b, V3 c)>();
        for (int i = 0; i < 2600; i++)
        {
            double m = Noise.Rand(i, 3, 911);
            stars.Add(
                (
                    Noise.Rand(i, 1, 911) * W,
                    Noise.Rand(i, 2, 911) * 124,
                    30 + 260 * Math.Pow(m, 7),
                    Mix(new V3(1, 0.86, 0.72), new V3(0.74, 0.85, 1), Noise.Rand(i, 4, 911))
                )
            );
        }
        Parallel.For(0, h, Y =>
        {
            double v = (Y + 0.5) / k;
            for (int X = 0; X < w; X++)
            {
                double u = (X + 0.5) / k,
                    t = u / W,
                    q = Math.Clamp(v / Hor, 0, 1),
                    du = (u - MU) / 1.6,
                    dv = v - MV,
                    dm = Math.Sqrt(du * du + dv * dv),
                    halo = Math.Exp(-Math.Max(0, dm - MR) / 26);
                var c = new V3(5 + 27 * q * q, 7 + 31 * q * q, 17 + 46 * q * q) + new V3(56, 60, 68) * halo;
                double milk = Noise.Fbm(t, v / 512, 6, 6, 960),
                    lane = Math.Exp(-Math.Pow((v - 40 - 34 * Math.Sin(t * 6.283 + 2.4)) / 26, 2));
                c += new V3(16, 17, 26) * (lane * milk * 1.4 * (1 - halo));
                int i = Y * w + X;
                o.R[i] = (float)c.X;
                o.G[i] = (float)c.Y;
                o.B[i] = (float)c.Z;
                o.A[i] = 1;
            }
        });
        foreach (var s in stars)
        {
            double hh = 1 - s.v / Hor * 0.75,
                dm = Math.Sqrt(Math.Pow((s.u - MU) / 1.6, 2) + Math.Pow(s.v - MV, 2));
            if (dm < 34)
                continue;
            for (int j = -2; j <= 2; j++)
            for (int i = -3; i <= 3; i++)
            {
                int X = (int)(s.u * k) + i,
                    Y = (int)(s.v * k) + j;
                if (Y < 0 || Y >= h)
                    continue;
                X = (X + w) % w;
                double a = Math.Exp(-(i * i / 2.56 + j * j) * 1.5) * s.b * hh;
                int n = Y * w + X;
                o.R[n] += (float)(a * s.c.X);
                o.G[n] += (float)(a * s.c.Y);
                o.B[n] += (float)(a * s.c.Z);
            }
        }
        Parallel.For(0, h, Y =>
        {
            double v = (Y + 0.5) / k;
            for (int X = 0; X < w; X++)
            {
                int i = Y * w + X;
                double u = (X + 0.5) / k,
                    t = u / W,
                    du = (u - MU) / 1.6,
                    dv = v - MV,
                    dm = Math.Sqrt(du * du + dv * dv);
                var c = new V3(o.R[i], o.G[i], o.B[i]);
                if (dm < MR + 0.6)
                {
                    double nx = du / MR,
                        ny = dv / MR,
                        z = Math.Sqrt(Math.Max(0, 1 - nx * nx - ny * ny)),
                        mare = Noise.Fbm(du / 60 + 0.5, dv / 60 + 0.5, 4, 6, 920),
                        cr = Noise.Fbm(du / 60 + 0.5, dv / 60 + 0.5, 16, 4, 921);
                    double b = (0.72 + 0.28 * z) * (1 - 0.36 * Sm(0.5, 0.6, mare)) * (0.86 + 0.28 * cr);
                    c = Mix(c, new V3(250, 246, 230) * b, Sm(MR + 0.6, MR - 0.4, dm));
                }
                double n = Noise.Fbm(t, v / 640, 8, 9, 930),
                    band = Sm(10, 50, v) * (1 - Sm(100, 124, v)),
                    dens = Sm(0.55, 0.76, n) * band * (1 - Math.Exp(-dm / 40)),
                    over = Math.Exp(-Math.Pow((v - MV - 11) / 6, 2) - Math.Pow((u - MU) / 110, 2));
                dens = Math.Max(dens, Math.Clamp(over * Sm(0.3, 0.5, n) * 1.3, 0, 0.95));
                double lit = Math.Exp(-Math.Max(0, dm - MR) / 50),
                    edge = Math.Clamp(1 - dens * 1.6, 0, 1);
                c = Mix(c, new V3(26, 29, 40) + new V3(150, 152, 150) * (lit * edge + 0.17 * lit), dens);
                if (v >= far[X])
                {
                    double slope = far[(X + 9) % w] - far[(X + w - 9) % w],
                        d = v - far[X],
                        rock = Noise.Fbm(t + d / 3000, v / 1100, 220, 6, 951),
                        gully = 1 - Math.Abs(Noise.Fbm(t + 0.02 * Math.Sin(d * 0.05), v / 2600, 150, 6, 952) * 2 - 1);
                    c =
                        new V3(25, 28, 41)
                        * ((1 - 0.4 * Math.Clamp(d / 40, 0, 1)) * (1 + Math.Clamp(slope * 0.09, -0.35, 0.35)) * (0.75 + 0.5 * rock));
                    // nieve y bruma
                    if (far[X] < Hor - 30)
                        c = Mix(
                            c,
                            new V3(74, 80, 96) * (0.55 + 0.6 * rock) * (1 + Math.Clamp(slope * 0.12, -0.45, 0.35)),
                            Sm(0.56, 0.74, gully + 0.25 - d / 34) * Sm(Hor - 26, Hor - 46, far[X] + d * 0.3) * 0.85
                        );
                    c = Mix(c, new V3(38, 42, 56), 0.5 * Sm(Hor - 26, Hor, v));
                }
                if (v >= near[X])
                    c = new V3(8, 11, 12);
                if (v > Hor + 24)
                    c = new V3(6, 8, 8);
                o.R[i] = (float)c.X;
                o.G[i] = (float)c.Y;
                o.B[i] = (float)c.Z;
            }
        });
        return o;
    }
}

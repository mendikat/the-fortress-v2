namespace Forge;

/// <summary>
/// Cielo de noche para los exteriores: un panorama de 2048x256 (360 grados) que el motor reparte en
/// cuatro teselas de 512x256 (SKY..SKY3, pskybits = 2). El horizonte cae en la fila 128.
/// El motor estira el cielo 1,6 veces en horizontal, así que la luna se dibuja 1,6 veces más ancha.
/// </summary>
public static class Sky
{
    public const int W = 2048,
        H = 256,
        Horizon = 128;
    const double Stretch = 1.6;

    static double Smooth(double a, double b, double x)
    {
        double t = Math.Clamp((x - a) / (b - a), 0, 1);
        return t * t * (3 - 2 * t);
    }

    static (double r, double g, double b) Cloud((double r, double g, double b) c, double dens, double lit)
    {
        if (dens <= 0)
            return c;
        // borde plateado donde la luna ilumina la nube
        double edge = Math.Clamp(1 - dens * 1.6, 0, 1);
        (double r, double g, double b) cl = (
            30 + 130 * lit * edge + 24 * lit,
            32 + 132 * lit * edge + 24 * lit,
            42 + 130 * lit * edge + 26 * lit
        );
        return (c.r + (cl.r - c.r) * dens, c.g + (cl.g - c.g) * dens, c.b + (cl.b - c.b) * dens);
    }

    public static Img[] Render()
    {
        var pano = new Img(W, H);
        double moonU = 380,
            moonV = 62,
            moonR = 15;

        // crestas de las montañas (periódicas): una lejana, azulada, y otra cercana, casi negra
        var far = new double[W];
        var near = new double[W];
        for (int u = 0; u < W; u++)
        {
            double t = u / (double)W;
            far[u] = Horizon - 8 - 150 * Math.Max(0, Noise.Fbm(t, 0.31, 5, 6, 901) - 0.4);
            near[u] = Horizon + 2 - 22 * Noise.Fbm(t, 0.77, 10, 4, 902);
        }

        for (int v = 0; v < H; v++)
        for (int u = 0; u < W; u++)
        {
            double t = u / (double)W;
            double h = Math.Clamp(v / (double)Horizon, 0, 1);
            // degradado: negro azulado arriba, más claro y frío junto al horizonte
            (double r, double g, double b) c = (6 + 30 * h * h, 8 + 32 * h * h, 18 + 44 * h * h);

            // halo de la luna
            double du = (u - moonU) / Stretch,
                dv = v - moonV;
            double dm = Math.Sqrt(du * du + dv * dv);
            double halo = Math.Exp(-Math.Max(0, dm - moonR) / 26.0);
            c = (c.r + 60 * halo, c.g + 62 * halo, c.b + 66 * halo);

            // estrellas (menos cerca del horizonte y del halo)
            double s = Noise.Rand(u, v, 911);
            if (s > 0.9965 && halo < 0.3)
            {
                double k = (s - 0.9965) / 0.0035 * (1 - h * 0.8);
                c = (c.r + 200 * k, c.g + 200 * k, c.b + 190 * k);
            }

            // nubes sueltas y alargadas a media altura (despejado alrededor de la luna)
            double n = Noise.Fbm(t, v / 640.0, 8, 5, 930);
            double band = Smooth(10, 50, v) * (1 - Smooth(100, 124, v));
            double dens = Smooth(0.58, 0.76, n) * band * (1 - Math.Exp(-dm / 40.0));
            double lit = Math.Exp(-Math.Max(0, dm - moonR) / 50.0);
            c = Cloud(c, dens, lit);

            // disco de la luna, con mares
            if (dm < moonR)
            {
                double mare = Noise.Fbm((u - moonU) / 90.0 + 0.5, (v - moonV) / 60.0 + 0.5, 3, 3, 920);
                double limb = Math.Sqrt(1 - (dm / moonR) * (dm / moonR));
                double k = (0.78 + 0.22 * limb) * (mare > 0.56 ? 0.72 : 1.0);
                c = (236 * k, 232 * k, 212 * k);
            }

            // la nube que tapa la parte baja de la luna
            double over = Math.Exp(-Math.Pow((v - (moonV + 11)) / 6.0, 2) - Math.Pow((u - moonU) / 110.0, 2));
            c = Cloud(c, Math.Clamp(over * Smooth(0.3, 0.5, n) * 1.3, 0, 0.95), lit);

            // montañas lejanas, con la ladera que mira a la luna un poco más clara
            if (v >= far[u])
            {
                double slope = far[(u + 4) % W] - far[(u + W - 4) % W];
                double lm = 1 + Math.Clamp(slope * 0.06, -0.3, 0.3);
                double depth = Math.Clamp((v - far[u]) / 40.0, 0, 1);
                c = ((24 - 10 * depth) * lm, (27 - 10 * depth) * lm, (40 - 12 * depth) * lm);
                if (v - far[u] < 2 + 3 * Noise.Rand(u, 1, 950) && far[u] < Horizon - 32)
                    c = (c.r + 40, c.g + 42, c.b + 46); // nieve en las cumbres
            }
            // colinas cercanas con árboles: casi negras
            double tree = Noise.Rand(u / 3, 7, 940) > 0.6 ? 3 + 4 * Noise.Rand(u / 3, 8, 941) : 0;
            if (v >= near[u] - tree)
                c = (9, 12, 12);
            if (v > Horizon + 24)
                c = (6, 8, 8);

            pano.Set(u, v, c.r, c.g, c.b);
        }

        var tiles = new Img[4];
        for (int k = 0; k < 4; k++)
        {
            tiles[k] = new Img(W / 4, H);
            for (int y = 0; y < H; y++)
            for (int x = 0; x < W / 4; x++)
            {
                var (r, g, b) = pano.Get(k * (W / 4) + x, y);
                tiles[k].Set(x, y, r, g, b);
            }
        }
        return tiles;
    }
}

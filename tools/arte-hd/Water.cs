namespace Forge;

/// <summary>El agua y lo que vive en ella: la superficie, la burbuja y las pirañas. Y el soldado de la armada, con su calavera.</summary>
public static class Water
{
    /// <summary>Al final del todo, para no mover los números que guardan las partidas.</summary>
    public static void Build(Art art)
    {
        // la superficie, en cuadros de 4, 2 y 1 celdas; cuatro imágenes seguidas de cada uno
        foreach (var (name, size) in new[] { ("WATER", 128), ("WATERM", 64), ("WATERS", 32) })
        {
            int first = -1;
            for (int f = 0; f < 4; f++)
            {
                int n = art.Add(f == 0 ? name : name + f, Surface(f, size), dither: 4);
                if (f == 0)
                    first = n;
            }
            art.Tiles[first].AnimFrames = 3;
            art.Tiles[first].AnimType = 1;
            art.Tiles[first].AnimSpeed = 5;
        }
        var deep = new Img(8, 8);
        deep.Fill(12, 62, 78);
        art.Add("WATERTINT", deep, dither: 0);
        art.Add("BUBBLE", Bubble(), dither: 0);
        for (int f = 0; f < 4; f++)
            art.Add(f == 0 ? "PIRANHA" : "PIRANHA" + f, Piranha(f, 0), dither: 2);
        art.Add("PIRANHA_AIM", Piranha(1, 1), dither: 2);
        art.Add("PIRANHA_FIRE", Piranha(3, 2), dither: 2);
        art.Add("PIRANHA_PAIN", Piranha(2, 2), dither: 2);
        for (int f = 0; f < 4; f++)
            art.Add("PIRANHA_DIE" + f, DeadPiranha(f), dither: 2);
    }

    static Img Surface(int frame, int size)
    {
        var g = new Img(size, size);
        double ph = frame * Math.PI / 6;
        for (int y = 0; y < size; y++)
        for (int x = 0; x < size; x++)
        {
            double u = x / 128.0,
                v = y / 128.0,
                p = 2 * Math.PI;
            double wx = 0.03 * Math.Sin(p * (2 * v) + ph),
                wy = 0.03 * Math.Sin(p * (2 * u) + ph * 1.3);
            double n = Noise.Fbm((u + wx + 1) % 1, (v + wy + 1) % 1, 5, 3, 301),
                m = Noise.Fbm((u - wy + 1) % 1, (v + wx + 1) % 1, 7, 2, 302);
            double crest = Math.Max(0, 1 - Math.Abs(n - m) * 16); // las crestas de luz
            double k = 0.65 + 0.7 * n;
            g.Set(x, y, 16 * k + 55 * crest, 74 * k + 70 * crest, 82 * k + 66 * crest);
        }
        return g;
    }

    static Img Bubble()
    {
        var g = new Img(10, 10, false);
        g.Ellipse(5, 5, 4.6, 4.6, (a, b) => (120, 190, 200));
        g.Ellipse(5, 5, 3.2, 3.2, (a, b) => (30, 90, 104));
        g.Rect(3, 3, 4, 4, 240, 255, 255);
        return g;
    }

    /// <summary>De perfil, mirando a la derecha (el juego le da la vuelta). mouth: 0 cerrada, 1 entreabierta, 2 el mordisco.</summary>
    static Img Piranha(int walk, int mouth, bool dead = false)
    {
        var g = new Img(48, 34, false);
        double sway = dead
                ? 0
                : (
                    walk switch
                    {
                        0 => -3,
                        1 => 0,
                        2 => 3,
                        _ => 0,
                    }
                ),
            gap = mouth * 3.2;
        (double, double, double) Skin(int x, int y)
        {
            double t = (y - 5) / 23.0,
                sc = ((int)(x + y) % 4 == 0 || (int)(x - y + 64) % 4 == 0) ? 0.82 : 1.05; // escamas
            var c = t < 0.55 ? (66.0, 84.0, 96.0) : (176.0, 44.0, 30.0); // lomo de acero, vientre rojo
            if (t is > 0.48 and < 0.6)
                c = (140, 96, 76);
            double k = (1.35 - 0.75 * t) * sc;
            return (c.Item1 * k, c.Item2 * k, c.Item3 * k);
        }
        g.Poly(new (double, double)[] { (12, 17), (1, 6 + sway), (4, 17 + sway * 0.5), (1, 28 + sway) }, (x, y) =>
            (150 - 4 * (12 - x), 36, 28)
        ); // cola
        // aletas
        g.Poly(new (double, double)[] { (16, 9), (21, 1), (30, 6) }, (x, y) => (52, 62, 72));
        g.Poly(new (double, double)[] { (17, 25), (16, 33), (28, 27) }, (x, y) => (160, 38, 28));
        g.Poly(
            new (double, double)[]
            {
                (8, 17),
                (15, 9),
                (25, 5),
                (36, 8),
                (44, 15 - gap * 0.6),
                (36, 18),
                (44, 20 + gap),
                (37, 26 + gap * 0.5),
                (25, 29),
                (15, 25),
            },
            Skin
        );
        if (mouth > 0)
            g.Poly(new (double, double)[] { (35, 18), (44, 15.5 - gap * 0.6), (43, 20 + gap) }, (x, y) => (40, 6, 8));
        for (int i = 0; i < 4; i++) // los dientes, como sierras
        {
            double x = 37 + i * 2,
                up = 17.5 - gap * 0.6 * (x - 35) / 9,
                lo = 18.8 + gap * (x - 35) / 9;
            g.Poly(new (double, double)[] { (x - 1, up - 0.8), (x + 1.2, up - 0.8), (x, up + 2.6) }, (a, b) => (244, 240, 220));
            g.Poly(new (double, double)[] { (x - 1, lo + 0.8), (x + 1.2, lo + 0.8), (x, lo - 2.4) }, (a, b) => (230, 226, 204));
        }
        // el ojo, con mala idea
        g.Ellipse(33, 12, 3, 3, (a, b) => dead ? (170, 170, 160) : (250, 196, 40));
        g.Ellipse(33.6, 12.2, 1.3, 1.6, (a, b) => (10, 4, 4));
        g.Line(29, 9, 36, 10.5, 24, 30, 36, 1.5);
        g.Line(28, 11, 27, 22, 36, 34, 40, 1);
        g.Poly(new (double, double)[] { (25, 18), (18, 22 + sway * 0.5), (25, 23) }, (x, y) => (150, 40, 30));
        return g;
    }

    static Img DeadPiranha(int frame)
    {
        var s = Piranha(1, 1, true);
        if (frame == 0)
            return Piranha(0, 2, true);
        if (frame == 1)
            return Sprites.Rotate(s, 90, 34, 48, 24, 17, 17, 24);
        var g = new Img(48, 34, false); // panza arriba, en su propia sangre
        for (int y = 0; y < 34; y++)
        for (int x = 0; x < 48; x++)
        {
            int i = (33 - y) * 48 + x;
            if (s.A[i] > 0.5)
                g.Set(x, y, s.R[i] * 0.85, s.G[i] * 0.85, s.B[i] * 0.85);
        }
        g.Remap(s, (x, y) => (x, 34 - y), 0.85);
        g.Ellipse(24, 14, 4, 3, (a, b) => (120, 10, 10));
        g.Line(20, 12, 28, 17, 150, 16, 14, 1);
        return g;
    }

    /// <summary>
    /// El soldado de la armada: uniforme y gorra de camuflaje, cananas cruzadas y, debajo, una calavera. Lleva la ametralladora
    /// de tambor.
    /// </summary>
    public static Img Marine(int walk, int pose)
    {
        var g = new Img(48, 80, false);
        int b = walk % 2 == 1 ? 1 : 0,
            l = walk == 1 ? -3
            : walk == 3 ? 2
            : 0,
            r = walk == 1 ? 2
            : walk == 3 ? -3
            : 0;
        bool hurt = pose == 3,
            aim = pose is 1 or 2;
        (double, double, double) sleeve = hurt ? (130, 66, 44) : (74, 92, 44),
            bone = hurt ? (240, 200, 176) : (218, 206, 172),
            gold = (222, 178, 66);
        (double, double, double) M((double r, double g, double b) c, double k) => (c.r * k, c.g * k, c.b * k);
        // las manchas del camuflaje, pegadas al cuerpo
        (double, double, double) Camo(double x, double y, double k)
        {
            double n = Noise.Fbm((x + 3) / 48.0, (y - b + 20) / 48.0, 8, 2, 711),
                m = Noise.Fbm((x + 11) / 48.0, (y - b + 5) / 48.0, 9, 2, 712);
            (double, double, double) c =
                m > 0.6 ? (30, 34, 24)
                : n > 0.57 ? (96, 66, 38)
                : n < 0.41 ? (140, 132, 84)
                : (70, 90, 42);
            if (hurt)
                c = ((c.Item1 + 170) / 2, (c.Item2 + 50) / 2, (c.Item3 + 40) / 2);
            return M(c, k);
        }
        // pantalón de camuflaje con bolsillos y botas negras
        foreach (var (x0, st, k) in new[] { (14, l, 1.05), (25, r, 0.78) })
        {
            g.Poly(new (double, double)[] { (x0, 50 + b), (x0 + 10, 50 + b), (x0 + 9, 69 + st), (x0, 69 + st) }, (x, y) =>
                Camo(x, y, k * (1.12 - 0.05 * (x - x0)))
            );
            int px = x0 < 20 ? x0 - 1 : x0 + 7;
            g.Rect(px, 57 + b, px + 3, 63 + b, 54 * k, 62 * k, 32 * k);
            g.Rect(px, 57 + b, px + 3, 57 + b, 104 * k, 110 * k, 62 * k);
            g.Rect(x0 - 1, 68 + st, x0 + 9, 78 + st, 28 * k, 26 * k, 24 * k);
            g.Rect(x0 + 3, 69 + st, x0 + 5, 75 + st, 78 * k, 74 * k, 66 * k);
        }
        // guerrera de camuflaje, abierta por el cuello, y dos cananas de balas cruzadas
        g.Poly(new (double, double)[] { (12, 25 + b), (36, 25 + b), (38, 55 + b), (10, 55 + b) }, (x, y) =>
            Camo(x, y, 1.32 - 0.03 * (x - 10))
        );
        bool back = pose == 6;
        if (!back)
        {
            g.Poly(new (double, double)[] { (19, 25 + b), (29, 25 + b), (24, 32 + b) }, (x, y) => M(bone, 0.5));
            g.Line(18, 25 + b, 24, 33 + b, 40, 48, 26, 2);
            g.Line(30, 25 + b, 24, 33 + b, 34, 42, 22, 2);
        }
        foreach (int s in new[] { -1, 1 })
        {
            g.Line(24 - s * 11, 27 + b, 24 + s * 12, 47 + b, 44, 32, 20, 4);
            for (int k = 0; k < 9 && !back; k++)
            {
                int x = (int)(24 - s * 11 + s * k * 2.6),
                    y = (int)(26 + k * 2.3) + b;
                g.Rect(x, y, x, y + 2, gold.Item1, gold.Item2, gold.Item3);
                g.Set(x, y, 255, 232, 150);
            }
        }
        g.Rect(10, 48 + b, 38, 51 + b, 38, 34, 24);
        if (!back)
        {
            g.Rect(21, 47 + b, 27, 52 + b, gold.Item1, gold.Item2, gold.Item3);
            g.Rect(23, 49 + b, 25, 50 + b, 90, 60, 20);
        }
        // la calavera
        g.Rect(22, 21 + b, 26, 26 + b, 150, 140, 112);
        g.Ellipse(24, 13 + b, 8.5, 8, (dx, dy) => M(bone, 1.08 - 0.28 * dx - 0.18 * dy));
        g.Poly(new (double, double)[] { (18, 18 + b), (30, 18 + b), (28.5, 24.5 + b), (19.5, 24.5 + b) }, (x, y) =>
            M(bone, 0.95 - 0.02 * (x - 18))
        );
        if (!back)
        {
            foreach (int x in new[] { 20, 28 })
            {
                g.Ellipse(x, 14.5 + b, 2.9, 3, (dx, dy) => (10, 6, 8));
                if (pose == 5)
                    continue;
                g.Set(x, 15 + b, 255, 70, 30);
                g.Set(x - 1, 15 + b, 190, 30, 16);
            }
            g.Poly(new (double, double)[] { (24, 16 + b), (26, 20 + b), (22, 20 + b) }, (x, y) => (24, 14, 14));
            g.Rect(19, 21 + b, 29, 22 + b, 30, 18, 16);
            for (int x = 19; x <= 29; x += 2)
                g.Rect(x, 20 + b, x, 23 + b, 236, 228, 200);
        }
        g.Rect(16, 17 + b, 17, 19 + b, 90, 78, 60);
        g.Line(27, 7 + b, 30, 11 + b, 90, 76, 58);
        // la gorra de campaña, también de camuflaje, con el ancla de la armada
        g.Poly(new (double, double)[] { (14, 2 + b), (34, 2 + b), (34, 9 + b), (14, 9 + b) }, (x, y) => Camo(x, y, 1.35 - 0.03 * (x - 14)));
        g.Ellipse(24, 2 + b, 10.4, 2.4, (dx, dy) => Camo(24 + dx * 10, 2 + b, 1.45 - 0.2 * dx));
        g.Rect(14, 7 + b, 34, 7 + b, 34, 40, 22);
        g.Poly(new (double, double)[] { (14, 8 + b), (34, 8 + b), (37, 11.5 + b), (11, 11.5 + b) }, (x, y) =>
            M((52, 62, 32), 1.2 - 0.02 * (x - 11))
        );
        g.Rect(12, 11 + b, 36, 11 + b, 20, 24, 14);
        if (back)
            return g;
        g.Rect(24, 2 + b, 24, 6 + b, gold.Item1, gold.Item2, gold.Item3);
        g.Rect(22, 5 + b, 26, 5 + b, gold.Item1, gold.Item2, gold.Item3);
        g.Set(21, 4 + b, 222, 178, 66);
        g.Set(27, 4 + b, 222, 178, 66);
        if (pose == 5)
            return g;
        // los brazos y la ametralladora
        int by = aim ? 31 : 41;
        g.Line(12, 28 + b, 15, by + b, sleeve.Item1 * 1.15, sleeve.Item2 * 1.15, sleeve.Item3 * 1.15, 6);
        g.Line(36, 28 + b, 33, by + b, sleeve.Item1 * 0.8, sleeve.Item2 * 0.8, sleeve.Item3 * 0.8, 6);
        // y sus manchas
        for (int y = 28; y < by - 4; y++)
        for (int x = 9; x < 40; x++)
            if ((x < 16 || x > 31) && Noise.Rand(x / 2, y / 2, 713) > 0.62)
                g.Shade(x, y + b, 0.55);
        Held.Shadow(g, 24, by + 4 + b, 13, 10);
        var mz = Held.Put(g, Held.Drum, false, 24, by - 1 + b, aim ? 74 : 60, aim ? 20 : 52, aim ? 14 : 18);
        if (pose == 2)
            Held.Flash(g, mz.x, mz.y, 9);
        // los dedos, en los huesos
        foreach (int x in new[] { 16, 32 })
            for (int k = 0; k < 3; k++)
                g.Rect(x - 2 + k * 2, by - 1 + b, x - 2 + k * 2, by + 3 + b, bone.Item1, bone.Item2, bone.Item3);
        return g;
    }
}

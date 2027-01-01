namespace Forge;

/// <summary>El comandante: uniforme de camuflaje, chaleco, casco con funda y gafas, galones y el bazoka al hombro.</summary>
public static class Commander
{
    public static Img Draw(int walk, int pose)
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
        (double, double, double) skin = hurt ? (240, 160, 130) : (198, 142, 104),
            gold = (226, 186, 70),
            web = (78, 74, 48);
        (double, double, double) M((double r, double g, double b) c, double k) => (c.r * k, c.g * k, c.b * k);
        // las manchas: verde oliva, verde oscuro, marrón y arena, pegadas al cuerpo (bajan con él al andar)
        (double, double, double) Camo(double x, double y, double k)
        {
            double n = Noise.Fbm((x + 5) / 48.0, (y - b + 9) / 48.0, 7, 2, 611),
                m = Noise.Fbm((x + 9) / 48.0, (y - b + 3) / 48.0, 8, 2, 612);
            (double, double, double) c =
                m > 0.6 ? (36, 40, 28)
                : n > 0.57 ? (112, 76, 42)
                : n < 0.42 ? (164, 148, 98)
                : (82, 98, 48);
            if (hurt)
                c = ((c.Item1 + 170) / 2, (c.Item2 + 50) / 2, (c.Item3 + 40) / 2);
            return M(c, k);
        }
        // pantalón con bolsillos, metido en las botas
        foreach (var (x0, st, k) in new[] { (13, l, 1.05), (25, r, 0.78) })
        {
            g.Poly(new (double, double)[] { (x0 + 1, 51 + b), (x0 + 10, 51 + b), (x0 + 9, 69 + st), (x0 + 1, 69 + st) }, (x, y) =>
                Camo(x, y, k * (1.1 - 0.05 * (x - x0)))
            );
            g.Rect(x0 + (x0 < 20 ? 0 : 7), 57 + b, x0 + (x0 < 20 ? 3 : 10), 63 + b, 62 * k, 68 * k, 38 * k);
            g.Rect(x0 + (x0 < 20 ? 0 : 7), 57 + b, x0 + (x0 < 20 ? 3 : 10), 57 + b, 110 * k, 112 * k, 66 * k);
            g.Rect(x0, 68 + st, x0 + 10, 78 + st, 30 * k, 26 * k, 24 * k);
            g.Rect(x0 + 4, 69 + st, x0 + 6, 75 + st, 76 * k, 70 * k, 62 * k);
            g.Rect(x0 - 1, 77 + st, x0 + 10, 78 + st, 14, 12, 12);
        }
        // guerrera, y encima el chaleco con sus cartucheras
        g.Poly(new (double, double)[] { (11, 25 + b), (37, 25 + b), (38, 54 + b), (10, 54 + b) }, (x, y) =>
            Camo(x, y, 1.3 - 0.028 * (x - 10))
        );
        g.Poly(new (double, double)[] { (16, 26 + b), (32, 26 + b), (33, 46 + b), (15, 46 + b) }, (x, y) =>
            M(web, (1.25 - 0.035 * (x - 15)) * (y % 4 == 0 ? 0.75 : 1))
        );
        bool back = pose == 6;
        for (int k = 0; k < 3 && !back; k++)
        {
            int x = 16 + k * 6;
            g.Rect(x, 38 + b, x + 4, 45 + b, 54, 52, 32);
            g.Rect(x, 38 + b, x + 4, 39 + b, 112, 106, 70);
            g.Set(x + 2, 40 + b, 200, 180, 90);
        }
        g.Rect(10, 47 + b, 38, 50 + b, 40, 36, 26);
        if (!back)
        {
            g.Rect(21, 46 + b, 27, 51 + b, gold.Item1, gold.Item2, gold.Item3);
            g.Rect(23, 48 + b, 25, 49 + b, 70, 50, 20);
            // una granada
            g.Ellipse(14, 32 + b, 2.6, 3.2, (dx, dy) => M((70, 84, 46), 1.2 - 0.4 * dx));
            g.Rect(13, 28 + b, 15, 29 + b, 150, 150, 150);
        }
        for (int k = 0; k < 3 && !back; k++)
            // el pasador de las medallas
            g.Rect(26 + k * 2, 29 + b, 27 + k * 2, 30 + b, k == 1 ? 190 : 214, k == 1 ? 40 : 176, k == 1 ? 34 : 70);
        // cabeza: mandíbula cuadrada, bigote y una cicatriz
        g.Rect(20, 20 + b, 28, 26 + b, skin.Item1 * 0.65, skin.Item2 * 0.65, skin.Item3 * 0.65);
        g.Poly(new (double, double)[] { (16, 9 + b), (32, 9 + b), (32, 19 + b), (29, 24 + b), (19, 24 + b), (16, 19 + b) }, (x, y) =>
            back && y < 20 ? M((58, 40, 26), 1.18 - 0.03 * (x - 16)) : M(skin, 1.18 - 0.03 * (x - 16))
        );
        if (!back)
            Face(g, b, skin);
        // casco con funda de camuflaje, gafas y barboquejo; delante, la estrella del mando
        g.Ellipse(24, 8 + b, 12, 8, (dx, dy) => Camo(24 + dx * 12, 8 + b + dy * 8, 1.25 - 0.3 * dx - 0.15 * dy));
        g.Rect(11, 11 + b, 37, 12 + b, 48, 54, 30);
        g.Rect(12, 7 + b, 36, 8 + b, 30, 28, 24);
        if (back)
            return g;
        foreach (int x in new[] { 18, 30 })
        {
            g.Ellipse(x, 7.5 + b, 4, 2.6, (dx, dy) => (34, 34, 38));
            g.Ellipse(x, 7.5 + b, 2.8, 1.6, (dx, dy) => (150 - 60 * dx, 110, 40));
        }
        g.Rect(23, 2 + b, 25, 4 + b, gold.Item1, gold.Item2, gold.Item3);
        g.Set(24, 1 + b, 255, 226, 130);
        g.Set(22, 3 + b, 226, 186, 70);
        g.Set(26, 3 + b, 226, 186, 70);
        g.Line(16, 12 + b, 18, 23 + b, 46, 40, 26, 1);
        g.Line(32, 12 + b, 30, 23 + b, 46, 40, 26, 1);
        if (pose == 5)
            return g;
        // hombreras con galones, brazos y el bazoka al hombro
        g.Line(12, 28 + b, 17, (aim ? 38 : 42) + b, 82, 96, 48, 6);
        g.Line(36, 28 + b, 34, 36 + b, 60, 72, 36, 6);
        for (int k = 0; k < 4; k++)
        {
            g.Set(11 + k, 33 + b + k % 2, 164, 148, 98);
            g.Set(12 + k, 37 + b, 40, 44, 30);
            g.Set(34 + k % 3, 32 + b + k, 104, 72, 40);
        }
        g.Rect(9, 25 + b, 15, 27 + b, 60, 66, 36);
        g.Rect(10, 26 + b, 14, 26 + b, gold.Item1, gold.Item2, gold.Item3);
        var mz = Held.Put(g, Held.Bazooka, pose != 2, 35, 22 + b, 104, -16, 10);
        if (pose == 2)
            Held.Flash(g, mz.x, mz.y, 9);
        g.Rect(32, 31 + b, 35, 38 + b, 44, 40, 32);
        // guantes
        g.Ellipse(18, (aim ? 39 : 43) + b, 3.2, 2.8, (dx, dy) => (44, 40, 34));
        g.Ellipse(33.5, 36 + b, 3.2, 2.8, (dx, dy) => (52, 46, 38));
        return g;
    }

    static void Face(Img g, int b, (double, double, double) skin)
    {
        g.Rect(18, 13 + b, 22, 14 + b, 40, 26, 18);
        g.Rect(26, 13 + b, 30, 14 + b, 40, 26, 18);
        g.Rect(19, 15 + b, 21, 16 + b, 236, 230, 216);
        g.Rect(27, 15 + b, 29, 16 + b, 236, 230, 216);
        g.Rect(20, 15 + b, 21, 16 + b, 20, 16, 16);
        g.Rect(27, 15 + b, 28, 16 + b, 20, 16, 16);
        g.Rect(23, 16 + b, 25, 18 + b, skin.Item1 * 0.78, skin.Item2 * 0.74, skin.Item3 * 0.7);
        g.Rect(19, 19 + b, 29, 20 + b, 58, 40, 26);
        g.Rect(21, 22 + b, 27, 22 + b, 96, 44, 38);
        g.Line(30, 14 + b, 28, 21 + b, 150, 70, 60, 1);
    }
}

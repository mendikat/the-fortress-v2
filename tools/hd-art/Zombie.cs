namespace Forge;

/// <summary>
/// El zombi: un campesino muerto hace tiempo, flaco y encorvado, con la carne verdosa, la camisa hecha jirones sobre las costillas
/// y tierra por todas partes. Lleva un tridente oxidado.
/// </summary>
public static class Zombie
{
    /// <summary>Las imágenes de su tesela, en orden: 4 pasos, el tridente atrás, el pinchazo y el dolor.</summary>
    public const int Frames = 7;

    public static Img Frame(int f) => f < 4 ? Draw(f, 0) : Draw(0, f - 3);

    static (double, double, double) M((double r, double g, double b) c, double k) => (c.r * k, c.g * k, c.b * k);

    /// <summary>walk y pose, como en Sprites.Enemy.</summary>
    public static Img Draw(int walk, int pose)
    {
        var g = new Img(48, 80, false);
        bool hurt = pose == 3,
            back = pose == 6,
            dead = pose >= 5;
        (double, double, double) skin = hurt ? (150, 128, 92) : (118, 128, 94),
            shirt = hurt ? (124, 74, 58) : (104, 88, 66),
            pants = (62, 56, 58),
            bone = (196, 186, 150),
            gore = (92, 14, 12),
            dirt = (58, 42, 28);
        int b = walk % 2 == 1 ? 1 : 0,
            l = walk == 1 ? -3
            : walk == 3 ? 1
            : 0,
            r = walk == 1 ? 1
            : walk == 3 ? -3
            : 0;
        double lean =
            walk == 1 ? -1
            : walk == 3 ? 1
            : 0; // se bambolea
        // la ropa y la piel, con manchas de tierra y de podredumbre
        (double, double, double) Dirty((double r, double g, double b) c, double x, double y, double k)
        {
            double n = Noise.Fbm((x + 5) / 48.0, (y - b + 9) / 48.0, 8, 3, 811),
                t = Math.Clamp((n - 0.5) * 5, 0, 0.75);
            return M((c.r + (dirt.Item1 - c.r) * t, c.g + (dirt.Item2 - c.g) * t, c.b + (dirt.Item3 - c.b) * t), k);
        }
        // piernas flacas: una pernera rota a media pantorrilla; la otra, más larga
        foreach (var (x0, st, k, cut) in new[] { (14, l, 1.1, 64), (26, r, 0.8, 70) })
        {
            g.Poly(new (double, double)[] { (x0 + 2, 60 + b), (x0 + 7, 60 + b), (x0 + 6, 76 + st), (x0 + 2, 76 + st) }, (x, y) =>
                Dirty(skin, x, y, k * (1.1 - 0.07 * (x - x0)))
            );
            g.Line(x0 + 3.2, 62 + b, x0 + 3.2, 74 + st, 168 * k, 166 * k, 128 * k, 0.8); // la tibia se marca
            g.Poly(
                new (double, double)[]
                {
                    (x0, 50 + b),
                    (x0 + 9, 50 + b),
                    (x0 + 8.5, cut + st - 3),
                    (x0 + 6.5, cut + st),
                    (x0 + 5, cut + st - 4),
                    (x0 + 3, cut + st + 1),
                    (x0 + 0.5, cut + st - 2),
                },
                (x, y) => Dirty(pants, x, y, k * (1.25 - 0.07 * (x - x0)) * (1 + 0.14 * Math.Sin((x - x0) * 1.3 + y * 0.25)))
            );
            g.Ellipse(x0 + 4, 76.5 + st, 4.6, 2.4, (dx, dy) => Dirty(skin, x0 + 4 + dx * 4, 76, k * (0.95 - 0.3 * dx - 0.2 * dy)));
            for (int t = 0; t < 3 && !back; t++)
                g.Line(x0 + 2 + t * 2, 77 + st, x0 + 2 + t * 2, 78 + st, 40, 36, 24, 0.6);
        }
        // tronco hundido, con la camisa hecha jirones
        g.Poly(
            new (double, double)[] { (13 + lean, 27 + b), (35 + lean, 27 + b), (34, 42 + b), (34.5, 53 + b), (13.5, 53 + b), (14, 42 + b) },
            (x, y) => Dirty(skin, x, y, 1.15 - 0.032 * (x - 13))
        );
        g.Poly(
            new (double, double)[]
            {
                (11.5 + lean, 27 + b),
                (20 + lean, 24 + b),
                (28 + lean, 24 + b),
                (36.5 + lean, 27 + b),
                (35.5, 42 + b),
                (36.5, 56 + b),
                (33, 53 + b),
                (30, 59 + b),
                (26, 54 + b),
                (22, 58 + b),
                (18, 53 + b),
                (14, 57 + b),
                (11.5, 54 + b),
                (12.5, 42 + b),
            },
            (x, y) => Dirty(shirt, x, y, (1.22 - 0.032 * (x - 12)) * (1 + 0.13 * Math.Sin((x - 24) * 0.9 + (y - 24) * 0.2)))
        );
        if (back)
        {
            g.Poly(new (double, double)[] { (19, 33), (25, 31), (28, 41), (24, 46), (20, 42) }, (x, y) => Dirty(skin, x, y, 0.85));
            for (int i = 0; i < 4; i++)
                g.Ellipse(23.6, 33.5 + i * 3.2, 1, 1, (dx, dy) => M(bone, 0.8)); // el espinazo
        }
        else
        {
            // el desgarrón: las costillas al aire
            g.Poly(
                new (double, double)[]
                {
                    (20 + lean, 29 + b),
                    (29 + lean, 31 + b),
                    (33 + lean, 36 + b),
                    (31, 44 + b),
                    (26, 46 + b),
                    (21, 43 + b),
                    (22, 37 + b),
                },
                (x, y) => M((52, 22, 18), 1.1 - 0.02 * (x - 20))
            );
            for (int i = 0; i < 4; i++)
                g.Line(
                    22.5 + lean + (i == 0 ? -0.6 : 0),
                    32 + i * 3.2 + b,
                    30.5 + lean * 0.5,
                    33.6 + i * 3 + b,
                    bone.Item1 * (1 - 0.07 * i),
                    bone.Item2 * (1 - 0.07 * i),
                    bone.Item3 * (1 - 0.07 * i),
                    1.3
                );
            g.Line(23 + lean, 31 + b, 23.4, 43 + b, bone.Item1 * 0.8, bone.Item2 * 0.8, bone.Item3 * 0.8, 1.2);
            g.Ellipse(17, 47 + b, 2.6, 3.4, (dx, dy) => gore, 0.8);
            g.Line(17, 49 + b, 16.5, 55 + b, gore.Item1, gore.Item2, gore.Item3, 1, 0.8);
        }
        // una soga por cinturón
        g.Rect(12, 50 + b, 35, 51 + b, 128, 108, 72);
        for (int x = 13; x < 36; x += 3)
            g.Set(x, 51 + b, 78, 62, 40);
        // cuello y cabeza, caída hacia un lado
        double hx = 23 + lean * 1.5,
            hy = 15 + b;
        g.Poly(new (double, double)[] { (21 + lean, 21 + b), (27 + lean, 21 + b), (28.5 + lean, 28 + b), (19.5 + lean, 28 + b) }, (x, y) =>
            M(skin, 0.68)
        );
        g.Ellipse(hx - 7.2, hy + 1, 1.6, 2.6, (dx, dy) => M(skin, 0.95)); // las orejas
        g.Ellipse(hx + 7.2, hy + 1.6, 1.5, 2.2, (dx, dy) => M(skin, 0.62));
        g.Ellipse(hx, hy - 1.5, 7.4, 8.2, (dx, dy) => Dirty(skin, hx + dx * 7, hy + dy * 8, 1.08 - 0.3 * dx - 0.22 * dy));
        if (!back)
            Face(g, hx, hy, skin, bone, gore, hurt, dead, pose is 1 or 2);
        // cuatro pelos lacios, con la calva al aire
        var hair = back
            ? new[] { (-6.0, -3.0, 11.0), (-4, -5, 13), (-1, -5, 15), (2, -5, 14), (5, -4, 12), (6.5, -1, 9) }
            : new[] { (-6.6, -4.0, 10.0), (-5.4, -7, 7), (-3, -9, 4), (2, -9.4, 3.4), (5.4, -7, 8), (6.8, -3, 9) };
        foreach (var (x, y, len) in hair)
            g.Line(hx + x, hy + y, hx + x * 1.12, hy + y + len, 50, 44, 34, 0.8);
        if (dead)
            return g;
        Arms(g, pose, b, lean, skin, shirt, Dirty);
        return g;
    }

    static void Face(
        Img g,
        double x,
        double y,
        (double, double, double) skin,
        (double, double, double) bone,
        (double, double, double) gore,
        bool hurt,
        bool dead,
        bool mad
    )
    {
        // mejillas chupadas, cuencas hondas con dos ascuas y media nariz
        g.Ellipse(x - 4.6, y + 2.6, 1.9, 3, (dx, dy) => M(skin, 0.62));
        g.Ellipse(x + 4.6, y + 2.6, 1.9, 3, (dx, dy) => M(skin, 0.48));
        foreach (int s in new[] { -1, 1 })
        {
            g.Ellipse(x + s * 3, y - 1.2, 2.3, 2.1, (dx, dy) => (18, 14, 12));
            if (dead)
                continue;
            double k =
                hurt ? 1.3
                : mad ? 1.25
                : 1;
            g.Ellipse(x + s * 2.9, y - 1, k, k, (dx, dy) => (255, 120 - 50 * (dx * dx + dy * dy), 40));
        }
        g.Line(x - 5.4, y - 4, x - 1.2, y - 3, 62, 70, 44, 1);
        g.Line(x + 5.4, y - 3.8, x + 1.2, y - 3, 50, 58, 36, 1);
        g.Poly(new (double, double)[] { (x, y), (x + 1.3, y + 2.6), (x - 1.3, y + 2.6) }, (_, _) => (26, 18, 14));
        // la mandíbula, descolgada y torcida
        double drop = mad || hurt ? 3.4 : 2.2;
        g.Poly(
            new (double, double)[]
            {
                (x - 4.6, y + 4),
                (x + 4.8, y + 4),
                (x + 4, y + 6.4 + drop),
                (x + 0.8, y + 8 + drop),
                (x - 2.8, y + 7.2 + drop),
            },
            (px, _) => M(skin, 0.92 - 0.045 * (px - x))
        );
        g.Ellipse(x + 0.3, y + 5 + drop / 2, 3.1, 1.3 + drop / 2, (dx, dy) => (26, 8, 8));
        for (int i = 0; i < 4; i++)
            if (i != 2) // le falta alguno
                g.Rect(x - 2.2 + i * 1.3, y + 3.9, x - 1.5 + i * 1.3, y + 5, bone.Item1, bone.Item2, bone.Item3);
        for (int i = 0; i < 3; i++)
            if (i != 0)
                g.Rect(
                    x - 1.5 + i * 1.3,
                    y + 5.6 + drop,
                    x - 0.9 + i * 1.3,
                    y + 6.3 + drop,
                    bone.Item1 * 0.8,
                    bone.Item2 * 0.8,
                    bone.Item3 * 0.8
                );
        g.Line(x + 2.4, y + 6.5 + drop, x + 2.8, y + 11 + drop, gore.Item1, gore.Item2, gore.Item3, 1.1, 0.9);
        g.Line(x + 2, y - 8.6, x + 5, y - 4.6, gore.Item1, gore.Item2, gore.Item3, 1.3); // una brecha en la frente
    }

    /// <summary>Los brazos, la manga rota por el codo, y el tridente, que lleva con las dos manos.</summary>
    static void Arms(
        Img g,
        int pose,
        int b,
        double lean,
        (double, double, double) skin,
        (double, double, double) shirt,
        Func<(double r, double g, double b), double, double, double, (double, double, double)> dirty
    )
    {
        // codo y mano de cada brazo, y dónde y cómo va el tridente
        var (le, lh, re, rh) = pose switch
        {
            1 => ((9.0, 38.0), (17.0, 44.0), (41.0, 36.0), (36.0, 30.0)), // lo echa atrás
            2 => ((9.0, 38.0), (21.0, 47.0), (40.0, 37.0), (28.0, 40.0)), // pincha
            3 => ((6.0, 35.0), (5.0, 45.0), (41.5, 38.0), (39.0, 46.0)),
            _ => ((8.5, 39.0), (11.0, 51.0), (40.0, 38.0), (39.5, 47.0)),
        };
        void Limb((double x, double y) s, (double x, double y) e, (double x, double y) h, double k)
        {
            void Seg((double x, double y) p, (double x, double y) q, double w, (double, double, double) c, double v)
            {
                double dx = q.x - p.x,
                    dy = q.y - p.y,
                    n = Math.Max(Math.Sqrt(dx * dx + dy * dy), 0.1),
                    ux = -dy / n * w,
                    uy = dx / n * w;
                g.Poly(
                    new[]
                    {
                        (p.x + ux, p.y + uy),
                        (q.x + ux * 0.8, q.y + uy * 0.8),
                        (q.x - ux * 0.8, q.y - uy * 0.8),
                        (p.x - ux, p.y - uy),
                    },
                    (x, y) => dirty(c, x, y, v)
                );
            }
            Seg(e, h, 2.1, skin, k);
            g.Ellipse(e.x, e.y, 2.3, 2.3, (dx, dy) => M(skin, k * (1 - 0.2 * dx)));
            var mid = (s.x + (e.x - s.x) * 0.85, s.y + (e.y - s.y) * 0.85);
            Seg(s, mid, 3.4, shirt, k * 1.05);
            g.Ellipse(s.x, s.y, 3.5, 3.2, (dx, dy) => dirty(shirt, s.x + dx * 3, s.y + dy * 3, k * 1.12));
        }
        void Hand((double x, double y) h, double k)
        {
            g.Ellipse(h.x, h.y, 2.7, 2.4, (dx, dy) => M(skin, k * (1.05 - 0.25 * dx - 0.2 * dy)));
            for (int i = 0; i < 3; i++)
                g.Line(h.x - 2.4, h.y - 1.4 + i * 1.5, h.x + 2, h.y - 1.2 + i * 1.5, 60 * k, 68 * k, 42 * k, 0.5);
        }
        (double, double) P((double x, double y) p) => (p.x, p.y + b);
        Limb((13 + lean, 29 + b), P(le), P(lh), 1.08);
        Limb((35 + lean, 29 + b), P(re), P(rh), 0.78);
        switch (pose)
        {
            case 1:
                Held.Put(g, Held.Trident, true, 27, 36 + b, 38, 32, -38);
                break;
            case 2:
                Held.Shadow(g, 24, 38 + b, 11, 12);
                Held.Put(g, Held.Trident, true, 24, 44 + b, 64, 8, -30);
                break;
            case 3:
                Held.Put(g, Held.Trident, true, 39, 42 + b, 44, 0, -80, -12);
                break;
            default:
                Held.Put(g, Held.Trident, true, 39.5, 42 + b, 46, 0, -82);
                break;
        }
        Hand(P(lh), 1.05);
        Hand(P(rh), 0.9);
    }
}

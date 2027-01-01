namespace Forge;

/// <summary>Los muebles y adornos de las salas. Un píxel son 8 unidades del mapa (una celda, 32 píxeles; un hombre, unos 64).</summary>
public static class Decor
{
    /// <summary>Dónde va: Wall colgado en la pared; Stand plano, de pie contra la pared; Side estorba, junto a la pared;
    /// Center estorba, en medio; Free no estorba, en cualquier parte; Tree estorba, al raso; Hang del techo; Flat tendido en el
    /// suelo.</summary>
    public enum At
    {
        Wall,
        Stand,
        Side,
        Center,
        Free,
        Tree,
        Hang,
        Flat,
    }

    public sealed record Item(At Where, Func<Img> Draw, int Lift = 0, bool Glow = false);

    /// <summary>A qué altura se cuelga en una sala así de alta; -1 si no cabe.</summary>
    public static int LiftIn(string name, int height, int head)
    {
        int want = Items[name].Lift,
            l = Math.Min(want, head - 16 - height);
        return l >= (height > 560 ? Math.Min(want, 12) : want * 2 / 5) ? l : -1;
    }

    public static bool Blocks(At w) => w is At.Side or At.Center or At.Tree;

    static readonly (double r, double g, double b) Wood = (128, 84, 46),
        Dark = (84, 54, 32),
        Iron = (112, 116, 124),
        Stone = (124, 122, 118),
        Bone = (208, 196, 164),
        Gold = (214, 168, 60),
        Red = (142, 26, 24),
        Straw = (190, 156, 74),
        Black = (12, 10, 10),
        Cloth = (176, 164, 140);

    public static readonly Dictionary<string, Item> Items = new()
    {
        ["OVEN"] = new(At.Stand, () => Oven(0), Glow: true),
        ["KNIVES"] = new(At.Wall, Knives, 330),
        ["SHELF"] = new(At.Wall, Shelf, 300),
        ["BOOKS"] = new(At.Stand, Books),
        ["ARMS"] = new(At.Wall, Arms, 230),
        ["TAPESTRY"] = new(At.Wall, Tapestry, 90),
        ["PAINTING"] = new(At.Wall, Painting, 260),
        ["CHAINS"] = new(At.Wall, Chains, 190),
        ["PRISONER"] = new(At.Wall, Prisoner, 60),
        ["NICHE"] = new(At.Wall, Niche, 220, true),
        ["TOOLS"] = new(At.Wall, Tools, 200),
        ["TABLE"] = new(At.Center, Table),
        ["CAULDRON"] = new(At.Side, Cauldron, 0, true),
        ["SACKS"] = new(At.Side, Sacks),
        ["CRATE"] = new(At.Side, Crate),
        ["STOOL"] = new(At.Free, Stool),
        ["BED"] = new(At.Side, Bed),
        ["CANDLES"] = new(At.Free, Candles, 0, true),
        ["ANVIL"] = new(At.Center, Anvil),
        ["STATUE"] = new(At.Side, Statue),
        ["COFFIN"] = new(At.Side, Coffin),
        ["CROSS"] = new(At.Free, Cross),
        ["TREE"] = new(At.Tree, Tree),
        ["WEEDS"] = new(At.Free, Weeds),
        ["CART"] = new(At.Side, Cart),
        ["ORE"] = new(At.Free, Ore),
        ["STALAG"] = new(At.Side, Stalagmite),
        ["MUSH"] = new(At.Free, Mushrooms, 0, true),
        ["HAY"] = new(At.Side, Hay),
        ["URN"] = new(At.Free, Urn),
        ["PEW"] = new(At.Center, Pew),
        ["ALTAR"] = new(At.Center, Altar, 0, true),
        ["RACK"] = new(At.Center, Rack),
        ["MAIDEN"] = new(At.Side, Maiden),
        ["CAGE"] = new(At.Hang, Cage),
        ["DUMMY"] = new(At.Tree, Dummy),
        ["HAMS"] = new(At.Hang, Hams),
        ["LAMP"] = new(At.Hang, Lamp, 0, true),
        ["BONEPILE"] = new(At.Free, BonePile),
        ["RUG"] = new(At.Flat, Rug),
        ["STAIN"] = new(At.Flat, Stain),
    };

    /// <summary>Se añade detrás de todo lo demás, para no mover los números que guardan las partidas.</summary>
    public static void Build(Art art)
    {
        foreach (var (name, it) in Items)
        {
            int n = art.Add("D_" + name, it.Draw(), dither: 3);
            if (name != "OVEN")
                continue;
            // el fuego se mueve
            art.Add("D_OVEN_B", Oven(1), dither: 3);
            art.Add("D_OVEN_C", Oven(2), dither: 3);
            art.Tiles[n].AnimFrames = 2;
            art.Tiles[n].AnimType = 2;
            art.Tiles[n].AnimSpeed = 4;
        }
    }

    // ------------------------------------------------------------------ pinceles
    static (double, double, double) K((double r, double g, double b) c, double k) => (c.r * k, c.g * k, c.b * k);

    /// <summary>Rectángulo con volumen: luz arriba y a la izquierda, sombra abajo y a la derecha, y algo de grano.</summary>
    static void Box(Img g, int x0, int y0, int x1, int y1, (double r, double g, double b) c, bool grain = true)
    {
        for (int y = y0; y <= y1; y++)
        for (int x = x0; x <= x1; x++)
        {
            double k = 1 - 0.28 * (x - x0) / Math.Max(1, x1 - x0);
            if (y == y0 || x == x0)
                k *= 1.28;
            else if (y == y1 || x == x1)
                k *= 0.6;
            if (grain)
                k *= 0.86 + 0.28 * Noise.Rand(x / 3, y, 61);
            g.Low(x, y, c.r * k, c.g * k, c.b * k);
        }
        // la veta, a lo largo
        double W = x1 - x0 + 1,
            H = y1 - y0 + 1;
        bool wood = grain && c.r > c.b * 1.25,
            across = W >= H;
        g.Paint(x0, y0, x1 + 1, y1 + 1, (x, y) =>
        {
            double l = x - x0,
                t = y - y0,
                r = W - l,
                d = H - t,
                k = 1 - 0.28 * l / W,
                bev = Math.Min(0.8, Math.Min(W, H) / 4);
            if (Math.Min(l, t) < bev)
                k *= 1.28;
            else if (Math.Min(r, d) < bev)
                k *= 0.6;
            if (grain)
                k *= wood
                    ? 0.72
                        + 0.3 * Noise.Fbm((across ? x : x * 5) / 64, (across ? y * 5 : y) / 64, 8, 4, 61)
                        + 0.26 * Noise.Fbm((across ? x * 0.7 : x * 14) / 64, (across ? y * 14 : y * 0.7) / 64, 8, 2, 62)
                    : 0.78 + 0.44 * Noise.Fbm(x / 48, y / 48, 12, 5, 63);
            return (c.r * k, c.g * k, c.b * k, 1);
        });
    }

    static void Ball(Img g, double cx, double cy, double rx, double ry, (double r, double g, double b) c) =>
        g.Ellipse(cx, cy, rx, ry, (dx, dy) => K(c, Math.Clamp(1.12 - 0.42 * dx - 0.45 * dy - 0.35 * (dx * dx + dy * dy), 0.3, 1.4)));

    static void Line(Img g, double x0, double y0, double x1, double y1, (double r, double g, double b) c, double w = 1) =>
        g.Line(x0, y0, x1, y1, c.r, c.g, c.b, w);

    static void Skull(Img g, double x, double y, double s = 1)
    {
        Ball(g, x, y, 4.5 * s, 4 * s, Bone);
        g.Rect(x - 2 * s, y + 3 * s, x + 2 * s, y + 5 * s, 178, 166, 136);
        g.Rect(x - 2.6 * s, y, x - 1.2 * s, y + 1.4 * s, 16, 12, 12);
        g.Rect(x + 0.8 * s, y, x + 2.2 * s, y + 1.4 * s, 16, 12, 12);
    }

    static void Flame(Img g, double x, double y, double s = 1)
    {
        g.Ellipse(x, y - 2.5 * s, 1.9 * s, 3.6 * s, (a, b) => (240, 116, 30));
        g.Ellipse(x, y - 1.7 * s, 1.2 * s, 2.3 * s, (a, b) => (255, 214, 110));
        g.Set((int)x, (int)y, 255, 250, 220);
    }

    static void Candle(Img g, int x, int y, int h)
    {
        Box(g, x - 1, y - h, x + 1, y, (222, 206, 168), false);
        Flame(g, x + 0.5, y - h - 1, 0.8);
    }

    static void ChainV(Img g, int x, int y0, int y1)
    {
        for (int y = y0; y <= y1; y++)
        {
            int k = (y - y0) % 5;
            if (k < 3)
            {
                g.Set(x - 1, y, 136, 140, 148);
                g.Set(x + 1, y, 70, 72, 78);
                if (k != 1)
                    g.Set(x, y, 110, 114, 122);
            }
            else
                g.Set(x, y, 96, 100, 108);
        }
    }

    /// <summary>Contorno oscuro, para que el mueble se despegue del fondo.</summary>
    static Img Edge(Img g)
    {
        g.Outline = true;
        return g;
#pragma warning disable CS0162
        var s = g.Clone();
        for (int y = 0; y < g.H; y++)
        for (int x = 0; x < g.W; x++)
        {
            if (s.A[y * g.W + x] < 0.5)
                continue;
            bool e = false;
            foreach (var (dx, dy) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) })
            {
                int nx = x + dx,
                    ny = y + dy;
                if (nx >= 0 && ny >= 0 && nx < g.W && ny < g.H && s.A[ny * g.W + nx] < 0.5)
                    e = true;
            }
            if (e)
                g.Shade(x, y, 0.5);
        }
        return g;
    }

    // ------------------------------------------------------------------ cocina y despensa
    static Img Oven(int frame)
    {
        var g = new Img(64, 76);
        for (int y = 0; y < 76; y++)
        for (int x = 0; x < 64; x++) // campana y cuerpo de sillares
        {
            int row = y / 9,
                off = row % 2 * 8;
            bool joint = y % 9 == 0 || (x + off) % 16 == 0;
            double k =
                (joint ? 0.5 : 0.82 + 0.3 * Noise.Rand((x + off) / 16, row, 4))
                * (1.1 - 0.3 * x / 64.0)
                * (0.92 + 0.16 * Noise.Rand(x, y, 5));
            if (y < 30 && Math.Abs(x - 32) > 14 + y * 0.6)
                g.Erase(x, y);
            else
                g.Set(x, y, 132 * k, 122 * k, 112 * k);
        }
        Box(g, 0, 30, 63, 34, (150, 142, 130)); // repisa
        for (int y = 38; y < 76; y++)
        for (int x = 10; x < 54; x++) // la boca, en arco
        {
            double dx = (x + 0.5 - 32) / 21,
                dy = (y - 56) / 17.0;
            if (Math.Abs(dx) > 1 || (dy < 0 && dx * dx + dy * dy > 1))
                continue;
            double e = 1 - Math.Max(Math.Abs(dx), dy < 0 ? Math.Sqrt(dx * dx + dy * dy) : 0),
                h = Math.Clamp((y - 44) / 30.0, 0, 1);
            if (e < 0.1)
                g.Set(x, y, 70, 58, 50);
            else
                g.Set(x, y, 30 + 120 * h * e, 12 + 34 * h * e, 8);
        }
        for (int i = 0; i < 9; i++) // las llamas
        {
            double x = 16 + i * 4,
                h = 9 + 9 * Noise.Rand(i, frame, 31);
            g.Poly(new[] { (x - 3, 71.0), (x + 3, 71.0), (x + (Noise.Rand(i, frame, 32) - 0.5) * 6, 71 - h) }, (a, b) =>
                b > 66 ? (255, 226, 130)
                : b > 61 ? (250, 150, 44)
                : (206, 66, 20)
            );
        }
        for (int i = 0; i < 4; i++)
            Box(g, 14 + i * 9, 69 + i % 2, 23 + i * 9, 73, (92, 48, 28));
        // pucheros en la repisa
        foreach (var x in new[] { 8, 20, 46 })
        {
            Ball(g, x, 26, 4.5, 4, (150, 88, 52));
            g.Rect(x - 3, 21, x + 3, 22, 120, 66, 40);
        }
        return g;
    }

    static Img Knives()
    {
        var g = new Img(56, 34, false);
        Box(g, 0, 0, 55, 5, Wood);
        void Blade(int x, int len, int w, bool cleaver)
        {
            g.Rect(x, 4, x + 1, 6, 60, 60, 64);
            Box(g, x - 1, 6, x + 2, 13, Dark, false);
            for (int y = 14; y < 14 + len; y++)
            {
                int ww = cleaver ? w : Math.Max(1, (int)(w * (1 - Math.Pow((y - 14) / (double)len, 2.5))));
                for (int k = 0; k < ww; k++)
                {
                    double v = k == 0 ? 1.55 : 1.25 - 0.12 * k;
                    g.Set(x - 1 + k, y, 146 * v, 150 * v, 158 * v);
                }
            }
        }
        Blade(5, 14, 4, false);
        Blade(13, 18, 3, false);
        Blade(20, 10, 9, true);
        Blade(34, 12, 3, false);
        // cucharón
        Line(g, 42, 5, 42, 24, Iron, 2);
        Ball(g, 42, 28, 4.5, 4, Iron);
        // sierra; y sangre en el hacha
        Line(g, 51, 5, 51, 16, Iron, 1.5);
        g.Ellipse(51, 24, 4, 8, (a, b) => K(Iron, 0.9 - 0.3 * a));
        g.Rect(20, 22, 27, 23, 120, 20, 18);
        return Edge(g);
    }

    static Img Shelf()
    {
        var g = new Img(56, 42, false);
        foreach (int y in new[] { 18, 38 })
        {
            Box(g, 0, y, 55, y + 3, Wood);
            g.Rect(5, y + 3, 7, y + 3, 60, 40, 24);
        }
        (double, double, double)[] c = { (150, 92, 54), (92, 110, 74), (120, 122, 130), (160, 140, 96), (110, 50, 40) };
        for (int r = 0; r < 2; r++)
        for (int i = 0; i < 5; i++)
        {
            double x = 6 + i * 11,
                b = 18 + r * 20;
            var col = c[(i * 2 + r * 3) % 5];
            // tarro
            if ((i + r) % 3 == 0)
            {
                Box(g, (int)x - 3, (int)b - 13, (int)x + 3, (int)b - 1, col);
                g.Rect(x - 2, b - 15, x + 2, b - 14, 190, 176, 140);
            }
            // olla
            else if ((i + r) % 3 == 1)
            {
                Ball(g, x, b - 5, 5, 4.8, col);
                g.Rect(x - 3, b - 11, x + 3, b - 10, 90, 60, 40);
            }
            // botella
            else
            {
                Ball(g, x, b - 4, 3.6, 3.8, col);
                g.Rect(x - 1, b - 13, x + 1, b - 7, 70, 90, 70);
            }
        }
        return Edge(g);
    }

    static Img Table()
    {
        var g = new Img(60, 42, false);
        foreach (int x in new[] { 5, 50 })
            Box(g, x, 20, x + 4, 41, Dark);
        Box(g, 9, 32, 50, 34, Dark);
        g.Poly(new (double, double)[] { (6, 13), (53, 13), (59, 18), (0, 18) }, (x, y) =>
            K(Wood, 1.15 - 0.004 * x + 0.1 * Noise.Rand(x / 4, y, 8))
        );
        Box(g, 0, 18, 59, 21, Wood);
        // hogaza
        Ball(g, 14, 12, 7, 4, (186, 126, 62));
        Line(g, 11, 10, 13, 12, (120, 74, 34));
        Line(g, 15, 9, 17, 12, (120, 74, 34));
        // copa
        Candle(g, 27, 15, 7);
        Box(g, 36, 8, 40, 14, Iron, false);
        g.Rect(37, 7, 39, 8, 110, 20, 26);
        g.Rect(38, 14, 38, 16, 90, 92, 98);
        // carne
        Ball(g, 48, 13, 6, 3, (150, 60, 44));
        Line(g, 45, 13, 55, 11, Bone, 1.5);
        return Edge(g);
    }

    static Img Cauldron()
    {
        var g = new Img(42, 46, false);
        for (int i = 0; i < 6; i++)
            Flame(g, 9 + i * 5, 44, 1 + 0.35 * (i % 2));
        for (int i = 0; i < 3; i++)
            Box(g, 6 + i * 10, 42, 16 + i * 10, 45, Dark);
        Line(g, 8, 28, 4, 44, Iron, 2);
        Line(g, 33, 28, 38, 44, Iron, 2);
        Ball(g, 21, 24, 18, 14, (62, 62, 70));
        Box(g, 3, 11, 38, 14, (96, 98, 106), false);
        g.Ellipse(21, 11, 16, 3, (a, b) => K((96, 140, 60), 1 - 0.3 * a));
        Ball(g, 14, 10, 3, 2.5, (140, 180, 84));
        Ball(g, 27, 9, 2.5, 2, (140, 180, 84));
        Line(g, 25, 11, 33, 0, Wood, 2);
        return Edge(g);
    }

    static Img Sacks()
    {
        var g = new Img(46, 36, false);
        void Sack(double x, double y, double s)
        {
            Ball(g, x, y, 10 * s, 11 * s, (164, 140, 98));
            Ball(g, x, y - 11 * s, 3.5 * s, 2.6 * s, (150, 126, 86));
            g.Rect(x - 3 * s, y - 9.6 * s, x + 3 * s, y - 8.6 * s, 96, 70, 40);
        }
        Sack(23, 15, 0.95);
        Sack(11, 24, 1);
        Sack(35, 25, 0.95);
        g.Ellipse(24, 34, 7, 2, (a, b) => (206, 184, 124));
        return Edge(g);
    }

    static Img Crate()
    {
        var g = new Img(40, 40);
        Box(g, 0, 0, 39, 39, Wood);
        for (int y = 9; y < 39; y += 10)
            g.Rect(4, y, 35, y, 50, 32, 18);
        for (int i = 4; i < 36; i++)
        for (int k = 0; k < 4; k++)
        {
            double v =
                k == 0 ? 1.2
                : k == 3 ? 0.55
                : 0.95;
            g.Set(i, Math.Min(35, i + k), 116 * v, 76 * v, 42 * v);
        }
        foreach (int x in new[] { 0, 36 })
            Box(g, x, 0, x + 3, 39, Dark);
        foreach (int y in new[] { 0, 36 })
            Box(g, 0, y, 39, y + 3, Dark);
        foreach (var (x, y) in new[] { (1, 1), (37, 1), (1, 37), (37, 37) })
            g.Rect(x, y, x + 1, y + 1, 150, 152, 160);
        return g;
    }

    static Img Hams()
    {
        var g = new Img(56, 40, false);
        Box(g, 0, 0, 55, 3, Dark);
        foreach (var (x, h) in new[] { (9, 9), (28, 6), (47, 10) })
        {
            Line(g, x, 3, x, h, (170, 150, 110));
            Line(g, x, h, x, h + 5, Bone, 2);
            g.Ellipse(x, h + 15, 6.5, 10, (a, b) => K((122, 66, 44), 1.1 - 0.4 * a - 0.2 * b));
        }
        // ristras
        foreach (int x in new[] { 18, 38 })
            for (int k = 0; k < 4; k++)
                Ball(g, x, 7 + k * 7, 2.4, 3.6, (108, 52, 38));
        return Edge(g);
    }

    // ------------------------------------------------------------------ salas y dormitorios
    static Img Books()
    {
        var g = new Img(64, 76);
        Box(g, 0, 0, 63, 75, Dark);
        (double, double, double)[] c = { (118, 34, 30), (44, 66, 48), (50, 56, 92), (128, 96, 48), (78, 48, 66), (90, 84, 74) };
        for (int s = 0; s < 4; s++)
        {
            int y1 = 18 + s * 18;
            g.Rect(3, y1 - 15, 60, y1, 20, 14, 10);
            for (int x = 4; x < 59; )
            {
                int w = 2 + (int)(Noise.Rand(x, s, 71) * 3),
                    h = 11 + (int)(Noise.Rand(x, s, 72) * 5);
                double r = Noise.Rand(x, s, 73);
                if (r > 0.9)
                {
                    if (s == 1 && x < 48)
                    {
                        Skull(g, x + 5, y1 - 6);
                        x += 12;
                    }
                    else
                        x += 4;
                    continue;
                }
                Box(g, x, y1 - h, Math.Min(59, x + w), y1, c[(int)(r * 6.5) % 6], false);
                g.Rect(x + 1, y1 - h + 3, Math.Min(59, x + w) - 1, y1 - h + 3, 190, 150, 70);
                x += w + 1;
            }
            Box(g, 2, y1 + 1, 61, y1 + 2, Wood);
        }
        return g;
    }

    static Img Tapestry()
    {
        var g = new Img(52, 76, false);
        for (int y = 3; y < 76; y++)
        for (int x = 2; x < 50; x++)
        {
            if (y > 68 && (x * 7 % 5 + x / 3 % 3) < (y - 68))
                continue; // flecos
            double f = 0.82 + 0.22 * Math.Sin(x * 0.42 + y * 0.03);
            bool b = x < 6 || x > 45 || y < 8 || y > 62;
            var c = b ? ((x + y) % 6 < 3 ? K(Gold, 0.75) : (90, 20, 20)) : (42.0, 24.0, 44.0);
            g.Set(x, y, c.Item1 * f, c.Item2 * f, c.Item3 * f);
        }
        g.Ellipse(26, 22, 9, 9, (a, b) => K((190, 42, 30), 1 - 0.2 * b)); // la luna roja y el monje
        g.Poly(new (double, double)[] { (26, 20), (33, 32), (38, 60), (14, 60), (19, 32) }, (x, y) => (14, 10, 16));
        g.Ellipse(26, 29, 4, 5, (a, b) => (70, 60, 74));
        g.Ellipse(26, 30, 3, 4, (a, b) => (6, 4, 8));
        g.Set(24, 29, 255, 90, 40);
        g.Set(27, 29, 255, 90, 40);
        Box(g, 0, 0, 51, 3, Wood);
        g.Rect(0, 0, 1, 4, 210, 168, 60);
        g.Rect(50, 0, 51, 4, 210, 168, 60);
        return g;
    }

    static Img Painting()
    {
        var g = new Img(34, 42);
        Box(g, 0, 0, 33, 41, Gold);
        g.Rect(3, 3, 30, 38, 26, 20, 18);
        g.Ellipse(17, 34, 12, 11, (a, b) => K((60, 26, 30), 1 - 0.3 * a));
        g.Rect(3, 39, 33, 41, 120, 84, 26);
        Ball(g, 17, 16, 5.5, 7, (188, 160, 132));
        g.Ellipse(17, 10, 6.5, 4, (a, b) => (40, 28, 22));
        // y una cuchillada
        g.Rect(14, 15, 15, 16, 20, 10, 10);
        g.Rect(19, 15, 20, 16, 20, 10, 10);
        g.Rect(15, 20, 19, 20, 90, 40, 36);
        g.Line(6, 5, 27, 31, 12, 8, 8, 1);
        return g;
    }

    static Img Bed()
    {
        var g = new Img(52, 46, false);
        Box(g, 2, 0, 49, 22, Dark);
        Box(g, 5, 3, 46, 19, Wood);
        foreach (int x in new[] { 0, 47 })
        {
            Box(g, x, 0, x + 4, 45, Dark);
            Ball(g, x + 2, 1, 2.5, 2, Wood);
        }
        Box(g, 9, 15, 42, 23, (206, 198, 180), false);
        g.Poly(new (double, double)[] { (6, 22), (46, 22), (50, 38), (1, 38) }, (x, y) =>
            K(Red, (0.9 + 0.2 * Math.Sin(x * 0.5 + y * 0.2)) * (1.15 - 0.01 * (y - 22)))
        );
        g.Rect(6, 22, 45, 24, 210, 202, 184);
        Box(g, 2, 37, 49, 42, Wood);
        return Edge(g);
    }

    static Img Stool()
    {
        var g = new Img(20, 22, false);
        foreach (var (a, b) in new[] { (5, 2), (14, 17), (10, 10) })
            Line(g, a, 5, b, 21, Dark, 2);
        g.Ellipse(10, 4, 9.5, 3.5, (a, b) => K(Wood, 1.1 - 0.2 * a));
        g.Rect(1, 5, 18, 6, 84, 54, 30);
        return Edge(g);
    }

    static Img Candles()
    {
        var g = new Img(30, 68, false);
        Line(g, 15, 18, 15, 62, Iron, 2);
        Line(g, 15, 60, 6, 67, Iron, 2);
        Line(g, 15, 60, 24, 67, Iron, 2);
        Ball(g, 15, 34, 3, 3, Iron);
        Line(g, 4, 20, 26, 20, Iron, 2);
        Line(g, 4, 20, 15, 28, Iron, 1);
        Line(g, 26, 20, 15, 28, Iron, 1);
        Edge(g);
        foreach (var (x, h) in new[] { (4, 9), (15, 11), (25, 7) })
            Candle(g, x, 18, h);
        return g;
    }

    static Img Lamp()
    {
        var g = new Img(60, 48, false);
        ChainV(g, 30, 0, 22);
        Line(g, 30, 20, 5, 35, Iron);
        Line(g, 30, 20, 55, 35, Iron);
        g.Ellipse(30, 38, 29, 6, (a, b) => K(Dark, b < 0 ? 0.6 : 1.3));
        g.Ellipse(30, 37, 24, 3, (a, b) => Black);
        Edge(g);
        foreach (int x in new[] { 4, 15, 30, 44, 55 })
            Candle(
                g,
                x,
                36
                    + (
                        x == 30 ? 5
                        : x is 4 or 55 ? 0
                        : 4
                    ),
                7
            );
        return g;
    }

    static Img Rug()
    {
        var g = new Img(64, 64);
        for (int y = 0; y < 64; y++)
        for (int x = 0; x < 64; x++)
        {
            int e = Math.Min(Math.Min(x, y), Math.Min(63 - x, 63 - y)),
                d = Math.Abs(x - 32) + Math.Abs(y - 32);
            double n = 0.82 + 0.3 * Noise.Rand(x, y, 9);
            var c =
                e < 2 ? (150, 120, 60)
                : e is > 4 and < 7 ? (168, 128, 48)
                : d is > 15 and < 19 || d < 5 ? (176, 132, 50)
                : e < 5 ? (70, 14, 16)
                : (118.0, 22.0, 22.0);
            g.Set(x, y, c.Item1 * n, c.Item2 * n, c.Item3 * n);
        }
        return g;
    }

    static Img Statue()
    {
        var g = new Img(38, 86, false);
        Box(g, 2, 72, 35, 85, Stone);
        Box(g, 5, 68, 32, 72, Stone);
        g.Poly(new (double, double)[] { (12, 22), (26, 22), (33, 31), (30, 48), (32, 68), (6, 68), (8, 48), (5, 31) }, (x, y) =>
            K(Stone, 1.1 - 0.02 * (x - 8) + 0.16 * Math.Sin(x * 1.1 + y * 0.02) - 0.1 * Noise.Rand(x, y, 6))
        );
        g.Poly(new (double, double)[] { (19, 0), (28, 12), (29, 26), (9, 26), (10, 12) }, (x, y) => K(Stone, 1.25 - 0.028 * (x - 8)));
        g.Ellipse(19, 16, 5.5, 8, (a, b) => (26, 24, 26));
        // las manos en la espada
        Line(g, 8, 32, 18, 41, K(Stone, 1.35), 3);
        Line(g, 30, 32, 20, 41, K(Stone, 0.7), 3);
        Line(g, 19, 36, 19, 66, K(Iron, 0.9), 2);
        Line(g, 13, 42, 25, 42, K(Iron, 0.9), 2);
        return Edge(g);
    }

    static Img Pew()
    {
        var g = new Img(60, 34, false);
        Box(g, 2, 0, 57, 14, Wood);
        for (int x = 9; x < 56; x += 8)
            g.Rect(x, 2, x, 13, 60, 38, 20);
        Box(g, 0, 17, 59, 21, Wood);
        foreach (int x in new[] { 0, 55 })
            Box(g, x, 0, x + 4, 33, Dark);
        g.Rect(5, 22, 54, 24, 40, 26, 16);
        return Edge(g);
    }

    static Img Altar()
    {
        var g = new Img(64, 50, false);
        Box(g, 5, 24, 58, 49, Stone);
        Box(g, 1, 20, 62, 25, Stone);
        for (int y = 20; y < 44; y++)
        for (int x = 20; x < 44; x++)
            if (y < 36 + (12 - Math.Abs(x - 32)) * 0.7)
            {
                double f = 0.9 + 0.2 * Math.Sin(x * 0.7);
                g.Set(x, y, 120 * f, 20 * f, 24 * f);
            }
        g.Rect(31, 25, 33, 38, 206, 164, 60);
        g.Rect(27, 29, 37, 30, 206, 164, 60);
        Skull(g, 32, 14, 1.1);
        Edge(g);
        foreach (int x in new[] { 7, 14, 49, 56 })
            Candle(g, x, 20, 6 + x % 5);
        return g;
    }

    // ------------------------------------------------------------------ guardia, tortura y fragua
    static Img Arms()
    {
        var g = new Img(60, 56, false);
        foreach (int s in new[] { -1, 1 })
        { // dos espadas cruzadas detrás del escudo
            double x0 = 30 - s * 24,
                x1 = 30 + s * 25;
            Line(g, x0, 50, x1, 3, K(Iron, 1.45), 3);
            Line(g, x0 + s, 50, x1, 4, K(Iron, 0.9));
            Line(g, x0 + s * 2 - 5, 40 + (s > 0 ? -2 : 7), x0 + s * 2 + 7, 47 + (s > 0 ? 2 : -7), Gold, 2);
            Line(g, x0 - s * 2, 53, x0 + s * 2, 47, Dark, 3);
        }
        g.Poly(new (double, double)[] { (15, 12), (45, 12), (44, 32), (30, 48), (16, 32) }, (x, y) => K(Iron, 1.25 - 0.015 * (x - 15)));
        g.Poly(new (double, double)[] { (18, 15), (42, 15), (41, 31), (30, 44), (19, 31) }, (x, y) =>
            x < 30 ^ y < 27 ? K(Red, 1.1) : (40, 36, 40)
        );
        Ball(g, 30, 27, 4, 4, Gold);
        return Edge(g);
    }

    static Img Chains()
    {
        var g = new Img(30, 54, false);
        foreach (int x in new[] { 6, 23 })
        {
            Ball(g, x, 3, 3, 3, Iron);
            ChainV(g, x, 6, 38 - (x == 23 ? 9 : 0));
            double y = 44 - (x == 23 ? 9 : 0);
            g.Ellipse(x, y, 5, 5, (a, b) => K(Iron, 1.1 - 0.4 * a));
            g.Ellipse(x, y, 2.6, 2.6, (a, b) => (20, 14, 14));
        }
        g.Rect(5, 50, 6, 53, 96, 12, 12);
        return g;
    }

    static Img Prisoner()
    {
        var g = new Img(44, 72, false);
        foreach (int s in new[] { -1, 1 })
        {
            ChainV(g, 22 + s * 18, 0, 12);
            Line(g, 22 + s * 18, 14, 22 + s * 13, 24, Bone, 2);
            Line(g, 22 + s * 13, 24, 22 + s * 7, 27, Bone, 2);
            g.Rect(22 + s * 18 - 2, 11, 22 + s * 18 + 2, 14, 100, 104, 112);
        }
        Line(g, 22, 22, 22, 48, K(Bone, 0.8), 2);
        for (int k = 0; k < 6; k++)
        {
            double w = 8 - Math.Abs(k - 2) * 0.8;
            Line(g, 22 - w, 28 + k * 3 - 1, 22, 27 + k * 3, Bone);
            Line(g, 22 + w, 28 + k * 3 - 1, 22, 27 + k * 3, K(Bone, 0.8));
        }
        g.Ellipse(22, 48, 7, 4, (a, b) => K(Bone, 0.9 - 0.2 * a));
        foreach (int s in new[] { -1, 1 })
        {
            Line(g, 22 + s * 4, 50, 22 + s * 6, 60, Bone, 2);
            Line(g, 22 + s * 6, 60, 22 + s * 5, 71, Bone, 2);
        }
        g.Poly(new (double, double)[] { (14, 45), (30, 45), (32, 57), (25, 53), (20, 59), (13, 54) }, (x, y) => (74, 60, 46));
        Skull(g, 20, 17, 1.25);
        return g;
    }

    static Img Rack()
    {
        var g = new Img(68, 38, false);
        foreach (int x in new[] { 6, 56 })
            Box(g, x, 16, x + 5, 37, Dark);
        Box(g, 2, 13, 65, 18, Wood);
        foreach (int x in new[] { 5, 62 })
        {
            Ball(g, x, 11, 5, 8, Dark);
            for (int k = 0; k < 4; k++)
            {
                double a = k * Math.PI / 4 + 0.3;
                Line(g, x - 9 * Math.Cos(a), 11 - 9 * Math.Sin(a), x + 9 * Math.Cos(a), 11 + 9 * Math.Sin(a), K(Wood, 0.9));
            }
        }
        Line(g, 10, 10, 58, 10, (170, 146, 100));
        Line(g, 20, 12, 48, 12, Bone, 2);
        Skull(g, 18, 9, 0.9);
        g.Rect(28, 14, 40, 16, 104, 14, 14);
        g.Rect(31, 17, 32, 26, 104, 14, 14);
        g.Rect(37, 17, 37, 22, 104, 14, 14);
        return Edge(g);
    }

    static Img Maiden()
    {
        var g = new Img(38, 78, false);
        for (int y = 14; y < 78; y++)
        for (int x = 0; x < 38; x++)
        {
            double h = 14 + 4 * Math.Sin((y - 14) / 64.0 * Math.PI * 0.9);
            if (Math.Abs(x + 0.5 - 19) > h)
                continue;
            double k = 1.05 - 0.55 * (x - 19 + h) / (2 * h) + 0.1 * Noise.Rand(x, y, 12);
            if (y % 20 < 3)
                k *= 1.4;
            g.Set(x, y, 84 * k, 82 * k, 90 * k);
        }
        Ball(g, 19, 11, 10, 11, (104, 102, 110));
        g.Rect(18, 22, 19, 77, 16, 12, 14);
        g.Rect(13, 9, 16, 10, 10, 8, 8);
        g.Rect(21, 9, 24, 10, 10, 8, 8);
        g.Rect(15, 15, 22, 16, 10, 8, 8);
        for (int y = 27; y < 76; y += 10)
            foreach (int x in new[] { 9, 28 })
            {
                g.Rect(x, y, x + 1, y + 1, 170, 170, 178);
            }
        g.Rect(17, 60, 20, 77, 96, 12, 12);
        return Edge(g);
    }

    static Img Cage()
    {
        var g = new Img(36, 84, false);
        ChainV(g, 18, 0, 30);
        g.Ellipse(18, 40, 14, 10, (a, b) => K(Iron, 0.5));
        g.Rect(4, 41, 31, 74, 0, 0, 0, 0);
        Skull(g, 16, 52, 1.1);
        Line(g, 17, 57, 19, 70, Bone, 2);
        for (int k = 0; k < 4; k++)
            Line(g, 12, 60 + k * 2, 24, 60 + k * 2, Bone);
        Line(g, 13, 72, 26, 70, Bone, 2);
        for (int y = 32; y < 41; y++)
        for (int x = 0; x < 36; x++)
            if (g.A[y * 36 + x] > 0 && x % 6 is not (0 or 1) && y > 33)
                g.Erase(x, y);
        for (int x = 4; x <= 32; x += 5)
        {
            Line(g, x, 40, x, 76, x < 18 ? K(Iron, 1.2) : K(Iron, 0.75), 1.5);
        }
        foreach (int y in new[] { 40, 58, 75 })
            Box(g, 3, y, 33, y + 2, Iron, false);
        return g;
    }

    static Img Anvil()
    {
        var g = new Img(44, 42, false);
        Box(g, 11, 22, 33, 41, Dark);
        for (int k = 0; k < 3; k++)
            g.Rect(11, 26 + k * 6, 33, 26 + k * 6, 44, 28, 18);
        g.Poly(new (double, double)[] { (0, 7), (40, 5), (40, 12), (29, 15), (27, 18), (33, 23), (11, 23), (17, 18), (15, 14) }, (x, y) =>
            K((92, 94, 104), y < 8 ? 1.6 : 1.1 - 0.012 * x)
        );
        Line(g, 22, 4, 38, 1, Wood, 2);
        Box(g, 18, 0, 24, 6, Iron, false);
        g.Rect(28, 5, 36, 6, 250, 130, 40);
        return Edge(g);
    }

    static Img Dummy()
    {
        var g = new Img(44, 72, false);
        Box(g, 20, 22, 23, 71, Dark);
        Line(g, 3, 28, 40, 28, Wood, 3);
        Line(g, 12, 71, 32, 71, Dark, 2);
        g.Ellipse(22, 38, 9.5, 14, (a, b) => K(Straw, 1.05 - 0.35 * a + 0.2 * Math.Sin(a * 14 + b * 5)));
        Ball(g, 22, 14, 7, 8, Cloth);
        g.Rect(15, 20, 28, 21, 110, 80, 44);
        g.Rect(13, 42, 31, 43, 110, 80, 44);
        Line(g, 18, 11, 20, 13, Black);
        Line(g, 20, 11, 18, 13, Black);
        Line(g, 24, 11, 26, 13, Black);
        Line(g, 26, 11, 24, 13, Black);
        Line(g, 30, 30, 14, 48, (110, 78, 34));
        Line(g, 27, 36, 42, 30, (150, 110, 60));
        g.Rect(40, 28, 43, 31, 190, 40, 32);
        return Edge(g);
    }

    static Img Hay()
    {
        var g = new Img(52, 36, false);
        for (int y = 0; y < 36; y++)
        for (int x = 0; x < 52; x++)
        {
            double top = 3 + Math.Pow(Math.Abs(x - 25) / 26.0, 2.2) * 30 + 3 * Noise.Rand(x, 0, 77);
            if (y < top)
                continue;
            double k = 0.6 + 0.65 * Noise.Rand(x / 2 + y / 2, y - x / 2, 78) - 0.004 * x;
            g.Set(x, y, 196 * k, 158 * k, 74 * k);
        }
        Line(g, 38, 2, 24, 30, Wood, 2);
        return g;
    }

    static Img Tools()
    {
        var g = new Img(52, 48, false);
        Box(g, 0, 6, 51, 9, Wood);
        Line(g, 10, 4, 14, 46, Wood, 2);
        g.Poly(new (double, double)[] { (0, 12), (8, 5), (18, 5), (26, 11), (17, 9), (9, 9) }, (x, y) => K(Iron, 1.2));
        Line(g, 31, 3, 31, 32, Wood, 2);
        g.Poly(new (double, double)[] { (26, 30), (36, 30), (36, 41), (31, 47), (26, 41) }, (x, y) => K(Iron, 1.25 - 0.04 * (x - 26)));
        Line(g, 44, 6, 44, 34, Wood, 2);
        Box(g, 39, 32, 49, 39, Iron);
        return Edge(g);
    }

    // ------------------------------------------------------------------ criptas, cementerio y minas
    static Img Niche()
    {
        var g = new Img(48, 44, false);
        for (int y = 0; y < 44; y++)
        for (int x = 0; x < 48; x++)
        {
            double dx = (x + 0.5 - 24) / 23,
                dy = (y - 22) / 21.0,
                d = dy < 0 ? Math.Sqrt(dx * dx + dy * dy) : Math.Abs(dx);
            if (d > 1)
                continue;
            double n = 0.85 + 0.25 * Noise.Rand(x / 3, y / 3, 15);
            if (d > 0.8 || y > 39)
                g.Set(x, y, 128 * n, 124 * n, 116 * n);
            else
                g.Set(x, y, 20, 15, 15);
        }
        Skull(g, 14, 33, 1.1);
        Skull(g, 33, 33, 1.1);
        Skull(g, 23, 25, 1.1);
        Candle(g, 23, 39, 5);
        Candle(g, 41, 39, 3);
        return g;
    }

    static Img Coffin()
    {
        var g = new Img(36, 76, false);
        (double, double)[] p = { (10, 0), (26, 0), (35, 18), (28, 75), (8, 75), (1, 18) };
        g.Poly(p, (x, y) => K(Dark, 1.1));
        g.Poly(new (double, double)[] { (11, 3), (25, 3), (32, 18), (26, 72), (10, 72), (4, 18) }, (x, y) =>
            K(Wood, (x - 18) % 6 == 0 ? 0.55 : 1.0 - 0.012 * (x - 4) + 0.2 * (Noise.Rand(x, y / 5, 17) - 0.5))
        );
        g.Rect(17, 12, 19, 40, 176, 146, 66);
        g.Rect(11, 19, 25, 21, 176, 146, 66);
        foreach (var (x, y) in new[] { (11, 6), (24, 6), (6, 18), (29, 18), (11, 68), (24, 68) })
            g.Rect(x, y, x + 1, y + 1, 160, 160, 166);
        return Edge(g);
    }

    static Img Urn()
    {
        var g = new Img(24, 34, false);
        Ball(g, 12, 17, 10.5, 12, (134, 92, 66));
        Box(g, 7, 2, 16, 6, (150, 104, 74));
        Box(g, 8, 28, 16, 33, (120, 82, 58));
        for (int x = 3; x < 21; x++)
            if (x % 4 < 2)
                g.Set(x, 14, 40, 26, 22);
            else
                g.Set(x, 15, 40, 26, 22);
        g.Rect(3, 18, 20, 18, 60, 38, 30);
        return Edge(g);
    }

    static Img BonePile()
    {
        var g = new Img(48, 24, false);
        for (int k = 0; k < 13; k++)
        {
            double x = 5 + Noise.Rand(k, 1, 51) * 34,
                y = 13 + Noise.Rand(k, 2, 51) * 9,
                a = Noise.Rand(k, 3, 51) * 3.1;
            Line(g, x, y, x + 9 * Math.Cos(a), Math.Clamp(y - 4 * Math.Sin(a), 6, 22), K(Bone, 0.7 + 0.35 * Noise.Rand(k, 4, 51)), 2);
        }
        Skull(g, 14, 16);
        Skull(g, 32, 17);
        Skull(g, 23, 9, 1.05);
        return Edge(g);
    }

    static Img Cross()
    {
        var g = new Img(34, 54, false);
        double L(int y) => (y - 53) * -0.1;
        for (int y = 0; y < 50; y++)
        for (int x = 0; x < 34; x++)
        {
            double cx = 15 + L(y);
            bool v = Math.Abs(x - cx) < 3.2,
                h = y is > 11 and < 19 && Math.Abs(x - cx) < 12;
            if (!v && !h)
                continue;
            double k = 1.1 - 0.05 * (x - cx) + 0.3 * (Noise.Rand(x, y, 21) - 0.5);
            g.Set(x, y, 122 * k, 122 * k, 114 * k);
            if (Noise.Rand(x / 3, y / 3, 22) > 0.72)
                g.Set(x, y, 74 * k, 90 * k, 52 * k);
        }
        g.Ellipse(15, 51, 14, 4, (a, b) => K((70, 54, 36), 1 - 0.3 * a));
        return Edge(g);
    }

    static Img Tree()
    {
        var g = new Img(120, 128, false);
        var r = new Random(8);
        void Branch(double x, double y, double a, double len, double w)
        {
            double x1 = x + len * Math.Cos(a),
                y1 = y - len * Math.Sin(a);
            for (int k = 0; k < 2; k++)
                Line(g, x - k * w * 0.25, y, x1 - k * w * 0.2, y1, k == 0 ? (50, 40, 34) : (86, 72, 60), Math.Max(1, k == 0 ? w : w * 0.5));
            if (len < 7)
                return;
            int n = w > 5 ? 3 : 2;
            for (int i = 0; i < n; i++)
                Branch(
                    x1,
                    y1,
                    a + (i - (n - 1) / 2.0) * 0.75 + (r.NextDouble() - 0.5) * 0.5,
                    len * (0.62 + r.NextDouble() * 0.16),
                    w * 0.62
                );
        }
        Branch(62, 126, 1.62, 40, 11);
        foreach (int s in new[] { -1, 1 })
            Line(g, 62 + s * 3, 118, 62 + s * 13, 127, (50, 40, 34), 4);
        g.Ellipse(60, 104, 2.5, 4.5, (a, b) => Black);
        return g;
    }

    static Img Weeds()
    {
        var g = new Img(40, 26, false);
        for (int k = 0; k < 26; k++)
        {
            double x = 6 + Noise.Rand(k, 1, 33) * 28,
                h = 9 + Noise.Rand(k, 2, 33) * 15,
                t = (Noise.Rand(k, 3, 33) - 0.5) * 14,
                v = 0.6 + 0.6 * Noise.Rand(k, 4, 33);
            Line(g, x, 25, x + t * 0.4, 25 - h * 0.6, (86 * v, 104 * v, 48 * v));
            Line(g, x + t * 0.4, 25 - h * 0.6, x + t, 25 - h, (110 * v, 122 * v, 60 * v));
        }
        return g;
    }

    static Img Cart()
    {
        var g = new Img(56, 42, false);
        for (int k = 0; k < 9; k++)
            Ball(g, 9 + k * 4.8, 8 - 3 * Math.Sin(k * 0.4) + k % 2 * 2, 5, 4.5, k % 3 == 0 ? (150, 84, 54) : (112, 98, 92));
        g.Poly(new (double, double)[] { (1, 10), (55, 10), (48, 33), (8, 33) }, (x, y) =>
            K(Wood, (y - 10) % 8 == 0 ? 0.5 : 1.1 - 0.008 * x)
        );
        Box(g, 0, 9, 55, 12, Iron);
        foreach (int x in new[] { 12, 41 })
            Box(g, x, 12, x + 2, 32, Iron, false);
        foreach (int x in new[] { 15, 41 })
        {
            Ball(g, x, 35, 6.5, 6.5, (92, 94, 102));
            g.Ellipse(x, 35, 2, 2, (a, b) => Black);
        }
        return Edge(g);
    }

    static Img Ore()
    {
        var g = new Img(44, 26, false);
        foreach (var (x, y, s) in new[] { (22, 12, 9), (10, 18, 8), (33, 18, 8), (21, 20, 6) })
        {
            Ball(g, x, y, s * 1.15, s * 0.95, (108, 100, 96));
            g.Rect(x - 3, y - 2, x - 1, y, 176, 96, 54);
            g.Rect(x + 2, y + 1, x + 4, y + 2, 206, 132, 70);
        }
        return Edge(g);
    }

    static Img Stalagmite()
    {
        var g = new Img(36, 72, false);
        foreach (var (cx, h, w) in new[] { (17, 70, 9.0), (28, 38, 7.0), (7, 28, 6.0) })
            for (int y = 72 - h; y < 72; y++)
            {
                double t = (y - 72 + h) / (double)h,
                    hw = w * Math.Pow(t, 0.75) + Math.Sin(y * 0.6) * 0.8 * t;
                for (int x = 0; x < 36; x++)
                    if (Math.Abs(x + 0.5 - cx) <= hw)
                    {
                        double k = 1.15 - 0.6 * (x - cx + hw) / (2 * hw + 0.1) + 0.12 * Math.Sin(y * 0.6);
                        g.Set(x, y, 116 * k, 106 * k, 98 * k);
                    }
            }
        return Edge(g);
    }

    static Img Mushrooms()
    {
        var g = new Img(30, 24, false);
        foreach (var (x, y, s) in new[] { (9, 9, 7.0), (21, 13, 6.0), (15, 17, 4.0) })
        {
            Line(g, x, y, x, 23, (176, 186, 160), 2);
            g.Ellipse(x, y, s, s * 0.62, (a, b) => b > 0.35 ? (60, 90, 80) : K((130, 206, 176), 1.05 - 0.3 * a - 0.2 * b));
            g.Set(x - 2, y - 2, 220, 255, 230);
            g.Set(x + 2, y - 1, 220, 255, 230);
        }
        return g;
    }

    static Img Stain()
    {
        var g = new Img(48, 48, false);
        for (int y = 0; y < 48; y++)
        for (int x = 0; x < 48; x++)
        {
            double dx = x - 23.5,
                dy = y - 23.5,
                a = Math.Atan2(dy, dx),
                r = 13 + 5 * Math.Sin(a * 3 + 1) + 3 * Math.Sin(a * 7),
                d = Math.Sqrt(dx * dx + dy * dy);
            if (d < r || (d < 23 && Noise.Rand(x / 2, y / 2, 44) > 0.95))
            {
                double k = d > r - 2 ? 0.6 : 0.9;
                g.Set(x, y, 92 * k, 12 * k, 10 * k);
            }
        }
        return g;
    }
}

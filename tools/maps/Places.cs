namespace Forge;

/// <summary>Más zonas. Cada una sale en un solo nivel y tiene una planta que no se parece a la de ninguna otra.</summary>
public static partial class Zones
{
    public const int Rotunda = 22,
        Spiral = 23,
        Forest = 24,
        Arena = 25,
        Library = 26,
        Harbor = 27,
        Bridge = 28,
        Cistern = 29,
        Ziggurat = 30,
        Swamp = 31,
        Cathedral = 32,
        Foundry = 33,
        Chess = 34,
        Strongroom = 35;

    /// <summary>Pinta con c las celdas que cumplen la condición, de las que ahora tengan una letra de over (o todas).</summary>
    static void Paint(GridMap m, char c, Func<int, int, bool> where, string? over = null)
    {
        for (int y = 0; y < m.H; y++)
        for (int x = 0; x < m.W; x++)
            if ((over == null || over.Contains(m.Cells[x, y])) && where(x, y))
                m.Cells[x, y] = c;
    }

    /// <summary>Quita los trozos sueltos de un suelo (las letras que cumplen floor) y deja solo el mayor.</summary>
    static void Prune(GridMap m, char c, Func<char, bool> floor)
    {
        var seen = new bool[m.W, m.H];
        var parts = new List<List<(int x, int y)>>();
        for (int y = 0; y < m.H; y++)
        for (int x = 0; x < m.W; x++)
        {
            if (seen[x, y] || !floor(m.Cells[x, y]))
                continue;
            var p = new List<(int x, int y)> { (x, y) };
            seen[x, y] = true;
            for (int i = 0; i < p.Count; i++)
                foreach (var (dx, dy) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) })
                {
                    int a = p[i].x + dx,
                        b = p[i].y + dy;
                    if (a < 0 || b < 0 || a >= m.W || b >= m.H || seen[a, b] || !floor(m.Cells[a, b]))
                        continue;
                    if (Math.Abs(m.Rooms[m.Cells[a, b]].Floor - m.Rooms[m.Cells[p[i].x, p[i].y]].Floor) > 80)
                        continue; // un escalón así no se sube
                    seen[a, b] = true;
                    p.Add((a, b));
                }
            parts.Add(p);
        }
        foreach (var p in parts.OrderByDescending(p => p.Count).Skip(1))
        foreach (var (x, y) in p)
            m.Cells[x, y] = c;
    }

    /// <summary>Cierra con c los recovecos del suelo k (o de todos) en los que no cabe un cuadro de tres celdas.</summary>
    static void Smooth(GridMap m, string? k, char c)
    {
        var wide = new bool[m.W, m.H];
        for (int y = 1; y < m.H - 1; y++)
        for (int x = 1; x < m.W - 1; x++)
            if (Enumerable.Range(0, 9).All(i => m.Cells[x + i % 3 - 1, y + i / 3 - 1] is var q && q != '#' && q != '1' && q != c))
                for (int i = 0; i < 9; i++)
                    wide[x + i % 3 - 1, y + i / 3 - 1] = true;
        Paint(m, c, (x, y) => !wide[x, y], k);
    }

    static double Len(double x, double y) => Math.Sqrt(x * x + y * y);

    // ------------------------------------------------------------------ nivel 1
    /// <summary>Una cárcel redonda: las celdas, sin rejas ya, se abren como pétalos a un patio con su torre de vigilancia.</summary>
    public static Zone Petals(int seed)
    {
        const double C = 35.5;
        var z = new Zone(Rotunda, 72, 72, seed);
        var m = z.M;
        z.Room('y', 0, 1600, Ash, Flag, Vault, 9, "STATUE*2 CRATE*5 BONEPILE*6 STAIN*8 CART URN*4");
        z.Room('r', 0, 704, Rub, Flag, Vault, 11, "URN*5 CHAINS*9 STAIN*8 MUSH*8 BONEPILE*6");
        z.Room('w', 448, 1600, Ash, Planks, Vault, 6, "LAMP*2");
        string[] what =
        {
            "BED*2 CHAINS*3 STAIN*2 STOOL",
            "PRISONER*2 CHAINS*2 BONEPILE*2 CAGE",
            "RACK MAIDEN STAIN*3 TOOLS CANDLES",
            "CRATE*3 SACKS*2 URN*2",
            "BED*2 BONEPILE*2 CANDLES STOOL",
            "COFFIN*2 NICHE*2 BONEPILE*3",
        };
        for (int k = 0; k < 12; k++)
            z.Room((char)('A' + k), 0, 768, k % 2 == 0 ? Brick : RubM, k % 3 == 0 ? Flag : Dirt, Vault, 12, what[k % 6]);
        for (int y = 0; y < 72; y++)
        for (int x = 0; x < 72; x++)
        {
            double dx = x - C,
                dy = y - C,
                r = Len(dx, dy),
                a = (Math.Atan2(dy, dx) / (Math.PI / 6) + 12) % 12;
            int k = (int)Math.Round(a) % 12;
            double off = r * Math.Sin((0.5 - Math.Abs(a - Math.Round(a))) * Math.PI / 6);
            if (r <= 15)
                m.Cells[x, y] = 'y';
            else if (r <= 27 && off > 1.1)
                m.Cells[x, y] = (char)('A' + k);
            else if (r > 29.5 && r <= 33.5)
                m.Cells[x, y] = 'r';
        }
        foreach (int i in new[] { 7, 62 }) // el corredor de alrededor, al norte y al sur
            m.Fill(35, i, 36, i + 2, 'r');
        m.Fill(0, 35, 8, 36, 'r');
        m.Fill(63, 35, 71, 36, 'r');
        for (int k = 0; k < 12; k++) // un pilar entre celda y celda
        {
            double a = (k + 0.5) * Math.PI / 6;
            m.Cells[(int)Math.Round(C + 12 * Math.Cos(a)), (int)Math.Round(C + 12 * Math.Sin(a))] = '#';
        }
        Disc(m, C, C, 4.7, 4.7, 'w', "y");
        m.Stairs(35, 40, 36, 46, 0, -1, 0, 64, f => 1600, Ash, Flag, Vault, 8);
        z.In = new(0, 35, -1, 0);
        z.Out = new(71, 35, 1, 0);
        z.ChestRooms = "JDwBH";
        return z;
    }

    /// <summary>Un pozo con dos rampas en espiral: se baja por una hasta el fondo y se sube por la otra.</summary>
    public static Zone Coil(int seed)
    {
        const double C = 35.5,
            Turn = 14;
        const int Steps = 16,
            High = 832;
        var z = new Zone(Spiral, 72, 72, seed);
        var m = z.M;
        int top = (int)Math.Floor(2.0 * Steps + 0.5); // a la altura de las dos entradas
        char Key(int n) => (char)(160 + n);
        var used = new SortedSet<int>();
        for (int y = 0; y < 72; y++)
        for (int x = 0; x < 72; x++)
        {
            double dx = x - C,
                dy = y - C,
                r = Len(dx, dy);
            if (r < 9 || r > 33)
                continue;
            double th = (Math.Atan2(dy, dx) / (2 * Math.PI) + 1) % 1,
                u = r / Turn - th,
                f = u - Math.Floor(u);
            bool b = f >= 0.5;
            if (b)
                f -= 0.5;
            if (f > 0.36)
                continue;
            int n = (int)Math.Floor((th + Math.Floor(u) + (b ? 0.5 : 0)) * Steps + 0.5);
            used.Add(n);
            m.Cells[x, y] = Key(n);
        }
        int low = used.Min;
        foreach (int n in used)
        {
            int f = (n - top) * 64;
            var (wall, floor) = (n - low) switch
            {
                < 12 => (Cave, Dirt),
                < 24 => (RubM, Dirt),
                _ => (Rub, Flag),
            };
            z.Room(Key(n), f, f + High, wall, floor, Vault, 9 + (top - n) / 7, n % 2 == 0 ? "URN BONEPILE STAIN" : "MUSH CHAINS");
        }
        int pit = (low - top) * 64;
        z.Room('c', pit, pit + 1700, Cave, Dirt, Vault, 12, "STALAG*4 BONEPILE*7 MUSH*8 STAIN*3");
        z.Room('l', pit - 72, pit + 1700, Cave, Mud, Vault, 12);
        Disc(m, C, C, 9, 9, 'c', "#");
        Disc(m, C, C, 3.6, 3.6, 'l', "c");
        Smooth(m, null, '#'); // las puntas y las virutas del borde
        Prune(m, '#', c => c != '#');
        m.Flood(28, 28, 43, 43, pit - 12);
        foreach (bool east in new[] { false, true })
        {
            int x = 0;
            while (m.Cells[east ? 71 - x : x, 35] == '#')
                x++;
            int f = m.Rooms[m.Cells[east ? 71 - x : x, 35]].Floor;
            m.Fill(east ? 72 - x : 0, 35, east ? 71 : x - 1, 36, m.Def(f, f + 640, Rub, Flag, Vault, 9));
        }
        z.In = new(0, 35, -1, 0);
        z.Out = new(71, 35, 1, 0);
        z.ChestRooms = "c";
        return z;
    }

    // ------------------------------------------------------------------ nivel 2
    /// <summary>Un bosque cerrado: lomas que tapan la vista, sendas que se bifurcan, un arroyo, una cabaña y un corro de piedras.</summary>
    public static Zone Woods(int seed)
    {
        var z = Open(Forest, 96, 66, seed, Grass, 32, 32, "TREE*75 WEEDS*90 MUSH*12 ORE*8 BONEPILE*3");
        var m = z.M;
        var r = z.Rng;
        double Path(double x) => 32.5 + 15 * Math.Sin((x - 6) / 84 * Math.PI * 3);
        bool Near(double x, double y, double q)
        {
            for (double t = 4; t < 92; t += 0.5)
                if (Len(t - x, Path(t) - y) < q)
                    return true;
            return false;
        }
        for (int i = 0; i < 95; i++)
            Disc(m, 7 + r.Next(82), 7 + r.Next(52), 2.2 + r.NextDouble() * 3.4, 2.2 + r.NextDouble() * 2.6, '2', "F");
        for (int y = 5; y < 61; y++)
        for (int x = 5; x < 91; x++)
            if (Near(x, y, 2.4))
                m.Cells[x, y] = 'F';
        void Trail(double x0, double y0, double x1, double y1)
        {
            for (double t = 0; t <= 1; t += 0.01)
                Disc(m, x0 + (x1 - x0) * t + 2 * Math.Sin(t * 9), y0 + (y1 - y0) * t, 1.9, 1.9, 'F', "2");
        }
        Disc(m, 48, 50, 9, 8, 'F', "2"); // el claro de las piedras
        Disc(m, 46, 15, 11, 9, 'F', "2"); // y el de la cabaña
        Disc(m, 80, 14, 7, 7, 'F', "2");
        Disc(m, 15, 53, 7, 6, 'F', "2");
        Trail(48, 50, 30, Path(30));
        Trail(48, 50, 72, Path(72));
        Trail(46, 15, 24, Path(24));
        Trail(46, 15, 62, Path(62));
        Trail(80, 14, 74, Path(74));
        Trail(15, 53, 12, Path(12));
        Hut(z, 39, 8, 16, 13, 2, 'h', Brick, Planks, "@cottage");
        Smooth(m, "F", '2');
        // los rincones a los que no llega ninguna senda, monte
        var seen = new bool[96, 66];
        var q = new Queue<(int x, int y)>();
        q.Enqueue((6, 32));
        while (q.Count > 0)
        {
            var (x, y) = q.Dequeue();
            if (x < 5 || y < 5 || x > 90 || y > 60 || seen[x, y] || "#12".Contains(m.Cells[x, y]))
                continue;
            seen[x, y] = true;
            foreach (var (dx, dy) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) })
                q.Enqueue((x + dx, y + dy));
        }
        Paint(m, '2', (x, y) => !seen[x, y], "F");
        z.Room('s', -72, 1500, Hill, Mud, Sky, 12);
        Paint(m, 's', (x, y) => Math.Abs(x - 66 - 5 * Math.Sin(y / 8.0)) < 1.7, "F");
        m.Flood(55, 5, 78, 60, -12);
        char stone = m.Def(700, 1500, Ash, Flag, Sky, 9, sky: true);
        for (int k = 0; k < 9; k++)
            m.Cells[(int)Math.Round(48 + 5 * Math.Cos(k * Math.PI * 2 / 9)), (int)Math.Round(50 + 5 * Math.Sin(k * Math.PI * 2 / 9))] =
                stone;
        z.Room('o', 64, 1500, Ash, Flag, Sky, 9);
        m.Fill(47, 49, 49, 51, 'o');
        z.ChestRooms = "hF";
        return z;
    }

    /// <summary>La arena: un óvalo de tierra entre gradas, y en las esquinas lo que hace falta para la función.</summary>
    public static Zone Ring(int seed)
    {
        const double Cx = 49.5,
            Cy = 32.5;
        const int Top = 2300;
        var z = new Zone(Arena, 100, 66, seed);
        var m = z.M;
        z.Room('a', 0, Top, Sand, Dirt, Sky, 9, "STAIN*12 BONEPILE*6 CART WEEDS*5 DUMMY*3 SPEARS");
        for (int i = 0; i < 6; i++)
            z.Room((char)('1' + i), 384 + 64 * i, Top, Sand, i == 5 ? Flag : Planks, Sky, 8, i == 5 ? "STATUE*6 URN*5" : "");
        for (int y = 0; y < 66; y++)
        for (int x = 0; x < 100; x++)
        {
            double e = Len((x - Cx) / 41, (y - Cy) / 30);
            if (e <= 1)
                m.Cells[x, y] = e < 0.55 ? 'a' : (char)('1' + Math.Min(5, (int)((e - 0.55) / 0.075)));
        }
        foreach (int s in new[] { -1, 1 }) // las escaleras de las gradas, al norte y al sur
        {
            int near = s < 0 ? 16 : 49;
            m.Stairs(
                48,
                Math.Min(near, near + s * 10),
                51,
                Math.Max(near, near + s * 10),
                0,
                s,
                0,
                64,
                f => Top,
                Sand,
                Flag,
                Sky,
                8,
                sky: true
            );
        }
        foreach (var (x, y) in new[] { (39, 27), (59, 27), (39, 37), (59, 37) })
            m.Fill(x, y, x + 1, y + 1, '#');
        z.Room('v', 0, 640, Ash, Flag, Vault, 9, "ARMS*4 CHAINS*4 STAIN*4");
        m.Fill(0, 31, 28, 34, '#');
        m.Fill(0, 32, 28, 33, 'v');
        m.Fill(71, 31, 99, 34, '#');
        m.Fill(71, 32, 99, 33, 'v');
        int k = 0;
        foreach (int x in new[] { 2, 84 })
        foreach (int y in new[] { 2, 53 })
        {
            char c = (char)('A' + k);
            Suite(z, c, new[] { "armory", "stable", "infirmary", "trophies" }[k++], 0, 704, 9);
            m.Fill(x, y, x + 13, y + 10, c);
            int cx = x == 2 ? 4 : 94;
            m.Fill(cx, y == 2 ? 14 : 34, cx + 1, y == 2 ? 31 : 51, 'v');
            int door = y == 2 ? 13 : 52;
            z.Door(cx, door, cx + 1, door);
        }
        z.In = new(0, 32, -1, 0);
        z.Out = new(99, 32, 1, 0);
        z.ChestRooms = "BC6a";
        return z;
    }

    // ------------------------------------------------------------------ nivel 3
    /// <summary>Una biblioteca inmensa: una nave en medio, estantes como paredes a los lados y una galería en lo alto.</summary>
    public static Zone Stacks(int seed)
    {
        const int Top = 1500;
        var z = new Zone(Library, 84, 62, seed);
        var m = z.M;
        z.Room('n', 0, Top, Ash, Planks, Beams, 6, "@stacks TAPESTRY*4");
        z.Room('u', 0, Top, Brick, Planks, Beams, 7, "@stacks");
        z.Room('d', 0, Top, Sand, Planks, Beams, 7, "@stacks");
        z.Room('g', 512, Top, Ash, Planks, Beams, 5, "PAINTING*6 BOOKPILE*6 CANDLES*4 TAPESTRY*3");
        m.Fill(3, 25, 80, 36, 'n');
        m.Fill(3, 5, 80, 24, 'u');
        m.Fill(3, 37, 80, 58, 'd');
        for (int i = 0; i < 10; i++)
        {
            int x = 10 + 7 * i;
            m.Fill(x, 9, x, 22, '#');
            m.Fill(x, 39, x, 54, '#');
            int gap = z.Rng.Next(3);
            if (gap > 0) // en algunos, un paso a media calle
                m.Fill(x, 13 + gap * 2, x, 14 + gap * 2, 'u');
            gap = z.Rng.Next(3);
            if (gap > 0)
                m.Fill(x, 43 + gap * 2, x, 44 + gap * 2, 'd');
        }
        m.Fill(3, 2, 5, 4, 'u');
        m.Fill(78, 2, 80, 4, 'u');
        m.Stairs(6, 2, 13, 4, 1, 0, 0, 64, f => Top, Ash, Planks, Beams, 6);
        m.Fill(14, 2, 69, 4, 'g');
        m.Stairs(70, 2, 77, 4, -1, 0, 0, 64, f => Top, Ash, Planks, Beams, 6);
        for (int i = 0; i < 3; i++) // el estrado del bibliotecario
            m.Fill(36 + i, 27 + i, 47 - i, 34 - i, m.Def(64 + 64 * i, Top, Ash, Planks, Beams, 5));
        m.Fill(0, 30, 2, 31, 'n');
        m.Fill(81, 30, 83, 31, 'n');
        z.In = new(0, 30, -1, 0);
        z.Out = new(83, 30, 1, 0);
        z.ChestRooms = "gdu";
        return z;
    }

    // ------------------------------------------------------------------ nivel 4
    /// <summary>Un puerto: almacenes en el muelle, embarcaderos sobre el mar, dos barcos amarrados y un faro.</summary>
    public static Zone Docks(int seed)
    {
        var z = Open(Harbor, 98, 68, seed, Flag, 20, 20, "CRATE*16 CART*4 SACKS*8 BASKET*8 WEEDS*8 URN*6 CASKS*3");
        var m = z.M;
        z.Room('o', -1000, 1500, Moss, Mud, Sky, 13);
        m.Fill(5, 30, 92, 62, 'o');
        m.Flood(5, 30, 92, 62, -60);
        z.Room('k', 0, 1500, Ash, Planks, Sky, 9, "CRATE*3 SACKS BASKET*3");
        foreach (var (x0, x1, y1) in new[] { (12, 15, 52), (36, 39, 58), (60, 63, 52), (84, 87, 46) })
            m.Fill(x0, 30, x1, y1, 'k');
        m.Fill(8, 50, 19, 53, 'k');
        foreach (var (cx, cy) in new[] { (26, 44), (73, 46) }) // los barcos: la proa al sur, alta, y el palo en medio
        {
            char Deck(int f) => m.Def(f, 1500, Brick, Planks, Sky, 9, sky: true);
            for (int y = cy - 11; y <= cy + 13; y++)
            {
                double half = y > cy ? 4.6 * Math.Sqrt(Math.Max(0, 1 - Math.Pow((y - cy) / 14.0, 2))) : 4.6;
                int f =
                    y > cy + 6 ? 128 + 64 * Math.Min(3, y - cy - 6)
                    : y < cy - 6 ? 128 + 64 * Math.Min(4, cy - 6 - y)
                    : 128;
                for (int x = cx - 4; x <= cx + 5; x++)
                    if (Math.Abs(x - cx - 0.5) < half)
                        m.Cells[x, y] = Deck(f);
            }
            m.Cells[cx, cy] = '#';
            m.Fill(cx + 5, cy - 3, cx + 9, cy - 2, m.Def(64, 1500, Ash, Planks, Sky, 9, sky: true)); // la pasarela
        }
        z.Room('f', 0, 1500, Moss, Flag, Sky, 10, "CRATE*2 WEEDS*4");
        Disc(m, 45, 58, 8, 4.4, 'f', "ok");
        Disc(m, 47, 58, 2.3, 2.3, '#', "f");
        Hut(z, 8, 5, 20, 12, 2, 'h', Brick, Planks, "@store");
        Hut(z, 32, 5, 18, 12, 2, 'i', Sand, Planks, "@tavern", 768);
        Hut(z, 53, 5, 18, 12, 2, 'j', Brick, Planks, "@workshop");
        Hut(z, 75, 5, 15, 12, 2, 'q', Ash, Planks, "@guardroom");
        z.ChestRooms = "fikh";
        z.Fish = 6;
        return z;
    }

    /// <summary>Un puente larguísimo sobre un río hondo, con sus bastiones, una puerta fortificada y un trozo caído.</summary>
    public static Zone Span(int seed)
    {
        const int Top = 1900;
        var z = new Zone(Bridge, 106, 52, seed);
        var m = z.M;
        z.Room('o', -1700, Top, RubM, Mud, Sky, 14);
        z.Room('F', 0, Top, Moss, Grass, Sky, 11, "TREE*5 WEEDS*14 CART CRATE*2 CROSS*2");
        z.Room('b', 0, Top, Ash, Flag, Sky, 9, "CRATE*3 CART STAIN*5 WEEDS*6");
        z.Room('c', 0, Top, Ash, Flag, Sky, 9, "STATUE SPEARS CRATE URN*2");
        z.Room('t', 0, 704, Ash, Flag, Vault, 8, "ARMS*3 ARMOR*2 TAPESTRY*2 CANDLES*2");
        z.Room('k', 0, Top, Ash, Planks, Sky, 9);
        m.Fill(18, 1, 87, 50, 'o');
        m.Fill(1, 1, 17, 50, 'F');
        m.Fill(88, 1, 104, 50, 'F');
        m.Flood(18, 1, 87, 50, -760);
        m.Fill(18, 22, 87, 29, 'b');
        foreach (double x in new[] { 33.5, 76.5 })
            Disc(m, x, 25.5, 7.5, 8.5, 'c', "ob");
        m.Fill(47, 18, 58, 33, '#');
        m.Fill(48, 19, 57, 32, 't');
        m.Fill(47, 24, 47, 27, 't');
        m.Fill(58, 24, 58, 27, 't');
        m.Fill(64, 22, 67, 29, 'o'); // lo caído: quedan dos tablones
        m.Fill(64, 25, 67, 26, 'k');
        foreach (bool north in new[] { true, false }) // las escaleras para salir del agua, en las dos orillas
        foreach (bool west in new[] { true, false })
            for (int i = 0; i < 12; i++)
            {
                int x = west ? 18 + i : 87 - i,
                    y = north ? 8 : 42;
                m.Fill(x, y, x, y + 1, m.Def(-64 * (i + 1), Top, Moss, Flag, Sky, 11, sky: true));
            }
        var edge = new List<(int x, int y)>();
        for (int y = 1; y < 51; y++)
        for (int x = 1; x < 105; x++)
            if ("bc".Contains(m.Cells[x, y]) && new[] { (0, 1), (0, -1) }.Any(d => m.Cells[x + d.Item1, y + d.Item2] == 'o'))
                edge.Add((x, y));
        foreach (var (x, y) in edge)
            m.Crenel(x, y, x, y, 0, 9, skyCeil: Top);
        Hut(z, 3, 4, 13, 13, 2, 'h', Ash, Planks, "@guardroom");
        Hut(z, 90, 34, 13, 13, 0, 'i', Brick, Flag, "@stable");
        z.Room('v', 0, 640, Ash, Flag, Vault, 8);
        m.Fill(0, 22, 3, 27, '#');
        m.Fill(0, 24, 3, 25, 'v');
        m.Fill(102, 22, 105, 27, '#');
        m.Fill(102, 24, 105, 25, 'v');
        z.In = new(0, 24, -1, 0);
        z.Out = new(105, 24, 1, 0);
        z.ChestRooms = "ithF";
        z.Fish = 5;
        return z;
    }

    // ------------------------------------------------------------------ nivel 5
    /// <summary>Una cisterna: un bosque de columnas en un palmo de agua, con pozas hondas e islas de piedra.</summary>
    public static Zone Columns(int seed)
    {
        const int Top = 1300;
        var z = new Zone(Cistern, 84, 64, seed);
        var m = z.M;
        var r = z.Rng;
        z.Room('s', -72, Top, Moss, Mud, Vault, 11);
        z.Room('d', -900, Top, Moss, Mud, Vault, 14);
        z.Room('w', 0, Top, Moss, Flag, Vault, 9, "URN*3 STATUE MUSH*3 BONEPILE*2 CRATE");
        z.Room('t', 64, Top, Ash, Flag, Vault, 7, "STATUE*2 CANDLES*4 URN*2");
        Paint(m, 's', (x, y) => Math.Pow(Math.Abs(x - 41.5) / 39, 4) + Math.Pow(Math.Abs(y - 31.5) / 29, 4) <= 1);
        foreach (var (x, y, q) in new[] { (22, 46, 8.0), (60, 17, 9.0), (64, 47, 6.5), (20, 15, 5.5) })
            Disc(m, x, y, q, q * 0.8, 'd', "s");
        foreach (
            var (x, y, q) in new[] { (7, 31, 5.5), (76, 31, 5.5), (41, 7, 6.5), (41, 56, 6.5), (74, 12, 5.5), (10, 50, 5.0), (74, 50, 5.5) }
        )
            Disc(m, x + 0.5, y + 0.5, q, q, 'w', "s");
        Disc(m, 41.5, 31.5, 9.5, 9.5, 'w', "sd");
        Disc(m, 41.5, 31.5, 6.5, 6.5, 't', "w");
        for (int y = 6; y < 60; y += 7)
        for (int x = 6 + y / 7 % 2 * 4; x < 80; x += 8)
            if (Len(x - 41, y - 31) > 7 && r.Next(9) > 0 && Math.Abs(y - 31) + (x is < 4 or > 78 ? 0 : 3) > 2)
                m.Fill(x, y, x + 1, y + 1, '#');
        m.Flood(0, 0, 83, 63, -12);
        m.Fill(0, 31, 4, 32, 'w');
        m.Fill(79, 31, 83, 32, 'w');
        z.In = new(0, 31, -1, 0);
        z.Out = new(83, 31, 1, 0);
        z.ChestRooms = "tw";
        z.Fish = 7;
        return z;
    }

    /// <summary>Una pirámide escalonada dentro de una cueva: cada terraza se sube por un lado distinto.</summary>
    public static Zone Steps(int seed)
    {
        const double C = 39.5;
        const int Top = 2700;
        var z = new Zone(Ziggurat, 80, 80, seed);
        var m = z.M;
        var r = z.Rng;
        z.Room('g', 0, Top, Cave, Dirt, Vault, 13, "STALAG*14 MUSH*16 BONEPILE*10 ORE*8");
        double p1 = r.NextDouble() * 6,
            p2 = r.NextDouble() * 6;
        Paint(m, 'g', (x, y) =>
        {
            double a = Math.Atan2(y - C, x - C);
            return Len(x - C, y - C) < 34.5 + 1.8 * Math.Sin(5 * a + p1) + 1.4 * Math.Sin(11 * a + p2);
        });
        int[] half = { 22, 17, 12, 7 };
        string[] what = { "URN*6 STATUE*4 BONEPILE*4", "URN*5 STATUE*3 CANDLES*4", "STATUE*3 CANDLES*4", "ALTAR CANDLES*5 STATUE*2" };
        for (int i = 0; i < 4; i++)
        {
            char k = (char)('1' + i);
            z.Room(k, 256 * (i + 1), Top, i % 2 == 0 ? Sand : Bone, Flag, Vault, 10 - 2 * i, what[i]);
            m.Fill(40 - half[i], 40 - half[i], 39 + half[i], 39 + half[i], k);
        }
        for (int i = 0; i < 4; i++) // sur, este, norte y oeste
        {
            int h = half[i],
                from = 256 * i;
            string wall = Ash;
            Func<int, int> ceil = _ => Top;
            if (i == 0)
                m.Stairs(38, 40 + h, 41, 43 + h, 0, -1, from, 64, ceil, wall, Flag, Vault, 9);
            else if (i == 1)
                m.Stairs(40 + h, 38, 43 + h, 41, -1, 0, from, 64, ceil, wall, Flag, Vault, 8);
            else if (i == 2)
                m.Stairs(38, 36 - h, 41, 39 - h, 0, 1, from, 64, ceil, wall, Flag, Vault, 7);
            else
                m.Stairs(36 - h, 38, 39 - h, 41, 1, 0, from, 64, ceil, wall, Flag, Vault, 6);
        }
        foreach (int x in new[] { 34, 45 })
        foreach (int y in new[] { 34, 45 })
            m.Cells[x, y] = m.Def(1700, Top, Sand, Flag, Vault, 4);
        m.Fill(0, 39, 8, 40, 'g');
        m.Fill(71, 39, 79, 40, 'g');
        z.In = new(0, 39, -1, 0);
        z.Out = new(79, 39, 1, 0);
        z.ChestRooms = "42g";
        return z;
    }

    // ------------------------------------------------------------------ nivel 6
    /// <summary>Una ciénaga: barro, charcas, hoyas hondas y unas pasarelas de tablas que van de cabaña en cabaña.</summary>
    public static Zone Marsh(int seed)
    {
        var z = Open(Swamp, 98, 66, seed, Mud, 32, 32, "TREE*45 WEEDS*90 MUSH*20 CROSS*6 BONEPILE*6");
        var m = z.M;
        var r = z.Rng;
        z.Room('s', -72, 1500, Moss, Mud, Sky, 13);
        z.Room('d', -700, 1500, Moss, Mud, Sky, 15);
        for (int i = 0; i < 46; i++)
            Disc(m, 8 + r.Next(82), 8 + r.Next(50), 3 + r.NextDouble() * 6, 2 + r.NextDouble() * 3.5, 's', "F");
        foreach (var (x, y) in new[] { (28, 17), (66, 50), (54, 27), (30, 47) })
            Disc(m, x, y, 6.5, 4.2, 'd', "Fs");
        m.Flood(5, 5, 92, 60, -12);
        foreach (var (x, y) in new[] { (15, 14), (48, 52), (80, 17) })
            Disc(m, x, y, 10, 9, 'F', "sd");
        z.Room('k', 48, 1500, Ash, Planks, Sky, 10);
        void Walk(params (int x, int y)[] p)
        {
            for (int i = 0; i + 1 < p.Length; i++)
                m.Fill(
                    Math.Min(p[i].x, p[i + 1].x),
                    Math.Min(p[i].y, p[i + 1].y),
                    Math.Max(p[i].x, p[i + 1].x) + 1,
                    Math.Max(p[i].y, p[i + 1].y) + 1,
                    'k'
                );
        }
        Walk((8, 32), (22, 32), (22, 38), (40, 38), (40, 30), (62, 30), (62, 40), (76, 40), (76, 32), (88, 32));
        Walk((40, 30), (40, 18), (28, 18));
        Walk((62, 30), (62, 20), (70, 20));
        Hut(z, 8, 7, 15, 13, 1, 'h', Brick, Planks, "@lab");
        Hut(z, 41, 46, 15, 13, 0, 'i', RubM, Planks, "@cottage");
        Hut(z, 73, 9, 16, 14, 3, 'j', Moss, Flag, "@tomb");
        z.ChestRooms = "jhiF";
        z.Fish = 7;
        return z;
    }

    /// <summary>Una catedral en cruz: la nave con sus columnas y capillas, el coro en alto, la sacristía y la cripta.</summary>
    public static Zone Cross(int seed)
    {
        const int Top = 2000;
        var z = new Zone(Cathedral, 100, 62, seed);
        var m = z.M;
        z.Room('n', 0, Top, Ash, Flag, Vault, 7, "PEW*26 STATUE*8 CANDLES*12 LAMP*6 TAPESTRY*6 FONT*2 RUG*3");
        z.Room('c', 192, Top, Ash, Flag, Vault, 5, "ALTAR ORGAN STATUE*4 CANDLES*8 TAPESTRY*3 LECTERN*2");
        m.Fill(5, 22, 70, 39, 'n');
        m.Fill(54, 5, 69, 56, 'n');
        m.Stairs(70, 22, 72, 39, 1, 0, 0, 64, f => Top, Ash, Flag, Vault, 6);
        m.Fill(73, 22, 84, 39, 'c');
        Disc(m, 84.5, 30.5, 9.4, 9.4, 'c', "#");
        for (int x = 11; x <= 47; x += 6)
            foreach (int y in new[] { 25, 35 })
                m.Fill(x, y, x + 1, y + 1, '#');
        foreach (int x in new[] { 56, 66 })
        foreach (int y in new[] { 20, 40 })
            m.Fill(x, y, x + 1, y + 1, '#');
        string[] what = { "tomb", "chapel", "sarcophagi", "ossuary" };
        for (int i = 0; i < 8; i++) // las capillas, abiertas a la nave
        {
            char k = (char)('A' + i);
            int x = 7 + i % 4 * 12;
            bool north = i < 4;
            Suite(z, k, what[(i + i / 4) % 4], 0, 960, 9);
            m.Fill(x, north ? 11 : 41, x + 8, north ? 20 : 50, k);
            m.Fill(x + 2, north ? 21 : 40, x + 6, north ? 21 : 40, k);
        }
        m.Stairs(70, 47, 77, 50, -1, 0, -576, 64, f => f + 832, Bone, Flag, Vault, 10); // la cripta
        Suite(z, 'u', "sarcophagi", -512, 832, 12, "BONEPILE*4 COFFIN*3");
        m.Fill(78, 43, 97, 58, 'u');
        Suite(z, 'l', "scriptorium", 0, 768, 8); // la sacristía
        m.Fill(75, 5, 95, 17, 'l');
        z.Sill(70, 10, 73, 11);
        z.Door(74, 10, 74, 11);
        z.Room('v', 0, 704, Ash, Flag, Vault, 8);
        m.Fill(0, 30, 4, 31, 'v');
        m.Fill(61, 0, 62, 4, 'v');
        z.In = new(0, 30, -1, 0);
        z.Out = new(61, 0, 0, -1);
        z.ChestRooms = "uclF";
        return z;
    }

    // ------------------------------------------------------------------ nivel 7
    /// <summary>Una fundición: seis naves redondas, cada una con su horno en el fondo de un hoyo escalonado.</summary>
    public static Zone Smelters(int seed)
    {
        const int Top = 1200;
        var z = new Zone(Foundry, 104, 76, seed);
        var m = z.M;
        z.Room('r', 0, Top, Brick, Flag, Beams, 9, "CART*5 CRATE*9 ORE*22 SACKS*6 TOOLS*6 URN*4 CHAINS*6 GRINDER*2");
        z.Room('p', -192, Top, Brick, Dirt, Beams, 8, "@smelter");
        z.Room('q', -700, Top, Moss, Mud, Beams, 13);
        (int x, int y)[] at = { (17, 37), (39, 17), (39, 57), (62, 37), (85, 17), (85, 57) };
        void Link(int a, int b)
        {
            var (x0, y0) = at[a];
            var (x1, y1) = at[b];
            for (double t = 0; t <= 1; t += 0.005)
                Disc(m, x0 + (x1 - x0) * t, y0 + (y1 - y0) * t, 2.9, 2.9, 'r', "#");
        }
        foreach (var (a, b) in new[] { (0, 1), (0, 2), (1, 3), (2, 3), (3, 4), (3, 5), (1, 4), (2, 5) })
            Link(a, b);
        foreach (var (x, y) in at)
            Disc(m, x + 0.5, y + 0.5, 13, 13, 'r', "#");
        for (int i = 0; i < 6; i++)
        {
            var (x, y) = at[i];
            bool pool = i == 3; // la de en medio es la pila de templar
            for (int s = 0; s < (pool ? 1 : 3); s++)
                Disc(
                    m,
                    x + 0.5,
                    y + 0.5,
                    9 - s,
                    9 - s,
                    s == 2 ? 'p' : m.Def(-64 * (s + 1), Top, Brick, Flag, Beams, 9),
                    i < 0 ? "" : "r" + m.Def(-64, Top, Brick, Flag, Beams, 9) + m.Def(-128, Top, Brick, Flag, Beams, 9)
                );
            if (pool)
                Disc(m, x + 0.5, y + 0.5, 7.6, 7.6, 'q', "" + m.Def(-64, Top, Brick, Flag, Beams, 9));
            else
                m.Fill(x - 1, y - 1, x + 2, y + 2, '#');
        }
        m.Flood(52, 27, 73, 48, -76);
        m.Fill(0, 37, 5, 38, 'r');
        m.Fill(97, 57, 103, 58, 'r');
        z.In = new(0, 37, -1, 0);
        z.Out = new(103, 57, 1, 0);
        z.ChestRooms = "pr";
        z.Fish = 2;
        return z;
    }

    // ------------------------------------------------------------------ nivel 8
    /// <summary>Un salón que es un tablero de ajedrez, con las piezas de piedra, tan altas como torres, y dos galerías.</summary>
    public static Zone Board(int seed)
    {
        const int Top = 2000;
        var z = new Zone(Chess, 76, 76, seed);
        var m = z.M;
        z.Room('w', 0, Top, Sand, Flag, Vault, 5);
        z.Room('b', 32, Top, Brick, Planks, Vault, 11);
        z.Room('g', 512, Top, Ash, Planks, Vault, 6, "STATUE*6 TAPESTRY*6 URN*6 CANDLES*6 PAINTING*4");
        for (int y = 6; y < 70; y++)
        for (int x = 6; x < 70; x++)
            m.Cells[x, y] = ((x - 6) / 8 + (y - 6) / 8) % 2 == 0 ? 'w' : 'b';
        void Piece(int file, int rank, int kind, bool white) // 0 peón, 1 torre, 2 caballo, 3 alfil, 4 dama, 5 rey
        {
            int x = 6 + file * 8 + 2,
                y = 6 + rank * 8 + 2;
            char c = m.Def(
                new[] { 700, 1000, 1000, 1100, 1300, 1450 }[kind],
                Top,
                white ? Sand : Brick,
                white ? Flag : Planks,
                Vault,
                white ? 2 : 9
            );
            string[] shape = kind switch
            {
                0 => new[] { "....", ".xx.", ".xx.", "...." },
                1 => new[] { "xxxx", "xxxx", "xxxx", "xxxx" },
                2 => new[] { "xxx.", "xxxx", ".xx.", ".xx." },
                3 => new[] { ".xx.", "xxxx", "xxxx", ".xx." },
                4 => new[] { "x..x", "xxxx", "xxxx", "x..x" },
                _ => new[] { ".xx.", "xxxx", "xxxx", "xxxx" },
            };
            for (int j = 0; j < 4; j++)
            for (int i = 0; i < 4; i++)
                if (shape[j][i] == 'x')
                    m.Cells[x + i, y + j] = c;
        }
        int[] order = { 1, 2, 3, 4, 5, 3, 2, 1 };
        // una partida a medias: faltan piezas y otras se han movido
        foreach (
            var (rank, white) in new[]
            {
                (0, true),
                (1, true),
                (2, true),
                (4, true),
                (5, true),
                (7, true),
                (0, false),
                (3, false),
                (4, false),
                (6, false),
                (7, false),
            }
        )
            Piece(white ? 0 : 7, rank, order[rank], white);
        foreach (int rank in new[] { 0, 1, 5, 6, 7 })
            Piece(1, rank, 0, true);
        foreach (int rank in new[] { 0, 2, 5, 7 })
            Piece(6, rank, 0, false);
        Piece(3, 2, 0, true);
        Piece(3, 4, 0, true);
        Piece(2, 5, 2, true);
        Piece(4, 3, 0, false);
        Piece(5, 2, 2, false);
        Piece(4, 6, 3, false);
        foreach (int y in new[] { 3, 70 })
        {
            m.Stairs(6, y, 13, y + 2, 1, 0, 0, 64, f => Top, Ash, Planks, Vault, 6);
            m.Fill(14, y, 61, y + 2, 'g');
            m.Stairs(62, y, 69, y + 2, -1, 0, 0, 64, f => Top, Ash, Planks, Vault, 6);
        }
        z.Room('v', 0, 704, Ash, Flag, Vault, 7);
        m.Fill(0, 33, 5, 34, 'v');
        m.Fill(70, 33, 75, 34, 'v');
        z.In = new(0, 33, -1, 0);
        z.Out = new(75, 33, 1, 0);
        z.ChestRooms = "gb";
        return z;
    }

    /// <summary>La cámara acorazada: rombos uno dentro de otro, con los pasos siempre en el lado contrario, y el oro en medio.</summary>
    public static Zone Diamond(int seed)
    {
        var z = new Zone(Strongroom, 80, 80, seed);
        var m = z.M;
        z.Room('a', 0, 1000, Ash, Flag, Vault, 7, "ARMOR*12 STATUE*8 TAPESTRY*6 SPEARS*4 URN*8 CANDLES*6");
        z.Room('b', -192, 808, Sand, Flag, Vault, 9, "STATUE*8 URN*6 CRATE*6 BONEPILE*4 STAIN*6");
        z.Room('e', 0, 1500, Sand, Planks, Vault, 5, "COINS*16 STATUE*3 URN*5 CANDLES*6 ARMOR*3");
        double D(int x, int y) => Math.Abs(x - 39.5) + Math.Abs(y - 39.5);
        Paint(m, 'a', (x, y) => D(x, y) is >= 30 and <= 38);
        Paint(m, 'b', (x, y) => D(x, y) is >= 17 and < 27);
        Paint(m, 'e', (x, y) => D(x, y) < 14);
        char Tread(int f) => m.Def(f, f + 704, Ash, Flag, Vault, 8);
        foreach (int s in new[] { -1, 1 })
        {
            for (int i = 0; i < 4; i++) // del de fuera al de en medio, por el norte y el sur
            {
                int y = (int)(39.5 + s * (29.5 - i));
                m.Fill(38, y, 41, y, Tread(-64 * Math.Min(3, i + 1)));
            }
            for (int i = 0; i < 4; i++) // y de ahí al oro, por el este y el oeste
            {
                int x = (int)(39.5 + s * (16.5 - i));
                m.Fill(x, 38, x, 41, Tread(-192 + 64 * Math.Min(3, i + 1)));
            }
        }
        m.Fill(0, 39, 3, 40, 'a');
        m.Fill(76, 39, 79, 40, 'a');
        z.In = new(0, 39, -1, 0);
        z.Out = new(79, 39, 1, 0);
        z.ChestRooms = "eb";
        return z;
    }
}

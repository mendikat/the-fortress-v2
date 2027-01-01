namespace Forge;

/// <summary>Las zonas hechas con semilla; hay más en Places.cs. La semilla cambia las salas y los rincones, no la idea.</summary>
public static partial class Zones
{
    const string Ash = "WALL_ASHLAR",
        Moss = "WALL_ASHLAR_MOSS",
        Rub = "WALL_RUBBLE",
        RubM = "WALL_RUBBLE_MOSS",
        Brick = "WALL_BRICK",
        Sand = "WALL_SAND",
        Bone = "WALL_BONES",
        Cave = "WALL_CAVE",
        Hill = "HILL",
        Flag = "FLOOR_FLAG",
        Dirt = "FLOOR_DIRT",
        Planks = "FLOOR_PLANKS",
        Mud = "FLOOR_MUD",
        Grass = "FLOOR_GRASS",
        Vault = "CEIL_VAULT",
        Beams = "CEIL_BEAMS",
        Sky = "SKY";

    // los números con los que el juego anuncia cada zona (Game.ZoneNames)
    public const int Dungeon = 1,
        Yard = 2,
        Keep = 3,
        Walls = 4,
        Ossuary = 5,
        Graves = 6,
        Mine = 7,
        Throne = 8,
        Sewer = 9,
        Tower = 10,
        Mansion = 11,
        Barracks = 12,
        Monastery = 13,
        Village = 14,
        Garden = 15,
        Abbey = 16,
        Moat = 17,
        Quarry = 18,
        Cavern = 19,
        Crypts = 20,
        Palace = 21;

    static void Shuffle<T>(Random r, IList<T> a)
    {
        for (int i = a.Count - 1; i > 0; i--)
        {
            int j = r.Next(i + 1);
            (a[i], a[j]) = (a[j], a[i]);
        }
    }

    // ------------------------------------------------------------------ alcantarillas
    /// <summary>
    /// Canales que se cruzan, con sus andenes y puentes, y cámaras en los huecos. En el canal de en medio, un túnel sumergido
    /// lleva a un escondite.
    /// </summary>
    public static Zone Sewers(int seed, string wall = Brick)
    {
        var z = new Zone(Sewer, 84, 58, seed);
        var m = z.M;
        var r = z.Rng;
        z.Room('w', 0, 704, wall, Flag, Vault, 10, "URN*4 CHAINS*8 STAIN*7 MUSH*10 CRATE*3 BONEPILE*4");
        z.Room('c', -700, 704, RubM, Mud, Vault, 13);
        z.Room('B', 0, 704, wall, Planks, Vault, 10);
        int[] xs =  { 15, 41, 67 },
            ys =  { 14, 39 };
        foreach (int x in xs)
            m.Fill(x - 2, 1, x + 5, x == 41 ? 51 : 53, 'w');
        foreach (int y in ys)
            m.Fill(1, y - 2, 82, y + 5, 'w');
        foreach (int x in xs)
            m.Fill(x, 1, x + 3, 51, 'c');
        foreach (int y in ys)
            m.Fill(1, y, 82, y + 3, 'c');
        foreach (int x in xs)
        foreach (int y in ys)
        {
            foreach (int s in new[] { y - 2, y + 4 })
                if (r.Next(10) < 7)
                    m.Fill(x, s, x + 3, s + 1, 'B');
            foreach (int s in new[] { x - 2, x + 4 })
                if (r.Next(10) < 5)
                    m.Fill(s, y, s + 1, y + 3, 'B');
        }
        z.Room('i', -700, -360, RubM, Mud, Vault, 15);
        z.Room('e', -700, 576, RubM, Mud, Vault, 14);
        z.Room('U', 0, 576, Moss, Flag, Vault, 12, "", RoomKind.Secret);
        m.Fill(42, 52, 43, 53, 'i');
        m.Fill(40, 54, 45, 56, 'U');
        m.Fill(42, 54, 43, 54, 'e');
        m.Put(41, 56, 's');
        m.Put(43, 56, 'x');
        m.Put(45, 56, 'k');
        // las cámaras: cada una, distinta
        z.Room('p', -500, 704, RubM, Mud, Vault, 13);
        z.Room('q', 0, 704, Moss, Flag, Vault, 10, "CHAINS*4 URN*4 MUSH*4");
        z.Room('j', 0, 704, Rub, Dirt, Vault, 12, "@torture");
        z.Room('k', 0, 704, RubM, Dirt, Vault, 13, "PRISONER BONEPILE", RoomKind.Bars);
        foreach (
            var (k, what) in new[]
            {
                ('s', "store"),
                ('o', "ossuary"),
                ('a', "chapel"),
                ('g', "guardroom"),
                ('f', "forge"),
                ('l', "lab"),
                ('n', "cellar"),
                ('d', "workshop"),
                ('t', "treasury"),
                ('h', "cottage"),
                ('y', "tomb"),
                ('b', "dormitory"),
            }
        )
            Suite(z, k, what, 0, 704, 10);
        var cols = new[] { (1, 11), (22, 37), (48, 63), (74, 82) };
        var rows = new[] { (1, 10), (21, 35), (46, 55) };
        var kinds = new List<char>("soagflndthyb");
        Shuffle(r, kinds);
        kinds = kinds.Take(10).Concat("qj").ToList();
        Shuffle(r, kinds);
        int n = 0;
        for (int c = 0; c < 4; c++)
        for (int q = 0; q < 3; q++)
        {
            var (x0, x1) = cols[c];
            var (y0, y1) = rows[q];
            char k = kinds[n++];
            m.Fill(x0, y0, x1, y1, k);
            int my = q == 2 ? 50 : (y0 + y1) / 2,
                mx = (x0 + x1) / 2;
            if (k == 'q')
                m.Fill(x0 + 2, y0 + 2, x1 - 2, y1 - 2, 'p');
            if (k == 'j')
            {
                m.Fill(x0, y0, x0 + 1, y0 + 1, 'k');
                m.Fill(x1 - 1, y0, x1, y0 + 1, 'k');
                if (q != 2)
                {
                    m.Fill(x0, y1 - 1, x0 + 1, y1, 'k');
                    m.Fill(x1 - 1, y1 - 1, x1, y1, 'k');
                }
            }
            var sides = new List<int>();
            if (c > 0 && q < 2 || c == 3)
                sides.Add(0);
            if (c < 3 && q < 2 || c == 0)
                sides.Add(1);
            if (c is 1 or 2)
            {
                if (q > 0)
                    sides.Add(2);
                if (q < 2)
                    sides.Add(3);
            }
            Shuffle(r, sides);
            foreach (int s in sides.Take(r.Next(3) == 0 ? 1 : 2))
                if (s == 0)
                    z.Door(x0 - 1, my, x0 - 1, my + 1);
                else if (s == 1)
                    z.Door(x1 + 1, my, x1 + 1, my + 1);
                else if (s == 2)
                    z.Door(mx, y0 - 1, mx + 1, y0 - 1);
                else
                    z.Door(mx, y1 + 1, mx + 1, y1 + 1);
        }
        m.Fill(0, 12, 0, 13, 'w');
        z.In = new(0, 12, -1, 0);
        m.Fill(83, 43, 83, 44, 'w');
        z.Out = new(83, 43, 1, 0);
        m.Flood(0, 0, 83, 57, -12);
        z.ChestRooms = "tajofgsq";
        z.Fish = 9;
        z.TorchGap = 9;
        return z;
    }

    /// <summary>Una habitación de un oficio (Furnisher.Themes), con sus paredes y su suelo.</summary>
    static void Suite(Zone z, char key, string theme, int floor, int height, int shade, string extra = "")
    {
        var t = Furnisher.Themes[theme];
        z.Room(key, floor, floor + height, t.Wall, t.Floor, t.Ceil, shade, "@" + theme + " " + extra);
    }

    // ------------------------------------------------------------------ torre
    /// <summary>
    /// Un pozo de torre con la escalera dando la vuelta por dentro del muro, salas en cada rellano y, arriba, un puente hasta el
    /// pilar del centro. down: se entra por lo alto.
    /// </summary>
    public static Zone Shaft(int seed, string rooms, bool down = false, string wall = Ash, int step = 44)
    {
        var z = new Zone(Tower, 68, 68, seed);
        var m = z.M;
        int s = step,
            top = 69 * s,
            sky = top + 1100;
        int C(int f) => sky;
        z.Room('p', 0, sky, wall, Flag, Vault, 9, "STATUE*2 BONEPILE*4 CRATE*3 URN*3 STAIN*3 RUG");
        z.Room('T', top, sky, wall, Planks, Vault, 6);
        z.Room('n', 18 * s, sky, wall, Planks, Vault, 8);
        z.Room('e', 36 * s, sky, wall, Planks, Vault, 8);
        z.Room('d', 54 * s, sky, wall, Planks, Vault, 7);
        m.Fill(22, 22, 45, 45, 'p');
        m.Stairs(22, 25, 24, 42, 0, -1, 0, s, C, wall, Flag, Vault, 9);
        m.Fill(22, 22, 24, 24, 'n');
        m.Stairs(25, 22, 42, 24, 1, 0, 18 * s, s, C, wall, Flag, Vault, 8);
        m.Fill(43, 22, 45, 24, 'e');
        m.Stairs(43, 25, 45, 42, 0, 1, 36 * s, s, C, wall, Flag, Vault, 7);
        m.Fill(43, 43, 45, 45, 'd');
        m.Stairs(28, 43, 42, 45, -1, 0, 54 * s, s, C, wall, Flag, Vault, 6);
        m.Fill(25, 43, 27, 45, 'T');
        m.Fill(26, 34, 27, 42, 'T');
        m.Fill(28, 34, 30, 35, 'T');
        m.Fill(31, 31, 36, 36, 'T');
        // las salas de los rellanos, cada una de un oficio
        var kinds = rooms.Split(' ');
        void Room(char k, int h, int x0, int y0, int x1, int y1)
        {
            Suite(z, k, kinds[k - 'A'], h, 768, 7);
            m.Fill(x0, y0, x1, y1, k);
        }
        Room('A', 18 * s, 2, 20, 19, 33);
        z.Door(21, 23, 21, 24, 18 * s);
        z.Sill(20, 23, 20, 24, 18 * s);
        Room('B', 18 * s, 16, 2, 33, 18);
        z.Door(23, 21, 24, 21, 18 * s);
        z.Sill(23, 19, 24, 20, 18 * s);
        Room('C', 36 * s, 36, 2, 52, 18);
        z.Door(43, 21, 44, 21, 36 * s);
        z.Sill(43, 19, 44, 20, 36 * s);
        Room('D', 36 * s, 48, 20, 65, 33);
        z.Door(46, 23, 46, 24, 36 * s);
        z.Sill(47, 23, 47, 24, 36 * s);
        Room('E', 54 * s, 48, 38, 65, 50);
        z.Door(46, 43, 46, 44, 54 * s);
        z.Sill(47, 43, 47, 44, 54 * s);
        Room('F', 54 * s, 29, 49, 46, 65);
        z.Door(43, 46, 44, 46, 54 * s);
        z.Sill(43, 47, 44, 48, 54 * s);
        z.Room('Z', 54 * s, 54 * s + 576, Brick, Planks, Beams, 12, "SHELF CRATE", RoomKind.Secret);
        m.Fill(50, 35, 57, 36, 'Z');
        m.Fill(53, 37, 54, 37, m.Def(54 * s, 54 * s + 512, wall, Planks, Beams, 9, RoomKind.SecretDoor));
        m.Put(51, 35, 's');
        m.Put(56, 35, 'x');
        z.Room('G', 0, 704, wall, Flag, Vault, 8, "@guardroom");
        m.Fill(4, 38, 19, 52, 'G');
        z.Door(21, 43, 21, 44);
        z.Sill(20, 43, 20, 44);
        z.Sill(0, 44, 3, 45);
        z.Sill(25, 46, 26, 67, top);
        z.In = new(0, 44, -1, 0);
        z.Out = new(25, 67, 0, 1);
        if (down)
            (z.In, z.Out) = (z.Out, z.In);
        z.ChestRooms = down ? "GDAT" : "TDFB";
        z.TorchGap = 7;
        return z;
    }

    // ------------------------------------------------------------------ interior
    /// <summary>
    /// Un gran edificio: salón con galería, pasillo alrededor y catorce salas, cada una de un oficio. style: mansión, cuartel, monasterio o palacio.
    /// </summary>
    public static Zone House(int seed, int style)
    {
        var z = new Zone(style, 92, 70, seed);
        var m = z.M;
        var (hall, side, floor) = style switch
        {
            Barracks => (Rub, Brick, Flag),
            Monastery => (Moss, Ash, Flag),
            Palace => (Ash, Sand, Planks),
            _ => (Brick, Brick, Planks),
        };
        z.Room(
            'H',
            0,
            1536,
            hall,
            Flag,
            Beams,
            5,
            style == Monastery ? "STATUE*6 LAMP*4 RUG*3 CANDLES*8 FONT PLANTER*4"
                : style == Barracks ? "@mess DUMMY*3 CRATE*3 LAMP*3"
                : style == Palace ? "@throne LAMP*3 PLANTER*4"
                : "@dining LAMP*3 STATUE*3"
        );
        z.Room('g', 512, 1536, hall, Planks, Beams, 4, "PAINTING*4 TAPESTRY*3 URN*3");
        z.Room('b', 736, 1536, hall, Planks, Beams, 4);
        z.Room(
            'r',
            0,
            704,
            side,
            floor,
            style == Monastery ? Vault : Beams,
            7,
            style == Barracks ? "ARMS*8 PAINTING*3 URN*4 CRATE" : "PAINTING*8 TAPESTRY*6 ARMS*3 TROPHY*3 URN*6"
        );
        m.Fill(26, 18, 65, 51, 'r');
        m.Fill(28, 20, 63, 49, '#');
        m.Fill(30, 22, 61, 47, 'H');
        m.Fill(30, 22, 61, 23, 'g');
        m.Fill(30, 22, 31, 35, 'g');
        m.Fill(60, 22, 61, 35, 'g');
        m.Fill(32, 24, 32, 35, 'b');
        m.Fill(32, 24, 59, 24, 'b');
        m.Fill(59, 24, 59, 35, 'b');
        m.Stairs(30, 36, 31, 43, 0, -1, 0, 64, f => 1536, hall, Planks, Beams, 5);
        m.Stairs(60, 36, 61, 43, 0, -1, 0, 64, f => 1536, hall, Planks, Beams, 5);
        foreach (var (x, y) in new[] { (38, 30), (53, 30), (38, 40), (53, 40) })
            m.Fill(x, y, x, y, '#');
        foreach (int x in new[] { 37, 53 })
        {
            z.Sill(x, 48, x + 1, 48);
            z.Door(x, 49, x + 1, 49);
        }
        // las catorce salas, todas distintas: lo que se hace en una casa así
        var all = (
            style switch
            {
                Barracks => "kitchen mess armory dormitory forge guardroom store torture council stable workshop infirmary cellar study",
                Monastery => "library scriptorium chapel dining kitchen dormitory infirmary cellar lab garden weaving treasury study bath",
                Palace => "library dining bedroom kitchen music council gallery treasury bath armory chapel games garden pantry",
                _ => "library kitchen bedroom study games trophies cellar weaving garden music lab bath pantry gallery",
            }
        ).Split(' ');
        var at = new[]
        {
            (2, 2, 22, 14),
            (2, 18, 22, 31),
            (2, 41, 22, 51),
            (2, 55, 22, 67),
            (25, 2, 39, 14),
            (41, 2, 55, 14),
            (57, 2, 66, 14),
            (69, 2, 89, 14),
            (69, 18, 89, 31),
            (69, 39, 89, 51),
            (69, 55, 89, 67),
            (25, 55, 39, 67),
            (41, 55, 54, 67),
            (56, 55, 66, 67),
        };
        // las que más muebles llevan van a las salas grandes; las demás, a las otras
        int[] large =  { 0, 1, 2, 3, 7, 8, 9, 10 },
            small =  { 4, 5, 6, 11, 12, 13 };
        Shuffle(z.Rng, large);
        Shuffle(z.Rng, small);
        var slots = large.Concat(small).ToArray();
        string keys = "";
        for (int i = 0; i < 14; i++)
        {
            char k = (char)('A' + i);
            if (k == 'H') // ya es la del salón
                k = 'X';
            var (x0, y0, x1, y1) = at[slots[i]];
            Suite(z, k, all[i], 0, 768, 7);
            m.Fill(x0, y0, x1, y1, k);
            if (all[i] == "bath") // la piscina, en el centro
            {
                z.Room('x', -72, 768, Moss, Flag, Vault, 9);
                m.Fill(x0 + 4, y0 + 4, x1 - 4, y1 - 4, 'x');
                m.Flood(x0, y0, x1, y1, -14);
            }
            else
                keys += k;
        }
        foreach (int y in new[] { 24, 45 })
        {
            z.Sill(23, y, 24, y + 1);
            z.Door(25, y, 25, y + 1);
            z.Sill(67, y, 68, y + 1);
            z.Door(66, y, 66, y + 1);
        }
        foreach (int x in new[] { 32, 48, 61 })
        {
            z.Sill(x, 15, x + 1, 16);
            z.Door(x, 17, x + 1, 17);
            z.Sill(x, 53, x + 1, 54);
            z.Door(x, 52, x + 1, 52);
        }
        foreach (int x in new[] { 11, 79 })
        {
            z.Door(x, 15, x + 1, 15);
            z.Sill(x, 16, x + 1, 17);
            z.Door(x, 52, x + 1, 52);
            z.Sill(x, 53, x + 1, 54);
        }
        // y dos pasos entre salas
        z.Door(67, 7, 67, 8);
        z.Sill(68, 7, 68, 8);
        z.Door(23, 60, 23, 61);
        z.Sill(24, 60, 24, 61);
        z.Room('Q', 0, 512, side, Planks, Beams, 9, "", RoomKind.SecretDoor);
        z.Room('Z', 0, 576, Brick, Planks, Beams, 12, "SHELF CRATE", RoomKind.Secret);
        m.Fill(9, 40, 10, 40, 'Q');
        m.Fill(4, 38, 16, 39, 'Z');
        m.Put(5, 38, 's');
        m.Put(15, 39, 'x');
        m.Fill(0, 34, 25, 35, 'r');
        m.Fill(66, 34, 91, 35, 'r');
        z.In = new(0, 34, -1, 0);
        z.Out = new(91, 34, 1, 0);
        z.ChestRooms = "g" + new string(keys.OrderBy(_ => z.Rng.Next()).ToArray());
        return z;
    }

    // ------------------------------------------------------------------ exteriores
    /// <summary>El campo de alrededor: dos bancales de monte a los que no se sube y un paso cubierto a cada lado.</summary>
    static Zone Open(int id, int w, int h, int seed, string ground, int yIn, int yOut, string what, int sky = 1500)
    {
        var z = new Zone(id, w, h, seed);
        var m = z.M;
        z.Room('F', 0, sky, Moss, ground, Sky, 11, what);
        z.Room('1', 1000, sky, Hill, Grass, Sky, 14);
        z.Room('2', 620, sky, Hill, Grass, Sky, 13);
        m.Fill(1, 1, w - 2, h - 2, '1');
        m.Fill(3, 3, w - 4, h - 4, '2');
        m.Fill(5, 5, w - 6, h - 6, 'F');
        z.Room('v', 0, 640, Ash, Flag, Vault, 7);
        m.Fill(0, yIn - 2, 5, yIn + 3, '#');
        m.Fill(0, yIn, 5, yIn + 1, 'v');
        m.Fill(w - 6, yOut - 2, w - 1, yOut + 3, '#');
        m.Fill(w - 6, yOut, w - 1, yOut + 1, 'v');
        z.In = new(0, yIn, -1, 0);
        z.Out = new(w - 1, yOut, 1, 0);
        return z;
    }

    static void Disc(GridMap m, double cx, double cy, double rx, double ry, char c, string over)
    {
        for (int y = 0; y < m.H; y++)
        for (int x = 0; x < m.W; x++)
            if (over.Contains(m.Cells[x, y]) && Math.Pow((x - cx) / rx, 2) + Math.Pow((y - cy) / ry, 2) <= 1)
                m.Cells[x, y] = c;
    }

    /// <summary>Una loma a la que se sube por cualquier lado.</summary>
    static void Knoll(GridMap m, double cx, double cy, double r, int sky, string over, string tex = Grass)
    {
        for (int y = 0; y < m.H; y++)
        for (int x = 0; x < m.W; x++)
        {
            int l = (int)((r - Math.Sqrt((x - cx) * (x - cx) + (y - cy) * (y - cy))) / 1.45);
            if (l > 0 && over.Contains(m.Cells[x, y]))
                m.Cells[x, y] = m.Def(l * 56, sky, Hill, tex, Sky, 11, sky: true);
        }
    }

    /// <summary>Una casa de piedra con la puerta en medio de un lado (0 norte, 1 este, 2 sur, 3 oeste).</summary>
    static void Hut(Zone z, int x, int y, int w, int h, int side, char k, string wall, string floor, string what, int ceil = 640)
    {
        var m = z.M;
        z.Room(k, 0, ceil, wall, floor, Beams, 7, what);
        m.Fill(x, y, x + w - 1, y + h - 1, '#');
        int x0 = x + (side == 3 ? 2 : 1),
            x1 = x + w - 2 - (side == 1 ? 1 : 0),
            y0 = y + (side == 0 ? 2 : 1),
            y1 = y + h - 2 - (side == 2 ? 1 : 0),
            mx = x + w / 2 - 1,
            my = y + h / 2 - 1;
        m.Fill(x0, y0, x1, y1, k);
        if (side == 0)
        {
            z.Sill(mx, y, mx + 1, y);
            z.Door(mx, y + 1, mx + 1, y + 1);
        }
        else if (side == 2)
        {
            z.Sill(mx, y + h - 1, mx + 1, y + h - 1);
            z.Door(mx, y + h - 2, mx + 1, y + h - 2);
        }
        else if (side == 1)
        {
            z.Sill(x + w - 1, my, x + w - 1, my + 1);
            z.Door(x + w - 2, my, x + w - 2, my + 1);
        }
        else
        {
            z.Sill(x, my, x, my + 1);
            z.Door(x + 1, my, x + 1, my + 1);
        }
    }

    /// <summary>
    /// Una aldea de noche: casas en las que se entra, iglesia, herrería, un lago con embarcadero, una loma y una atalaya de
    /// madera.
    /// </summary>
    public static Zone Hamlet(int seed)
    {
        var z = Open(Village, 100, 72, seed, Grass, 34, 35, "TREE*16 WEEDS*44 HAY*6 CART*5 CRATE*5 CROSS*3 SACKS*3 ORE*2");
        var m = z.M;
        z.Room('p', 0, 1500, Ash, Mud, Sky, 10, "WEEDS*6 CART");
        m.Fill(6, 34, 93, 36, 'p');
        m.Fill(47, 8, 49, 62, 'p');
        m.Fill(41, 30, 55, 40, 'p');
        Knoll(m, 19, 27, 7, 1500, "F");
        z.Room('l', -900, 1500, Moss, Mud, Sky, 13);
        Disc(m, 72, 27, 13, 5.4, 'l', "F");
        z.Room('k', 0, 1500, Ash, Planks, Sky, 10);
        m.Fill(71, 24, 72, 33, 'k');
        m.Flood(56, 20, 88, 33, -12);
        Hut(z, 8, 6, 18, 14, 2, 'h', Brick, Planks, "@cottage");
        Hut(z, 30, 6, 15, 15, 1, 'i', Sand, Planks, "@weaving");
        Hut(z, 52, 6, 22, 14, 3, 'j', Brick, Planks, "@tavern", 768);
        Hut(z, 77, 6, 16, 14, 2, 'f', Brick, Dirt, "@forge", 768);
        Hut(z, 8, 43, 27, 20, 1, 's', Moss, Flag, "@chapel", 1100);
        Hut(z, 52, 46, 17, 16, 3, 'q', Rub, Dirt, "@stable");
        Hut(z, 74, 45, 19, 17, 0, 'u', Brick, Planks, "@study");
        z.Room('O', 512, 1500, Ash, Planks, Sky, 9);
        m.Fill(39, 48, 43, 52, 'O');
        m.Stairs(40, 53, 41, 60, 0, -1, 0, 64, f => 1500, Ash, Planks, Sky, 10, sky: true);
        z.Room('o', 96, 1500, Ash, Flag, Sky, 10);
        m.Fill(51, 32, 52, 33, 'o');
        z.ChestRooms = "sujOhf";
        z.Fish = 4;
        return z;
    }

    /// <summary>Un laberinto de setos más altos que un hombre, con una plaza y su fuente en medio y dos pabellones.</summary>
    public static Zone Maze(int seed)
    {
        const int N = 24,
            K = 17;
        var z = Open(Garden, 84, 63, seed, Grass, 30, 30, "WEEDS*30 STATUE*8 URN*8 TREE*4");
        var m = z.M;
        var r = z.Rng;
        z.Room('g', 580, 1500, Hill, Grass, Sky, 11);
        z.Room('p', 0, 1500, Ash, Flag, Sky, 9, "STATUE*4 URN*6 WEEDS*4");
        int X(int i) => 6 + i * 3;
        int Y(int j) => 6 + j * 3;
        m.Fill(5, 5, 78, 57, 'g');
        var seen = new bool[N, K];
        var stack = new Stack<(int, int)>();
        stack.Push((0, 8));
        seen[0, 8] = true;
        m.Fill(X(0), Y(8), X(0) + 1, Y(8) + 1, 'F');
        while (stack.Count > 0)
        {
            var (i, j) = stack.Peek();
            var go = new[] { (1, 0), (-1, 0), (0, 1), (0, -1) }
                .Where(d => i + d.Item1 >= 0 && j + d.Item2 >= 0 && i + d.Item1 < N && j + d.Item2 < K && !seen[i + d.Item1, j + d.Item2])
                .ToList();
            if (go.Count == 0)
            {
                stack.Pop();
                continue;
            }
            var (dx, dy) = go[r.Next(go.Count)];
            int a = i + dx,
                b = j + dy;
            seen[a, b] = true;
            m.Fill(Math.Min(X(i), X(a)), Math.Min(Y(j), Y(b)), Math.Max(X(i), X(a)) + 1, Math.Max(Y(j), Y(b)) + 1, 'F');
            stack.Push((a, b));
        }
        // y unos cuantos atajos
        for (int t = 0; t < 100; t++)
        {
            int i = r.Next(N - 1),
                j = r.Next(K - 1);
            if (r.Next(2) == 0)
                m.Fill(X(i), Y(j), X(i + 1) + 1, Y(j) + 1, 'F');
            else
                m.Fill(X(i), Y(j), X(i) + 1, Y(j + 1) + 1, 'F');
        }
        m.Fill(32, 21, 51, 40, 'p');
        z.Room('f', -72, 1500, Ash, Flag, Sky, 9);
        Disc(m, 41.5, 30.5, 5.6, 5.6, 'f', "p");
        m.Flood(34, 23, 49, 38, -14);
        z.Room('c', 160, 1500, Ash, Flag, Sky, 8);
        m.Fill(41, 30, 42, 31, 'c');
        m.Fill(8, 6, 29, 23, 'F');
        Hut(z, 10, 8, 18, 14, 2, 'h', Sand, Flag, "@garden");
        m.Fill(55, 40, 78, 57, 'F');
        Hut(z, 57, 42, 20, 14, 0, 'i', Ash, Planks, "@music", 768);
        m.Fill(5, 30, 7, 31, 'F');
        m.Fill(75, 30, 78, 31, 'F');
        m.Fill(30, 30, 32, 31, 'F');
        m.Fill(51, 30, 53, 31, 'F');
        m.Fill(41, 19, 42, 21, 'F');
        m.Fill(41, 40, 42, 42, 'F');
        z.ChestRooms = "ihF";
        return z;
    }

    /// <summary>
    /// Una abadía en ruinas: la nave sin techo con sus columnas rotas, el claustro hundido, tumbas, dos panteones y un estanque
    /// entre árboles.
    /// </summary>
    public static Zone Ruins(int seed)
    {
        var z = Open(Abbey, 78, 58, seed, Grass, 28, 28, "TREE*16 CROSS*16 WEEDS*36 BONEPILE*6 STATUE*3 ORE*6");
        var m = z.M;
        var r = z.Rng;
        z.Room('n', 0, 1500, Ash, Flag, Sky, 10, "STATUE*3 PEW*5 ALTAR CANDLES*5 WEEDS*10 ORE*8 BONEPILE*2");
        z.Room('p', 0, 1500, Moss, Mud, Sky, 11, "WEEDS*5");
        m.Fill(6, 28, 71, 29, 'p');
        char Wall() => m.Def(600 + r.Next(6) * 90, 1500, Moss, Flag, Sky, 10, sky: true);
        char Stone() => m.Def(192 + r.Next(2) * 64, 1500, Ash, Flag, Sky, 10, sky: true);
        void Ruin(int x0, int y0, int x1, int y1, int holes)
        {
            var c = new List<(int x, int y)>();
            for (int x = x0; x <= x1; x++)
            {
                c.Add((x, y0));
                c.Add((x, y1));
            }
            for (int y = y0 + 1; y < y1; y++)
            {
                c.Add((x0, y));
                c.Add((x1, y));
            }
            foreach (var (x, y) in c)
                m.Cells[x, y] = Wall();
            for (; holes > 0; holes--)
            {
                var (x, y) = c[r.Next(c.Count)];
                for (int b = -1; b <= 1; b++)
                for (int a = -1; a <= 1; a++)
                    if (c.Contains((x + a, y + b)))
                        m.Cells[x + a, y + b] = 'n';
            }
        }
        m.Fill(24, 17, 55, 38, 'n');
        Ruin(24, 17, 55, 38, 9);
        m.Fill(23, 27, 25, 30, 'n');
        m.Fill(54, 27, 56, 30, 'n');
        m.Fill(38, 16, 41, 18, 'n');
        m.Fill(38, 37, 41, 39, 'n');
        for (int x = 29; x <= 51; x += 4)
            foreach (int y in new[] { 22, 33 })
                m.Fill(x, y, x, y, r.Next(4) == 0 ? Stone() : Wall());
        m.Fill(28, 41, 50, 51, 'n');
        Ruin(28, 41, 50, 51, 7);
        m.Fill(38, 40, 41, 42, 'n');
        z.Room('c', -256, 1500, Moss, Grass, Sky, 12, "WEEDS*6 STATUE URN*3");
        m.Fill(33, 44, 45, 49, 'c');
        m.Stairs(33, 44, 35, 49, -1, 0, -256, 64, f => 1500, Moss, Flag, Sky, 11, sky: true);
        foreach (int y in new[] { 9, 13 })
            for (int x = 26; x <= 52; x += 3)
                if (r.Next(5) > 0 && (x < 37 || x > 42))
                    m.Fill(x, y, x, y, Stone());
        foreach (int y in new[] { 34, 38, 42, 46 })
            for (int x = 8; x <= 20; x += 3)
                if (r.Next(5) > 0)
                    m.Fill(x, y, x, y, Stone());
        z.Room('l', -700, 1500, Moss, Mud, Sky, 13);
        Disc(m, 64, 43, 7, 6, 'l', "F");
        m.Flood(54, 36, 72, 50, -12);
        Knoll(m, 65, 24.5, 4.5, 1500, "F");
        Hut(z, 7, 6, 16, 17, 2, 'h', Bone, Flag, "@tomb");
        Hut(z, 56, 6, 17, 13, 2, 'i', Moss, Flag, "@scriptorium");
        z.ChestRooms = "hcin";
        z.Fish = 3;
        return z;
    }

    /// <summary>
    /// Terrazas almenadas a distintas alturas sobre un foso hondo, unidas por pasarelas, con sus torreones. Quien se cae sale por
    /// las escaleras del agua.
    /// </summary>
    public static Zone Ramparts(int seed)
    {
        const int Top = 1900;
        var z = new Zone(Moat, 78, 54, seed);
        var m = z.M;
        z.Room('o', -1500, Top, Moss, Mud, Sky, 13);
        z.Room('1', 260, Top, Hill, Grass, Sky, 13);
        m.Fill(1, 1, 76, 52, '1');
        m.Fill(3, 3, 74, 50, 'o');
        m.Flood(1, 1, 76, 52, -900);
        z.Room('a', 0, Top, Ash, Flag, Sky, 9, "CRATE*3 ARMS WEEDS*3 DUMMY*2 CART");
        z.Room('b', 256, Top, Ash, Flag, Sky, 9, "CRATE*2 WEEDS*3 DUMMY SACKS");
        z.Room('c', 0, Top, Ash, Flag, Sky, 9, "CRATE*3 CART WEEDS*4 HAY*2");
        z.Room('d', 256, Top, Ash, Flag, Sky, 9, "CRATE*3 WEEDS*3 DUMMY*2 STATUE*2");
        z.Room('e', 512, Top, Ash, Flag, Sky, 8, "STATUE URN*2");
        z.Room('B', 0, Top, Ash, Planks, Sky, 9);
        z.Room('C', 256, Top, Ash, Planks, Sky, 9);
        m.Fill(4, 18, 22, 38, 'a');
        m.Fill(29, 4, 49, 19, 'b');
        m.Fill(29, 32, 51, 48, 'c');
        m.Fill(58, 14, 73, 40, 'd');
        m.Fill(34, 22, 44, 26, 'e');
        m.Stairs(19, 16, 20, 17, 0, -1, 0, 64, f => Top, Ash, Planks, Sky, 9, sky: true);
        m.Fill(19, 14, 20, 15, m.Def(192, Top, Ash, Planks, Sky, 9, sky: true));
        m.Fill(21, 14, 28, 15, 'C');
        m.Fill(23, 34, 28, 35, 'B');
        m.Fill(50, 16, 57, 17, 'C');
        m.Stairs(52, 36, 55, 37, 1, 0, 0, 64, f => Top, Ash, Planks, Sky, 9, sky: true);
        m.Fill(56, 36, 57, 37, 'C');
        // la escalera al torreón de en medio arranca dentro de la terraza del sur
        m.Stairs(38, 27, 39, 34, 0, -1, 0, 64, f => Top, Ash, Planks, Sky, 9, sky: true);
        // las pasarelas parten el foso en tres: cada trozo tiene su escalera para salir del agua
        char Tread(int f) => m.Def(f, Top, Moss, Flag, Sky, 11, sky: true);
        foreach (bool north in new[] { false, true })
        {
            int Y(int a) => north ? 56 - a : a;
            void Put(int x0, int y0, int x1, int y1, int f) => m.Fill(x0, Math.Min(Y(y0), Y(y1)), x1, Math.Max(Y(y0), Y(y1)), Tread(f));
            for (int i = 0; i < 12; i++)
                Put(19 - i, 43, 19 - i, 44, -896 + 64 * i);
            Put(6, 43, 7, 44, -128);
            Put(6, 41, 7, 42, -64);
            Put(6, 39, 7, 40, -16);
        }
        m.Fill(23, 18, 24, 18, Tread(-16));
        for (int i = 1; i <= 14; i++)
            m.Fill(23, 18 + i, 24, 18 + i, Tread(-64 * i));
        Hut(z, 31, 6, 17, 11, 2, 'h', Ash, Planks, "@council");
        Hut(z, 32, 38, 18, 9, 0, 'i', Ash, Flag, "@armory");
        Hut(z, 60, 19, 13, 14, 3, 'j', Ash, Planks, "@library");
        foreach (char k in "hj")
            m.Room(m.Rooms[k] with { Floor = 256, Ceil = 896 });
        Raise(31, 6, 47, 16);
        Raise(60, 19, 72, 32);
        void Raise(int x0, int y0, int x1, int y1)
        {
            for (int y = y0; y <= y1; y++)
            for (int x = x0; x <= x1; x++)
            {
                char c = m.Cells[x, y];
                if (c >= 256)
                {
                    var d = m.Rooms[c];
                    m.Cells[x, y] = m.Def(256, 896, d.Wall, d.FloorTex, d.CeilTex, d.Shade, d.Kind);
                }
            }
        }
        z.Room('v', 0, 640, Ash, Flag, Vault, 7);
        z.Room('w', 256, 896, Ash, Flag, Vault, 7);
        m.Fill(0, 25, 3, 30, '#');
        m.Fill(0, 27, 3, 28, 'v');
        m.Fill(74, 32, 77, 37, '#');
        m.Fill(74, 34, 77, 35, 'w');
        z.In = new(0, 27, -1, 0);
        z.Out = new(77, 34, 1, 0);
        // almenas donde la terraza da al agua
        var edge = new List<(int x, int y, int f)>();
        for (int y = 1; y < 53; y++)
        for (int x = 1; x < 77; x++)
            if (
                "abcde".Contains(m.Cells[x, y])
                && new[] { (1, 0), (-1, 0), (0, 1), (0, -1) }.Any(d => m.Cells[x + d.Item1, y + d.Item2] == 'o')
            )
                edge.Add((x, y, m.Rooms[m.Cells[x, y]].Floor));
        foreach (var (x, y, f) in edge)
            m.Crenel(x, y, x, y, f, 9, skyCeil: Top);
        z.ChestRooms = "ejhi";
        z.Fish = 6;
        return z;
    }

    /// <summary>Una cantera a cielo abierto: cuatro escalones enormes, con sus rampas, hasta la laguna del fondo.</summary>
    public static Zone Pit(int seed)
    {
        const int Top = 1700;
        var z = new Zone(Quarry, 76, 56, seed);
        var m = z.M;
        string[] what =
        {
            "CART*3 ORE*8 WEEDS*12 CRATE*4 TREE*4 TOOLS*2 SACKS*2",
            "ORE*8 WEEDS*8 CART*2 STALAG*3",
            "ORE*8 WEEDS*6 CRATE*2 STALAG*2",
            "ORE*8 MUSH*6 STALAG*3 BONEPILE*3",
        };
        var at = new[] { (2, 2, 73, 53), (19, 8, 68, 48), (25, 13, 62, 43), (31, 18, 56, 38) };
        for (int i = 0; i < 4; i++)
        {
            char k = (char)('0' + i);
            z.Room(k, -256 * i, Top, Cave, i == 3 ? Mud : Dirt, Sky, 11 + i, what[i]);
            var (a, b, c, d) = at[i];
            m.Fill(a, b, c, d, k);
        }
        void Ramp(int x0, int y0, int x1, int y1, int dx, int dy, int low) =>
            m.Stairs(x0, y0, x1, y1, dx, dy, low, 64, f => Top, Cave, Dirt, Sky, 12, sky: true);
        Ramp(19, 26, 21, 29, -1, 0, -256);
        Ramp(52, 8, 55, 10, 0, -1, -256);
        Ramp(41, 41, 44, 43, 0, 1, -512);
        Ramp(25, 17, 27, 20, -1, 0, -512);
        Ramp(54, 24, 56, 27, 1, 0, -768);
        Ramp(35, 18, 38, 20, 0, -1, -768);
        z.Room('l', -2000, Top, Cave, Mud, Sky, 14);
        Disc(m, 44, 29, 8, 6, 'l', "3");
        m.Flood(33, 21, 53, 37, -780);
        Hut(z, 3, 5, 15, 14, 1, 'h', Brick, Planks, "@dormitory");
        Hut(z, 3, 35, 15, 17, 1, 'i', Brick, Flag, "@forge");
        z.Room('v', 0, 640, Cave, Dirt, Beams, 9);
        m.Fill(0, 26, 1, 27, 'v');
        m.Fill(74, 26, 75, 27, 'v');
        z.In = new(0, 26, -1, 0);
        z.Out = new(75, 26, 1, 0);
        z.ChestRooms = "3ih2";
        z.Fish = 5;
        return z;
    }

    // ------------------------------------------------------------------ bajo tierra
    /// <summary>Cavernas naturales: suelo a escalones, estalagmitas y lagos en las hondonadas.</summary>
    public static Zone Caves(int seed)
    {
        const int Wd = 74,
            Hg = 54;
        var z = new Zone(Cavern, Wd, Hg, seed);
        var m = z.M;
        var r = z.Rng;
        var open = new bool[Wd, Hg];
        for (int y = 2; y < Hg - 2; y++)
        for (int x = 2; x < Wd - 2; x++)
            open[x, y] = r.NextDouble() < 0.57;
        void Dig(double x, double y, double q)
        {
            for (int b = 2; b < Hg - 2; b++)
            for (int a = 2; a < Wd - 2; a++)
                if ((a - x) * (a - x) + (b - y) * (b - y) <= q * q)
                    open[a, b] = true;
        }
        for (int pass = 0; pass < 5; pass++)
        {
            var n = new bool[Wd, Hg];
            for (int y = 2; y < Hg - 2; y++)
            for (int x = 2; x < Wd - 2; x++)
            {
                int c = 0;
                for (int b = -1; b <= 1; b++)
                for (int a = -1; a <= 1; a++)
                    if (open[x + a, y + b])
                        c++;
                n[x, y] = c >= 5;
            }
            open = n;
        }
        // un camino seguro de lado a lado
        double wy = 26;
        for (double x = 2; x < Wd - 2; x += 0.5)
        {
            wy += (r.NextDouble() - 0.5) * 2.4 + (26 - wy) * 0.02;
            if (x > Wd - 12)
                wy += (26.5 - wy) * 0.2;
            Dig(x, Math.Clamp(wy, 6, Hg - 7), 2.3);
        }
        for (int i = 0; i < 5; i++)
            Dig(10 + r.Next(54), 8 + r.Next(38), 4 + r.Next(4));
        for (int x = 0; x < 3; x++)
        for (int y = 26; y < 28; y++)
        {
            open[x, y] = true;
            open[Wd - 1 - x, y] = true;
        }
        var keep = new bool[Wd, Hg];
        var q0 = new Queue<(int x, int y)>();
        q0.Enqueue((0, 26));
        keep[0, 26] = true;
        while (q0.Count > 0)
        {
            var (x, y) = q0.Dequeue();
            foreach (var (dx, dy) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) })
            {
                int a = x + dx,
                    b = y + dy;
                if (a < 0 || b < 0 || a >= Wd || b >= Hg || keep[a, b] || !open[a, b])
                    continue;
                keep[a, b] = true;
                q0.Enqueue((a, b));
            }
        }
        // alturas: un ruido suave, en escalones de 64, sin saltos de más de uno entre celdas vecinas
        var g = new double[14, 11];
        for (int i = 0; i < 14; i++)
        for (int j = 0; j < 11; j++)
            g[i, j] = r.NextDouble();
        var h = new int[Wd, Hg];
        for (int y = 0; y < Hg; y++)
        for (int x = 0; x < Wd; x++)
        {
            double u = x / 6.0,
                v = y / 6.0;
            int i = (int)u,
                j = (int)v;
            double a = u - i,
                b = v - j;
            a = a * a * (3 - 2 * a);
            b = b * b * (3 - 2 * b);
            h[x, y] = (int)
                Math.Round(
                    ((g[i, j] * (1 - a) + g[i + 1, j] * a) * (1 - b) + (g[i, j + 1] * (1 - a) + g[i + 1, j + 1] * a) * b - 0.5) * 11
                );
            if (x < 4 || x > Wd - 5)
                h[x, y] = Math.Clamp(h[x, y], -1, 1);
        }
        for (bool more = true; more; )
        {
            more = false;
            for (int y = 1; y < Hg - 1; y++)
            for (int x = 1; x < Wd - 1; x++)
                foreach (var (dx, dy) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) })
                    if (h[x, y] > h[x + dx, y + dy] + 1)
                    {
                        h[x, y] = h[x + dx, y + dy] + 1;
                        more = true;
                    }
        }
        h[0, 26] = h[0, 27] = h[1, 26];
        h[1, 27] = h[1, 26];
        h[Wd - 1, 26] = h[Wd - 1, 27] = h[Wd - 2, 26];
        h[Wd - 2, 27] = h[Wd - 2, 26];
        z.Room('l', -1100, 1280, Cave, Mud, Vault, 14);
        for (int y = 0; y < Hg; y++)
        for (int x = 0; x < Wd; x++)
            if (keep[x, y])
            {
                int f = h[x, y];
                if (f <= -3)
                    m.Cells[x, y] = 'l';
                else
                {
                    char k = (char)('A' + f + 3);
                    z.M.Room(new(k, f * 64, 1280, Cave, f < 0 ? Mud : Dirt, Vault, 12));
                    m.Cells[x, y] = k;
                }
            }
        foreach (char k in m.Rooms.Keys.Where(k => k != 'l').ToList())
            z.Room(k, m.Rooms[k].Floor, 1280, Cave, m.Rooms[k].FloorTex, Vault, 12, "MUSH*2 STALAG ORE BONEPILE");
        m.Flood(0, 0, Wd - 1, Hg - 1, -140);
        z.In = new(0, 26, -1, 0);
        z.Out = new(Wd - 1, 26, 1, 0);
        z.Fish = 6;
        z.TorchGap = 9;
        return z;
    }

    /// <summary>Veinte criptas unidas por pasadizos: osarios, capillas, panteones, pozos inundados y fosas.</summary>
    public static Zone Vaults(int seed)
    {
        const int Nx = 5,
            Ny = 4;
        var z = new Zone(Crypts, 94, 68, seed);
        var m = z.M;
        var r = z.Rng;
        z.Room('C', 0, 640, Bone, Flag, Vault, 11, "NICHE*4 BONEPILE*3 URN*3 CANDLES*2");
        Suite(z, 'o', "ossuary", 0, 704, 12);
        Suite(z, 'a', "chapel", 0, 960, 9);
        Suite(z, 't', "tomb", 0, 768, 10);
        Suite(z, 's', "sarcophagi", 0, 768, 10);
        Suite(z, 'l', "lab", 0, 704, 11);
        Suite(z, 'y', "treasury", 0, 704, 10);
        Suite(z, 'w', "scriptorium", 0, 704, 10);
        Suite(z, 'n', "cellar", 0, 704, 12);
        Suite(z, 'r', "torture", 0, 704, 12);
        z.Room('p', 0, 768, RubM, Flag, Vault, 12, "URN*4 MUSH*5 NICHE*2");
        z.Room('q', -420, 768, RubM, Mud, Vault, 14);
        z.Room('j', 0, 704, Rub, Dirt, Vault, 13, "PRISONER*2 CHAINS*2 STAIN*2 BONEPILE CAGE");
        var box = new (int x0, int y0, int x1, int y1)[Nx, Ny];
        var kinds = new List<char>("ooattsslywnrppjjoasj");
        Shuffle(r, kinds);
        int Cx(int i) => 9 + i * 19;
        int Cy(int j) => 8 + j * 17;
        for (int i = 0; i < Nx; i++)
        for (int j = 0; j < Ny; j++)
        {
            int a = 5 + r.Next(3),
                b = 4 + r.Next(3),
                c = 5 + r.Next(3),
                d = 5 + r.Next(2);
            box[i, j] = (Cx(i) - a, Cy(j) - b, Cx(i) + c, Cy(j) + d);
        }
        var link = new HashSet<(int, int, bool)>();
        var seen = new HashSet<(int, int)> { (0, 1) };
        while (seen.Count < Nx * Ny)
        {
            var (i, j) = seen.ElementAt(r.Next(seen.Count));
            var (dx, dy) = new[] { (1, 0), (-1, 0), (0, 1), (0, -1) }[r.Next(4)];
            int a = i + dx,
                b = j + dy;
            if (a < 0 || b < 0 || a >= Nx || b >= Ny || !seen.Add((a, b)))
                continue;
            link.Add((Math.Min(i, a), Math.Min(j, b), dx != 0));
        }
        for (int t = 0; t < 9; t++)
        {
            int i = r.Next(Nx - 1),
                j = r.Next(Ny - 1);
            link.Add((i, j, r.Next(2) == 0));
        }
        foreach (var (i, j, flat) in link)
            if (flat)
                m.Fill(Cx(i), Cy(j), Cx(i + 1), Cy(j) + 1, 'C');
            else
                m.Fill(Cx(i), Cy(j), Cx(i) + 1, Cy(j + 1), 'C');
        for (int i = 0; i < Nx; i++)
        for (int j = 0; j < Ny; j++)
        {
            var (x0, y0, x1, y1) = box[i, j];
            char k = kinds[i * Ny + j];
            m.Fill(x0, y0, x1, y1, k);
            if (k == 'p')
                m.Fill(x0 + 2, y0 + 2, x1 - 2, y1 - 2, 'q');
        }
        foreach (var (i, j, flat) in link) // una puerta en algunos pasos
        {
            if (r.Next(2) == 0)
                continue;
            if (flat)
            {
                int x = box[i, j].x1 + 1;
                if (x < box[i + 1, j].x0)
                    z.Door(x, Cy(j), x, Cy(j) + 1);
            }
            else
            {
                int y = box[i, j].y1 + 1;
                if (y < box[i, j + 1].y0)
                    z.Door(Cx(i), y, Cx(i) + 1, y);
            }
        }
        m.Fill(0, Cy(1), box[0, 1].x0 - 1, Cy(1) + 1, 'C');
        m.Fill(box[4, 2].x1 + 1, Cy(2), 93, Cy(2) + 1, 'C');
        z.In = new(0, Cy(1), -1, 0);
        z.Out = new(93, Cy(2), 1, 0);
        m.Flood(0, 0, 93, 67, -12);
        z.ChestRooms = "yatsjo";
        return z;
    }
}

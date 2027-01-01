namespace Forge;

/// <summary>Los ocho niveles: qué zonas lleva cada uno, en qué orden, y qué hay en ellas.</summary>
public static class Huge
{
    public static readonly (string file, Func<GridMap> make)[] All =
    {
        ("MAZMORRA", () =>
            Compose.Level(
                1,
                new[] { 2, 1, 1, 2 },
                Dos("MAZMORRA"),
                With(Zones.Sewers(11), "gghhgghhjjgglh", "mmmkaaBCCs3"),
                With(Zones.Hamlet(12), "gghhhjjjhhgglloh", "mmmkkaaBBCTx"),
                With(Zones.House(13, Zones.Barracks), "gghhjjgghhjjlloohj", "mmmkaBBCCRsT")
            )
        ),
        ("PATIO", () =>
            Compose.Level(
                2,
                new[] { 1, 2, 1, 2 },
                With(Zones.Shaft(21, true), "gghhhjjllg", "mmkaBCs35"),
                Dos("PATIO"),
                With(Zones.Sewers(22, "WALL_RUBBLE"), "gghhjjjllgghoh", "mmmkaBBCCRe"),
                With(Zones.House(23, Zones.Mansion), "hhhjjjgglloohhjjqh", "mmmkkaBBCCRTsx")
            )
        ),
        ("TORRE", () =>
            Compose.Level(
                3,
                new[] { 2, 1, 1, 2 },
                Dos("TORRE"),
                With(Zones.Ramparts(31), "hhhjjllllohhgj", "mmmkaBBCRRTe"),
                With(Zones.Shaft(32, false, "WALL_RUBBLE", 48), "hhjjjlloohg", "mmmkBBCRsx"),
                With(Zones.House(33, Zones.Palace), "hhhjjjjlloooqhhjjg", "mmmmkBBCCRRTes")
            )
        ),
        ("MURALLA", () =>
            Compose.Level(
                4,
                new[] { 1, 2, 1, 2 },
                With(Zones.Sewers(41), "ghhjjjllgghoh", "mmmkaBBCCR6"),
                Dos("MURALLA"),
                With(Zones.Hamlet(42), "hhhjjjllloohhjjgg", "mmmkkaBBCCTRe"),
                With(Zones.Shaft(43, false, "WALL_ASHLAR_MOSS", 46), "hhjjjlllooqh", "mmmkBBCCRRsxe")
            )
        ),
        ("CATACUMB", () =>
            Compose.Level(
                5,
                new[] { 1, 1, 2, 1, 1 },
                Dos("CATACUMB"),
                With(Zones.Sewers(51, "WALL_BONES"), "gghhjjjllgghooh", "mmmkaBBCCRe"),
                With(Zones.Ruins(52), "hhhjjjlllooohhggjj", "mmmkkaBBCCRTe7"),
                With(Zones.Shaft(53, true, "WALL_ASHLAR_MOSS"), "hhjjllloog", "mmmkBCRsx"),
                With(Zones.Vaults(54), "gghhjjjjlllooqhh", "mmmkkBBCCRTes")
            )
        ),
        ("CEMENTER", () =>
            Compose.Level(
                6,
                new[] { 1, 2, 1, 1, 1 },
                With(Zones.Ruins(61), "gghhhjjjllohhgg", "mmmkaaBBCCR6"),
                Dos("CEMENTER"),
                With(Zones.Vaults(62), "gghhjjjjlllooqhh", "mmmkkBBCCRTes"),
                With(Zones.House(63, Zones.Monastery), "hhhjjjjllooohhggq", "mmmkBBCCRRTx"),
                With(Zones.Shaft(64, false, "WALL_RUBBLE_MOSS", 48), "hhjjjllooqqh", "mmmkBBCRRses")
            )
        ),
        ("MINAS", () =>
            Compose.Level(
                7,
                new[] { 1, 2, 1, 1, 1 },
                With(Zones.Pit(71), "hhhjjjllloohhjgg", "mmmkaaBBCCR46"),
                Dos("MINAS"),
                With(Zones.Caves(72), "gghhjjjjllloooqhh", "mmmkkBBCCRRTe"),
                With(Zones.Sewers(73, "WALL_RUBBLE"), "hhjjjjlllooqgg", "mmmkBBCCRes"),
                With(Zones.Shaft(74, false, "WALL_BRICK", 48), "hhjjjlllooqq", "mmmkBBCRRxes")
            )
        ),
        ("SENOR", () =>
            Compose.Level(
                8,
                new[] { 1, 1, 1, 1, 2 },
                With(Zones.Maze(81), "hhhjjjlllooohhjj", "mmmkkaBBCCRT68"),
                With(Zones.Sewers(82, "WALL_ASHLAR"), "hhjjjjlllooqhh", "mmmkBBCCRRe"),
                With(Zones.Shaft(83, false, "WALL_SAND", 48), "hhjjjlllooqq", "mmmkBBCRRxes"),
                With(Zones.House(84, Zones.Palace), "hhhjjjjllllooooqqhj", "mmmmkkBBCCRRTTees"),
                Dos("SENOR")
            )
        ),
    };

    static Zone With(Zone z, string foes, string loot)
    {
        z.Foes = foes;
        z.Loot = loot;
        return z;
    }

    /// <summary>Un mapa del juego de MS-DOS como una zona más: se le abre un paso de entrada y otro desde su antigua salida.</summary>
    static Zone Dos(string file)
    {
        var (id, m) = file switch
        {
            "MAZMORRA" => (Zones.Dungeon, Levels.Mazmorras()),
            "PATIO" => (Zones.Yard, Levels.Patio()),
            "TORRE" => (Zones.Keep, Levels.Torre()),
            "MURALLA" => (Zones.Walls, Levels.Murallas()),
            "CATACUMB" => (Zones.Ossuary, Levels.Catacumbas()),
            "CEMENTER" => (Zones.Graves, Levels.Cementerio()),
            "MINAS" => (Zones.Mine, Levels.Minas()),
            _ => (Zones.Throne, Levels.Senor()),
        };
        var z = new Zone(id, m, 1)
        {
            Ready = true,
            Plan = Furnisher.Plans[file],
            Final = file == "SENOR",
        };
        void Open(int x0, int y0, int x1, int y1, char c) => m.Fill(x0, y0, x1, y1, c);
        switch (file)
        {
            case "MAZMORRA":
                Open(23, 0, 24, 0, 'E');
                z.Out = new(23, 0, 0, -1);
                z.In = new(23, 0, 0, -1);
                break;
            case "PATIO":
                Open(83, 21, 83, 22, 'E');
                z.Out = new(83, 21, 1, 0);
                Open(0, 29, 0, 30, 'P');
                z.In = new(0, 29, -1, 0);
                break;
            case "TORRE":
                Open(33, 0, 34, 5, 'E');
                z.Out = new(33, 0, 0, -1);
                z.In = new(33, 0, 0, -1);
                break;
            case "MURALLA":
                Open(23, 39, 24, 39, 'E');
                z.Out = new(23, 39, 0, 1);
                Open(0, 14, 2, 15, 'W');
                z.In = new(0, 14, -1, 0);
                break;
            case "CATACUMB":
                Open(79, 37, 79, 38, 'E');
                z.Out = new(79, 37, 1, 0);
                z.In = new(79, 37, 1, 0);
                break;
            case "CEMENTER":
                Open(41, 57, 42, 57, 'E');
                z.Out = new(41, 57, 0, 1);
                Open(0, 27, 0, 28, 'p');
                z.In = new(0, 27, -1, 0);
                break;
            case "MINAS":
                Open(71, 46, 72, 49, 'E');
                z.Out = new(71, 49, 0, 1);
                Open(0, 23, 1, 24, 'G');
                z.In = new(0, 23, -1, 0);
                break;
            default:
                Open(41, 58, 42, 59, 'A');
                z.In = new(41, 59, 0, 1);
                z.Out = new(41, 1, 0, -1);
                break;
        }
        return z;
    }
}

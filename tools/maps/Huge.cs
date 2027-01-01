namespace Forge;

/// <summary>Los ocho niveles: qué zonas lleva cada uno, en qué orden, y qué hay en ellas.</summary>
public static class Huge
{
    // ninguna zona sale en dos niveles: cada uno tiene sus propios lugares
    public static readonly (string file, Func<GridMap> make)[] All =
    {
        ("MAZMORRA", () =>
            Compose.Level(
                1,
                2,
                "WALL_RUBBLE",
                "FLOOR_FLAG",
                new[] { 2, 1, 1, 2 },
                Dos("MAZMORRA"),
                With(Zones.Sewers(11), "gghhgghhjjgglh", "mmmkaaBCCs3"),
                With(Zones.Coil(12), "gghhhjjhhggl", "mmmkkaaBBCTx"),
                With(Zones.Petals(13), "gghhjjgghhjjlloohj", "mmmkaBBCCRsT")
            )
        ),
        ("PATIO", () =>
            Compose.Level(
                2,
                3,
                "WALL_ASHLAR_MOSS",
                "FLOOR_DIRT",
                new[] { 1, 2, 1, 2 },
                With(Zones.Woods(21), "gghhhjjllghhjj", "mmkaaBCs35"),
                Dos("PATIO"),
                With(Zones.Ring(22), "gghhjjjllgghohjj", "mmmkaBBCCRe"),
                With(Zones.House(23, Zones.Mansion), "hhhjjjgglloohhjjqh", "mmmkkaBBCCRTsx")
            )
        ),
        ("TORRE", () =>
            Compose.Level(
                3,
                2,
                "WALL_ASHLAR",
                "FLOOR_FLAG",
                new[] { 2, 1, 1, 2 },
                Dos("TORRE"),
                With(Zones.Ramparts(31), "hhhjjllllohhgj", "mmmkaBBCRRTe"),
                With(
                    Zones.Shaft(32, "store council dormitory lab weaving treasury", false, "WALL_RUBBLE", 48),
                    "hhjjjlloohg",
                    "mmmkBBCRsx"
                ),
                With(Zones.Stacks(33), "hhhjjjjlloooqhhjjg", "mmmmkBBCCRRTes")
            )
        ),
        ("MURALLA", () =>
            Compose.Level(
                4,
                3,
                "WALL_BRICK",
                "FLOOR_FLAG",
                new[] { 1, 2, 1, 2 },
                With(Zones.Docks(41), "ghhjjjllgghohjj", "mmmkaBBCCR6"),
                Dos("MURALLA"),
                With(Zones.Span(42), "hhhjjjlllooqhj", "mmmkBBCCRRsxe"),
                With(Zones.Hamlet(43), "hhhjjjllloohhjjgg", "mmmkkaBBCCTRe")
            )
        ),
        ("CATACUMB", () =>
            Compose.Level(
                5,
                2,
                "WALL_BONES",
                "FLOOR_FLAG",
                new[] { 1, 2, 1, 2 },
                Dos("CATACUMB"),
                With(Zones.Columns(51), "gghhjjjllgghooh", "mmmkaBBCCRe"),
                With(Zones.Vaults(52), "gghhjjjjlllooqhh", "mmmkkBBCCRTes"),
                With(Zones.Steps(53), "hhhjjjlllooohhggjj", "mmmkkaBBCCRTe7")
            )
        ),
        ("CEMENTER", () =>
            Compose.Level(
                6,
                3,
                "WALL_ASHLAR_MOSS",
                "FLOOR_DIRT",
                new[] { 1, 2, 1, 2 },
                With(Zones.Marsh(61), "gghhhjjjllohhgg", "mmmkaaBBCCR6"),
                Dos("CEMENTER"),
                With(Zones.Ruins(62), "gghhjjjjlllooqhh", "mmmkkBBCCRTes"),
                With(Zones.Cross(63), "hhhjjjjllooohhggq", "mmmkBBCCRRTxe")
            )
        ),
        ("MINAS", () =>
            Compose.Level(
                7,
                2,
                "WALL_CAVE",
                "FLOOR_DIRT",
                new[] { 1, 2, 1, 2 },
                With(Zones.Pit(71), "hhhjjjllloohhjgg", "mmmkaaBBCCR46"),
                Dos("MINAS"),
                With(Zones.Caves(72), "gghhjjjjllloooqhh", "mmmkkBBCCRRTe"),
                With(Zones.Smelters(73), "hhjjjjlllooqqgghj", "mmmkBBCCRRxes")
            )
        ),
        ("SENOR", () =>
            Compose.Level(
                8,
                3,
                "WALL_SAND",
                "FLOOR_FLAG",
                new[] { 1, 1, 2, 2 },
                With(Zones.Maze(81), "hhhjjjlllooohhjj", "mmmkkaBBCCRT68"),
                With(Zones.Board(82), "hhhjjjjllllooqqhhjj", "mmmmkkBBCCRRe"),
                With(Zones.Diamond(83), "hhhjjjjlllooooqqhj", "mmmmkkBBCCRRTTxes"),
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
        Port In,
            Out;
        void Open(int x0, int y0, int x1, int y1, char c) => m.Fill(x0, y0, x1, y1, c);
        switch (file)
        {
            case "MAZMORRA":
                Open(23, 0, 24, 0, 'E');
                Out = new(23, 0, 0, -1);
                In = new(23, 0, 0, -1);
                break;
            case "PATIO":
                Open(83, 21, 83, 22, 'E');
                Out = new(83, 21, 1, 0);
                Open(0, 29, 0, 30, 'P');
                In = new(0, 29, -1, 0);
                break;
            case "TORRE":
                Open(33, 0, 34, 5, 'E');
                Out = new(33, 0, 0, -1);
                In = new(33, 0, 0, -1);
                break;
            case "MURALLA":
                Open(23, 39, 24, 39, 'E');
                Out = new(23, 39, 0, 1);
                Open(0, 14, 2, 15, 'W');
                In = new(0, 14, -1, 0);
                break;
            case "CATACUMB":
                Open(79, 37, 79, 38, 'E');
                Out = new(79, 37, 1, 0);
                In = new(79, 37, 1, 0);
                break;
            case "CEMENTER":
                Open(41, 57, 42, 57, 'E');
                Out = new(41, 57, 0, 1);
                Open(0, 27, 0, 28, 'p');
                In = new(0, 27, -1, 0);
                break;
            case "MINAS":
                Open(71, 46, 72, 49, 'E');
                Out = new(71, 49, 0, 1);
                Open(0, 23, 1, 24, 'G');
                In = new(0, 23, -1, 0);
                break;
            default:
                Open(41, 58, 42, 59, 'A');
                In = new(41, 59, 0, 1);
                Out = new(41, 1, 0, -1);
                break;
        }
        // las salas pequeñas se ensanchan repitiendo filas y columnas que las cruzan
        var (cols, rows) = file switch
        {
            "MAZMORRA" => ("10*4 19*4 65*5", "12*3 30*3"),
            "PATIO" => ("10*3 34*4 48*3 72*3", "41*5"),
            "TORRE" => ("3*6 28*5 41*5 50*5", "13*4 23*3 39*4"),
            "MURALLA" => ("4*5 35*5 57*3", "23*2 26*4"),
            "CATACUMB" => ("4*3 38*3", "8*3"),
            "CEMENTER" => ("8*3 75*3", "8*3 46*3"),
            "MINAS" => ("76*4", "38*3 47*5"),
            _ => ("13*3 70*3", ""),
        };
        var (wider, move) = m.Stretch(cols, rows);
        (In.X, In.Y) = move(In.X, In.Y);
        (Out.X, Out.Y) = move(Out.X, Out.Y);
        return new Zone(id, wider, 1)
        {
            Ready = true,
            Plan = Furnisher.Plans[file],
            Final = file == "SENOR",
            In = In,
            Out = Out,
        };
    }
}

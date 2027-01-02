namespace Forge;

/// <summary>Los ocho niveles: qué zonas lleva cada uno, en qué orden, y qué hay en ellas.</summary>
public static class Huge
{
    // ninguna zona sale en dos niveles: cada uno tiene sus propios lugares
    public static readonly (string file, Func<GridMap> make)[] All =
    {
        ("DUNGEON", () =>
            Compose.Level(
                1,
                2,
                "WALL_RUBBLE",
                "FLOOR_FLAG",
                new[] { 2, 1, 1, 2 },
                Dos("DUNGEON"),
                With(Zones.Sewers(11), "gghhgghhjjgglh", "mmmkaaBCCs3"),
                With(Zones.Coil(12), "gghhhjjhhggl", "mmmkkaaBBCTx"),
                With(Zones.Petals(13), "gghhjjgghhjjlloohj", "mmmkaBBCCRsT")
            )
        ),
        ("YARD", () =>
            Compose.Level(
                2,
                3,
                "WALL_ASHLAR_MOSS",
                "FLOOR_DIRT",
                new[] { 1, 2, 1, 2 },
                With(Zones.Woods(21), "gghhhjjllghhjj", "mmkaaBCs35", 5),
                Dos("YARD"),
                With(Zones.Ring(22), "gghhjjjllgghohjj", "mmmkaBBCCRe"),
                With(Zones.House(23, Zones.Mansion), "hhhjjjgglloohhjjqh", "mmmkkaBBCCRTsx")
            )
        ),
        ("KEEP", () =>
            Compose.Level(
                3,
                2,
                "WALL_ASHLAR",
                "FLOOR_FLAG",
                new[] { 2, 1, 1, 2 },
                Dos("KEEP"),
                With(Zones.Ramparts(31), "hhhjjllllohhgj", "mmmkaBBCRRTe"),
                With(
                    Zones.Shaft(32, "store council dormitory lab weaving treasury", false, "WALL_RUBBLE", 48),
                    "hhjjjlloohg",
                    "mmmkBBCRsx"
                ),
                With(Zones.Stacks(33), "hhhjjjjlloooqhhjjg", "mmmmkBBCCRRTes")
            )
        ),
        ("WALLS", () =>
            Compose.Level(
                4,
                3,
                "WALL_BRICK",
                "FLOOR_FLAG",
                new[] { 1, 2, 1, 2 },
                With(Zones.Docks(41), "ghhjjjllgghohjj", "mmmkaBBCCR6"),
                Dos("WALLS"),
                With(Zones.Span(42), "hhhjjjlllooqhj", "mmmkBBCCRRsxe"),
                With(Zones.Hamlet(43), "hhhjjjllloohhjjgg", "mmmkkaBBCCTRe", 5)
            )
        ),
        ("CRYPTS", () =>
            Compose.Level(
                5,
                2,
                "WALL_BONES",
                "FLOOR_FLAG",
                new[] { 1, 2, 1, 2 },
                Dos("CRYPTS", 6),
                With(Zones.Columns(51), "gghhjjjllgghooh", "mmmkaBBCCRe"),
                With(Zones.Vaults(52), "gghhjjjjlllooqhh", "mmmkkBBCCRTes"),
                With(Zones.Steps(53), "hhhjjjlllooohhggjj", "mmmkkaBBCCRTe7")
            )
        ),
        ("GRAVES", () =>
            Compose.Level(
                6,
                3,
                "WALL_ASHLAR_MOSS",
                "FLOOR_DIRT",
                new[] { 1, 2, 1, 2 },
                With(Zones.Marsh(61), "gghhhjjjllohhgg", "mmmkaaBBCCR6", 8),
                Dos("GRAVES", 8),
                With(Zones.Ruins(62), "gghhjjjjlllooqhh", "mmmkkBBCCRTes", 7),
                With(Zones.Cross(63), "hhhjjjjllooohhggq", "mmmkBBCCRRTxe", 7)
            )
        ),
        ("MINES", () =>
            Compose.Level(
                7,
                2,
                "WALL_CAVE",
                "FLOOR_DIRT",
                new[] { 1, 2, 1, 2 },
                With(Zones.Pit(71), "hhhjjjllloohhjgg", "mmmkaaBBCCR46", 4),
                Dos("MINES"),
                With(Zones.Caves(72), "gghhjjjjllloooqhh", "mmmkkBBCCRRTe", 5),
                With(Zones.Smelters(73), "hhjjjjlllooqqgghj", "mmmkBBCCRRxes")
            )
        ),
        ("LORD", () =>
            Compose.Level(
                8,
                3,
                "WALL_SAND",
                "FLOOR_FLAG",
                new[] { 0, 0, 0, 0 }, // sin medallas: el portón lo abre la muerte del jefe
                With(Zones.Maze(81), "hhhjjjlllooohhjj", "mmmkkaBBCCRT68"),
                With(Zones.Board(82), "hhhjjjjllllooqqhhjj", "mmmmkkBBCCRRe"),
                With(Zones.Diamond(83), "hhhjjjjlllooooqqhj", "mmmmkkBBCCRRTTxes"),
                Dos("LORD")
            )
        ),
    };

    static Zone With(Zone z, string foes, string loot, int graves = 0)
    {
        z.Graves = graves;
        z.Foes = foes;
        z.Loot = loot;
        return z;
    }

    /// <summary>Un mapa del juego de MS-DOS como una zona más: se le abre un paso de entrada y otro desde su antigua salida.</summary>
    static Zone Dos(string file, int graves = 0)
    {
        var (id, m) = file switch
        {
            "DUNGEON" => (Zones.Dungeon, Levels.Mazmorras()),
            "YARD" => (Zones.Yard, Levels.Patio()),
            "KEEP" => (Zones.Keep, Levels.Torre()),
            "WALLS" => (Zones.Walls, Levels.Murallas()),
            "CRYPTS" => (Zones.Ossuary, Levels.Catacumbas()),
            "GRAVES" => (Zones.Graves, Levels.Cementerio()),
            "MINES" => (Zones.Mine, Levels.Minas()),
            _ => (Zones.Throne, Levels.Senor()),
        };
        Port In,
            Out;
        void Open(int x0, int y0, int x1, int y1, char c) => m.Fill(x0, y0, x1, y1, c);
        switch (file)
        {
            case "DUNGEON":
                Open(23, 0, 24, 0, 'E');
                Out = new(23, 0, 0, -1);
                In = new(23, 0, 0, -1);
                break;
            case "YARD":
                Open(83, 21, 83, 22, 'E');
                Out = new(83, 21, 1, 0);
                Open(0, 29, 0, 30, 'P');
                In = new(0, 29, -1, 0);
                break;
            case "KEEP":
                Open(33, 0, 34, 5, 'E');
                Out = new(33, 0, 0, -1);
                In = new(33, 0, 0, -1);
                break;
            case "WALLS":
                Open(23, 39, 24, 39, 'E');
                Out = new(23, 39, 0, 1);
                Open(0, 14, 2, 15, 'W');
                In = new(0, 14, -1, 0);
                break;
            case "CRYPTS":
                Open(79, 37, 79, 38, 'E');
                Out = new(79, 37, 1, 0);
                In = new(79, 37, 1, 0);
                break;
            case "GRAVES":
                Open(41, 57, 42, 57, 'E');
                Out = new(41, 57, 0, 1);
                Open(0, 27, 0, 28, 'p');
                In = new(0, 27, -1, 0);
                break;
            case "MINES":
                Open(71, 46, 72, 49, 'E');
                Out = new(71, 49, 0, 1);
                Open(0, 23, 1, 24, 'G');
                In = new(0, 23, -1, 0);
                break;
            default:
                Open(41, 58, 42, 59, 'A');
                In = new(41, 59, 0, 1);
                Out = new(41, 1, 0, -1);
                // se empieza en la sala de paso, ante la gran puerta cerrada: sin guardias, y con la capa y el doblador a los lados
                m.Objects.RemoveAll(o => o.Y is >= 38 and <= 43 && o.X is >= 20 and <= 63 && "ghjloq".Contains(o.Kind));
                m.Start = (41, 42, 1536);
                m.Put(40, 38, 'i');
                m.Put(43, 38, 'x');
                break;
        }
        // las salas pequeñas se ensanchan repitiendo filas y columnas que las cruzan
        var (cols, rows) = file switch
        {
            "DUNGEON" => ("10*4 19*4 65*5", "12*3 30*3"),
            "YARD" => ("10*3 34*4 48*3 72*3", "41*5"),
            "KEEP" => ("3*6 28*5 41*5 50*5", "13*4 23*3 39*4"),
            "WALLS" => ("4*5 35*5 57*3", "23*2 26*4"),
            "CRYPTS" => ("4*3 38*3", "8*3"),
            "GRAVES" => ("8*3 75*3", "8*3 46*3"),
            "MINES" => ("76*4", "38*3 47*5"),
            _ => ("13*3 70*3", ""),
        };
        var (wider, move) = m.Stretch(cols, rows);
        (In.X, In.Y) = move(In.X, In.Y);
        (Out.X, Out.Y) = move(Out.X, Out.Y);
        return new Zone(id, wider, 1)
        {
            Ready = true,
            Graves = graves,
            Plan = Furnisher.Plans[file],
            Final = file == "LORD",
            Begin = file == "LORD",
            In = In,
            Out = Out,
        };
    }
}

namespace Forge;

/// <summary>Por dónde se entra a una zona o se sale de ella: un paso de dos celdas en su borde, que mira hacia fuera (Dx, Dy).</summary>
public record struct Port(int X, int Y, int Dx, int Dy);

/// <summary>Un trozo de nivel con su ambiente: el trazado, las entradas y lo que hay que repartir por él.</summary>
public sealed class Zone
{
    public readonly GridMap M;
    public readonly Random Rng;
    public readonly int Id;
    public Port In,
        Out;
    public string ChestRooms = "",
        Foes = "",
        Loot = ""; // salas para las medallas, por orden; enemigos y objetos, uno por letra
    public int Graves; // zombis enterrados (Undead.cs)
    public int Fish,
        TorchGap = 8;
    public Action<Furnisher>? Plan;
    public bool Ready,
        Final, // Ready: ya trae lo suyo (los mapas del juego de DOS). Final: su portón y su salida son los del nivel
        Begin; // el nivel empieza aquí, y no en la primera zona
    readonly List<(char key, string what)> rooms = new();

    public Zone(int id, GridMap m, int seed)
    {
        Id = id;
        M = m;
        Rng = new Random(seed);
    }

    public Zone(int id, int w, int h, int seed)
        : this(id, new GridMap(w, h), seed) { }

    public void Room(
        char key,
        int floor,
        int ceil,
        string wall,
        string floorTex,
        string ceilTex,
        int shade,
        string what = "",
        RoomKind kind = RoomKind.Normal
    )
    {
        M.Room(new(key, floor, ceil, wall, floorTex, ceilTex, shade, kind, ceilTex == "SKY"));
        if (what != "")
            rooms.Add((key, what));
    }

    /// <summary>La puerta (1 celda de hondo) y su umbral, a la altura floor.</summary>
    public void Door(int x0, int y0, int x1, int y1, int floor = 0, string wall = "WALL_ASHLAR") =>
        M.Fill(x0, y0, x1, y1, M.Def(floor, floor + 640, "DOORFRAME", "FLOOR_FLAG", "DOORFRAME", 8, RoomKind.Door));

    public void Sill(int x0, int y0, int x1, int y1, int floor = 0, string wall = "WALL_ASHLAR") =>
        M.Fill(x0, y0, x1, y1, M.Def(floor, floor + 640, wall, "FLOOR_FLAG", "CEIL_VAULT", 8));

    // ------------------------------------------------------------------ espejos
    static Port Turn(Port p, GridMap m, bool fx, bool fy) =>
        new(
            fx ? m.W - 1 - p.X - (p.Dx == 0 ? 1 : 0) : p.X,
            fy ? m.H - 1 - p.Y - (p.Dy == 0 ? 1 : 0) : p.Y,
            fx ? -p.Dx : p.Dx,
            fy ? -p.Dy : p.Dy
        );

    public (Port a, Port b) Ports(bool fx, bool fy) => (Turn(In, M, fx, fy), Turn(Out, M, fx, fy));

    public void Flip(bool fx, bool fy)
    {
        (In, Out) = Ports(fx, fy);
        M.Flip(fx, fy);
    }

    // ------------------------------------------------------------------ lo que hay dentro
    (int x, int y) Inside => M.Start != default ? (M.Start.x, M.Start.y) : (In.X, In.Y);
    bool[,] reach = null!;

    RoomDef? D(int x, int y) => x < 0 || y < 0 || x >= M.W || y >= M.H || M.Cells[x, y] == '#' ? null : M.Rooms[M.Cells[x, y]];

    static readonly (int dx, int dy)[] Four = { (1, 0), (-1, 0), (0, 1), (0, -1) };

    static int Far((int x, int y) a, int x, int y) => Math.Max(Math.Abs(a.x - x), Math.Abs(a.y - y));

    /// <summary>Un sitio en el que se puede poner algo: se llega, es llano y está en seco.</summary>
    bool Flat(int x, int y)
    {
        var d = D(x, y);
        if (d == null || !reach[x, y] || d.Kind != RoomKind.Normal || d.Parapet || M.WaterAt(x, y) != int.MinValue)
            return false;
        foreach (var (dx, dy) in Four)
        {
            var n = D(x + dx, y + dy);
            if (n != null && (n.Floor != d.Floor || n.Kind != RoomKind.Normal))
                return false;
        }
        return true;
    }

    bool Room3(int x, int y)
    {
        char c = M.Cells[x, y];
        for (int b = -1; b <= 1; b++)
        for (int a = -1; a <= 1; a++)
            if (x + a < 0 || y + b < 0 || x + a >= M.W || y + b >= M.H || M.Cells[x + a, y + b] != c)
                return false;
        return true;
    }

    /// <summary>Reparte medallas, enemigos, munición, antorchas y muebles.</summary>
    public void Fill(int chests)
    {
        if (Ready)
        { // de las cuatro que tenía, las primeras; en el sitio de las otras, una poción
            int n = 0;
            for (int i = 0; i < M.Objects.Count; i++)
                if (M.Objects[i].Kind == 'c' && ++n > chests)
                    M.Objects[i] = M.Objects[i] with { Kind = 'm' };
            var g = new Furnisher(M, 4321) { Gap = 3 };
            Plan?.Invoke(g);
            return;
        }
        var s = Inside;
        reach = M.Reach(s.x, s.y);
        var cells = new List<(int x, int y)>();
        for (int y = 0; y < M.H; y++)
        for (int x = 0; x < M.W; x++)
            if (Flat(x, y))
                cells.Add((x, y));
        var used = new List<(int x, int y)>();
        var spots = new List<(int x, int y)>();
        foreach (char key in ChestRooms) // en cada sala, lo más lejos que se pueda de la entrada
        {
            if (spots.Count == chests)
                break;
            var best = cells
                .Where(c => M.Cells[c.x, c.y] == key && Room3(c.x, c.y) && !spots.Any(o => Far(o, c.x, c.y) < 12))
                .OrderByDescending(c => Math.Abs(c.x - In.X) + Math.Abs(c.y - In.Y))
                .ToList();
            if (best.Count > 0)
                spots.Add(best[Rng.Next(Math.Min(best.Count, 4))]);
        }
        while (spots.Count < chests)
            spots.Add(
                cells.Where(c => Room3(c.x, c.y)).OrderByDescending(c => spots.Append((In.X, In.Y)).Min(o => Far(o, c.x, c.y))).First()
            );
        foreach (var (x, y) in spots)
        {
            M.Put(x, y, 'c');
            used.Add((x, y));
        }

        var deep = new List<(int x, int y)>();
        for (int y = 1; y < M.H - 1; y++)
        for (int x = 1; x < M.W - 1; x++)
            if (reach[x, y] && M.DeepAt(x, y) && Room3(x, y))
                deep.Add((x, y));
        for (int i = 0; i < Fish && deep.Count > 0; i++)
        {
            var c = deep[Rng.Next(deep.Count)];
            M.Put(c.x, c.y, 'z');
            deep.RemoveAll(o => Far(o, c.x, c.y) < 3);
        }

        void Scatter(string what, int gap, bool foes)
        {
            var mine = new List<(int x, int y)>();
            foreach (char k in what)
                for (int g = gap, t = 0; ; t++)
                {
                    var c = cells[Rng.Next(cells.Count)];
                    if (t > 300)
                    {
                        g--;
                        t = 0;
                        if (g < 1)
                            throw new Exception($"Zona {Id}: no cabe '{k}'");
                    }
                    if (
                        used.Any(o => Far(o, c.x, c.y) < 2)
                        || mine.Any(o => Far(o, c.x, c.y) < g)
                        || Far((In.X, In.Y), c.x, c.y) < (foes ? 9 : 3)
                    )
                        continue;
                    if (!foes && g > 2 && D(c.x, c.y)!.Sky == false && !Four.Any(f => D(c.x + f.dx, c.y + f.dy) == null))
                        continue; // los objetos, por los rincones
                    M.Put(c.x, c.y, k, Rng.Next(4) * 512);
                    mine.Add(c);
                    used.Add(c);
                    break;
                }
        }
        Scatter(Foes, 6, true);
        Scatter(Loot, 9, false);

        var lit = new List<(int x, int y, char g)>(); // antorchas: cada pocos pasos, en todas las paredes de piedra
        foreach (
            var c in Enumerable
                .Range(0, M.W * M.H)
                .Select(i => (x: i % M.W, y: i / M.W))
                .Where(c => reach[c.x, c.y])
                .OrderBy(_ => Rng.Next())
                .ToList()
        )
        {
            var d = D(c.x, c.y)!;
            if (d.Kind != RoomKind.Normal || M.WaterAt(c.x, c.y) != int.MinValue || !Four.Any(f => D(c.x + f.dx, c.y + f.dy) == null))
                continue;
            if (Four.Any(f => D(c.x + f.dx, c.y + f.dy) is { Kind: not RoomKind.Normal }))
                continue;
            char g = M.Cells[c.x, c.y] < 256 ? M.Cells[c.x, c.y] : '\u0001';
            if (lit.Any(o => Far((o.x, o.y), c.x, c.y) < (o.g == g ? TorchGap : 3)))
                continue;
            M.Put(c.x, c.y, 't');
            lit.Add((c.x, c.y, g));
        }
        if (M.Start == default)
            M.Start = (In.X, In.Y, 0);
        var f = new Furnisher(M, Rng.Next()) { Gap = 3 };
        foreach (var (key, what) in rooms)
            f.Room(key, what);
    }
}

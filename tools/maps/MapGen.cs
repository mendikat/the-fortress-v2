namespace Forge;

public enum RoomKind
{
    Normal,
    Door,
    Bars,
    ExitDoor,
    Exit,
    SecretDoor,
    Secret,
}

/// <summary>Tipo de sala: alturas en unidades del plano (el motor multiplica la z por 16).</summary>
public sealed record RoomDef(
    char Key,
    int Floor,
    int Ceil,
    string Wall,
    string FloorTex,
    string CeilTex,
    int Shade,
    RoomKind Kind = RoomKind.Normal,
    bool Sky = false,
    int Visibility = 0,
    bool Parapet = false,
    int Zone = 0
); // Zone: el número con el que el juego la anuncia. Parapet: almena; el jugador no puede subirse (los disparos sí pasan)

public sealed record MapObject(int X, int Y, char Kind, int Ang = 0, string Name = "") // Kind 'D': un adorno de Decor, con su nombre
{
    /// <summary>Hacia dónde mira un mueble puesto en su sitio exacto (Spr.Turn); -1, lo decide el juego.</summary>
    public int Turn { get; init; } = -1;

    /// <summary>Lo que se aparta su centro del de la celda, en unidades.</summary>
    public int Ox { get; init; }
    public int Oy { get; init; }

    /// <summary>Lo que tapa un paso secreto: cómo se quita (Secrets.cs); 0, no tapa nada.</summary>
    public int Tag { get; init; }

    /// <summary>Las celdas que ocupa, respecto a la suya.</summary>
    public (int x, int y)[] Over { get; init; } = { (0, 0) };
}

/// <summary>
/// Un mapa por celdas (CELL unidades): cada celda tiene una letra de sala o '#' (roca).
/// Las celdas contiguas con la misma letra forman un sector.
/// </summary>
public sealed class GridMap
{
    public const int CELL = 256;
    static readonly string[] EnemyNames =  { "JAILER", "GUARD", "SOLDIER", "GUNNER", "BOMBER", "CAPTAIN", "LORD" },
        Weapons =  { "XBOW", "PISTOL", "SHOT", "SHOT2", "MG", "BAZ", "TNT", "TESLA", "KNIFE" };
    public readonly int W,
        H;
    public readonly char[,] Cells;
    public readonly Dictionary<char, RoomDef> Rooms = new();
    public readonly List<MapObject> Objects = new();
    public (int x, int y, int ang) Start;

    public GridMap(int w, int h)
    {
        W = w;
        H = h;
        Cells = new char[w, h];
        for (int y = 0; y < h; y++)
        for (int x = 0; x < w; x++)
            Cells[x, y] = '#';
    }

    public void Room(RoomDef d) => Rooms[d.Key] = d;

    public void Fill(int x0, int y0, int x1, int y1, char c)
    {
        for (int y = y0; y <= y1; y++)
        for (int x = x0; x <= x1; x++)
            Cells[x, y] = c;
    }

    readonly List<(int x0, int y0, int x1, int y1, int level)> pools = new();
    public IEnumerable<(int x0, int y0, int x1, int y1, int level)> Pools => pools;

    /// <summary>Inunda el rectángulo hasta level: se llena de agua toda sala cuyo suelo quede por debajo.</summary>
    public void Flood(int x0, int y0, int x1, int y1, int level) => pools.Add((x0, y0, x1, y1, level));

    /// <summary>La altura del agua en la celda, o int.MinValue si está seca.</summary>
    public int WaterAt(int x, int y)
    {
        if (x < 0 || y < 0 || x >= W || y >= H || Cells[x, y] == '#')
            return int.MinValue;
        foreach (var p in pools)
            if (x >= p.x0 && x <= p.x1 && y >= p.y0 && y <= p.y1 && Rooms[Cells[x, y]].Floor < p.level)
                return p.level;
        return int.MinValue;
    }

    public const int Deep = 300; // desde aquí se nada (SWIMDEPTH en FORT.C); con menos, se vadea

    public bool DeepAt(int x, int y)
    {
        int l = WaterAt(x, y);
        return l != int.MinValue && l - Rooms[Cells[x, y]].Floor >= Deep;
    }

    /// <summary>El mapa en un espejo, a lo ancho o a lo alto. Hay que hacerlo antes de amueblar.</summary>
    public void Flip(bool fx, bool fy)
    {
        int X(int x) => fx ? W - 1 - x : x;
        int Y(int y) => fy ? H - 1 - y : y;
        var old = (char[,])Cells.Clone();
        for (int y = 0; y < H; y++)
        for (int x = 0; x < W; x++)
            Cells[X(x), Y(y)] = old[x, y];
        for (int i = 0; i < pools.Count; i++)
        {
            var p = pools[i];
            pools[i] = (
                Math.Min(X(p.x0), X(p.x1)),
                Math.Min(Y(p.y0), Y(p.y1)),
                Math.Max(X(p.x0), X(p.x1)),
                Math.Max(Y(p.y0), Y(p.y1)),
                p.level
            );
        }
        int Ang(int a)
        {
            if (fx)
                a = 1024 - a;
            if (fy)
                a = -a;
            return a & 2047;
        }
        for (int i = 0; i < Objects.Count; i++)
        {
            var o = Objects[i];
            Objects[i] = o with { X = X(o.X), Y = Y(o.Y), Ang = Ang(o.Ang) };
        }
        if (Start != default)
            Start = (X(Start.x), Y(Start.y), Ang(Start.ang));
    }

    /// <summary>
    /// El mapa con algunas columnas y filas repetidas («10*3»: tres más como la 10), que así ensanchan las salas que cruzan.
    /// Devuelve también a dónde va a parar cada celda. Hay que hacerlo antes de amueblar.
    /// </summary>
    public (GridMap map, Func<int, int, (int x, int y)> move) Stretch(string cols, string rows)
    {
        static int[] Starts(string what, int n) // dónde empieza cada fila o columna, y el final
        {
            var more = what.Split(' ', StringSplitOptions.RemoveEmptyEntries)
                .Select(t => t.Split('*'))
                .ToDictionary(p => int.Parse(p[0]), p => int.Parse(p[1]));
            var at = new int[n + 1];
            for (int i = 0; i < n; i++)
                at[i + 1] = at[i] + 1 + more.GetValueOrDefault(i);
            return at;
        }
        int[] ax = Starts(cols, W),
            ay = Starts(rows, H);
        var m = new GridMap(ax[W], ay[H]) { nextKey = nextKey };
        foreach (var (k, d) in Rooms)
            m.Rooms[k] = d;
        foreach (var (d, k) in auto)
            m.auto[d] = k;
        for (int y = 0; y < H; y++)
        for (int x = 0; x < W; x++)
            m.Fill(ax[x], ay[y], ax[x + 1] - 1, ay[y + 1] - 1, Cells[x, y]);
        foreach (var p in pools)
            m.pools.Add((ax[p.x0], ay[p.y0], ax[p.x1 + 1] - 1, ay[p.y1 + 1] - 1, p.level));
        bool Rock(int x, int y) => x < 0 || y < 0 || x >= W || y >= H || Cells[x, y] == '#';
        foreach (var o in Objects) // lo que está contra una pared, sigue contra ella
            m.Objects.Add(o with { X = Rock(o.X + 1, o.Y) ? ax[o.X + 1] - 1 : ax[o.X], Y = Rock(o.X, o.Y + 1) ? ay[o.Y + 1] - 1 : ay[o.Y] });
        m.Start = (ax[Start.x], ay[Start.y], Start.ang);
        return (m, (x, y) => (ax[x], ay[y]));
    }

    /// <summary>Hasta dónde se llega andando desde una celda, con las puertas abiertas.</summary>
    public bool[,] Reach(int x0, int y0)
    {
        var solid = Solids();
        var seen = new bool[W, H];
        var q = new Queue<(int, int)>();
        q.Enqueue((x0, y0));
        seen[x0, y0] = true;
        while (q.Count > 0)
        {
            var (x, y) = q.Dequeue();
            foreach (var (dx, dy) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) })
            {
                int nx = x + dx,
                    ny = y + dy;
                if (nx < 0 || ny < 0 || nx >= W || ny >= H || Cells[nx, ny] == '#' || seen[nx, ny])
                    continue;
                if (
                    (Rooms[Cells[x, y]].Kind == RoomKind.Bars) != (Rooms[Cells[nx, ny]].Kind == RoomKind.Bars)
                    || !Step(x, y, nx, ny, 80, 480)
                )
                    continue;
                seen[nx, ny] = true;
                if (!solid.ContainsKey((nx, ny)))
                    q.Enqueue((nx, ny));
            }
        }
        return seen;
    }

    public void Put(int x, int y, char kind, int ang = 0) => Objects.Add(new MapObject(x, y, kind, ang));

    // ------------------------------------------------------------------ ayudas para trazar niveles

    /// <summary>Dibuja filas de texto desde (x0, y0): cada carácter es una sala ('#' roca); '.' deja la celda como estaba.</summary>
    public void Paint(int x0, int y0, params string[] rows)
    {
        for (int r = 0; r < rows.Length; r++)
        for (int c = 0; c < rows[r].Length; c++)
        {
            char ch = rows[r][c];
            if (ch == '.')
                continue;
            int x = x0 + c,
                y = y0 + r;
            if (x < 0 || y < 0 || x >= W || y >= H)
                throw new Exception($"Paint fuera del mapa: {x},{y}");
            Cells[x, y] = ch == ' ' ? '#' : ch;
        }
    }

    /// <summary>
    /// Convierte en escalera todas las celdas marcadas con la letra mark: sube en la dirección (dx, dy);
    /// el peldaño más bajo tiene el suelo low y cada uno sube step.
    /// </summary>
    public void StairsAt(
        char mark,
        int dx,
        int dy,
        int low,
        int step,
        Func<int, int> ceilOf,
        string wall,
        string floorTex,
        string ceilTex,
        int shade,
        bool sky = false
    )
    {
        int x0 = W,
            y0 = H,
            x1 = -1,
            y1 = -1;
        for (int y = 0; y < H; y++)
        for (int x = 0; x < W; x++)
            if (Cells[x, y] == mark)
            {
                x0 = Math.Min(x0, x);
                y0 = Math.Min(y0, y);
                x1 = Math.Max(x1, x);
                y1 = Math.Max(y1, y);
            }
        if (x1 < 0)
            throw new Exception("No hay escalera " + mark);
        Stairs(x0, y0, x1, y1, dx, dy, low - step, step, ceilOf, wall, floorTex, ceilTex, shade, sky);
    }

    char nextKey = '\u0100';
    readonly Dictionary<RoomDef, char> auto = new();

    /// <summary>Una sala sin letra propia (peldaños, almenas...): la misma definición da la misma letra.</summary>
    public char Def(
        int floor,
        int ceil,
        string wall,
        string floorTex,
        string ceilTex,
        int shade,
        RoomKind kind = RoomKind.Normal,
        bool sky = false,
        bool parapet = false
    )
    {
        var d = new RoomDef('\0', floor, ceil, wall, floorTex, ceilTex, shade, kind, sky, Parapet: parapet);
        if (auto.TryGetValue(d, out var c))
            return c;
        c = nextKey++;
        auto[d] = c;
        Room(d with { Key = c });
        return c;
    }

    /// <summary>
    /// Escalera en el rectángulo: sube un peldaño (step) por cada fila o columna en la dirección (dx, dy),
    /// empezando en from + step. ceilOf da el techo de cada peldaño a partir de su suelo.
    /// </summary>
    public void Stairs(
        int x0,
        int y0,
        int x1,
        int y1,
        int dx,
        int dy,
        int from,
        int step,
        Func<int, int> ceilOf,
        string wall,
        string floorTex,
        string ceilTex,
        int shade,
        bool sky = false
    )
    {
        int n = dx != 0 ? x1 - x0 + 1 : y1 - y0 + 1;
        for (int i = 0; i < n; i++)
        {
            int f = from + step * (i + 1);
            char c = Def(f, ceilOf(f), wall, floorTex, ceilTex, shade, sky: sky);
            if (dx > 0)
                Fill(x0 + i, y0, x0 + i, y1, c);
            else if (dx < 0)
                Fill(x1 - i, y0, x1 - i, y1, c);
            else if (dy > 0)
                Fill(x0, y0 + i, x1, y0 + i, c);
            else
                Fill(x0, y1 - i, x1, y1 - i, c);
        }
    }

    /// <summary>Almenas sobre un adarve de suelo floor: pretil (floor+224) y merlones (floor+512) alternos.</summary>
    public void Crenel(int x0, int y0, int x1, int y1, int floor, int shade, bool allMerlons = false, int skyCeil = 2048)
    {
        char lo = Def(floor + 224, skyCeil, "WALL_ASHLAR", "FLOOR_FLAG", "SKY", shade, sky: true, parapet: true);
        char hi = Def(floor + 512, skyCeil, "WALL_ASHLAR", "FLOOR_FLAG", "SKY", shade, sky: true, parapet: true);
        for (int y = y0; y <= y1; y++)
        for (int x = x0; x <= x1; x++)
            Cells[x, y] = allMerlons || ((x + y) & 1) == 0 ? hi : lo;
    }

    // ------------------------------------------------------------------ compilación

    sealed class Sector
    {
        public RoomDef Def = null!;
        public List<(int x, int y)> CellsIn = new();
        public List<List<Edge>> Loops = new();
        public int FirstWall;
    }

    sealed class Edge
    {
        public int X0,
            Y0,
            X1,
            Y1; // en celdas
        public int Neighbor; // sector del otro lado, -1 roca
        public int Index; // pared asignada
    }

    public byte[] Compile(Tiles art, out string report)
    {
        int[,] region = new int[W, H];
        for (int y = 0; y < H; y++)
        for (int x = 0; x < W; x++)
            region[x, y] = -1;
        var sectors = new List<Sector>();
        for (int y = 0; y < H; y++)
        for (int x = 0; x < W; x++)
        {
            char c = Cells[x, y];
            if (c == '#' || region[x, y] >= 0)
                continue;
            if (!Rooms.TryGetValue(c, out var def))
                throw new Exception($"Letra sin sala: '{c}' en {x},{y}");
            var s = new Sector { Def = def };
            int id = sectors.Count;
            sectors.Add(s);
            var q = new Queue<(int, int)>();
            q.Enqueue((x, y));
            region[x, y] = id;
            while (q.Count > 0)
            {
                var (cx, cy) = q.Dequeue();
                s.CellsIn.Add((cx, cy));
                foreach (var (dx, dy) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) })
                {
                    int nx = cx + dx,
                        ny = cy + dy;
                    if (nx < 0 || ny < 0 || nx >= W || ny >= H)
                        continue;
                    if (region[nx, ny] >= 0 || Cells[nx, ny] != c)
                        continue;
                    region[nx, ny] = id;
                    q.Enqueue((nx, ny));
                }
            }
        }
        int Reg(int x, int y) => x < 0 || y < 0 || x >= W || y >= H ? -1 : region[x, y];

        // aristas de borde con el interior a la derecha (y hacia abajo)
        for (int si = 0; si < sectors.Count; si++)
        {
            var s = sectors[si];
            var edges = new List<Edge>();
            foreach (var (x, y) in s.CellsIn)
            {
                if (Reg(x, y - 1) != si)
                    edges.Add(
                        new Edge
                        {
                            X0 = x,
                            Y0 = y,
                            X1 = x + 1,
                            Y1 = y,
                            Neighbor = Reg(x, y - 1),
                        }
                    );
                if (Reg(x + 1, y) != si)
                    edges.Add(
                        new Edge
                        {
                            X0 = x + 1,
                            Y0 = y,
                            X1 = x + 1,
                            Y1 = y + 1,
                            Neighbor = Reg(x + 1, y),
                        }
                    );
                if (Reg(x, y + 1) != si)
                    edges.Add(
                        new Edge
                        {
                            X0 = x + 1,
                            Y0 = y + 1,
                            X1 = x,
                            Y1 = y + 1,
                            Neighbor = Reg(x, y + 1),
                        }
                    );
                if (Reg(x - 1, y) != si)
                    edges.Add(
                        new Edge
                        {
                            X0 = x,
                            Y0 = y + 1,
                            X1 = x,
                            Y1 = y,
                            Neighbor = Reg(x - 1, y),
                        }
                    );
            }
            // encadenar: en un vértice con dos salidas se gira primero a la derecha
            var from = edges.GroupBy(e => (e.X0, e.Y0)).ToDictionary(g => g.Key, g => g.ToList());
            var used = new HashSet<Edge>();
            foreach (var e0 in edges)
            {
                if (used.Contains(e0))
                    continue;
                var loop = new List<Edge>();
                var e = e0;
                while (true)
                {
                    used.Add(e);
                    loop.Add(e);
                    var outs = from[(e.X1, e.Y1)].Where(o => !used.Contains(o)).ToList();
                    if (outs.Count == 0)
                        break;
                    int dx = e.X1 - e.X0,
                        dy = e.Y1 - e.Y0;
                    Edge? pick = null;
                    int best = 9;
                    foreach (var o in outs)
                    {
                        int ox = o.X1 - o.X0,
                            oy = o.Y1 - o.Y0;
                        int cross = dx * oy - dy * ox; // >0: gira a la derecha (y abajo)
                        int rank =
                            cross > 0 ? 0
                            : cross == 0 ? 1
                            : 2;
                        if (rank < best)
                        {
                            best = rank;
                            pick = o;
                        }
                    }
                    e = pick!;
                }
                // fusionar tramos rectos con el mismo vecino
                var merged = new List<Edge>();
                foreach (var x in loop)
                {
                    if (merged.Count > 0)
                    {
                        var l = merged[^1];
                        bool same =
                            l.Neighbor == x.Neighbor
                            && (l.X1 - l.X0) * (x.Y1 - x.Y0) == (l.Y1 - l.Y0) * (x.X1 - x.X0)
                            && Math.Sign(l.X1 - l.X0) == Math.Sign(x.X1 - x.X0)
                            && Math.Sign(l.Y1 - l.Y0) == Math.Sign(x.Y1 - x.Y0);
                        if (same)
                        {
                            l.X1 = x.X1;
                            l.Y1 = x.Y1;
                            continue;
                        }
                    }
                    merged.Add(
                        new Edge
                        {
                            X0 = x.X0,
                            Y0 = x.Y0,
                            X1 = x.X1,
                            Y1 = x.Y1,
                            Neighbor = x.Neighbor,
                        }
                    );
                }
                if (merged.Count > 1)
                {
                    var f = merged[0];
                    var l2 = merged[^1];
                    bool same =
                        f.Neighbor == l2.Neighbor
                        && Math.Sign(l2.X1 - l2.X0) == Math.Sign(f.X1 - f.X0)
                        && Math.Sign(l2.Y1 - l2.Y0) == Math.Sign(f.Y1 - f.Y0);
                    if (same)
                    {
                        f.X0 = l2.X0;
                        f.Y0 = l2.Y0;
                        merged.RemoveAt(merged.Count - 1);
                    }
                }
                s.Loops.Add(merged);
            }
            // el contorno exterior primero (el de mayor área)
            s.Loops = s.Loops.OrderByDescending(l => Math.Abs(Area(l))).ToList();
        }

        // numerar las paredes
        int nw = 0;
        foreach (var s in sectors)
        {
            s.FirstWall = nw;
            foreach (var l in s.Loops)
            foreach (var e in l)
                e.Index = nw++;
        }
        var byEnds = new Dictionary<(int, int, int, int), Edge>();
        foreach (var s in sectors)
        foreach (var l in s.Loops)
        foreach (var e in l)
            byEnds[(e.X0, e.Y0, e.X1, e.Y1)] = e;

        int T(string n)
        {
            int i = art.Index(n);
            if (i < 0)
                throw new Exception("Falta la tesela " + n);
            return i;
        }

        using var ms = new MemoryStream();
        using var w = new BinaryWriter(ms);
        w.Write(7);
        w.Write(Start.x * CELL + CELL / 2);
        w.Write(Start.y * CELL + CELL / 2);
        var startSector = Reg(Start.x, Start.y);
        w.Write(-sectors[startSector].Def.Floor * 16);
        w.Write((short)Start.ang);
        w.Write((short)startSector);

        w.Write((short)sectors.Count);
        int unmatched = 0;
        foreach (var s in sectors)
        {
            var d = s.Def;
            int wallnum = s.Loops.Sum(l => l.Count);
            w.Write((short)s.FirstWall);
            w.Write((short)wallnum);
            int floorz = -d.Floor * 16,
                ceilz = -d.Ceil * 16;
            if (d.Kind is RoomKind.Door or RoomKind.ExitDoor or RoomKind.SecretDoor)
                ceilz = floorz; // puertas: cerradas
            w.Write(ceilz);
            w.Write(floorz);
            // techo, suelo: texel de 8 unidades
            w.Write((short)((d.Sky ? 1 : 0) | 8));
            w.Write((short)8);
            w.Write((short)T(d.CeilTex));
            w.Write((short)0);
            w.Write((sbyte)(d.Sky ? 0 : d.Shade));
            w.Write((byte)0);
            w.Write((byte)0);
            w.Write((byte)0);
            w.Write((short)T(d.FloorTex));
            w.Write((short)0);
            w.Write((sbyte)d.Shade);
            w.Write((byte)0);
            w.Write((byte)0);
            w.Write((byte)0);
            w.Write((byte)d.Visibility);
            w.Write((byte)0);
            short lotag = d.Kind switch
            {
                RoomKind.Door => 1,
                RoomKind.ExitDoor => 2,
                RoomKind.Exit => 3,
                RoomKind.SecretDoor => 4,
                RoomKind.Secret => 5,
                _ => 0,
            };
            w.Write(lotag);
            w.Write((short)(d.Kind is RoomKind.Door or RoomKind.ExitDoor or RoomKind.SecretDoor ? d.Ceil - d.Floor : d.Zone));
            int water = WaterAt(s.CellsIn[0].x, s.CellsIn[0].y);
            if (s.CellsIn.Any(c => WaterAt(c.x, c.y) != water))
                throw new Exception($"Una sala a medio inundar: '{d.Key}' {s.CellsIn[0]}");
            w.Write((short)(water == int.MinValue ? 0 : water - d.Floor)); // extra: la profundidad del agua
        }

        w.Write((short)nw);
        for (int si = 0; si < sectors.Count; si++)
        {
            var s = sectors[si];
            foreach (var loop in s.Loops)
                for (int k = 0; k < loop.Count; k++)
                {
                    var e = loop[k];
                    var next = loop[(k + 1) % loop.Count];
                    short nextwall = -1,
                        nextsector = -1;
                    if (e.Neighbor >= 0)
                    {
                        if (byEnds.TryGetValue((e.X1, e.Y1, e.X0, e.Y0), out var o))
                        {
                            nextwall = (short)o.Index;
                            nextsector = (short)e.Neighbor;
                        }
                        else
                            unmatched++;
                    }
                    var d = s.Def;
                    var nd = e.Neighbor >= 0 ? sectors[e.Neighbor].Def : null;
                    string tex = d.Wall;
                    short cstat = 0,
                        over = 0;
                    if (nd is { Kind: RoomKind.Door })
                        tex = "DOOR"; // lo que baja del dintel es la puerta
                    if (nd is { Kind: RoomKind.ExitDoor })
                        tex = "PORTON";
                    if (d.Kind is RoomKind.Door or RoomKind.ExitDoor && e.Neighbor < 0)
                        tex = "DOORFRAME";
                    bool bars = (d.Kind == RoomKind.Bars) != (nd?.Kind == RoomKind.Bars) && nd != null;
                    if (bars)
                    {
                        cstat |= 1 | 16;
                        over = (short)T("BARS");
                    }
                    if (nd != null && d.Parapet != nd.Parapet)
                        cstat |= 1; // de un salto se podría caer al otro lado de la muralla
                    int len = Math.Abs(e.X1 - e.X0) + Math.Abs(e.Y1 - e.Y0);
                    w.Write(e.X0 * CELL);
                    w.Write(e.Y0 * CELL);
                    w.Write((short)next.Index);
                    w.Write(nextwall);
                    w.Write(nextsector);
                    w.Write(cstat);
                    w.Write((short)T(tex));
                    w.Write(over);
                    w.Write((sbyte)d.Shade);
                    w.Write((byte)0);
                    w.Write((byte)Math.Clamp(len * CELL / 64, 1, 255));
                    w.Write((byte)16);
                    w.Write((byte)0);
                    w.Write((byte)0);
                    w.Write((short)0);
                    w.Write((short)0);
                    w.Write((short)0);
                }
        }

        // sprites
        var spr = new List<byte[]>();
        foreach (var o in Objects)
        {
            int sec = Reg(o.X, o.Y);
            if (sec < 0)
                throw new Exception($"Objeto '{o.Kind}' en roca: {o.X},{o.Y}");
            var d = sectors[sec].Def;
            int x = o.X * CELL + CELL / 2,
                y = o.Y * CELL + CELL / 2,
                z = -d.Floor * 16;
            string pic;
            short cstat = 0,
                statnum = 0,
                lotag = 0;
            byte rep = 32,
                clip = 32;
            int ang = o.Ang,
                glow = 0;
            switch (o.Kind)
            {
                case 'W': // el jefe: el Señor de la Fortaleza, más grande y más ancho
                    pic = EnemyNames[6];
                    cstat = 1 | 256;
                    statnum = 1;
                    rep = 46;
                    clip = 44;
                    lotag = 6;
                    break;
                case 'g' or 'h' or 'j' or 'l' or 'o' or 'q':
                {
                    int type = "ghjloq".IndexOf(o.Kind);
                    pic = EnemyNames[type];
                    cstat = 1 | 256;
                    statnum = 1;
                    rep = (byte)(type == 5 ? 31 : 28);
                    lotag = (short)type;
                    break;
                }
                case 'u': // zombi: espera bajo tierra
                    pic = "ZOMBIE";
                    cstat = 1 | 256;
                    statnum = 1;
                    rep = 28;
                    lotag = 8;
                    break;
                case 'z': // piraña: a media agua
                    if (!DeepAt(o.X, o.Y))
                        throw new Exception($"Piraña en seco: {o.X},{o.Y}");
                    pic = "PIRANHA";
                    cstat = 256;
                    statnum = 1;
                    rep = 20;
                    clip = 16;
                    lotag = 7;
                    z -= (WaterAt(o.X, o.Y) - d.Floor) * 8;
                    break;
                case 'c':
                    pic = "CHEST";
                    cstat = 1;
                    statnum = 2;
                    lotag = 1;
                    clip = 24;
                    rep = 22;
                    break;
                case 'm':
                    pic = "POTION";
                    statnum = 3;
                    lotag = 1;
                    break;
                case 'a':
                    pic = "AMMO_BOLTS";
                    statnum = 3;
                    lotag = 20;
                    rep = 15;
                    break;
                case 'k':
                    pic = "MEDKIT";
                    statnum = 3;
                    lotag = 3;
                    rep = 15;
                    break;
                case 's':
                    pic = "SHIELD";
                    statnum = 3;
                    lotag = 4;
                    rep = 15;
                    break;
                case 'i': // la capa de invisibilidad
                case 'f': // y el espejo
                    pic = o.Kind == 'i' ? "CLOAK" : "MIRROR";
                    statnum = 3;
                    lotag = (short)(o.Kind == 'i' ? 6 : 7);
                    rep = 24;
                    break;
                case 'x':
                    pic = "DOUBLER";
                    statnum = 3;
                    lotag = 5;
                    rep = 24;
                    break;
                case >= '2' and <= '8':
                    pic = "PK_" + Weapons[o.Kind - '1'];
                    statnum = 3;
                    lotag = (short)(10 + o.Kind - '0');
                    rep = 15;
                    break;
                case 'B':
                    pic = "AMMO_BULLETS";
                    statnum = 3;
                    lotag = 21;
                    rep = 15;
                    break;
                case 'C':
                    pic = "AMMO_SHELLS";
                    statnum = 3;
                    lotag = 22;
                    rep = 15;
                    break;
                case 'R':
                    pic = "AMMO_ROCKETS";
                    statnum = 3;
                    lotag = 23;
                    rep = 15;
                    break;
                case 'T':
                    pic = "AMMO_TNT";
                    statnum = 3;
                    lotag = 24;
                    rep = 15;
                    break;
                case 'e':
                    pic = "AMMO_CELLS";
                    statnum = 3;
                    lotag = 25;
                    rep = 15;
                    break;
                case 'b':
                    pic = "BONES";
                    statnum = 4;
                    break;
                case 'D':
                {
                    var it = Decor.Items[o.Name];
                    pic = "D_" + o.Name;
                    statnum = 4;
                    if (o.Turn >= 0)
                    {
                        x += o.Ox;
                        y += o.Oy;
                        lotag = (short)(o.Turn + 1);
                    }
                    z -= Decor.LiftIn(o.Name, Furnisher.HeightOf(o.Name), d.Ceil - d.Floor) * 16;
                    if (it.Glow)
                        glow = 10;
                    // y para los disparos, salvo las ramas
                    if (Decor.Blocks(it.Where))
                    {
                        cstat = (short)(it.Where == Decor.At.Tree ? 1 : 1 | 256);
                        clip = 24;
                    }
                    if (it.Where is Decor.At.Wall or Decor.At.Stand)
                    {
                        cstat = 16 | 64; // sprite de pared, de un lado
                        int off = CELL / 2 - 6;
                        if (o.Ang == 512)
                            y -= off;
                        else if (o.Ang == 1024)
                            x += off;
                        else if (o.Ang == 1536)
                            y += off;
                        else
                            x -= off;
                    }
                    if (o.Tag != 0) // de espaldas al paso
                    {
                        cstat = 16 | 64;
                        clip = 0;
                        lotag = (short)o.Tag;
                        if (o.Turn < 0 && Decor.Blocks(it.Where)) // y arrimado a la pared
                        {
                            x -= (int)Math.Round(Math.Cos(o.Ang * Math.PI / 1024)) * (CELL / 2 - 60);
                            y -= (int)Math.Round(Math.Sin(o.Ang * Math.PI / 1024)) * (CELL / 2 - 60);
                        }
                    }
                    // tendido en el suelo
                    if (it.Where == Decor.At.Flat)
                    {
                        cstat = 32;
                        z -= 16;
                    }
                    if (it.Where == Decor.At.Hang)
                    {
                        z = (-d.Ceil + Furnisher.HeightOf(o.Name)) * 16;
                        if (o.Name == "HAMS")
                            foreach (var (dx, dy) in new[] { (0, -1), (1, 0), (0, 1), (-1, 0) })
                                if (Reg(o.X + dx, o.Y + dy) < 0)
                                {
                                    x += dx * 70;
                                    y += dy * 70;
                                }
                    }
                    break;
                }
                case 'r':
                    pic = "BARREL";
                    cstat = 1 | 256;
                    statnum = 4;
                    clip = 24;
                    rep = 28;
                    break;
                case 't':
                case 'n':
                {
                    // contra la pared más cercana (la primera roca alrededor)
                    pic = o.Kind == 't' ? "TORCH" : "BANNER";
                    statnum = 4;
                    foreach (var (dx, dy, a) in new[] { (0, -1, 512), (1, 0, 1024), (0, 1, 1536), (-1, 0, 0) })
                        if (Reg(o.X + dx, o.Y + dy) < 0)
                        {
                            x += dx * (CELL / 2 - 6);
                            y += dy * (CELL / 2 - 6);
                            ang = a;
                            break;
                        }
                    if (o.Kind == 't')
                    {
                        rep = 20;
                        z = -d.Floor * 16 - 300 * 16;
                        cstat = 0;
                    }
                    // estandarte: sprite de pared, de un lado
                    else
                    {
                        z = -d.Floor * 16 - 240 * 16;
                        cstat = 16 | 64;
                    }
                    break;
                }
                default:
                    throw new Exception("Objeto desconocido " + o.Kind);
            }
            using var sm = new MemoryStream();
            using var sw = new BinaryWriter(sm);
            sw.Write(x);
            sw.Write(y);
            sw.Write(z);
            sw.Write(cstat);
            sw.Write((short)T(pic));
            sw.Write((sbyte)Math.Max(d.Shade - glow, 0));
            sw.Write((byte)0);
            sw.Write(clip);
            sw.Write((byte)0);
            sw.Write(rep);
            sw.Write(rep);
            sw.Write((sbyte)0);
            sw.Write((sbyte)0);
            sw.Write((short)sec);
            sw.Write(statnum);
            sw.Write((short)ang);
            sw.Write((short)-1);
            sw.Write((short)0);
            sw.Write((short)0);
            sw.Write((short)0);
            sw.Write(lotag);
            sw.Write((short)0);
            sw.Write((short)0);
            spr.Add(sm.ToArray());
        }
        // la superficie del agua: sprites tumbados y translúcidos, en cuadros de 4, 2 o 1 celdas
        var wet = new bool[W, H];
        for (int y = 0; y < H; y++)
        for (int x = 0; x < W; x++)
            wet[x, y] = WaterAt(x, y) != int.MinValue && Rooms[Cells[x, y]].Ceil > WaterAt(x, y);
        int sheets = 0;
        foreach (var (k, pic) in new[] { (4, "WATER"), (2, "WATERM"), (1, "WATERS") })
            for (int y = 0; y + k <= H; y++)
            for (int x = 0; x + k <= W; x++)
            {
                bool ok = true;
                int lev = WaterAt(x, y);
                for (int i = 0; i < k * k && ok; i++)
                    ok = wet[x + i % k, y + i / k] && WaterAt(x + i % k, y + i / k) == lev;
                if (!ok)
                    continue;
                for (int i = 0; i < k * k; i++)
                    wet[x + i % k, y + i / k] = false;
                using var sm = new MemoryStream();
                using var sw = new BinaryWriter(sm);
                int cx = x + k / 2,
                    cy = y + k / 2;
                var d = Rooms[Cells[cx, cy]];
                sw.Write(x * CELL + k * CELL / 2);
                sw.Write(y * CELL + k * CELL / 2);
                sw.Write(-lev * 16);
                sw.Write((short)(32 | 2));
                sw.Write((short)T(pic));
                sw.Write((sbyte)Math.Max(d.Shade - 6, 0));
                sw.Write((byte)0);
                sw.Write((byte)0);
                sw.Write((byte)0);
                sw.Write((byte)32);
                sw.Write((byte)32);
                sw.Write((sbyte)0);
                sw.Write((sbyte)0);
                sw.Write((short)Reg(cx, cy));
                sw.Write((short)4);
                for (int i = 0; i < 8; i++)
                    sw.Write((short)(i == 1 ? -1 : 0));
                spr.Add(sm.ToArray());
                sheets++;
            }
        w.Write((short)spr.Count);
        foreach (var b in spr)
            w.Write(b);

        report =
            $"{sectors.Count} sectores, {nw} paredes, {spr.Count} sprites"
            + (sheets > 0 ? $", {sheets} de agua, {Objects.Count(o => o.Kind == 'z')} pirañas" : "")
            + (unmatched > 0 ? $", {unmatched} paredes sin pareja (!)" : "");
        return ms.ToArray();
    }

    /// <summary>
    /// Comprueba el nivel: desde el inicio, andando (peldaños de hasta 80, bajadas de cualquier altura, puertas abiertas,
    /// sin atravesar rejas), se tiene que llegar a los cofres y a la salida. Los barriles y cofres no pueden tocar
    /// otra sala (taparían una puerta, una escalera o un pasillo).
    /// </summary>
    public List<string> Check(int pieces = 4)
    {
        var problems = new List<string>();
        RoomDef? D(int x, int y) => x < 0 || y < 0 || x >= W || y >= H || Cells[x, y] == '#' ? null : Rooms[Cells[x, y]];
        var solid = Solids(); // a un mueble se llega, pero no se pasa por él
        var seen = new bool[W, H];
        var q = new Queue<(int, int)>();
        q.Enqueue((Start.x, Start.y));
        seen[Start.x, Start.y] = true;
        while (q.Count > 0)
        {
            var (x, y) = q.Dequeue();
            var a = D(x, y)!;
            foreach (var (dx, dy) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) })
            {
                int nx = x + dx,
                    ny = y + dy;
                var b = D(nx, ny);
                if (b == null || seen[nx, ny])
                    continue;
                if ((a.Kind == RoomKind.Bars) != (b.Kind == RoomKind.Bars) && Cells[x, y] != Cells[nx, ny])
                    continue;
                if (!Step(x, y, nx, ny, 80, 480))
                    continue;
                seen[nx, ny] = true;
                if (!solid.ContainsKey((nx, ny)))
                    q.Enqueue((nx, ny));
            }
        }
        bool exit = false;
        for (int y = 0; y < H; y++)
        for (int x = 0; x < W; x++)
            if (seen[x, y] && D(x, y)!.Kind == RoomKind.Exit)
                exit = true;
        if (!exit)
            problems.Add("no se llega a la salida");
        // y a la inversa: desde cualquier sitio al que se llegue hay que poder volver a la salida (nada de hoyos sin escalera)
        bool Walk(int x, int y, int nx, int ny)
        {
            var a = D(x, y);
            var b = D(nx, ny);
            if (a == null || b == null)
                return false;
            if ((a.Kind == RoomKind.Bars) != (b.Kind == RoomKind.Bars) && Cells[x, y] != Cells[nx, ny])
                return false;
            return Step(x, y, nx, ny, 80, 480);
        }
        var back = new bool[W, H];
        for (int y = 0; y < H; y++)
        for (int x = 0; x < W; x++)
            if (seen[x, y] && D(x, y)!.Kind == RoomKind.Exit)
            {
                back[x, y] = true;
                q.Enqueue((x, y));
            }
        while (q.Count > 0)
        {
            var (x, y) = q.Dequeue();
            foreach (var (dx, dy) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) })
            {
                int px = x + dx,
                    py = y + dy;
                if (px < 0 || py < 0 || px >= W || py >= H || back[px, py] || !Walk(px, py, x, y) || solid.ContainsKey((x, y)))
                    continue;
                back[px, py] = true;
                q.Enqueue((px, py));
            }
        }
        var trapped = new Dictionary<char, (int x, int y, int n)>();
        for (int y = 0; y < H; y++)
        for (int x = 0; x < W; x++)
            if (seen[x, y] && !back[x, y])
            {
                char c = Cells[x, y];
                trapped[c] = trapped.TryGetValue(c, out var t) ? (t.x, t.y, t.n + 1) : (x, y, 1);
            }
        if (exit)
            foreach (var (c, t) in trapped)
                problems.Add(
                    $"de aquí no se puede salir: sala '{(c < 256 ? c.ToString() : "de la zona " + Rooms[c].Zone)}' ({t.x},{t.y}), a {Rooms[c].Floor}, {t.n} celdas"
                );
        CheckJumps(problems);
        int chests = 0;
        foreach (var o in Objects)
        {
            if (D(o.X, o.Y) == null)
            {
                problems.Add($"'{o.Kind}' en roca ({o.X},{o.Y})");
                continue;
            }
            if (o.Kind == 'c')
            {
                chests++;
                if (!seen[o.X, o.Y])
                    problems.Add($"cofre inalcanzable ({o.X},{o.Y})");
            }
            if (
                (o.Kind is 'm' or 'a' or 'k' or 's' or 'x' or 'i' or 'f' or 'B' or 'C' or 'R' or 'T' or 'e' or (>= '2' and <= '8'))
                && !seen[o.X, o.Y]
            )
                problems.Add($"'{o.Kind}' inalcanzable ({o.X},{o.Y})");
            if (o.Kind is 'c' or 'r')
            {
                char me = Cells[o.X, o.Y];
                foreach (var (dx, dy) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1), (1, 1), (1, -1), (-1, 1), (-1, -1) })
                {
                    var n = D(o.X + dx, o.Y + dy);
                    if (n != null && Cells[o.X + dx, o.Y + dy] != me)
                        problems.Add($"'{o.Kind}' pegado a otra sala ({o.X},{o.Y})");
                }
                if ((D(o.X - 1, o.Y) == null && D(o.X + 1, o.Y) == null) || (D(o.X, o.Y - 1) == null && D(o.X, o.Y + 1) == null))
                    problems.Add($"'{o.Kind}' en un pasillo de una celda ({o.X},{o.Y})");
            }
        }
        if (chests != pieces)
            problems.Add($"{chests} cofres (tienen que ser {pieces})");
        return problems;
    }

    /// <summary>
    /// ¿Cabe y llega uno de una celda a la de al lado? Nadando se sube y se baja lo que haga falta, y del agua se sale a una
    /// orilla de hasta 80.
    /// </summary>
    bool Step(int x, int y, int nx, int ny, int climb, int head, int boost = 0)
    {
        var a = Rooms[Cells[x, y]];
        var b = Rooms[Cells[nx, ny]];
        bool wa = DeepAt(x, y),
            wb = DeepAt(nx, ny);
        int roof = Math.Min(a.Ceil, b.Ceil),
            room = roof - Math.Max(a.Floor, b.Floor);
        if (wa && wb)
            return room >= 340; // buceando
        if (wa)
            return roof - Math.Max(WaterAt(x, y), b.Floor) >= Math.Min(head, 400)
                && b.Floor - WaterAt(x, y) <= (climb >= JumpMax ? climb : 80);
        return b.Floor - a.Floor - boost <= climb && room >= head;
    }

    // lo que se sube saltando (JumpVel en GamePlayer.cs): 338 del salto + 96 del escalón; encogiendo las piernas en el aire, 216 más
    const int JumpClimb = 338 + 96,
        JumpMax = JumpClimb + 216;

    /// <summary>Las celdas con algo que estorba el paso y su altura (desde encima se salta más arriba).</summary>
    Dictionary<(int, int), int> Solids()
    {
        var r = new Dictionary<(int, int), int>();
        foreach (var o in Objects)
            if (o.Kind == 'r')
                r[(o.X, o.Y)] = 336;
            else if (o.Kind == 'c')
                r[(o.X, o.Y)] = 198;
            else if (o.Kind == 'D' && o.Tag == 0 && (o.Turn >= 0 || Decor.Blocks(Decor.Items[o.Name].Where)))
                foreach (var (dx, dy) in o.Over)
                    r[(o.X + dx, o.Y + dy)] = Math.Max(r.GetValueOrDefault((o.X + dx, o.Y + dy)), Furnisher.HeightOf(o.Name));
        return r;
    }

    /// <summary>Saltando no se puede acabar en un sitio sin vuelta ni llegar a la salida sin pasar por el portón.</summary>
    void CheckJumps(List<string> problems)
    {
        RoomDef? D(int x, int y) => x < 0 || y < 0 || x >= W || y >= H || Cells[x, y] == '#' ? null : Rooms[Cells[x, y]];
        var solid = Solids();
        int Up(int x, int y, int climb) => solid.TryGetValue((x, y), out int h) && h <= climb ? h : 0; // se puede uno subir encima
        bool Go(int x, int y, int nx, int ny, int climb, int head)
        {
            var a = D(x, y);
            var b = D(nx, ny);
            if (a == null || b == null || a.Parapet != b.Parapet)
                return false;
            if ((a.Kind == RoomKind.Bars) != (b.Kind == RoomKind.Bars) && Cells[x, y] != Cells[nx, ny])
                return false;
            return Step(x, y, nx, ny, climb, head, climb > JumpClimb ? Up(x, y, climb) : 0);
        }
        bool[,] Flood(IEnumerable<(int, int)> from, bool back, int climb, int head, bool gate)
        {
            var seen = new bool[W, H];
            var q = new Queue<(int, int)>();
            foreach (var (x, y) in from)
            {
                seen[x, y] = true;
                q.Enqueue((x, y));
            }
            while (q.Count > 0)
            {
                var (x, y) = q.Dequeue();
                foreach (var (dx, dy) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) })
                {
                    int nx = x + dx,
                        ny = y + dy;
                    if (D(nx, ny) == null || seen[nx, ny] || (gate && D(nx, ny)!.Kind == RoomKind.ExitDoor))
                        continue;
                    if (!(back ? Go(nx, ny, x, y, climb, head) : Go(x, y, nx, ny, climb, head)))
                        continue;
                    seen[nx, ny] = true;
                    q.Enqueue((nx, ny));
                }
            }
            return seen;
        }
        var all = from y in Enumerable.Range(0, H) from x in Enumerable.Range(0, W) select (x, y);
        var exits = all.Where(c => D(c.x, c.y)?.Kind == RoomKind.Exit).ToList();
        var start = new[] { (Start.x, Start.y) };
        var reach = Flood(start, false, JumpMax, 280, false);
        var home = Flood(exits, true, JumpClimb - 17, 480 - 256, false); // en el juego los techos están 256 más altos (World.Raise)
        var stuck = all.Where(c => reach[c.x, c.y] && !home[c.x, c.y]).ToList();
        if (stuck.Count > 0)
            problems.Add($"saltando se llega a un sitio sin vuelta: ({stuck[0].x},{stuck[0].y}), {stuck.Count} celdas");
        var closed = Flood(start, false, JumpMax, 280, true);
        if (exits.Any(c => closed[c.x, c.y]))
            problems.Add("saltando se llega a la salida sin abrir el portón");
    }

    static long Area(List<Edge> loop)
    {
        long a = 0;
        foreach (var e in loop)
            a += (long)e.X0 * e.Y1 - (long)e.X1 * e.Y0;
        return a;
    }

    /// <summary>
    /// Plano en PNG para revisar el trazado: más claro, más alto; verde, al raso; azul, agua; puntos de color, las cosas.
    /// </summary>
    public void Preview(string path)
    {
        const int k = 5;
        int w = W * k,
            h = H * k;
        var p = new byte[w * h * 3];
        int lo = int.MaxValue,
            hi = int.MinValue;
        void Box(int x, int y, int a, int b, int r, int g, int bl)
        {
            for (int yy = a; yy < b; yy++)
            for (int xx = a; xx < b; xx++)
            {
                int o = ((y * k + yy) * w + x * k + xx) * 3;
                p[o] = (byte)Math.Clamp(r, 0, 255);
                p[o + 1] = (byte)Math.Clamp(g, 0, 255);
                p[o + 2] = (byte)Math.Clamp(bl, 0, 255);
            }
        }
        for (int y = 0; y < H; y++)
        for (int x = 0; x < W; x++)
            if (Cells[x, y] != '#')
            {
                int f = Rooms[Cells[x, y]].Floor;
                lo = Math.Min(lo, f);
                hi = Math.Max(hi, f);
            }
        for (int y = 0; y < H; y++)
        for (int x = 0; x < W; x++)
        {
            if (Cells[x, y] == '#')
            {
                Box(x, y, 0, k, 14, 14, 18);
                continue;
            }
            var d = Rooms[Cells[x, y]];
            double t = 0.3 + 0.7 * (d.Floor - lo) / Math.Max(hi - lo, 1);
            int v = (int)(t * 220);
            if (WaterAt(x, y) != int.MinValue)
                Box(x, y, 0, k, 20, 60, 150);
            else if (d.Kind is RoomKind.Door)
                Box(x, y, 0, k, 170, 110, 40);
            else if (d.Kind is RoomKind.ExitDoor or RoomKind.Exit)
                Box(x, y, 0, k, 240, 120, 0);
            else if (d.Kind is RoomKind.SecretDoor or RoomKind.Secret)
                Box(x, y, 0, k, 170, 40, 190);
            else if (d.Sky)
                Box(x, y, 0, k, v / 2, v, v / 2);
            else
                Box(x, y, 0, k, v, v * 9 / 10, v * 8 / 10);
        }
        foreach (var o in Objects)
            switch (o.Kind)
            {
                case 'c':
                    Box(o.X, o.Y, 0, k, 255, 255, 0);
                    break;
                case 't' or 'n' or 'D' or 'b':
                    Box(o.X, o.Y, 2, 3, 200, 150, 90);
                    break;
                case 'g' or 'h' or 'j' or 'l' or 'o' or 'q' or 'W' or 'z' or 'u':
                    Box(o.X, o.Y, 1, 4, 255, 40, 40);
                    break;
                default:
                    Box(o.X, o.Y, 1, 4, 80, 255, 255);
                    break;
            }
        Box(Start.x, Start.y, 0, k, 255, 255, 255);
        Png.Save(path, w, h, p);
    }
}

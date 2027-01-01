namespace Forge;

/// <summary>Reparte los muebles de Decor por las salas de un mapa sin estorbar el paso; con la misma semilla sale siempre igual.</summary>
public sealed class Furnisher
{
    static readonly (int dx, int dy, int ang)[] Sides = { (0, -1, 512), (1, 0, 1024), (0, 1, 1536), (-1, 0, 0) };
    readonly GridMap m;
    readonly Random rng;
    readonly HashSet<(int, int, int)> walls = new(); // pared (celda y lado) ya ocupada
    readonly HashSet<(int, int)> solid = new(),
        used = new(); // celdas con algo que estorba, y con algo en el suelo
    readonly HashSet<(int, int)> fixedAt = new(); // lo que ya había: enemigos, cofres, objetos
    public int Placed,
        Skipped,
        Gap = 2; // Gap: celdas entre dos cosas que estorban; con 3 no queda un rincón tapado entre ellas

    public Furnisher(GridMap map, int seed)
    {
        m = map;
        rng = new Random(seed);
        foreach (var o in m.Objects)
        {
            if (o.Kind is 't' or 'n')
            {
                for (int s = 0; s < 4; s++)
                    if (Rock(o.X + Sides[s].dx, o.Y + Sides[s].dy))
                    {
                        walls.Add((o.X, o.Y, s));
                        break;
                    }
            }
            else
                fixedAt.Add((o.X, o.Y));
            if (o.Kind is 'r' or 'c')
                solid.Add((o.X, o.Y));
        }
    }

    bool Rock(int x, int y) => x < 0 || y < 0 || x >= m.W || y >= m.H || m.Cells[x, y] == '#';

    bool Edge(int x, int y, int floor) => Rock(x, y) || m.Rooms[m.Cells[x, y]].Floor - floor >= 300; // la roca, o el borde de un foso

    /// <summary>Amuebla cada sala con esa letra (cada trozo suelto por su cuenta). what: nombres de Decor, con *n para repetir.</summary>
    public Furnisher Room(char key, string what)
    {
        var seen = new HashSet<(int, int)>();
        for (int y = 0; y < m.H; y++)
        for (int x = 0; x < m.W; x++)
            if (m.Cells[x, y] == key && !seen.Contains((x, y)))
                Fill(Region(x, y, key, seen), what);
        return this;
    }

    List<(int x, int y)> Region(int x0, int y0, char key, HashSet<(int, int)> seen)
    {
        var r = new List<(int, int)> { (x0, y0) };
        seen.Add((x0, y0));
        for (int i = 0; i < r.Count; i++)
            foreach (var (dx, dy, _) in Sides)
            {
                int x = r[i].Item1 + dx,
                    y = r[i].Item2 + dy;
                if (!Rock(x, y) && m.Cells[x, y] == key && seen.Add((x, y)))
                    r.Add((x, y));
            }
        return r;
    }

    void Fill(List<(int x, int y)> cells, string what)
    {
        var set = cells.ToHashSet();
        var def = m.Rooms[m.Cells[cells[0].x, cells[0].y]];
        foreach (var token in what.Split(' ', StringSplitOptions.RemoveEmptyEntries))
        {
            var p = token.Split('*');
            for (int n = p.Length > 1 ? int.Parse(p[1]) : 1; n > 0; n--)
                if (Place(set, cells, def, p[0]))
                    Placed++;
                else
                {
                    Skipped++;
                    if (Environment.GetEnvironmentVariable("DECOR") != null)
                        Console.WriteLine(
                            $"  no cabe {p[0]} en {m.Cells[cells[0].x, cells[0].y]} ({cells.Count} celdas, {cells[0].x},{cells[0].y})"
                        );
                }
        }
    }

    static int Far((int x, int y) a, (int, int) b) => Math.Max(Math.Abs(a.x - b.Item1), Math.Abs(a.y - b.Item2));

    bool Place(HashSet<(int x, int y)> set, List<(int x, int y)> cells, RoomDef def, string name)
    {
        var it = Decor.Items[name];
        var (w, h) = Size[name];
        int head = def.Ceil - def.Floor;
        foreach (var c in cells.OrderBy(_ => rng.Next()).ToList())
        {
            if (it.Where is Decor.At.Wall or Decor.At.Stand)
            {
                if (Decor.LiftIn(name, h * 8, head) < 0)
                    return false;
                for (int s0 = rng.Next(4), k = 0; k < 4; k++)
                {
                    int s = (s0 + k) % 4;
                    var (dx, dy, ang) = Sides[s];
                    bool ok = Rock(c.x + dx, c.y + dy);
                    for (int t = -1; ok && t <= 1; t++)
                    { // la pared tiene que seguir a los dos lados si el mueble es más ancho que la celda, sin nada colgado al lado
                        int x = c.x + (dx == 0 ? t : 0),
                            y = c.y + (dy == 0 ? t : 0);
                        if (walls.Contains((x, y, s)))
                            ok = false;
                        if (w > 32 && (!set.Contains((x, y)) || !Rock(x + dx, y + dy)))
                            ok = false;
                        if (solid.Contains((x, y)))
                            ok = false;
                    }
                    if (!ok)
                        continue;
                    walls.Add((c.x, c.y, s));
                    if (it.Where == Decor.At.Stand)
                        used.Add(c);
                    m.Objects.Add(new MapObject(c.x, c.y, 'D', ang, name));
                    return true;
                }
                continue;
            }
            if (it.Where == Decor.At.Hang)
            {
                bool side = Sides.Any(s => Rock(c.x + s.dx, c.y + s.dy));
                // que no tape la vista
                if (head - h * 8 < 600 && !(side && name == "HAMS"))
                {
                    if (name != "HAMS")
                        return false;
                    continue;
                }
                if (used.Contains((c.x + 1000, c.y)))
                    continue;
                for (int dx = -3; dx <= 3; dx++)
                for (int dy = -3; dy <= 3; dy++)
                    used.Add((c.x + dx + 1000, c.y + dy));
                m.Objects.Add(new MapObject(c.x, c.y, 'D', 0, name));
                return true;
            }
            if (fixedAt.Contains(c) || used.Contains(c) || Far((m.Start.x, m.Start.y), c) < 2)
                continue;
            if (it.Where == Decor.At.Flat)
            {
                bool clear = true;
                int R = w > 32 ? 1 : 0;
                for (int dx = -R; dx <= R; dx++)
                for (int dy = -R; dy <= R; dy++)
                    if (!set.Contains((c.x + dx, c.y + dy)))
                        clear = false;
                if (!clear)
                    continue;
                used.Add((c.x, c.y));
                m.Objects.Add(new MapObject(c.x, c.y, 'D', rng.Next(4) * 512, name));
                return true;
            }
            if (!Decor.Blocks(it.Where))
            {
                if (Sides.Any(s => used.Contains((c.x + s.dx, c.y + s.dy))))
                    continue;
                // en el juego, los jarrones y los taburetes también estorban
                bool thick = Gap > 2 && (name is "URN" or "STOOL");
                if (thick && solid.Any(b => Far(c, b) < Gap))
                    continue;
                if (def.Kind != RoomKind.Bars && !def.Sky && !Sides.Any(s => Edge(c.x + s.dx, c.y + s.dy, def.Floor)))
                    continue; // en el interior, por los rincones
                used.Add(c);
                if (thick)
                    solid.Add(c);
                m.Objects.Add(new MapObject(c.x, c.y, 'D', 0, name));
                return true;
            }
            // lo que estorba: ni junto a otra sala, ni pegado a cofres u objetos, ni partiendo la sala en dos
            bool rock = false,
                fits = true;
            for (int dx = -1; dx <= 1 && fits; dx++)
            for (int dy = -1; dy <= 1; dy++)
            {
                int x = c.x + dx,
                    y = c.y + dy;
                if (Rock(x, y))
                {
                    if (dx == 0 || dy == 0)
                        rock = true;
                    if (it.Where != Decor.At.Side)
                        fits = false;
                }
                else if (!set.Contains((x, y)))
                    fits = false;
                if (fixedAt.Contains((x, y)))
                    fits = false;
            }
            if (
                !fits
                || (it.Where == Decor.At.Side && !rock)
                || solid.Any(b => Far(c, b) < Gap)
                || Sides.Select((_, s) => (c.x, c.y, s)).Any(walls.Contains)
            )
                continue;
            if (
                it.Where == Decor.At.Side
                && w > 40
                && (Rock(c.x - 1, c.y) || Rock(c.x + 1, c.y))
                && (Rock(c.x, c.y - 1) || Rock(c.x, c.y + 1))
            )
                continue;
            solid.Add(c);
            if (!Connected(set))
            {
                solid.Remove(c);
                continue;
            }
            used.Add(c);
            m.Objects.Add(new MapObject(c.x, c.y, 'D', 0, name));
            return true;
        }
        return false;
    }

    bool Connected(HashSet<(int x, int y)> set)
    {
        var free = set.Where(c => !solid.Contains(c)).ToList();
        if (free.Count == 0)
            return false;
        var seen = new HashSet<(int, int)> { free[0] };
        var q = new Queue<(int x, int y)>();
        q.Enqueue(free[0]);
        while (q.Count > 0)
        {
            var c = q.Dequeue();
            foreach (var (dx, dy, _) in Sides)
            {
                var n = (c.x + dx, c.y + dy);
                if (set.Contains(n) && !solid.Contains(n) && seen.Add(n))
                    q.Enqueue(n);
            }
        }
        return seen.Count == free.Count;
    }

    static readonly Dictionary<string, (int w, int h)> Size = Decor.Items.ToDictionary(k => k.Key, k => Decor.Tiles.Size("D_" + k.Key));

    public static int HeightOf(string name) => Size[name].h * 8;

    // ------------------------------------------------------------------ qué lleva cada sala
    public static readonly Dictionary<string, Action<Furnisher>> Plans = new()
    {
        ["MAZMORRA"] = f =>
            f.Room('c', "PRISONER BONEPILE STAIN")
                .Room('p', "CHAINS HAY BONEPILE")
                .Room('k', "PRISONER STAIN")
                .Room('C', "CHAINS*3 STAIN*2 BONEPILE")
                .Room('G', "TABLE STOOL*3 ARMS*2 SHELF CRATE*2 SACKS PAINTING")
                .Room('T', "RACK*2 MAIDEN*2 CAGE CHAINS*3 TOOLS STAIN*4 BONEPILE*2 CANDLES*2")
                .Room('J', "OVEN KNIVES*2 SHELF*2 TABLE*2 CAULDRON HAMS*3 SACKS*2 STOOL*2 URN*2")
                .Room('S', "CRATE*3 SACKS*2 SHELF*3 URN*3 TOOLS")
                .Room('H', "STATUE*4 TAPESTRY*3 LAMP*2 RUG*2 CANDLES*4 ARMS")
                .Room('Z', "CRATE SHELF BOOKS")
                .Room('L', "MUSH*6 STALAG*4 CHAINS*3 BONEPILE*2")
                .Room('Y', "MUSH*3 BONEPILE")
                .Room('O', "COFFIN*4 NICHE*5 URN*5 BONEPILE*5 STAIN*2")
                .Room('V', "ALTAR COFFIN NICHE*2 CANDLES*2")
                .Room('R', "COFFIN*2 NICHE*2 CANDLES*3 URN*2")
                .Room('K', "CHAINS*4 STAIN")
                .Room('P', "BONEPILE*4 MUSH*4")
                .Room('I', "WEEDS*12 BONEPILE*6 URN*3")
                .Room('U', "WEEDS*2 CHAINS NICHE BONEPILE"),
        ["PATIO"] = f =>
            f.Room('P', "HAY*3 DUMMY*4 CRATE*3 SACKS*2 CART*2 WEEDS*10 ARMS*3 TREE*2")
                .Room('F', "DUMMY*4 CART*2 HAY*2 CRATE*3 WEEDS*10 TREE*3 ARMS*2")
                .Room('W', "CRATE*3 SACKS*2")
                .Room('A', "CRATE SACKS CHAINS TOOLS URN*2")
                .Room('S', "HAY*3 TOOLS*2 SACKS*2 STOOL URN CHAINS")
                .Room('R', "ARMS*4 CRATE*2 DUMMY SHELF STOOL*2")
                .Room('Z', "SHELF CRATE")
                .Room('Y', "ALTAR PEW*4 STATUE*2 CANDLES*4 TAPESTRY*2 LAMP RUG PAINTING")
                .Room('z', "COFFIN NICHE*2 BONEPILE*2")
                .Room('H', "TABLE*2 STOOL*4 BED*2 ARMS*2 SHELF*2 PAINTING CRATE CANDLES")
                .Room('K', "CRATE")
                .Room('w', "TAPESTRY"),
        ["TORRE"] = f =>
            f.Room('A', "STATUE*2 TAPESTRY*2 CANDLES*2")
                .Room('H', "TABLE*4 STOOL*5 STATUE*2 LAMP*3 RUG*3 TAPESTRY*2 ARMS*2")
                .Room('g', "PAINTING*4 TAPESTRY*2 URN*2")
                .Room('L', "BOOKS*5 TABLE STOOL CANDLES*2 RUG")
                .Room('K', "OVEN*2 KNIVES*2 SHELF*3 TABLE*2 CAULDRON*2 HAMS*3 SACKS*2 STOOL*2 URN*2")
                .Room('Z', "SHELF CRATE SACKS")
                .Room('e', "PAINTING*5 TAPESTRY*3 ARMS*2 URN*3")
                .Room('M', "BED*2 PAINTING RUG CANDLES BOOKS URN")
                .Room('U', "ARMS*2 CRATE*2 TABLE STOOL*2 SHELF BED PAINTING")
                .Room('R', "STATUE*4 TAPESTRY*4 LAMP*3 RUG*4 CANDLES*4 PAINTING*2")
                .Room('W', "BOOKS PAINTING")
                .Room('p', "TAPESTRY ARMS"),
        ["MURALLA"] = f =>
            f.Room('B', "TREE*4 WEEDS*16 HAY*3 CART*2 CRATE*3 DUMMY*3 CROSS*3 SACKS*2")
                .Room('W', "WEEDS*3")
                .Room('T', "WEEDS")
                .Room('S', "BED TABLE STOOL OVEN SHELF KNIVES SACKS")
                .Room('F', "OVEN ANVIL TOOLS*2 ARMS*2 SHELF CRATE SACKS")
                .Room('K', "BED*2 TABLE STOOL*3 ARMS*3 SHELF PAINTING CRATE CANDLES")
                .Room('o', "WEEDS*10 BONEPILE*6 STALAG*2")
                .Room('Z', "WEEDS*3 BONEPILE*2")
                .Room('I', "TREE*6 WEEDS*10")
                .Room('v', "CHAINS ARMS"),
        ["CATACUMB"] = f =>
            f.Room('A', "COFFIN*2 NICHE*3 URN*3 CANDLES*2 BONEPILE")
                .Room('C', "NICHE*3 URN*2 BONEPILE*2")
                .Room('K', "ALTAR PEW*2 STATUE*2 COFFIN*2 CANDLES*3 NICHE*2 RUG")
                .Room('H', "COFFIN*4 STATUE*3 NICHE*4 LAMP*2 BONEPILE*6 URN*4 CANDLES*4 ALTAR CAGE*2")
                .Room('G', "NICHE*4 URN*2")
                .Room('b', "NICHE*4 CHAINS*3 URN*3")
                .Room('L', "MUSH*7 BONEPILE*4")
                .Room('c', "NICHE BONEPILE")
                .Room('O', "BONEPILE*12 COFFIN*4 NICHE*6 PRISONER*3 URN*4 MUSH*4 STAIN*5")
                .Room('R', "COFFIN*5 STATUE*4 CANDLES*6 NICHE*5 PEW*4 TAPESTRY*3 URN*4")
                .Room('q', "RUG")
                .Room('Z', "BONEPILE*2 NICHE*2 URN"),
        ["CEMENTER"] = f =>
            f.Room('F', "TREE*7 CROSS*14 WEEDS*18 STATUE BONEPILE*3")
                .Room('p', "WEEDS*4 BONEPILE*2")
                .Room('M', "COFFIN*3 NICHE*2 CANDLES*2 URN*2 STATUE TAPESTRY")
                .Room('K', "ALTAR PEW*6 STATUE*3 CANDLES*5 TAPESTRY*3 LAMP*3 RUG*2 PAINTING*2")
                .Room('Y', "COFFIN*3 BONEPILE*4 NICHE*4 URN*3 MUSH*2")
                .Room('Z', "COFFIN URN*2 NICHE"),
        ["MINAS"] = f =>
            f.Room('G', "TOOLS*2 CRATE CART ORE*3 MUSH*2")
                .Room('V', "CART*4 ORE*12 STALAG*9 TOOLS*4 MUSH*8 CRATE*4 SACKS*2 BONEPILE*3")
                .Room('P', "WEEDS*14 BONEPILE*7 ORE*8")
                .Room('U', "ORE*3 TOOLS*2 CRATE")
                .Room('g', "TOOLS*2 ORE*3 MUSH*2")
                .Room('F', "OVEN*3 ANVIL*2 TOOLS*3 CART*2 ORE*3 CRATE*2 ARMS*2 CHAINS*2 SACKS")
                .Room('S', "CRATE*3 SACKS*2 SHELF*4 TOOLS*2 URN*2 ARMS")
                .Room('Z', "ORE*2 MUSH*2 TOOLS"),
        ["SENOR"] = f =>
            f.Room('A', "STATUE*3 TAPESTRY*2 CANDLES*3 RUG PAINTING*2")
                .Room('C', "PAINTING*2 CHAINS")
                .Room('J', "TAPESTRY*5 PAINTING*4 ARMS*3 STATUE*4 CANDLES*4 RUG*2 URN*4")
                .Room('L', "BOOKS*6 TABLE*3 STOOL*4 LAMP*2 RUG*2 CANDLES*3 PAINTING*2 STATUE*2")
                .Room('R', "RACK*2 MAIDEN*3 CAGE*3 PRISONER*4 CHAINS*4 STAIN*6 CANDLES*3 BONEPILE*3")
                .Room('U', "PAINTING*3 URN*2 BOOKS")
                .Room('T', "STATUE*8 TAPESTRY*6 LAMP*6 RUG*6 CANDLES*8 ARMS*4")
                .Room('b', "PAINTING*3 TAPESTRY*2")
                .Room('Z', "BOOKS CRATE SHELF URN"),
    };
}

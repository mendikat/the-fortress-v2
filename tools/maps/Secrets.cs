namespace Forge;

/// <summary>
/// Los pasos secretos: dos o tres por nivel, cada uno en un sitio. Excava un escondite en la roca, tras una pared lisa o tras algo
/// que la tape: un mueble o un adorno de los que ya hay en la sala, una estantería o una lápida. Los escondites que traían los
/// mapas pasan a ser cuartos corrientes, con su puerta.
/// </summary>
public static class Secrets
{
    // los Lotag de las tapas, los mismos que en Game.cs
    public const int Left = 9,
        Right = 10,
        Sink = 11;

    const string Wall = "",
        Decoration = "*"; // y si no, el nombre de la tapa

    static readonly (int dx, int dy, int ang)[] Sides = { (0, -1, 512), (1, 0, 1024), (0, 1, 1536), (-1, 0, 0) };
    static readonly string[] Loot = { "iB", "fC", "iR", "fe", "xT", "sC" };

    // dan luz, y la luz no se mueve con ellos
    static readonly HashSet<string> Lit = new() { "STOVE", "HEARTH", "FORGE", "BANQUET", "DESK", "MAPTABLE", "ALCHEMY" };

    /// <summary>Un sitio posible: la celda de delante, el lado de la pared, las celdas de ancho del paso y lo que lo tapa.</summary>
    sealed record Spot(int X, int Y, int Side, int From, int To, int Tag, string Cover, int Object);

    static bool Rock(GridMap m, int x, int y) => x < 0 || y < 0 || x >= m.W || y >= m.H || m.Cells[x, y] == '#';

    static int Near((int x, int y) a, int x, int y) => Math.Max(Math.Abs(a.x - x), Math.Abs(a.y - y));

    /// <summary>Hay que llamarlo con el nivel montado y amueblado: cava en la roca que queda libre.</summary>
    public static void Hide(GridMap m, int seed)
    {
        Demote(m);
        var rng = new Random(seed * 31 + 7);
        var reach = m.Reach(m.Start.x, m.Start.y);
        // siempre una pared y un adorno; el tercero, si lo hay, de cualquier clase
        var plan = new List<string> { Wall, Decoration };
        if (rng.Next(3) > 0)
            plan.Add(new[] { Decoration, "TOMB", "BOOKCASE" }[seed % 3]);
        var dug = new List<(int x, int y)>();
        var names = new HashSet<string>();
        foreach (var cover in plan)
        {
            bool ok = false;
            foreach (int apart in new[] { 50, 30, 12 }) // repartidos por el nivel
            foreach (int room in new[] { 1, 0 })
                ok = ok || Dig(m, rng, cover, reach, dug, names, apart, room);
            if (!ok)
                throw new Exception($"No cabe un secreto tras «{cover}»");
        }
    }

    /// <summary>Los escondites de antes: los secos, con una puerta a la vista; los de debajo del agua, fuera.</summary>
    static void Demote(GridMap m)
    {
        bool Kind(int x, int y, RoomKind k) => !Rock(m, x, y) && m.Rooms[m.Cells[x, y]].Kind == k;
        for (int y = 0; y < m.H; y++)
        for (int x = 0; x < m.W; x++)
        {
            if (!Kind(x, y, RoomKind.SecretDoor) || !m.DeepAt(x, y))
                continue;
            var q = new Queue<(int x, int y)>();
            q.Enqueue((x, y));
            while (q.Count > 0)
            {
                var (cx, cy) = q.Dequeue();
                if (!Kind(cx, cy, RoomKind.SecretDoor) && !Kind(cx, cy, RoomKind.Secret))
                    continue;
                m.Cells[cx, cy] = '#';
                m.Objects.RemoveAll(o => o.X == cx && o.Y == cy);
                foreach (var (dx, dy, _) in Sides)
                    q.Enqueue((cx + dx, cy + dy));
            }
        }
        foreach (var (key, d) in m.Rooms.ToList())
            if (d.Kind == RoomKind.Secret)
                m.Rooms[key] = d with { Kind = RoomKind.Normal };
            else if (d.Kind == RoomKind.SecretDoor)
                m.Rooms[key] = d with { Kind = RoomKind.Door, Ceil = d.Floor + 640, Wall = "DOORFRAME", CeilTex = "DOORFRAME" };
    }

    /// <summary>¿Le va esa tapa a la sala? La estantería, a un interior de obra; la lápida, al raso o a una cripta.</summary>
    static bool Suits(string cover, RoomDef d)
    {
        if (d.Kind != RoomKind.Normal || d.Parapet || d.Ceil - d.Floor < 560)
            return false;
        return cover switch
        {
            "TOMB" => d.FloorTex != "FLOOR_PLANKS"
                && (d.Sky || d.Wall is "WALL_RUBBLE" or "WALL_RUBBLE_MOSS" or "WALL_ASHLAR_MOSS" or "WALL_BONES"),
            "BOOKCASE" => d.Zone > 0
                && !d.Sky
                && d.Wall is "WALL_ASHLAR" or "WALL_BRICK" or "WALL_SAND"
                && d.FloorTex is "FLOOR_PLANKS" or "FLOOR_FLAG",
            _ => true,
        };
    }

    /// <summary>Lo que no molesta: hierbas, huesos, manchas y lo que cuelga del techo.</summary>
    static bool InWay(MapObject o) =>
        o.Kind != 'D' || o.Name is not ("WEEDS" or "BONEPILE" or "MUSH" or "STAIN" or "RUG") && Decor.Items[o.Name].Where != Decor.At.Hang;

    static bool OnWall(MapObject o) => o.Kind == 'D' && Decor.Items[o.Name].Where is (Decor.At.Wall or Decor.At.Stand);

    /// <summary>La celda a t pasos a la derecha de la tapa y d hacia dentro de la pared.</summary>
    static (int x, int y) At(int x, int y, int side, int d, int t)
    {
        var (dx, dy, _) = Sides[side];
        return (x + dx * d + dy * t, y + dy * d - dx * t);
    }

    /// <summary>¿Está libre la pared, de la celda from a la to, sin nada colgado ni delante?</summary>
    static bool Clear(GridMap m, int x, int y, int side, int from, int to)
    {
        for (int t = from; t <= to; t++)
        {
            var (cx, cy) = At(x, y, side, 0, t);
            var (bx, by) = At(x, y, side, 1, t);
            if (Rock(m, cx, cy) || m.Cells[cx, cy] != m.Cells[x, y] || m.WaterAt(cx, cy) != int.MinValue || !Rock(m, bx, by))
                return false;
            if (m.Objects.Any(o => InWay(o) && o.Over.Any(c => o.X + c.x == cx && o.Y + c.y == cy)))
                return false;
        }
        // ni nada ancho al lado, que llegue hasta aquí
        var a = At(x, y, side, 0, from - 1);
        var b = At(x, y, side, 0, to + 1);
        return !m.Objects.Any(o => OnWall(o) && ((o.X, o.Y) == a || (o.X, o.Y) == b));
    }

    /// <summary>Paredes libres: lisas, o con sitio para una tapa nueva.</summary>
    static IEnumerable<Spot> Free(GridMap m, string cover, bool[,] reach)
    {
        for (int y = 0; y < m.H; y++)
        for (int x = 0; x < m.W; x++)
        {
            if (Rock(m, x, y) || !reach[x, y] || !Suits(cover, m.Rooms[m.Cells[x, y]]))
                continue;
            for (int s = 0; s < 4; s++)
            {
                if (
                    !Clear(m, x, y, s, -1, 1)
                    || m.Objects.Any(o => InWay(o) && !OnWall(o) && o.Over.Any(c => Near((o.X + c.x, o.Y + c.y), x, y) < 2))
                )
                    continue;
                int tag =
                    cover != "BOOKCASE" ? Sink
                    : Clear(m, x, y, s, 2, 2) ? Right
                    : Clear(m, x, y, s, -2, -2) ? Left
                    : 0;
                if (tag != 0)
                    yield return new Spot(x, y, s, 0, 0, tag, cover, -1);
            }
        }
    }

    /// <summary>Muebles y adornos que ya están contra una pared y se pueden hundir en el suelo.</summary>
    static IEnumerable<Spot> Used(GridMap m, bool[,] reach)
    {
        for (int i = 0; i < m.Objects.Count; i++)
        {
            var o = m.Objects[i];
            if (o.Kind != 'D' || o.Tag != 0 || o.Turn < 0 && !OnWall(o) || Decor.Items[o.Name].Glow || Lit.Contains(o.Name))
                continue;
            var (w, h) = Decor.Tiles.Size("D_" + o.Name);
            if (w < 24 || h < 30 || h > 96 || o.Turn >= 0 && Decor.Tiles.Box(o.Name).d > 100 || !reach[o.X, o.Y])
                continue;
            int s = Array.FindIndex(Sides, q => q.ang == (o.Turn >= 0 ? o.Turn * 512 : o.Ang));
            var (bx, by) = At(o.X, o.Y, s, 1, 0);
            if (!Rock(m, bx, by) || !Suits(Decoration, m.Rooms[m.Cells[o.X, o.Y]]) || m.WaterAt(o.X, o.Y) != int.MinValue)
                continue;
            // lo que ocupa a lo largo de la pared
            var span = Enumerable.Range(-3, 7).Where(t => o.Over.Any(c => At(o.X, o.Y, s, 0, t) == (o.X + c.x, o.Y + c.y))).ToList();
            if (span.Count is 0 or > 2 || !span.Contains(0))
                continue;
            // si otro mueble pisa esas celdas, quitar este no deja pasar
            var mine = o.Over.Select(c => (o.X + c.x, o.Y + c.y)).ToHashSet();
            if (m.Objects.Any(b => b != o && InWay(b) && !OnWall(b) && b.Over.Any(c => mine.Contains((b.X + c.x, b.Y + c.y)))))
                continue;
            yield return new Spot(o.X, o.Y, s, span.Min(), span.Max(), Sink, o.Name, i);
        }
    }

    /// <summary>
    /// Excava un paso y un escondite detrás de una pared, y pone la tapa. room: celdas que sobresale el escondite a cada lado del
    /// paso; de hondo, dos. Falso si no cabe en ninguna parte a apart celdas de los otros secretos.
    /// </summary>
    static bool Dig(
        GridMap m,
        Random rng,
        string cover,
        bool[,] reach,
        List<(int x, int y)> dug,
        HashSet<string> names,
        int apart,
        int room
    )
    {
        // roca maciza en el hueco y a su alrededor, sin salirse del mapa ni meterse en lo que se inunda
        bool Solid((int x, int y) c, int floor) =>
            c.x > 0
            && c.y > 0
            && c.x < m.W - 1
            && c.y < m.H - 1
            && m.Cells[c.x, c.y] == '#'
            && !m.Pools.Any(p => c.x >= p.x0 && c.x <= p.x1 && c.y >= p.y0 && c.y <= p.y1 && p.level > floor);
        bool Fits(Spot p)
        {
            if (dug.Any(o => Near(o, p.X, p.Y) < apart) || Near((m.Start.x, m.Start.y), p.X, p.Y) < 6 || names.Contains(p.Cover))
                return false;
            int floor = m.Rooms[m.Cells[p.X, p.Y]].Floor;
            for (int d = -1; d >= -2; d--) // delante, sitio para plantarse
            {
                var (x, y) = At(p.X, p.Y, p.Side, d, 0);
                if (Rock(m, x, y) || Math.Abs(m.Rooms[m.Cells[x, y]].Floor - floor) > 80)
                    return false;
            }
            for (int d = 1; d <= 4; d++)
            for (int t = p.From - room - 1; t <= p.To + room + 1; t++)
                if ((d > 1 || t >= p.From - 1 && t <= p.To + 1) && !Solid(At(p.X, p.Y, p.Side, d, t), floor))
                    return false;
            return true;
        }
        var spots = (cover == Decoration ? Used(m, reach) : Free(m, cover, reach)).Where(Fits).ToList();
        if (spots.Count == 0)
            return false;
        // primero la clase de adorno, para que no salga siempre el que más abunda
        var kinds = spots.Select(p => p.Cover).Distinct().OrderBy(n => n, StringComparer.Ordinal).ToList();
        string kind = kinds[rng.Next(kinds.Count)];
        spots = spots.Where(p => p.Cover == kind).ToList();
        // las estanterías, mejor donde ya haya libros: entre otras no llaman la atención
        if (cover == "BOOKCASE")
        {
            var among = spots
                .Where(p => m.Objects.Any(o => o.Name is "BOOKCASE" or "BOOKS" or "BOOKROW" && Near((o.X, o.Y), p.X, p.Y) < 8))
                .ToList();
            if (among.Count > 0)
                spots = among;
        }
        var at = spots[rng.Next(spots.Count)];
        var hall = m.Rooms[m.Cells[at.X, at.Y]];
        bool crypt = hall.FloorTex != "FLOOR_PLANKS" && hall.Wall is not ("WALL_BRICK" or "WALL_SAND" or "WALL_ASHLAR");
        string wall = crypt ? "WALL_RUBBLE_MOSS" : "WALL_BRICK",
            under = crypt ? "FLOOR_DIRT" : "FLOOR_PLANKS",
            over = crypt ? "CEIL_VAULT" : "CEIL_BEAMS";
        int f = hall.Floor;
        char door = m.Def(f, f + 512, hall.Wall, under, over, hall.Shade, RoomKind.SecretDoor),
            den = m.Def(f, f + 576, wall, under, over, 11, RoomKind.Secret);
        void Set(int d, int t, char c)
        {
            var (x, y) = At(at.X, at.Y, at.Side, d, t);
            m.Cells[x, y] = c;
        }
        for (int t = at.From; t <= at.To; t++)
            Set(1, t, door);
        for (int d = 2; d <= 3; d++)
        for (int t = at.From - room; t <= at.To + room; t++)
            Set(d, t, den);
        string loot = Loot[rng.Next(Loot.Length)];
        bool wide = at.To - at.From + 2 * room > 0;
        for (int i = 0; i < loot.Length; i++)
        {
            var c = wide ? At(at.X, at.Y, at.Side, 3, i == 0 ? at.From - room : at.To + room) : At(at.X, at.Y, at.Side, 3 - i, at.From);
            m.Put(c.x, c.y, loot[i]);
        }
        int ang = Sides[at.Side].ang;
        if (at.Object >= 0)
            m.Objects[at.Object] = m.Objects[at.Object] with { Tag = at.Tag, Ang = ang };
        else if (cover != Wall)
            m.Objects.Add(new MapObject(at.X, at.Y, 'D', ang, cover) { Tag = at.Tag });
        dug.Add((at.X, at.Y));
        if (cover != Wall)
            names.Add(at.Cover);
        if (Environment.GetEnvironmentVariable("DECOR") != null)
            Console.WriteLine($"  secreto en la zona {hall.Zone}, tras {(cover == Wall ? "la pared" : at.Cover)}: {at.X},{at.Y}");
        return true;
    }
}

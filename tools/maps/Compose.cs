namespace Forge;

/// <summary>Junta varias zonas en un nivel: las coloca, las une con pasadizos y pone el portón y la salida.</summary>
public static class Compose
{
    const int Gap = 10,
        Edge = 9;

    /// <summary>
    /// cols: en cuántas columnas se reparten las zonas; wall y floor: de qué son sus pasadizos; chests: cuántas medallas lleva
    /// cada zona.
    /// </summary>
    public static GridMap Level(int seed, int cols, string wall, string floor, int[] chests, params Zone[] zones)
    {
        var rng = new Random(seed);
        int n = zones.Length,
            rows = (n + cols - 1) / cols;
        // las zonas van en serpentina; de todos los repartos con espejos, el de pasadizos más cortos
        int cw = zones.Max(z => z.M.W),
            ch = zones.Max(z => z.M.H);
        (long cost, int shape, int flips) best = (long.MaxValue, 0, 0);
        (int x, int y) Cell(int i, int shape)
        {
            int q,
                r;
            if ((shape & 4) == 0)
            {
                r = i / cols;
                q = i % cols;
                if (r % 2 == 1)
                    q = cols - 1 - q;
            }
            else
            {
                q = i / rows;
                r = i % rows;
                if (q % 2 == 1)
                    r = rows - 1 - r;
            }
            if ((shape & 1) != 0)
                q = cols - 1 - q;
            if ((shape & 2) != 0)
                r = rows - 1 - r;
            return (q, r);
        }
        for (int shape = 0; shape < 8; shape++)
        {
            var at0 = Place(shape);
            if (at0 == null)
                continue;
            for (int f = 0; f < 1 << 2 * n; f++)
            {
                long cost = 0;
                for (int i = 0; i + 1 < n && cost < best.cost; i++)
                {
                    var (_, a) = zones[i].Ports((f >> 2 * i & 1) != 0, (f >> 2 * i + 1 & 1) != 0);
                    var (b, _) = zones[i + 1].Ports((f >> 2 * i + 2 & 1) != 0, (f >> 2 * i + 3 & 1) != 0);
                    var (ax, ay) = at0[i];
                    var (bx, by) = at0[i + 1];
                    int dx = bx + b.X + 5 * b.Dx - ax - a.X - 5 * a.Dx,
                        dy = by + b.Y + 5 * b.Dy - ay - a.Y - 5 * a.Dy;
                    cost += Math.Abs(dx) + Math.Abs(dy) + (a.Dx * dx + a.Dy * dy < 0 ? 40 : 0) + (b.Dx * dx + b.Dy * dy > 0 ? 40 : 0);
                }
                if (cost < best.cost)
                    best = (cost, shape, f);
            }
        }
        (int x, int y)[]? Place(int shape)
        { // cada columna, tan ancha como su zona más ancha; cada fila, tan alta como la más alta
            var c = new (int x, int y)[n];
            for (int i = 0; i < n; i++)
            {
                c[i] = Cell(i, shape);
                if (c[i].x < 0 || c[i].y < 0 || c[i].x >= cols || c[i].y >= rows)
                    return null;
            }
            var wide = new int[cols];
            var high = new int[rows];
            for (int i = 0; i < n; i++)
            {
                wide[c[i].x] = Math.Max(wide[c[i].x], zones[i].M.W);
                high[c[i].y] = Math.Max(high[c[i].y], zones[i].M.H);
            }
            // dentro de su hueco, cada zona a un lado o a otro: que no queden en fila
            return c.Select(
                    (p, i) =>
                        (
                            Edge + wide.Take(p.x).Sum(v => v + Gap) + (wide[p.x] - zones[i].M.W) * ((seed + i * 5) % 3) / 2,
                            Edge + high.Take(p.y).Sum(v => v + Gap) + (high[p.y] - zones[i].M.H) * ((seed + i * 7) % 4) / 3
                        )
                )
                .ToArray();
        }
        var at = Place(best.shape)!;
        int W = at.Zip(zones, (p, z) => p.x + z.M.W).Max() + Edge,
            H = at.Zip(zones, (p, z) => p.y + z.M.H).Max() + Edge;
        var big = new GridMap(W, H);
        int lift = 0;
        char key = '\u1000';
        var names = new Dictionary<(int, char), char>();
        int begin = Math.Max(Array.FindIndex(zones, z => z.Begin), 0);
        int FloorAt(Zone z, Port p) => z.M.Rooms[z.M.Cells[p.X, p.Y]].Floor;
        for (int i = 0; i < n; i++)
        {
            var z = zones[i];
            z.Flip((best.flips >> 2 * i & 1) != 0, (best.flips >> 2 * i + 1 & 1) != 0);
            z.Fill(chests[i]);
            if (i > 0)
                lift += FloorAt(zones[i - 1], zones[i - 1].Out) - FloorAt(z, z.In); // a la altura por la que se sale de la anterior
            var (ox, oy) = at[i];
            if (i == begin)
                big.Start =
                    z.M.Start.x == z.In.X && z.M.Start.y == z.In.Y && !z.Ready
                        ? (
                            ox + z.In.X,
                            oy + z.In.Y,
                            z.In.Dx > 0 ? 1024
                            : z.In.Dx < 0 ? 0
                            : z.In.Dy > 0 ? 1536
                            : 512
                        )
                        : (ox + z.M.Start.x, oy + z.M.Start.y, z.M.Start.ang);
            for (int y = 0; y < z.M.H; y++)
            for (int x = 0; x < z.M.W; x++)
            {
                char c = z.M.Cells[x, y];
                if (c == '#')
                    continue;
                if (!names.TryGetValue((i, c), out char k))
                {
                    k = names[(i, c)] = key++;
                    var d = z.M.Rooms[c];
                    if (i < n - 1 || !z.Final)
                    {
                        if (d.Kind == RoomKind.ExitDoor)
                            d = d with { Kind = RoomKind.Door };
                        if (d.Kind == RoomKind.Exit)
                            d = d with { Kind = RoomKind.Normal, Shade = 8 };
                    }
                    big.Room(d with { Key = k, Floor = d.Floor + lift, Ceil = d.Ceil + lift, Zone = z.Id });
                }
                big.Cells[ox + x, oy + y] = k;
            }
            foreach (var (x0, y0, x1, y1, level) in z.M.Pools)
                big.Flood(ox + x0, oy + y0, ox + x1, oy + y1, level + lift);
            foreach (var o in z.M.Objects)
                big.Objects.Add(o with { X = o.X + ox, Y = o.Y + oy });
            if (i == n - 1)
            {
                if (!z.Final)
                    Gate(big, ox + z.Out.X, oy + z.Out.Y, z.Out, FloorAt(z, z.Out) + lift);
            }
        }
        lift = 0;
        for (int i = 0; i + 1 < n; i++)
        {
            if (i > 0)
                lift += FloorAt(zones[i - 1], zones[i - 1].Out) - FloorAt(zones[i], zones[i].In);
            Passage(big, rng, at[i], zones[i].Out, at[i + 1], zones[i + 1].In, FloorAt(zones[i], zones[i].Out) + lift, i, wall, floor);
        }
        if (zones[0].Id == Zones.Dungeon)
            ClearBack(big);
        Secrets.Hide(big, seed);
        Undead.Bury(big, seed, zones.Select((z, i) => (z, at[i].x, at[i].y)));
        return big;
    }

    /// <summary>
    /// En la celda del principio el juego pone un ataúd contra la pared que el preso tiene a la espalda (Game.PlaceCasket): ahí no
    /// puede haber nada.
    /// </summary>
    static void ClearBack(GridMap m)
    {
        var (sx, sy, ang) = m.Start;
        int t = (ang + 256) / 512 & 3;
        var (fx, fy) = new[] { (1, 0), (0, 1), (-1, 0), (0, -1) }[t];
        bool In(int x, int y) => m.Cells[x, y] == m.Cells[sx, sy];
        int bx = sx,
            by = sy;
        while (In(bx - fx, by - fy))
            (bx, by) = (bx - fx, by - fy);
        int a = 0,
            b = 0;
        while (In(bx - fy * (a + 1), by + fx * (a + 1)))
            a++;
        while (In(bx + fy * (b + 1), by - fx * (b + 1)))
            b++;
        float mid = (a - b) / 2f;
        m.Objects.RemoveAll(o =>
            o.Kind is not ('c' or 't' or 'n')
            && o.Over.Any(c =>
            {
                int x = o.X + c.x - bx,
                    y = o.Y + c.y - by;
                int deep = x * fx + y * fy;
                float along = -x * fy + y * fx - mid;
                return deep is >= 0 and <= 2 && Math.Abs(along) <= 2;
            })
            && !(o.Kind == 'D' && Decor.Items[o.Name].Where is (Decor.At.Wall or Decor.At.Stand or Decor.At.Hang))
        );
    }

    /// <summary>Un umbral, el portón y la sala de salida, hacia fuera del paso p.</summary>
    static void Gate(GridMap m, int x, int y, Port p, int floor)
    {
        void Band(int from, int to, int side, char c)
        {
            for (int i = from; i <= to; i++)
            for (int j = -side; j <= 1 + side; j++)
                m.Cells[x + p.Dx * i + (p.Dx == 0 ? j : 0), y + p.Dy * i + (p.Dy == 0 ? j : 0)] = c;
        }
        Band(1, 2, 0, m.Def(floor, floor + 896, "WALL_ASHLAR", "FLOOR_FLAG", "CEIL_VAULT", 6));
        Band(3, 3, 0, m.Def(floor, floor + 896, "DOORFRAME", "FLOOR_FLAG", "DOORFRAME", 2, RoomKind.ExitDoor));
        Band(4, 7, 1, m.Def(floor, floor + 896, "WALL_ASHLAR", "FLOOR_FLAG", "CEIL_VAULT", 0, RoomKind.Exit));
    }

    /// <summary>Un pasadizo de dos celdas de ancho por la roca, de una zona a la siguiente, sin tocar nada más.</summary>
    static void Passage(
        GridMap m,
        Random rng,
        (int x, int y) a,
        Port from,
        (int x, int y) b,
        Port to,
        int floor,
        int index,
        string wall,
        string ground
    )
    {
        int W = m.W,
            H = m.H;
        (int x, int y) s =
                (
                    a.x
                        + from.X
                        + from.Dx
                            * (
                                from.Dx > 0 ? 1
                                : from.Dx < 0 ? 2
                                : 0
                            ),
                    a.y
                        + from.Y
                        + from.Dy
                            * (
                                from.Dy > 0 ? 1
                                : from.Dy < 0 ? 2
                                : 0
                            )
                ),
            e =
                (
                    b.x
                        + to.X
                        + to.Dx
                            * (
                                to.Dx > 0 ? 1
                                : to.Dx < 0 ? 2
                                : 0
                            ),
                    b.y
                        + to.Y
                        + to.Dy
                            * (
                                to.Dy > 0 ? 1
                                : to.Dy < 0 ? 2
                                : 0
                            )
                );
        // los dos primeros pasos, rectos; luego, por donde quepa
        var head = new List<(int x, int y)> { s, (s.x + from.Dx, s.y + from.Dy), (s.x + 2 * from.Dx, s.y + 2 * from.Dy) };
        var tail = new List<(int x, int y)> { (e.x + 2 * to.Dx, e.y + 2 * to.Dy), (e.x + to.Dx, e.y + to.Dy), e };
        bool Free(int x, int y)
        {
            for (int j = -1; j <= 2; j++)
            for (int i = -1; i <= 2; i++)
                if (x + i < 0 || y + j < 0 || x + i >= W || y + j >= H || m.Cells[x + i, y + j] != '#')
                    return false;
            return true;
        }
        var dist = new Dictionary<(int x, int y, int d), int>();
        var prev = new Dictionary<(int x, int y, int d), (int x, int y, int d)>();
        var q = new PriorityQueue<(int x, int y, int d), int>();
        var dir = new[] { (1, 0), (-1, 0), (0, 1), (0, -1) };
        int d0 = Array.IndexOf(dir, (from.Dx, from.Dy)),
            d1 = Array.IndexOf(dir, (-to.Dx, -to.Dy));
        var first = (head[2].x, head[2].y, d0);
        dist[first] = 0;
        q.Enqueue(first, 0);
        (int x, int y, int d)? end = null;
        while (q.TryDequeue(out var c, out int cost))
        {
            if (cost > dist[c])
                continue;
            if (c.x == tail[0].x && c.y == tail[0].y && (c.d ^ 1) != d1)
            {
                end = c;
                break;
            }
            for (int d = 0; d < 4; d++)
            {
                if ((d ^ 1) == c.d)
                    continue;
                var (dx, dy) = dir[d];
                var k = (c.x + dx, c.y + dy, d);
                int v = cost + 1 + (d == c.d ? 0 : 6);
                if (!Free(c.x + dx, c.y + dy) || dist.TryGetValue(k, out int old) && old <= v)
                    continue;
                dist[k] = v;
                prev[k] = c;
                q.Enqueue(k, v);
            }
        }
        if (end == null)
            throw new Exception("No hay por dónde unir las zonas " + (index + 1) + " y " + (index + 2));
        var mid = new List<(int x, int y)>();
        for (var c = end.Value; ; c = prev[c])
        {
            mid.Add((c.x, c.y));
            if (!prev.ContainsKey(c))
                break;
        }
        mid.Reverse();
        var path = head.Take(2).Concat(mid).Concat(tail.Skip(1)).ToList();
        char hall = m.Def(floor, floor + 640, wall, ground, "CEIL_VAULT", 9);
        foreach (var (x, y) in path)
            m.Fill(x, y, x + 1, y + 1, hall);
        char door = m.Def(floor, floor + 640, "DOORFRAME", "FLOOR_FLAG", "DOORFRAME", 8, RoomKind.Door);
        var (tx, ty) = tail[1];
        if (to.Dx != 0)
            m.Fill(tx, ty, tx, ty + 1, door);
        else
            m.Fill(tx, ty, tx + 1, ty, door);
        for (int i = 4; i < path.Count - 5; i += 7) // antorchas a un lado y otro, y algún guardián
        {
            var (x, y) = path[i];
            var spot = new[] { (x, y), (x + 1, y + 1), (x + 1, y), (x, y + 1) }.Skip(i % 2).First();
            bool rock = new[] { (1, 0), (-1, 0), (0, 1), (0, -1) }.Any(d => m.Cells[spot.Item1 + d.Item1, spot.Item2 + d.Item2] == '#');
            if (rock)
                m.Put(spot.Item1, spot.Item2, 't');
            if (i % 3 == 0 && path.Count > 24)
                m.Put(x + 1, y, "gh"[rng.Next(2)]);
        }
        if (path.Count > 20)
        {
            var (x, y) = path[path.Count / 2];
            m.Put(x, y, "aBCm"[rng.Next(4)]);
        }
    }
}

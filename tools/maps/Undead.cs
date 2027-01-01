namespace Forge;

/// <summary>
/// Entierra a los zombis. Va lo último, con su propio azar, para que nada de lo demás cambie de sitio. Solo bajo tierra, barro o
/// hierba, que de la piedra no se sale, y en grupos, con sitio libre alrededor.
/// </summary>
public static class Undead
{
    public static void Bury(GridMap m, int seed, IEnumerable<(Zone zone, int x, int y)> zones)
    {
        var rng = new Random(seed * 101 + 13);
        var reach = m.Reach(m.Start.x, m.Start.y);
        // las hierbas y las setas no estorban
        var taken = m
            .Objects.Where(o => o.Kind != 'D' || o.Name is not ("WEEDS" or "MUSH" or "STAIN"))
            .SelectMany(o => o.Over.Select(c => (x: o.X + c.x, y: o.Y + c.y)))
            .ToHashSet();
        bool Soft(int x, int y)
        {
            if (!reach[x, y] || m.WaterAt(x, y) != int.MinValue)
                return false;
            var d = m.Rooms[m.Cells[x, y]];
            if (d.Kind != RoomKind.Normal || d.Parapet || d.FloorTex is not ("FLOOR_DIRT" or "FLOOR_MUD" or "FLOOR_GRASS"))
                return false;
            for (int j = -1; j <= 1; j++)
            for (int i = -1; i <= 1; i++)
                if (m.Cells[x + i, y + j] != m.Cells[x, y] || taken.Contains((x + i, y + j)))
                    return false;
            return true;
        }
        static int Far((int x, int y) a, (int x, int y) b) => Math.Max(Math.Abs(a.x - b.x), Math.Abs(a.y - b.y));
        foreach (var (zone, x0, y0) in zones)
        {
            if (zone.Graves == 0)
                continue;
            var cells = new List<(int x, int y)>();
            for (int y = y0 + 1; y < y0 + zone.M.H - 1; y++)
            for (int x = x0 + 1; x < x0 + zone.M.W - 1; x++)
                if (m.Cells[x, y] != '#' && Soft(x, y) && Far((x, y), (m.Start.x, m.Start.y)) > 12)
                    cells.Add((x, y));
            var put = new List<(int x, int y)>();
            var heads = new List<(int x, int y)>(); // el primero de cada grupo
            for (int left = zone.Graves, tries = 0; left > 0; tries++)
            {
                if (tries > 2000)
                    throw new Exception($"Zona {zone.Id}: no caben los zombis ({cells.Count} celdas)");
                var head = cells.Count > 0 ? cells[rng.Next(cells.Count)] : default;
                if (cells.Count == 0 || heads.Any(h => Far(h, head) < 14 - tries / 200))
                    continue;
                heads.Add(head);
                var group = cells.Where(c => Far(c, head) <= 4).OrderBy(c => c == head ? 0 : 1 + rng.NextDouble()).ToList();
                int want = Math.Min(left, 2 + rng.Next(2));
                foreach (var c in group)
                {
                    if (want == 0)
                        break;
                    if (put.Any(p => Far(p, c) < 2))
                        continue;
                    m.Put(c.x, c.y, 'u');
                    put.Add(c);
                    want--;
                    left--;
                }
            }
        }
    }
}

namespace Forge;

/// <summary>Las habitaciones por su oficio: con qué se hacen y cómo se colocan sus muebles. «@kitchen» en Furnisher.Room.</summary>
public sealed partial class Furnisher
{
    public sealed record Theme(string Wall, string Floor, string Ceil, Action<Suite> Fit);

    const string Brick = "WALL_BRICK",
        Ash = "WALL_ASHLAR",
        Moss = "WALL_ASHLAR_MOSS",
        Rub = "WALL_RUBBLE",
        Sand = "WALL_SAND",
        Bone = "WALL_BONES",
        Flag = "FLOOR_FLAG",
        Dirt = "FLOOR_DIRT",
        Planks = "FLOOR_PLANKS",
        Vault = "CEIL_VAULT",
        Beams = "CEIL_BEAMS";

    public static readonly Dictionary<string, Theme> Themes = new()
    {
        ["kitchen"] = new(Brick, Flag, Beams, s =>
            s.Line("STOVE")
                .Line("DRESSER COUNTER SINK COUNTER DRESSER", 8)
                .Islands("COUNTER", 2)
                .Some("OVEN KNIVES*2 SHELF*2 HAMS*3 CAULDRON BASKET*3 SACKS*2 URN*2 STOOL")
        ),
        ["pantry"] = new(Brick, Flag, Vault, s =>
            s.Line("JARS DRESSER", 4).Line("CASKS").Islands("COUNTER", 2).Some("HAMS*4 SACKS*4 BASKET*5 CRATE*3 SHELF*3 URN*4")
        ),
        ["library"] = new(Brick, Planks, Beams, s =>
            s.Line("BOOKCASE", 16).Aisles("BOOKROW").Middle("DESK", "CHAIR").Some("LECTERN GLOBE BOOKPILE*4 CANDLES*2 RUG LAMP")
        ),
        ["stacks"] = new(Ash, Planks, Beams, s => // la gran biblioteca: estantes por todas las paredes
            s.Line("BOOKCASE", 160).Islands("DESK", 5, "CHAIR").Some("LECTERN*3 GLOBE*2 BOOKPILE*8 CANDLES*4 RUG*3 LAMP*3")
        ),
        ["smelter"] = new(Brick, Dirt, Beams, s => s.Line("FORGE").Line("WORKBENCH").Some("ORE*5 STAIN*2 URN")),
        ["study"] = new(Ash, Planks, Beams, s =>
            s.Middle("DESK", "CHAIR")
                .Line("HEARTH")
                .Line("BOOKCASE", 7)
                .Islands("GLOBE LECTERN", 2)
                .Some("RUG*3 GLOBE BOOKPILE*4 PAINTING*3 TAPESTRY PLANTER*2 CANDLES LAMP")
        ),
        ["scriptorium"] = new(Ash, Planks, Vault, s =>
            s.Rows("DESK", "CHAIR").Line("BOOKCASE", 6).Some("LECTERN*2 BOOKPILE*4 CANDLES*3 TAPESTRY PAINTING")
        ),
        ["bedroom"] = new(Ash, Planks, Beams, s =>
            s.Beds("CANOPY", 1)
                .Line("HEARTH")
                .Line("WARDROBE VANITY WARDROBE", 3)
                .Islands("GAMES", 1, "CHAIR")
                .Line("BENCH DESK", 2, 60)
                .Some("RUG*4 PAINTING*3 TAPESTRY*2 PLANTER*2 CANDLES*2 CHAIR BOOKPILE URN")
        ),
        ["dormitory"] = new(Rub, Planks, Beams, s =>
            s.Beds("BED", 14).Middle("TABLE", "STOOL").Line("WARDROBE", 2).Some("CANDLES*2 SHELF*2 ARMS LAMP")
        ),
        ["infirmary"] = new(Ash, Flag, Vault, s =>
            s.Beds("BED", 10).Middle("TABLE", "STOOL").Line("JARS", 2).Line("SINK").Some("URN*3 CANDLES*3 STAIN*4 BASKET STOOL*2")
        ),
        ["dining"] = new(Ash, Planks, Beams, s =>
            s.Middle("BANQUET", "CHAIR")
                .Line("HEARTH")
                .Line("DRESSER", 2)
                .Some("RUG*3 LAMP*2 TAPESTRY*3 PAINTING*3 TROPHY*2 PLANTER*2 CANDLES*2")
        ),
        ["mess"] = new(Rub, Flag, Beams, s =>
            s.Rows("TABLE", "BENCH").Line("CASKS HEARTH", 2).Some("TROPHY*2 ARMS*2 SHELF BASKET LAMP CANDLES")
        ),
        ["armory"] = new(Ash, Flag, Beams, s =>
            s.Line("ARMOR", 6, 40).Line("SPEARS", 5, 20).Islands("SPEARS", 3).Line("GRINDER").Some("ARMS*6 CRATE*2 DUMMY*2 STOOL")
        ),
        ["guardroom"] = new(Ash, Planks, Beams, s =>
            s.Middle("GAMES", "STOOL").Line("SPEARS").Beds("BED", 3).Line("HEARTH").Some("ARMS*2 CRATE*2 SACKS SHELF CASKS PAINTING")
        ),
        ["council"] = new(Ash, Planks, Beams, s =>
            s.Middle("MAPTABLE", "CHAIR")
                .Line("BOOKCASE ARMOR BOOKCASE", 5, 24)
                .Line("BENCH", 3, 60)
                .Some("TAPESTRY*4 BANNER*3 GLOBE LECTERN CANDLES*3 RUG*4 LAMP")
        ),
        ["forge"] = new(Brick, Flag, Beams, s =>
            s.Line("FORGE").Line("WORKBENCH", 2).Line("SINK").Islands("ANVIL GRINDER ANVIL", 3).Some("ORE*3 TOOLS*4 ARMS*2 CRATE*2 CART")
        ),
        ["workshop"] = new(Brick, Planks, Beams, s =>
            s.Line("WORKBENCH", 4).Islands("WORKBENCH", 3, "STOOL").Some("GRINDER TOOLS*5 CRATE*3 CART STOOL*2 SHELF*2")
        ),
        ["weaving"] = new(Sand, Planks, Beams, s =>
            s.Rows("LOOM", "STOOL").Line("WARDROBE", 2).Some("URN*2 TAPESTRY*5 RUG PLANTER CANDLES")
        ),
        ["store"] = new(Brick, Planks, Beams, s =>
            s.Line("CRATE SACKS CRATE CRATE", 9, 12).Islands("CRATE CASKS CRATE", 4).Some("SHELF*4 URN*3 TOOLS CART BASKET*2")
        ),
        ["cellar"] = new(Rub, Dirt, Vault, s =>
            s.Line("CASKS CASKS WINERACK", 9).Aisles("WINERACK").Some("BARREL*3 CRATE URN*3 CANDLES*2 STOOL")
        ),
        ["chapel"] = new(Moss, Flag, Vault, s => s.Nave().Some("STATUE*3 FONT CANDLES*4 TAPESTRY*3 NICHE*2 LAMP")),
        ["lab"] = new(Moss, Flag, Vault, s =>
            s.Line("ALCHEMY JARS ALCHEMY JARS BOOKCASE", 6)
                .Islands("ALCHEMY", 2, "STOOL")
                .Some("CAULDRON*2 LECTERN GLOBE BOOKPILE*3 MUSH*3 CAGE CANDLES STAIN")
        ),
        ["treasury"] = new(Ash, Flag, Vault, s =>
            s.Islands("COINS", 6).Line("ARMOR STATUE", 4, 50).Some("COINS*5 URN*3 TAPESTRY*2 PAINTING*2 CRATE*2 CANDLES*2")
        ),
        ["bath"] = new(Sand, Flag, Vault, s =>
            s.Line("TUB", 4, 40).Line("SINK VANITY SINK", 3).Line("BENCH", 2).Some("URN*4 PLANTER*3 STATUE CANDLES*3")
        ),
        ["music"] = new(Sand, Planks, Beams, s =>
            s.Line("ORGAN").Rows("BENCH", "").Some("HARP*2 LECTERN*2 TAPESTRY*3 PAINTING*3 CANDLES*3 PLANTER*2 RUG LAMP")
        ),
        ["games"] = new(Brick, Planks, Beams, s =>
            s.Islands("GAMES", 3, "CHAIR").Line("HEARTH").Line("WINERACK").Some("TROPHY*4 PAINTING*3 RUG*3 LAMP CASKS PLANTER CANDLES")
        ),
        ["trophies"] = new(Brick, Planks, Beams, s =>
            s.Middle("TABLE", "CHAIR")
                .Line("HEARTH")
                .Line("SPEARS ARMOR", 4, 40)
                .Line("BENCH", 2, 60)
                .Some("LAMP TROPHY*8 TAPESTRY*2 RUG*4 CANDLES*2")
        ),
        ["garden"] = new(Sand, Flag, Beams, s =>
            s.Line("PLANTER", 9, 60).Islands("PLANTER FONT PLANTER", 6).Some("BENCH*2 STATUE*2 URN*3 WEEDS*6 BASKET LECTERN")
        ),
        ["gallery"] = new(Sand, Planks, Beams, s =>
            s.Line("STATUE ARMOR", 6, 90).Islands("BENCH STATUE BENCH", 3).Some("PAINTING*9 TAPESTRY*3 PLANTER*3 RUG*4 LAMP CANDLES*2")
        ),
        ["throne"] = new(Ash, Flag, Vault, s =>
            s.Head("THRONE").Line("ARMOR STATUE", 6, 90).Some("RUG*3 TAPESTRY*5 CANDLES*6 LAMP*2 BANNER*2")
        ),
        ["torture"] = new(Rub, Dirt, Vault, s =>
            s.Islands("RACK", 3).Line("MAIDEN", 2, 60).Some("CHAINS*5 PRISONER*2 CAGE*2 TOOLS*2 STAIN*5 CAULDRON BONEPILE*2 CANDLES*2")
        ),
        ["stable"] = new(Brick, Dirt, Beams, s =>
            s.Line("HAY SACKS", 5, 50).Line("SINK").Line("WORKBENCH").Islands("HAY CART", 2).Some("CART BASKET*2 TOOLS*3 HAY CRATE*2 STOOL")
        ),
        ["tavern"] = new(Brick, Planks, Beams, s =>
            s.Line("CASKS WINERACK DRESSER", 3)
                .Islands("GAMES", 2, "STOOL")
                .Rows("TABLE", "BENCH")
                .Line("HEARTH")
                .Some("HAMS*2 TROPHY*2 LAMP SHELF")
        ),
        ["cottage"] = new(Brick, Planks, Beams, s =>
            s.Line("STOVE").Beds("BED", 2).Middle("TABLE", "CHAIR").Line("COUNTER WARDROBE", 2).Some("SHELF*2 BASKET*2 URN CANDLES RUG")
        ),
        ["tomb"] = new(Bone, Flag, Vault, s => s.Line("COFFIN", 7, 40).Head("ALTAR").Some("NICHE*4 CANDLES*3 URN*3 STATUE BONEPILE*2")),
        ["ossuary"] = new(Bone, Dirt, Vault, s => s.Some("BONEPILE*6 NICHE*5 URN*4 COFFIN*2 STAIN*2 CANDLES")),
        ["sarcophagi"] = new(Ash, Flag, Vault, s =>
            s.Line("STATUE COFFIN", 6, 50).Islands("ALTAR", 1).Some("NICHE*3 CANDLES*4 URN*2 TAPESTRY")
        ),
    };

    /// <summary>Una sala a medio amueblar: coloca grupos de muebles, cada uno en su sitio y mirando a donde debe.</summary>
    public sealed class Suite
    {
        readonly Furnisher f;
        readonly HashSet<(int x, int y)> set;
        readonly List<(int x, int y)> cells;
        readonly RoomDef def;
        readonly HashSet<(int, int)> keep = new(); // delante de las puertas y las escaleras no se pone nada
        readonly int x0,
            y0,
            x1,
            y1;

        // hacia dónde mira cada orientación: 0 +x, 1 +y, 2 -x, 3 -y (Spr.Turn)
        static readonly (int dx, int dy)[] Look = { (1, 0), (0, 1), (-1, 0), (0, -1) };

        internal Suite(Furnisher f, HashSet<(int x, int y)> set, List<(int x, int y)> cells, RoomDef def)
        {
            this.f = f;
            this.set = set;
            this.cells = cells;
            this.def = def;
            (x0, y0, x1, y1) = (cells.Min(c => c.x), cells.Min(c => c.y), cells.Max(c => c.x), cells.Max(c => c.y));
            foreach (var (x, y) in cells)
            foreach (var (dx, dy, _) in Sides)
                if (!f.Rock(x + dx, y + dy) && !set.Contains((x + dx, y + dy)))
                    for (int i = 0; i < 3; i++)
                        keep.Add((x - dx * i, y - dy * i));
        }

        int Wide => x1 - x0 + 1;
        int High => y1 - y0 + 1;

        /// <summary>Pone el mueble con su centro en (cx, cy), en unidades del mapa, si cabe entero y no cierra el paso.</summary>
        bool Put(string name, float cx, float cy, int turn, int air = 0)
        {
            var (w, d) = Decor.Tiles.Box(name);
            float hx = (turn & 1) == 0 ? d : w,
                hy = (turn & 1) == 0 ? w : d;
            const int C = GridMap.CELL;
            int In(float v) => (int)MathF.Floor(v / C);
            int height = HeightOf(name);
            if (height > def.Ceil - def.Floor + 240) // en el juego, los techos están un metro más altos
                return false;
            foreach (var (x, y) in Over(hx + air, hy + air))
                if (!set.Contains((x, y)))
                    return false;
            var over = Over(hx - 20, hy - 20).ToList();
            foreach (var c in over)
            {
                if (!set.Contains(c) || keep.Contains(c) || f.fixedAt.Contains(c))
                    return false;
                if (height > 290) // lo alto taparía una antorcha o un cuadro
                    for (int s = 0; s < 4; s++)
                        if (f.walls.Contains((c.x, c.y, s)))
                            return false;
            }
            if (f.boxes.Any(b => Math.Abs(b.x - cx) < b.hx + hx - 6 && Math.Abs(b.y - cy) < b.hy + hy - 6))
                return false;
            if (over.Any(c => f.Far2((f.m.Start.x, f.m.Start.y), c) < 3))
                return false;
            var fresh = over.Where(c => !f.solid.Contains(c)).ToList();
            if (over.Any(c => f.solid.Contains(c) && !f.tall.ContainsKey(c)))
                return false; // la celda es de un mueble de los sueltos
            f.solid.UnionWith(fresh);
            if (!f.Connected(set))
            {
                f.solid.ExceptWith(fresh);
                return false;
            }
            f.used.UnionWith(over);
            f.boxes.Add((cx, cy, hx, hy));
            foreach (var c in over)
                f.tall[c] = Math.Max(f.tall.GetValueOrDefault(c), height);
            int ax = In(cx),
                ay = In(cy);
            f.m.Objects.Add(
                new MapObject(ax, ay, 'D', 0, name)
                {
                    Turn = turn,
                    Ox = (int)cx - ax * C - C / 2,
                    Oy = (int)cy - ay * C - C / 2,
                    Over = over.Select(c => (c.x - ax, c.y - ay)).ToArray(),
                }
            );
            f.Placed++;
            return true;

            IEnumerable<(int x, int y)> Over(float a, float b)
            {
                for (int y = In(cy - b + 1); y <= In(cy + b - 1); y++)
                for (int x = In(cx - a + 1); x <= In(cx + a - 1); x++)
                    yield return (x, y);
            }
        }

        /// <summary>Los tramos de pared, de mayor a menor: celda de arranque, largo y hacia dónde mira la pared.</summary>
        List<(int x, int y, int n, int turn)> Runs()
        {
            var r = new List<(int x, int y, int n, int turn)>();
            for (int t = 0; t < 4; t++)
            {
                var (dx, dy) = Look[t];
                int ax = dx == 0 ? 1 : 0,
                    ay = 1 - ax;
                bool Wall(int x, int y) => set.Contains((x, y)) && f.Rock(x - dx, y - dy) && !keep.Contains((x, y));
                foreach (var (x, y) in cells)
                    if (Wall(x, y) && !Wall(x - ax, y - ay))
                    {
                        int n = 1;
                        while (Wall(x + n * ax, y + n * ay))
                            n++;
                        r.Add((x, y, n, t));
                    }
            }
            return r.OrderByDescending(q => q.n).ThenBy(_ => f.rng.Next()).ToList();
        }

        /// <summary>Muebles arrimados a la pared, en fila: names se repite hasta poner count; gap, lo que se dejan entre sí.</summary>
        public Suite Line(string names, int count = 1, int gap = 2)
        {
            before = f.boxes.Count;
            var list = names.Split(' ');
            int k = 0;
            var runs = Runs();
            if (count == 1 && runs.Count > 0) // una pieza sola: en el centro de una pared larga
                foreach (var (x, y, n, t) in runs.Where(q => q.n * 2 >= runs[0].n))
                    for (int off = 0; off <= n * 128; off += 64)
                        foreach (int s in new[] { -1, 1 })
                            if (At(list[0], x, y, n * 128 + s * off, t))
                                return this;
            foreach (var (x, y, n, t) in runs)
            {
                for (float u = gap / 2 + 4; k < count; )
                {
                    string name = list[k % list.Length];
                    float w = Decor.Tiles.Box(name).w;
                    if (u + 2 * w > n * 256)
                        break;
                    if (At(name, x, y, u + w, t))
                    {
                        u += 2 * w + gap;
                        k++;
                    }
                    else
                        u += 32;
                }
                if (k >= count)
                    break;
            }
            return this;
        }

        int before; // los muebles que ya había al empezar la fila

        bool At(string name, int x, int y, float along, int t)
        {
            var (w, d) = Decor.Tiles.Box(name);
            d += 4;
            var (dx, dy) = Look[t];
            float cx = dx == 0 ? x * 256 + along
                : dx > 0 ? x * 256 + d
                : (x + 1) * 256 - d,
                cy = dy == 0 ? y * 256 + along
                : dy > 0 ? y * 256 + d
                : (y + 1) * 256 - d,
                hx = dx == 0 ? w : d,
                hy = dx == 0 ? d : w;
            // que entre este y los de antes no quede un rincón al que no se llega: o se tocan o se pasa
            for (int i = 0; i < before; i++)
            {
                var b = f.boxes[i];
                float gx = Math.Abs(b.x - cx) - b.hx - hx,
                    gy = Math.Abs(b.y - cy) - b.hy - hy;
                if (gx < 200 && gy < 200 && Math.Max(gx, gy) > 12)
                    return false;
            }
            return Put(name, cx, cy, t);
        }

        /// <summary>Camas con el cabecero en la pared, a los dos lados de la sala.</summary>
        public Suite Beds(string name, int count)
        {
            var (w, d) = Decor.Tiles.Box(name);
            foreach (var (x, y, n, t) in Runs())
            {
                var (dx, dy) = Look[t];
                for (float u = d + 40; u + d < n * 256 && count > 0; )
                    // el cabecero está en -x del modelo; girado un cuarto de vuelta, queda contra la pared
                    if (
                        Put(
                            name,
                            dx == 0 ? x * 256 + u
                                : dx > 0 ? x * 256 + w + 4
                                : (x + 1) * 256 - w - 4,
                            dy == 0 ? y * 256 + u
                                : dy > 0 ? y * 256 + w + 4
                                : (y + 1) * 256 - w - 4,
                            (t + 3) & 3
                        )
                    )
                    {
                        count--;
                        u += 2 * d + 250;
                    }
                    else
                        u += 64;
            }
            return this;
        }

        /// <summary>Sillas a los lados de una mesa, mirando hacia ella.</summary>
        void Seats(string chair, float cx, float cy, int turn, string table)
        {
            if (chair == "")
                return;
            var (w, d) = Decor.Tiles.Box(table);
            var (cw, cd) = Decor.Tiles.Box(chair);
            bool along = (turn & 1) == 1; // la mesa, a lo largo de x
            bool desk = table is "DESK" or "LOOM";
            int n = desk || cw > w * 0.6f ? 1 : Math.Max(1, (int)(2 * w / (2 * cw + 50)));
            foreach (int s in desk ? new[] { 1 } : new[] { -1, 1 })
                for (int i = 0; i < n; i++)
                {
                    float a = (i + 0.5f) * 2 * w / n - w,
                        b = s * (d + cd + 10);
                    if (desk)
                        b *= turn is 0 or 1 ? 1 : -1;
                    int face = along ? (b > 0 ? 3 : 1) : (b > 0 ? 2 : 0);
                    Put(chair, cx + (along ? a : b), cy + (along ? b : a), face);
                }
            if (table is "BANQUET" or "MAPTABLE" or "GAMES") // y las cabeceras
                foreach (int s in new[] { -1, 1 })
                    Put(
                        chair,
                        cx + (along ? s * (w + cd + 10) : 0),
                        cy + (along ? 0 : s * (w + cd + 10)),
                        along ? (s > 0 ? 2 : 0) : (s > 0 ? 3 : 1)
                    );
        }

        /// <summary>La pieza principal, en el centro de la sala y a lo largo de ella, con sus asientos.</summary>
        public Suite Middle(string table, string chair = "")
        {
            bool wide = Wide >= High;
            int turn = wide ? 1 : 0,
                n = table is "DESK" or "MAPTABLE" ? 1 : Math.Clamp(Math.Max(Wide, High) / 9, 1, 3);
            for (int i = 0; i < n; i++)
                foreach (
                    var (x, y) in Spots(
                        (x0 + (wide ? Wide * (i + 0.5f) / n : Wide / 2f)) * 256,
                        (y0 + (wide ? High / 2f : High * (i + 0.5f) / n)) * 256
                    )
                )
                    if (Put(table, x, y, turn, 256))
                    {
                        Seats(chair, x, y, turn, table);
                        break;
                    }
            return this;
        }

        IEnumerable<(float x, float y)> Spots(float mx, float my) =>
            from p in (
                from y in Enumerable.Range(y0 * 2, High * 2 + 1)
                from x in Enumerable.Range(x0 * 2, Wide * 2 + 1)
                select (x: x * 128f, y: y * 128f)
            )
            orderby Math.Abs(p.x - mx) + Math.Abs(p.y - my)
            select p;

        /// <summary>Unas cuantas piezas sueltas por el medio, repartidas por igual: más cuanto más grande es la sala.</summary>
        public Suite Islands(string names, int count, string chair = "")
        {
            var list = names.Split(' ');
            count = Math.Min((int)MathF.Ceiling(count * Math.Clamp(cells.Count / 180f, 0.6f, 1.5f)), Math.Max(1, cells.Count / 32));
            bool wide = Wide >= High;
            int lanes = count > 3 && Math.Min(Wide, High) > 9 ? 2 : 1,
                each = (count + lanes - 1) / lanes;
            for (int i = 0; i < count; i++)
            {
                string name = list[i % list.Length];
                float k = (i / lanes + 1f) / (each + 1),
                    q = (i % lanes + 1f) / (lanes + 1),
                    mx = (x0 + Wide * (wide ? k : q)) * 256,
                    my = (y0 + High * (wide ? q : k)) * 256;
                foreach (var (x, y) in Spots(mx, my).Take(60))
                    if (Put(name, x, y, wide ? 1 : 0, 256))
                    {
                        Seats(chair, x, y, wide ? 1 : 0, name);
                        break;
                    }
            }
            return this;
        }

        /// <summary>Hileras de estanterías exentas, con pasillos de dos celdas entre ellas y un paso por el medio.</summary>
        public Suite Aisles(string name)
        {
            var (w, d) = Decor.Tiles.Box(name);
            bool wide = Wide >= High;
            // las hileras cruzan la sala a lo corto; el centro queda libre para la mesa
            float from = (wide ? x0 : y0) * 256 + 3 * 256,
                to = (wide ? x1 + 1 : y1 + 1) * 256 - 3 * 256,
                mid = (from + to) / 2,
                a0 = (wide ? y0 : x0) * 256 + 2.4f * 256,
                a1 = (wide ? y1 + 1 : x1 + 1) * 256 - 2.4f * 256;
            int per = (int)((a1 - a0) / (2 * w + 2));
            for (float u = from + d; u + d <= to; u += 2 * d + 560)
            {
                if (Math.Abs(u - mid) < 620)
                    continue;
                for (int i = 0; i < per; i++)
                {
                    float v = (a0 + a1) / 2 + (i - (per - 1) / 2f) * (2 * w + 2);
                    if (name == "BOOKROW")
                        Put(name, wide ? u : v, wide ? v : u, wide ? 0 : 1);
                    else // de una cara: dos, espalda con espalda
                        foreach (int off in new[] { 0, 64, -64, 128, -128 })
                            if (Pair(name, wide ? u + off : v, wide ? v : u + off, d + 1, wide))
                                break;
                }
            }
            return this;
        }

        /// <summary>Dos muebles espalda con espalda, o ninguno: uno solo enseñaría la trasera.</summary>
        bool Pair(string name, float cx, float cy, float d, bool wide)
        {
            var solid = f.solid.ToList();
            var used = f.used.ToList();
            var tall = f.tall.ToList();
            int boxes = f.boxes.Count,
                objects = f.m.Objects.Count;
            bool One(int s) => Put(name, wide ? cx + s * d : cx, wide ? cy : cy + s * d, (wide ? 0 : 1) + (s > 0 ? 0 : 2));
            if (One(-1) && One(1))
                return true;
            f.solid.Clear();
            f.solid.UnionWith(solid);
            f.used.Clear();
            f.used.UnionWith(used);
            f.tall.Clear();
            foreach (var (c, h) in tall)
                f.tall[c] = h;
            f.boxes.RemoveRange(boxes, f.boxes.Count - boxes);
            f.m.Objects.RemoveRange(objects, f.m.Objects.Count - objects);
            return false;
        }

        /// <summary>Filas de mesas con su asiento, todas mirando a lo mismo.</summary>
        public Suite Rows(string table, string chair)
        {
            var (w, d) = Decor.Tiles.Box(table);
            float seat = chair == "" ? 0 : 2 * Decor.Tiles.Box(chair).d + 10;
            bool wide = Wide >= High;
            float sx = wide ? 2 * d + 2 * seat + 300 : 2 * w + 300,
                sy = wide ? 2 * w + 300 : 2 * d + 2 * seat + 300,
                ex = (wide ? d : w) + 480,
                ey = (wide ? w : d) + 480;
            int nx = Math.Min(4, 1 + (int)Math.Max(0, (Wide * 256 - 2 * ex) / sx)),
                ny = Math.Min(4, 1 + (int)Math.Max(0, (High * 256 - 2 * ey) / sy));
            for (int j = 0; j < ny; j++)
            for (int i = 0; i < nx; i++)
            {
                float cx = (x0 + x1 + 1) * 128 + (i - (nx - 1) / 2f) * sx,
                    cy = (y0 + y1 + 1) * 128 + (j - (ny - 1) / 2f) * sy;
                int turn = wide ? 0 : 1;
                if (Put(table, cx, cy, turn))
                    Seats(chair, cx, cy, turn, table);
            }
            return this;
        }

        /// <summary>La pieza que preside: en el centro de una de las paredes cortas.</summary>
        (float x, float y, int turn)? Front(string name)
        {
            bool wide = Wide >= High;
            foreach (var (x, y, n, t) in Runs().Where(r => (r.turn & 1) == (wide ? 0 : 1)))
                for (int off = 0; off <= n * 64; off += 64)
                    foreach (int s in new[] { -1, 1 })
                        if (At(name, x, y, n * 128 + s * off, t))
                            return (f.boxes[^1].x, f.boxes[^1].y, t);
            return null;
        }

        public Suite Head(string name)
        {
            if (Front(name) == null)
                Line(name);
            return this;
        }

        /// <summary>Capilla: el altar al fondo y los bancos en dos filas, con su pasillo, mirando hacia él.</summary>
        public Suite Nave()
        {
            if (Front("ALTAR") is not var (ax, ay, t))
                return Line("ALTAR").Some("PEW*3");
            var (w, d) = Decor.Tiles.Box("PEW");
            var (dx, dy) = Look[t];
            int length = dx != 0 ? Wide : High,
                across = dx != 0 ? High : Wide,
                sides = Math.Clamp((int)((across * 256 - 2 * 300 - 220) / (2 * w + 20)) / 2, 0, 2);
            if (sides == 0)
                return Some("PEW*2");
            for (int i = 0; i < 8; i++)
            {
                float u = 3.2f * 256 + i * (2 * d + 190);
                if (u + d > (length - 2.2f) * 256)
                    break;
                for (int k = 0; k < 2 * sides; k++)
                {
                    float v = (k % 2 == 0 ? 1 : -1) * (130 + w + k / 2 * (2 * w + 8));
                    Put("PEW", ax + dx * u + (dx == 0 ? v : 0), ay + dy * u + (dy == 0 ? v : 0), (t + 2) & 3);
                }
            }
            return this;
        }

        /// <summary>El resto, repartido por donde quepa: más cuanto más grande es la sala.</summary>
        public Suite Some(string what)
        {
            float k = Math.Clamp(cells.Count / 130f, 0.6f, 2);
            foreach (var token in what.Split(' ', StringSplitOptions.RemoveEmptyEntries))
            {
                var p = token.Split('*');
                int n = p.Length > 1 ? Math.Max(1, (int)MathF.Round(int.Parse(p[1]) * k)) : 1;
                for (; n > 0; n--)
                {
                    bool ok =
                        p[0] == "BANNER" ? Banner()
                        : p[0] == "BARREL" ? Barrel()
                        : f.Place(set, cells, def, p[0], keep);
                    if (ok)
                        f.Placed++;
                    else
                        f.Skipped++;
                }
            }
            return this;
        }

        bool Banner()
        {
            foreach (var (x, y, n, t) in Runs())
            {
                int i = f.rng.Next(n);
                var c = (x: x + ((t & 1) == 1 ? i : 0), y: y + ((t & 1) == 0 ? i : 0));
                int s = Array.FindIndex(Sides, q => q.dx == -Look[t].dx && q.dy == -Look[t].dy);
                // el juego lo cuelga en la primera roca que encuentra: en una esquina sería otra pared
                if (f.solid.Contains(c) || Sides.Count(q => f.Rock(c.x + q.dx, c.y + q.dy)) != 1)
                    continue;
                if (Enumerable.Range(-1, 3).Any(k => f.walls.Contains((c.x + ((t & 1) == 1 ? k : 0), c.y + ((t & 1) == 0 ? k : 0), s))))
                    continue;
                f.walls.Add((c.x, c.y, s));
                f.m.Put(c.x, c.y, 'n');
                return true;
            }
            return false;
        }

        bool Barrel()
        {
            int n = f.m.Objects.Count;
            if (!f.Place(set, cells, def, "CRATE", keep))
                return false;
            var o = f.m.Objects[n];
            f.m.Objects[n] = new MapObject(o.X, o.Y, 'r');
            return true;
        }
    }
}

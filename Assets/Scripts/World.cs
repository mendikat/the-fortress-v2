using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

public sealed class Sector
{
    public int Wall0,
        Walls,
        CeilPic,
        FloorPic,
        CeilShade,
        FloorShade,
        Lotag,
        Hitag,
        Depth; // Depth: hondura del agua, en unidades
    public float Ceil,
        Floor; // z de Build: crece hacia abajo, 16 por unidad
    public bool Sky,
        Moves;
    public float WaterZ => Depth > 0 ? Floor - Depth * 16 : float.MaxValue;
    public bool Deep => Depth >= World.SwimDepth;
}

public sealed class Wall
{
    public int X,
        Y,
        Next,
        NextSector,
        Cstat,
        Pic,
        Over,
        Shade;
}

public enum Stat
{
    None,
    Enemy,
    Chest,
    Pickup,
    Decor,
    Corpse,
    Effect,
    Proj,
}

public sealed class Spr
{
    public float X,
        Y,
        Z,
        Ang,
        VX,
        VY,
        VZ,
        PushX, // lo que le queda por recorrer de un empujón
        PushY;
    public int Cstat,
        Pic,
        Shade,
        Clip,
        Rep,
        Sect,
        Lotag;
    public Stat Stat;
    public bool Dead; // borrado: sale de la lista al acabar el movimiento
    public int Hp,
        Timer,
        State,
        Cool,
        Type,
        Burst; // enemigos, proyectiles y efectos
    public Spr Owner;

    // dónde estaba en el movimiento anterior
    public float OldX,
        OldY,
        OldZ;
    public bool Seen;
    public float Height => Lying ? Mathf.Min(BodyTall * Rep * 4, 92 * 16f) : BuildData.Tiles[Pic].H * Rep * 4f; // en z
    public float HalfWidth => BuildData.Tiles[Pic].W * Rep / 8f;
    public bool Face => (Cstat & 48) == 0;
    public int Turn; // hacia dónde mira un mueble: 0 +x, 1 +y, 2 -x, 3 -y
    public float SizeX,
        SizeY; // media caja de un mueble en el mapa; 0: se usa Clip
    public float BoxX =>
        Lying ? Mathf.Abs(Cos) * SizeX + Mathf.Abs(Sin) * SizeY
        : SizeX > 0 ? SizeX
        : Clip * 4 - 28; // lo que choca, algo más estrecho que en Build
    public float BoxY =>
        Lying ? Mathf.Abs(Sin) * SizeX + Mathf.Abs(Cos) * SizeY
        : SizeY > 0 ? SizeY
        : Clip * 4 - 28;

    // el cuerpo de un enemigo muerto, en píxeles de la tesela: media talla, media anchura y grosor. Su caja va girada: SizeX, a
    // lo largo de Ang (hacia la cabeza), y SizeY, a lo ancho. Se puede pisar: no es más alta que un escalón
    public const float BodyLong = 39,
        BodyWide = 13,
        BodyTall = 12;
    public bool Lying => Stat == Stat.Corpse && SizeX > 0;
    float Cos => Mathf.Cos(Ang * Mathf.PI / 1024);
    float Sin => Mathf.Sin(Ang * Mathf.PI / 1024);

    /// <summary>Pasa un punto o una dirección, respecto al centro, a los ejes de la caja.</summary>
    public (float x, float y) Local(float dx, float dy) => Lying ? (dx * Cos + dy * Sin, dy * Cos - dx * Sin) : (dx, dy);

    /// <summary>¿Está el punto a menos de m de la caja?</summary>
    public bool Near(float x, float y, float m)
    {
        if (!Lying)
            return Mathf.Abs(x - X) < m + BoxX && Mathf.Abs(y - Y) < m + BoxY;
        var (a, b) = Local(x - X, y - Y);
        return Mathf.Abs(a) < m + SizeX && Mathf.Abs(b) < m + SizeY;
    }

    /// <summary>Un enemigo que ya ha caído: desde ahora para los disparos y se le pisa. Las pirañas, que flotan, solo lo primero.</summary>
    public void Lay()
    {
        Cstat |= 256;
        if (Type == Game.Piranha)
            return;
        Cstat |= 1;
        SizeX = BodyLong * Rep / 4f;
        SizeY = BodyWide * Rep / 4f;
    }
}

/// <summary>
/// El mapa y su física. Todos los mapas de The Fortress son una cuadrícula de celdas de 256 unidades sin rampas:
/// saber en qué sector se está, chocar y lanzar rayos se hace celda a celda.
/// </summary>
public sealed class World
{
    public const int Cell = 256,
        SwimDepth = 300;
    public const float Scale = 1f / 256; // una celda es un metro de Unity
    public Sector[] Sectors;
    public Wall[] Walls;
    public readonly List<Spr> Sprites = new List<Spr>();
    public float StartX,
        StartY,
        StartZ,
        StartAng;
    public int StartSect,
        W,
        H;
    short[] grid;
    readonly HashSet<int> barred = new HashSet<int>(); // parejas de sectores separadas por una reja o un pretil

    /// <summary>
    /// Lo que se suben los techos respecto a los mapas del juego de DOS: un metro, todos por igual, para que arcos, escaleras y
    /// dinteles sigan casando.
    /// </summary>
    public const float Raise = 256 * 16;

    public static bool Hangs(int pic) => pic == T.D_LAMP || pic == T.D_CAGE || pic == T.D_HAMS;

    /// <summary>Tras cargar una partida: si es de cuando los techos eran bajos, los sube. ceil: los del mapa.</summary>
    public void FixCeilings(float[] ceil)
    {
        bool old = false;
        for (int i = 0; i < Sectors.Length; i++)
            if (!Sectors[i].Moves && Sectors[i].Ceil != ceil[i])
            {
                Sectors[i].Ceil = ceil[i];
                old = true;
            }
        if (old)
            foreach (var s in Sprites)
                if (Hangs(s.Pic))
                    s.Z -= Raise;
    }

    public static Vector3 Pos(float x, float y, float z) => new Vector3(x * Scale, -z * Scale / 16, -y * Scale);

    /// <summary>La huella de un mapa: cambia si cambia cualquier byte de su fichero (FNV-1a).</summary>
    public static uint PrintOf(string file) => PrintOf(File.ReadAllBytes(BuildData.PathOf(file)));

    static uint PrintOf(byte[] bytes)
    {
        uint print = 2166136261;
        foreach (byte b in bytes)
            print = unchecked((print ^ b) * 16777619);
        return print;
    }

    /// <summary>La huella del mapa con el que se hizo este nivel.</summary>
    public readonly uint Print;

    public World(string file)
    {
        var bytes = File.ReadAllBytes(BuildData.PathOf(file));
        Print = PrintOf(bytes);
        using var f = new BinaryReader(new MemoryStream(bytes));
        if (f.ReadInt32() != 7)
            throw new Exception("Versión de mapa desconocida: " + file);
        StartX = f.ReadInt32();
        StartY = f.ReadInt32();
        StartZ = f.ReadInt32();
        StartAng = f.ReadInt16();
        StartSect = f.ReadInt16();
        Sectors = new Sector[f.ReadInt16()];
        for (int i = 0; i < Sectors.Length; i++)
        {
            var s = Sectors[i] = new Sector
            {
                Wall0 = f.ReadInt16(),
                Walls = f.ReadInt16(),
                Ceil = f.ReadInt32(),
                Floor = f.ReadInt32(),
            };
            s.Sky = (f.ReadInt16() & 1) != 0;
            f.ReadInt16();
            s.CeilPic = f.ReadInt16();
            f.ReadInt16();
            s.CeilShade = f.ReadSByte();
            f.ReadBytes(3);
            s.FloorPic = f.ReadInt16();
            f.ReadInt16();
            s.FloorShade = f.ReadSByte();
            f.ReadBytes(3);
            f.ReadBytes(2);
            s.Lotag = f.ReadInt16();
            s.Hitag = f.ReadInt16();
            s.Depth = f.ReadInt16();
            s.Moves = s.Lotag == 1 || s.Lotag == 2 || s.Lotag == 4;
            if (!s.Sky && !s.Moves)
                s.Ceil -= Raise;
            if (s.Lotag == 4)
                s.Hitag = Math.Max(s.Hitag, 640); // los pasos secretos, tan altos como las puertas
        }
        Walls = new Wall[f.ReadInt16()];
        for (int i = 0; i < Walls.Length; i++)
        {
            var w = Walls[i] = new Wall
            {
                X = f.ReadInt32(),
                Y = f.ReadInt32(),
                Next = f.ReadInt16(),
            };
            f.ReadInt16();
            w.NextSector = f.ReadInt16();
            w.Cstat = f.ReadInt16();
            w.Pic = f.ReadInt16();
            w.Over = f.ReadInt16();
            w.Shade = f.ReadSByte();
            f.ReadBytes(11);
            W = Math.Max(W, w.X / Cell);
            H = Math.Max(H, w.Y / Cell);
        }
        for (int n = f.ReadInt16(); n > 0; n--)
        {
            var s = new Spr
            {
                X = f.ReadInt32(),
                Y = f.ReadInt32(),
                Z = f.ReadInt32(),
                Cstat = f.ReadInt16(),
                Pic = f.ReadInt16(),
                Shade = f.ReadSByte(),
            };
            f.ReadByte();
            s.Clip = f.ReadByte();
            f.ReadByte();
            s.Rep = f.ReadByte();
            f.ReadBytes(3);
            s.Sect = f.ReadInt16();
            s.Stat = (Stat)f.ReadInt16();
            s.Ang = f.ReadInt16();
            f.ReadBytes(8);
            s.Lotag = f.ReadInt16();
            f.ReadBytes(4);
            if (Hangs(s.Pic))
                s.Z -= Raise;
            Sprites.Add(s);
        }
        // qué sector ocupa cada celda: se rellena entre cada pareja de paredes verticales de la fila
        grid = new short[W * H];
        for (int i = 0; i < grid.Length; i++)
            grid[i] = -1;
        var xs = new List<int>();
        for (int k = 0; k < Sectors.Length; k++)
        for (int cy = 0; cy < H; cy++)
        {
            xs.Clear();
            int mid = cy * Cell + Cell / 2;
            for (int i = Sectors[k].Wall0; i < Sectors[k].Wall0 + Sectors[k].Walls; i++)
            {
                int y0 = Walls[i].Y,
                    y1 = Walls[Walls[i].Next].Y;
                if ((y0 < mid) != (y1 < mid))
                    xs.Add(Walls[i].X / Cell);
            }
            xs.Sort();
            for (int i = 0; i + 1 < xs.Count; i += 2)
            for (int cx = xs[i]; cx < xs[i + 1]; cx++)
                grid[cy * W + cx] = (short)k;
        }
        for (int k = 0; k < Sectors.Length; k++)
        for (int i = Sectors[k].Wall0; i < Sectors[k].Wall0 + Sectors[k].Walls; i++)
            if (Walls[i].NextSector >= 0 && (Walls[i].Cstat & 1) != 0)
            {
                barred.Add(k << 16 | Walls[i].NextSector);
                barred.Add(Walls[i].NextSector << 16 | k);
            }
        Solidify();
    }

    /// <summary>
    /// Media caja de cada objeto, a lo ancho y a lo hondo, ajustada a su modelo; en árboles y maniquíes, la del tronco. 0: se
    /// atraviesa (hierbas, huesos, setas y lo que cuelga).
    /// </summary>
    public static (int w, int d) BoxOf(int pic) =>
        pic switch
        {
            T.CHEST or T.CHEST_OPEN => (116, 76),
            T.BARREL => (108, 108),
            T.D_TABLE => (232, 124),
            T.D_CAULDRON => (124, 124),
            T.D_SACKS => (156, 116),
            T.D_CRATE => (156, 156),
            T.D_STOOL => (64, 64),
            T.D_BED => (204, 120),
            T.D_CANDLES => (60, 60),
            T.D_ANVIL => (124, 80),
            T.D_STATUE => (132, 114),
            T.D_COFFIN => (136, 68),
            T.D_CROSS => (100, 48),
            T.D_TREE => (92, 92),
            T.D_CART => (204, 116),
            T.D_ORE => (124, 124),
            T.D_STALAG => (112, 96),
            T.D_HAY => (184, 160),
            T.D_URN => (78, 78),
            T.D_PEW => (232, 72),
            T.D_ALTAR => (244, 124),
            T.D_RACK => (248, 116),
            T.D_MAIDEN => (136, 132),
            T.D_DUMMY => (76, 76),
            T.D_TROPHY => (0, 0), // va en la pared
            T.D_MOUND => (0, 0), // se pisa
            >= T.NUMTILES_FORT => (T.Own[pic - T.NUMTILES_FORT].W * 4, T.Own[pic - T.NUMTILES_FORT].D * 4),
            _ => (0, 0),
        };

    /// <summary>¿Lo ha colocado el generador de mapas en su sitio exacto? Entonces no se mueve, y mira hacia Lotag - 1.</summary>
    static bool Set(Spr s) => s.Stat == Stat.Decor && s.Lotag is >= 1 and <= 4;

    float Free(Spr s, int q) =>
        Ray(
            s.X,
            s.Y,
            s.Z - 24 * 16,
            q == 0 ? 1
                : q == 2 ? -1
                : 0,
            q == 1 ? 1
                : q == 3 ? -1
                : 0,
            0,
            2048,
            false
        ).Dist;

    /// <summary>
    /// Coloca los objetos y les da su caja, que para a quien anda y a los disparos. También tras cargar una partida, por si es de
    /// antes de que la tuvieran.
    /// </summary>
    public void Solidify()
    {
        foreach (var s in Sprites)
        {
            var (w, d) = BoxOf(s.Pic);
            if (Game.Covering(s))
            {
                s.Turn = Mathf.RoundToInt(s.Ang / 512) & 3;
                s.SizeX = (s.Turn & 1) == 0 ? d : w;
                s.SizeY = (s.Turn & 1) == 0 ? w : d;
                if (s.State == 0 && w > 0) // quieta; mientras se aparta, o ya hundida, no estorba
                    s.Cstat |= 257;
                continue;
            }
            if (s.Stat != Stat.Chest && s.Stat != Stat.Decor || !s.Face)
                continue;
            if (Set(s))
            {
                s.Turn = s.Lotag - 1;
                s.SizeX = (s.Turn & 1) == 0 ? d : w;
                s.SizeY = (s.Turn & 1) == 0 ? w : d;
                if (w > 0)
                    s.Cstat |= 257;
                continue;
            }
            if (w == 0)
                continue;
            // la espalda, a la pared más cercana; los bancos, hacia el altar
            int back = 0;
            float best = float.MaxValue;
            for (int q = 0; q < 4; q++)
            {
                float f = Free(s, q);
                if (f < best - 1)
                {
                    best = f;
                    back = q;
                }
            }
            s.Turn = (back + 2) & 3;
            if (s.Pic == T.D_PEW)
            {
                Spr altar = null;
                float near = 16 * Cell;
                foreach (var o in Sprites)
                    if (o.Pic == T.D_ALTAR)
                    {
                        float r = Mathf.Max(Mathf.Abs(o.X - s.X), Mathf.Abs(o.Y - s.Y));
                        if (r < near)
                        {
                            near = r;
                            altar = o;
                        }
                    }
                if (altar != null)
                {
                    float ax = altar.X - s.X,
                        ay = altar.Y - s.Y;
                    s.Turn =
                        Mathf.Abs(ax) > Mathf.Abs(ay)
                            ? ax > 0
                                ? 0
                                : 2
                            : ay > 0
                                ? 1
                                : 3;
                }
            }
            bool along = (s.Turn & 1) == 0;
            s.SizeX = along ? d : w;
            s.SizeY = along ? w : d;
            s.Cstat |= 257;
            for (int q = 0; q < 4; q++) // que no se meta en la pared: se aparta lo justo, si al otro lado hay sitio
            {
                float need = (q & 1) == 0 ? s.SizeX : s.SizeY,
                    f = Free(s, q),
                    over = need + 4 - f;
                if (over <= 0 || Free(s, (q + 2) & 3) < need + over)
                    continue;
                float nx =
                        s.X
                        + (
                            q == 0 ? -over
                            : q == 2 ? over
                            : 0
                        ),
                    ny =
                        s.Y
                        + (
                            q == 1 ? -over
                            : q == 3 ? over
                            : 0
                        );
                int k = SectAt(nx, ny);
                if (
                    k >= 0
                    && Sectors[k].Floor == Sectors[Mathf.Clamp(s.Sect, 0, Sectors.Length - 1)].Floor
                    && Sectors[k].Lotag == Sectors[s.Sect].Lotag
                )
                {
                    s.X = nx;
                    s.Y = ny;
                    s.Sect = k;
                }
            }
            // si entre la pared y él no se cabe, contra la pared: así el sitio queda al otro lado
            for (int q = 0; q < 4 && s.Pic != T.D_PEW && s.Pic != T.D_ALTAR; q++)
            {
                float gap = Free(s, q) - ((q & 1) == 0 ? s.SizeX : s.SizeY) - 4;
                if (gap <= 0 || gap >= Lane)
                    continue;
                float nx =
                        s.X
                        + (
                            q == 0 ? gap
                            : q == 2 ? -gap
                            : 0
                        ),
                    ny =
                        s.Y
                        + (
                            q == 1 ? gap
                            : q == 3 ? -gap
                            : 0
                        );
                int k = SectAt(nx, ny);
                if (k < 0 || Sectors[k].Floor != Sectors[Mathf.Max(SectAt(s.X, s.Y), 0)].Floor || Sectors[k].Moves)
                    continue;
                if (
                    Sprites.Exists(o =>
                        o != s
                        && o.SizeX > 0
                        && !o.Dead
                        && Mathf.Abs(o.X - nx) < o.SizeX + s.SizeX
                        && Mathf.Abs(o.Y - ny) < o.SizeY + s.SizeY
                    )
                )
                    continue;
                s.X = nx;
                s.Y = ny;
                s.Sect = k;
            }
            for (int q = 0; q < 2; q++) // en un pasillo, que quepa quien pasa: se arrima a una pared y, si no basta, estorba menos
            {
                float a = Free(s, q),
                    b = Free(s, q + 2),
                    size = q == 0 ? s.SizeX : s.SizeY,
                    across = Free(s, 1 - q) + Free(s, 3 - q);
                if (a + b > 3 * Cell || across <= a + b || Mathf.Max(a, b) - size >= Lane)
                    continue;
                size = Mathf.Min(size, (a + b - 4 - Lane) / 2);
                if (size < 24)
                {
                    s.SizeX = s.SizeY = 0;
                    s.Clip = 0;
                    s.Cstat &= ~1;
                    break;
                }
                if (q == 0)
                    s.SizeX = size;
                else
                    s.SizeY = size;
                float go = a < b ? a - size - 4 : -(b - size - 4);
                if (q == 0)
                    s.X += go;
                else
                    s.Y += go;
                s.Sect = Mathf.Max(SectAt(s.X, s.Y), 0);
            }
        }
        Untangle();
        foreach (var s in Sprites)
            if (s.Stat == Stat.Corpse)
                s.Lay();
        Index();
    }

    // por casillas, los objetos que estorban (no se mueven) y, aparte, los enemigos: así chocar no cuesta más en un mapa grande
    const int Margin = 130;
    static readonly List<Spr> none = new List<Spr>();
    List<Spr>[] still;
    readonly List<Spr> foes = new List<Spr>();

    /// <summary>Hay que repetirlo cuando cambia de sitio algo que estorba.</summary>
    public void Index()
    {
        still = new List<Spr>[W * H];
        foes.Clear();
        foreach (var s in Sprites)
        {
            if ((s.Cstat & 1) == 0 || s.Dead)
                continue;
            if (s.Stat == Stat.Enemy)
            {
                foes.Add(s);
                continue;
            }
            for (int cy = Mathf.Max(C(s.Y - s.BoxY - Margin), 0); cy <= Mathf.Min(C(s.Y + s.BoxY + Margin), H - 1); cy++)
            for (int cx = Mathf.Max(C(s.X - s.BoxX - Margin), 0); cx <= Mathf.Min(C(s.X + s.BoxX + Margin), W - 1); cx++)
                (still[cy * W + cx] ??= new List<Spr>()).Add(s);
        }
    }

    List<Spr> Still(float x, float y)
    {
        int cx = C(x),
            cy = C(y);
        return cx < 0 || cy < 0 || cx >= W || cy >= H ? none : still[cy * W + cx] ?? none;
    }

    /// <summary>
    /// Con cuántos objetos cierra el paso s, puesto en (x, y), en un pasillo que se cruza en el sentido q: los que están al otro
    /// lado, en zigzag.
    /// </summary>
    int Shuts(Spr s, int q, float x, float y)
    {
        int n = 0;
        float size = q == 0 ? s.SizeX : s.SizeY;
        foreach (var o in Sprites)
        {
            if (o == s || o.SizeX <= 0 || o.Dead)
                continue;
            float wide = q == 0 ? o.SizeX : o.SizeY,
                across = Mathf.Abs(q == 0 ? o.X - x : o.Y - y),
                along = Mathf.Abs(q == 0 ? o.Y - y : o.X - x),
                lens = q == 0 ? o.SizeY + s.SizeY : o.SizeX + s.SizeX;
            if (
                across > 60
                && across - wide - size < 2 * Slim + 8
                && along < lens + 2 * Slim + 8
                && CanSee(x, y, s.Z - 24 * 16, o.X, o.Y, s.Z - 24 * 16)
            )
                n++;
        }
        return n;
    }

    /// <summary>Deshace los zigzags: cambia de lado el objeto con el que más paso se gana, hasta que no haya más que ganar.</summary>
    void Untangle()
    {
        for (int i = 0; i < 20; i++)
        {
            Spr best = null;
            int gain = 0,
                turn = 0;
            float bx = 0,
                by = 0;
            foreach (var s in Sprites)
                for (int q = 0; q < 2 && s.SizeX > 0 && !s.Dead && !Set(s); q++)
                {
                    float a = Free(s, q),
                        b = Free(s, q + 2),
                        size = q == 0 ? s.SizeX : s.SizeY;
                    if (a + b > 3 * Cell || a + b - 2 * size < Lane)
                        continue;
                    int now = Shuts(s, q, s.X, s.Y);
                    if (now <= gain)
                        continue;
                    float go = a < b ? 4 + size - b : a - size - 4,
                        nx = s.X + (q == 0 ? go : 0),
                        ny = s.Y + (q == 1 ? go : 0);
                    int k = SectAt(nx, ny);
                    if (k < 0 || Sectors[k].Floor != Sectors[Mathf.Max(SectAt(s.X, s.Y), 0)].Floor || Sectors[k].Moves)
                        continue;
                    if (
                        Sprites.Exists(o =>
                            o != s
                            && o.SizeX > 0
                            && !o.Dead
                            && Mathf.Abs(o.X - nx) < o.SizeX + s.SizeX - 40
                            && Mathf.Abs(o.Y - ny) < o.SizeY + s.SizeY - 40
                        )
                    )
                        continue;
                    int less = now - Shuts(s, q, nx, ny);
                    if (less > gain)
                    {
                        gain = less;
                        best = s;
                        bx = nx;
                        by = ny;
                        turn = (s.Turn & 1) == q ? 2 : 0;
                    }
                }
            if (best == null)
                return;
            best.X = bx;
            best.Y = by;
            best.Sect = SectAt(bx, by);
            best.Turn ^= turn;
        }
    }

    public int CellSect(int cx, int cy) => cx < 0 || cy < 0 || cx >= W || cy >= H ? -1 : grid[cy * W + cx];

    static int C(float v) => Mathf.FloorToInt(v / Cell);

    public int SectAt(float x, float y) => CellSect(C(x), C(y));

    // ------------------------------------------------------------------ choques
    /// <summary>¿No cabe en el sector k quien viene de cur con los pies en feet y la cabeza en head?</summary>
    bool Solid(int k, int cur, float feet, float head, float step)
    {
        if (k == cur)
            return false;
        if (k < 0)
            return true;
        var s = Sectors[k];
        return s.Floor < feet - step || s.Ceil > head || s.Floor - s.Ceil < 100 * 16 || barred.Contains(cur << 16 | k);
    }

    /// <summary>Entre los muebles se pasa más estrecho que entre paredes; con los enemigos se choca con todo el cuerpo.</summary>
    public const float Slim = 44,
        Lane = Game.Half + Slim + 6;

    static float Body(Spr s, Spr self, float half) =>
        s.Lying || self == null && (s.Stat == Stat.Decor || s.Stat == Stat.Chest) ? Mathf.Min(half, Slim) : half;

    /// <summary>¿Cabe ahí algo tendido a la altura floor? Ni pared, ni escalón, ni puerta, ni mueble.</summary>
    public bool Bare(float x, float y, float floor)
    {
        int k = SectAt(x, y);
        if (k < 0 || Sectors[k].Moves || Mathf.Abs(Sectors[k].Floor - floor) > 64)
            return false;
        foreach (var s in Still(x, y))
            if (!s.Lying && !s.Dead && (s.Cstat & 1) != 0 && s.Near(x, y, 0))
                return false;
        return true;
    }

    bool Blocked(float x, float y, float ox, float oy, float half, float feet, float head, float step, int cur, Spr self)
    {
        const float e = 0.01f;
        for (int cy = C(y - half + e); cy <= C(y + half - e); cy++)
        for (int cx = C(x - half + e); cx <= C(x + half - e); cx++)
        {
            if (!Solid(CellSect(cx, cy), cur, feet, head, step))
                continue;
            float mx = (cx + 0.5f) * Cell,
                my = (cy + 0.5f) * Cell,
                lim = half + Cell / 2 - 2 * e;
            bool was = Mathf.Abs(ox - mx) < lim && Mathf.Abs(oy - my) < lim; // ya estaba dentro (una puerta): dejar salir
            if (was && Math.Max(Mathf.Abs(x - mx), Mathf.Abs(y - my)) >= Math.Max(Mathf.Abs(ox - mx), Mathf.Abs(oy - my)))
                continue;
            return true;
        }
        for (int pass = 0; pass < 2; pass++)
            foreach (var s in pass == 0 ? Still(x, y) : foes)
            {
                if ((s.Cstat & 1) == 0 || s == self || s.Dead)
                    continue;
                float b = Body(s, self, half);
                if (!s.Near(x, y, b))
                    continue;
                float top = s.Z - s.Height;
                if (top >= feet - step || s.Z <= head)
                    continue; // se pasa por encima o por debajo
                if ((x - s.X) * (x - s.X) + (y - s.Y) * (y - s.Y) >= (ox - s.X) * (ox - s.X) + (oy - s.Y) * (oy - s.Y))
                    continue; // se aleja
                return true;
            }
        return false;
    }

    /// <summary>Mueve una caja resbalando por las paredes; devuelve si ha chocado.</summary>
    public bool Move(ref float x, ref float y, float dx, float dy, float half, float feet, float head, float step, Spr self = null)
    {
        bool hit = false;
        int n = Mathf.Max(1, Mathf.CeilToInt(Mathf.Max(Mathf.Abs(dx), Mathf.Abs(dy)) / 24));
        dx /= n;
        dy /= n;
        for (; n > 0; n--)
        {
            int cur = SectAt(x, y);
            if (dx != 0)
            {
                if (Blocked(x + dx, y, x, y, half, feet, head, step, cur, self))
                    hit = true;
                else
                    x += dx;
            }
            cur = SectAt(x, y);
            if (dy != 0)
            {
                if (Blocked(x, y + dy, x, y, half, feet, head, step, cur, self))
                    hit = true;
                else
                    y += dy;
            }
        }
        return hit;
    }

    /// <summary>El suelo y el techo que hay para una caja; on: el objeto sobre el que se está, si es uno.</summary>
    public void Range(
        float x,
        float y,
        float half,
        float feet,
        float head,
        float step,
        out float ceil,
        out float floor,
        out Spr on,
        Spr self = null
    )
    {
        int cur = SectAt(x, y);
        on = null;
        ceil = cur < 0 ? feet : Sectors[cur].Ceil;
        floor = cur < 0 ? feet : Sectors[cur].Floor;
        for (int cy = C(y - half + 0.1f); cy <= C(y + half - 0.1f); cy++)
        for (int cx = C(x - half + 0.1f); cx <= C(x + half - 0.1f); cx++)
        {
            int k = CellSect(cx, cy);
            if (k == cur || Solid(k, cur, feet, head, step))
                continue;
            floor = Mathf.Min(floor, Sectors[k].Floor);
            ceil = Mathf.Max(ceil, Sectors[k].Ceil);
        }
        for (int pass = 0; pass < 2; pass++)
            foreach (var s in pass == 0 ? Still(x, y) : foes)
            {
                if ((s.Cstat & 1) == 0 || s == self || s.Dead)
                    continue;
                float top = s.Z - s.Height,
                    b = Body(s, self, half);
                if (top >= feet - step && top < floor && s.Near(x, y, b))
                {
                    floor = top;
                    on = s;
                }
            }
    }

    // ------------------------------------------------------------------ rayos
    public struct Hit
    {
        public bool Any;
        public Spr Sprite;
        public float X,
            Y,
            Z,
            Dist;
        public int Sect;
    }

    /// <summary>Sigue un rayo (slope: z por unidad horizontal) hasta una pared, el suelo, el techo o, si sprites, un blanco.</summary>
    public Hit Ray(float x, float y, float z, float dx, float dy, float slope, float max, bool sprites)
    {
        float len = Mathf.Sqrt(dx * dx + dy * dy);
        if (len < 1e-5f)
        {
            dx = 1;
            len = 1;
        }
        dx /= len;
        dy /= len;
        int cx = C(x),
            cy = C(y),
            k = CellSect(cx, cy);
        float t = 0,
            end = max;
        bool any = false;
        while (k >= 0)
        {
            float tx =
                dx > 0 ? ((cx + 1) * Cell - x) / dx
                : dx < 0 ? (cx * Cell - x) / dx
                : float.MaxValue;
            float ty =
                dy > 0 ? ((cy + 1) * Cell - y) / dy
                : dy < 0 ? (cy * Cell - y) / dy
                : float.MaxValue;
            float t2 = Mathf.Min(tx, ty),
                z2 = z + slope * Mathf.Min(t2, max);
            var s = Sectors[k];
            if (slope > 0 && z2 > s.Floor)
            {
                end = Mathf.Clamp((s.Floor - z) / slope, t, t2);
                any = true;
                break;
            }
            if (slope < 0 && z2 < s.Ceil)
            {
                end = Mathf.Clamp((s.Ceil - z) / slope, t, t2);
                any = true;
                break;
            }
            if (t2 >= max)
                break;
            int nx = cx,
                ny = cy;
            if (tx < ty)
                nx += dx > 0 ? 1 : -1;
            else
                ny += dy > 0 ? 1 : -1;
            int n = CellSect(nx, ny);
            if (n < 0 || (n != k && (z2 >= Sectors[n].Floor || z2 <= Sectors[n].Ceil)))
            {
                end = t2;
                any = true;
                break;
            }
            cx = nx;
            cy = ny;
            k = n;
            t = t2;
        }
        var h = new Hit { Any = any, Dist = end };
        if (sprites)
            foreach (var s in Sprites)
            {
                if ((s.Cstat & 256) == 0 || s.Dead || !s.Face && s.SizeX <= 0)
                    continue;
                if (s.Stat == Stat.Decor || s.Stat == Stat.Chest || s.Lying) // los objetos tienen volumen; los enemigos, el ancho del dibujo
                {
                    float near = 0,
                        far = h.Dist,
                        bx = s.Lying ? s.SizeX : s.BoxX,
                        by = s.Lying ? s.SizeY : s.BoxY;
                    var (ox, oy) = s.Local(s.X - x, s.Y - y);
                    var (ax, ay) = s.Local(dx, dy);
                    if (
                        Slab(ox - bx, ox + bx, ax, ref near, ref far)
                        && Slab(oy - by, oy + by, ay, ref near, ref far)
                        && Slab(s.Z - s.Height - z, s.Z - z, slope, ref near, ref far)
                        && near > 0
                    )
                    {
                        h.Dist = near;
                        h.Sprite = s;
                        h.Any = true;
                    }
                    continue;
                }
                float px = s.X - x,
                    py = s.Y - y,
                    along = px * dx + py * dy;
                if (along <= 0 || along >= h.Dist || Mathf.Abs(px * dy - py * dx) > s.HalfWidth)
                    continue;
                float zz = z + slope * along;
                if (zz > s.Z || zz < s.Z - s.Height)
                    continue;
                h.Dist = along;
                h.Sprite = s;
                h.Any = true;
            }
        h.X = x + dx * h.Dist;
        h.Y = y + dy * h.Dist;
        h.Z = z + slope * h.Dist;
        h.Sect = SectAt(h.X, h.Y);
        return h;
    }

    /// <summary>Recorta el tramo near..far del rayo a lo que cae entre a y b en un eje; falso si no queda nada.</summary>
    static bool Slab(float a, float b, float d, ref float near, ref float far)
    {
        if (Mathf.Abs(d) < 1e-6f)
            return a < 0 && b > 0;
        a /= d;
        b /= d;
        near = Mathf.Max(near, Mathf.Min(a, b));
        far = Mathf.Min(far, Mathf.Max(a, b));
        return near < far;
    }

    public bool CanSee(float x0, float y0, float z0, float x1, float y1, float z1)
    {
        float d = Mathf.Sqrt((x1 - x0) * (x1 - x0) + (y1 - y0) * (y1 - y0));
        if (d < 1)
            return true;
        return !Ray(x0, y0, z0, x1 - x0, y1 - y0, (z1 - z0) / d, d - 0.5f, false).Any;
    }
}

using System.Collections.Concurrent;
using System.IO.Compression;
using Forge;

// hd-art [-png carpeta]; con -cuerpos, solo los enemigos muertos (BODIES.HD): las teselas del juego a x4 y en color real, en un solo fichero para los gráficos mejorados de Unity.
string dst = Path.Combine(Repo(AppContext.BaseDirectory), "Assets", "StreamingAssets", "hd", "ART.HD"),
    tmp = Path.Combine(AppContext.BaseDirectory, "revision");
string? pngs = args.Length > 1 && args[0] == "-png" ? args[1] : null;
Directory.CreateDirectory(Path.GetDirectoryName(dst)!);
Directory.CreateDirectory(tmp);
if (pngs != null)
    Directory.CreateDirectory(pngs);
static string Repo(string d)
{
    while (!Directory.Exists(Path.Combine(d, "Assets")))
        d = Path.GetDirectoryName(d.TrimEnd('\\', '/')) ?? throw new Exception("No encuentro la carpeta Assets");
    return d;
}

// para probarlo suelto
if (args.Length > 1 && args[0] == "-cielo")
{
    File.WriteAllBytes(args[1], PngA.Encode(SkyHD.Render()));
    return;
}
var clock = System.Diagnostics.Stopwatch.StartNew();
Bodies(args.Length > 1 && args[0] == "-cuerpos" ? args[1] : pngs);
if (args.Length > 0 && args[0] == "-cuerpos")
    return;

// los enemigos muertos, que el juego articula: de cada tipo, el cuerpo sin brazos por delante y por detrás y el arma suelta;
// y, a continuación, el zombi vivo, que no está entre las teselas del juego de DOS
void Bodies(string? show)
{
    const int Kinds = Sprites.Zombie + 1;
    var made = new byte[Kinds * 3 + Zombie.Frames][];
    Parallel.For(0, made.Length, i =>
    {
        int t = i / 3;
        var m =
            t >= Kinds ? Zombie.Frame(i - Kinds * 3)
            : i % 3 == 2 ? Held.Loose(t)
            : Sprites.Enemy(t, 0, 5 + i % 3);
        made[i] = PngA.Encode(Up.Dilate(m.Final()));
        if (show != null)
            File.WriteAllBytes(Path.Combine(show, t >= Kinds ? $"zombi{i - Kinds * 3}.png" : $"cuerpo{t}-{i % 3}.png"), made[i]);
    });
    using var f = new BinaryWriter(File.Create(Path.Combine(Path.GetDirectoryName(dst)!, "BODIES.HD")));
    f.Write(made.Length);
    foreach (var b in made)
        f.Write(b.Length);
    foreach (var b in made)
        f.Write(b);
    Console.WriteLine($"cuerpos: {clock.Elapsed.TotalSeconds:0} s");
}
if (args.Length > 1 && args[0] == "-enemigos") // solo los enemigos, para probarlos sueltos
{
    Directory.CreateDirectory(args[1]);
    Parallel.For(0, 7 * 11, i =>
    {
        int t = i / 11,
            f = i % 11;
        var m =
            f < 4 ? Sprites.Enemy(t, f, 0)
            : f < 7 ? Sprites.Enemy(t, 0, f - 3)
            : Sprites.EnemyDeath(t, f - 7);
        File.WriteAllBytes(Path.Combine(args[1], $"{i:00}_{Sprites.EnemyNames[t]}{f}.png"), PngA.Encode(m.Final()));
    });
    Console.WriteLine($"{clock.Elapsed.TotalSeconds:0} s");
    return;
}
if (args.Length > 1 && args[0] == "-armas") // y solo las armas
{
    Directory.CreateDirectory(args[1]);
    var only = new Art();
    Arsenal.Build(only, tmp);
    for (int i = 0; i < only.Tiles.Count; i++)
        File.WriteAllBytes(Path.Combine(args[1], $"{i:00}_{only.Tiles[i].Name}.png"), PngA.Encode(only.Images[i].Final()));
    Console.WriteLine($"{clock.Elapsed.TotalSeconds:0} s");
    return;
}
var art = new Art();
ArtList.Build(art, tmp);
Console.WriteLine($"{art.Tiles.Count} teselas dibujadas, {clock.Elapsed.TotalSeconds:0} s");

V3 stone = new(112, 112, 116),
    sand = new(150, 132, 104),
    dark = new(84, 82, 80);
var hd = new Dictionary<string, Func<Img>>
{
    ["WALL_RUBBLE"] = () => TexHD.Rubble(11, dark, 5, false),
    ["WALL_RUBBLE_MOSS"] = () => TexHD.Rubble(12, dark, 5, true),
    ["WALL_ASHLAR"] = () => TexHD.Ashlar(21, stone),
    ["WALL_ASHLAR_MOSS"] = () => TexHD.Ashlar(22, stone, moss: true),
    ["WALL_SAND"] = () => TexHD.Ashlar(23, sand, 32, 48, 88),
    ["WALL_BRICK"] = () => TexHD.Brick(31),
    ["DOORFRAME"] = () => TexHD.Ashlar(41, stone, 16, 24, 40, 0.3),
    ["FLOOR_FLAG"] = () => TexHD.Flagstones(51, stone),
    ["FLOOR_DIRT"] = () => TexHD.Dirt(52),
    ["FLOOR_PLANKS"] = () => TexHD.Planks(53, new(120, 82, 50)),
    ["CEIL_VAULT"] = () => TexHD.Ashlar(61, new(96, 94, 92), 16, 24, 40, 0.3),
    ["CEIL_BEAMS"] = () => TexHD.Beams(62),
    ["DOOR"] = () => TexHD.Door(71, false, false),
    ["PORTON"] = () => TexHD.Door(72, true, false),
    ["PORTON_OPEN"] = () => TexHD.Door(72, true, true),
    ["BARS"] = () => TexHD.Bars(81),
    ["FLOOR_GRASS"] = () => TexHD.Grass(54),
    ["FLOOR_MUD"] = () => TexHD.Mud(55),
    ["HILL"] = () => TexHD.Hill(56),
    ["WALL_BONES"] = () => TexHD.Bones(57),
    ["WALL_CAVE"] = () => TexHD.Cave(58),
};
var title = Title3D.Render(1280, 800, 2);
HdSprites.BuildSize = s =>
{
    var t = art.Images[art.Tiles.FindIndex(q => q.Name == s)];
    return (t.W, t.H);
};
var files = new byte[art.Tiles.Count][];
Parallel.For(0, art.Tiles.Count, i =>
{
    string n = art.Tiles[i].Name;
    var src = art.Images[i];
    Img o;
    if (hd.TryGetValue(n, out var f))
        o = f();
    else if (n == "TITLE")
        o = title;
    else if (n == "SKY")
        o = SkyHD.Render(); // el panorama entero
    // el agua la hace el programa de sombreado
    else if (n.StartsWith("SKY") || (n.StartsWith("WATER") && n != "WATERTINT"))
    {
        files[i] = Array.Empty<byte>();
        return;
    }
    else if (HdSprites.Make(n) is { } made)
        o = Up.Dilate(made);
    else if (src.Hi != null)
        o = Up.Dilate(src.Hi);
    else if (n.StartsWith("END_SEA"))
        o = Up.Cubic(src, 2);
    else
        lock (src)
            o = Up.Dilate(src.Final());
    files[i] = PngA.Encode(o);
    if (pngs != null)
        File.WriteAllBytes(Path.Combine(pngs, $"{i:000}_{n}.png"), files[i]);
});
using (var f = new BinaryWriter(File.Create(dst)))
{
    f.Write(files.Length);
    foreach (var b in files)
        f.Write(b.Length);
    foreach (var b in files)
        f.Write(b);
}
Console.WriteLine($"{dst}: {new FileInfo(dst).Length / 1048576.0:0.0} MB, {clock.Elapsed.TotalSeconds:0} s");

/// <summary>Ampliar sin escalones: las diagonales se rellenan (EPX, con tolerancia) y luego se suaviza un poco.</summary>
static class Up
{
    static bool Like(Img m, int a, int b)
    {
        if ((m.A[a] > 0.5f) != (m.A[b] > 0.5f))
            return false;
        if (m.A[a] <= 0.5f)
            return true;
        return Math.Abs(m.R[a] - m.R[b]) + Math.Abs(m.G[a] - m.G[b]) + Math.Abs(m.B[a] - m.B[b]) < 54;
    }

    public static Img Scale(Img s)
    {
        int W = s.W * 2,
            H = s.H * 2;
        var o = new Img(W, H, false);
        void Put(int x, int y, int a, int b)
        {
            int i = y * W + x;
            float wa = s.A[a] + 1e-4f,
                wb = s.A[b] + 1e-4f,
                w = wa + wb;
            o.R[i] = (s.R[a] * wa + s.R[b] * wb) / w;
            o.G[i] = (s.G[a] * wa + s.G[b] * wb) / w;
            o.B[i] = (s.B[a] * wa + s.B[b] * wb) / w;
            o.A[i] = (s.A[a] + s.A[b]) / 2;
        }
        for (int y = 0; y < s.H; y++)
        for (int x = 0; x < s.W; x++)
        {
            int e = y * s.W + x,
                u = y > 0 ? e - s.W : e,
                d = y < s.H - 1 ? e + s.W : e,
                l = x > 0 ? e - 1 : e,
                r = x < s.W - 1 ? e + 1 : e;
            bool ul = Like(s, u, l),
                ur = Like(s, u, r),
                dl = Like(s, d, l),
                dr = Like(s, d, r);
            if (ul && !ur && !dl)
                Put(x * 2, y * 2, u, l);
            else
                Put(x * 2, y * 2, e, e);
            if (ur && !ul && !dr)
                Put(x * 2 + 1, y * 2, u, r);
            else
                Put(x * 2 + 1, y * 2, e, e);
            if (dl && !ul && !dr)
                Put(x * 2, y * 2 + 1, d, l);
            else
                Put(x * 2, y * 2 + 1, e, e);
            if (dr && !dl && !ur)
                Put(x * 2 + 1, y * 2 + 1, d, r);
            else
                Put(x * 2 + 1, y * 2 + 1, e, e);
        }
        return Soften(o);
    }

    public static Img Soften(Img s)
    {
        var o = new Img(s.W, s.H, false);
        float[] k = { 1, 3, 1 };
        for (int y = 0; y < s.H; y++)
        for (int x = 0; x < s.W; x++)
        {
            float r = 0,
                g = 0,
                b = 0,
                a = 0,
                w = 0,
                wa = 0;
            for (int j = -1; j <= 1; j++)
            for (int i = -1; i <= 1; i++)
            {
                int xx = Math.Clamp(x + i, 0, s.W - 1),
                    yy = Math.Clamp(y + j, 0, s.H - 1),
                    n = yy * s.W + xx;
                float q = k[i + 1] * k[j + 1],
                    p = q * s.A[n];
                r += s.R[n] * p;
                g += s.G[n] * p;
                b += s.B[n] * p;
                a += p;
                w += q;
                wa += p;
            }
            int m = y * s.W + x;
            o.A[m] = a / w;
            if (wa > 1e-5f)
            {
                o.R[m] = r / wa;
                o.G[m] = g / wa;
                o.B[m] = b / wa;
            }
        }
        return o;
    }

    public static Img Cubic(Img s, int k)
    {
        var o = new Img(s.W * k, s.H * k, false);
        static double C(double t)
        {
            t = Math.Abs(t);
            return t < 1 ? (4 - 6 * t * t + 3 * t * t * t) / 6
                : t < 2 ? Math.Pow(2 - t, 3) / 6
                : 0;
        }
        for (int y = 0; y < o.H; y++)
        for (int x = 0; x < o.W; x++)
        {
            double u = (x + 0.5) / k - 0.5,
                v = (y + 0.5) / k - 0.5,
                r = 0,
                g = 0,
                b = 0,
                a = 0;
            int ix = (int)Math.Floor(u),
                iy = (int)Math.Floor(v);
            for (int j = -1; j <= 2; j++)
            for (int i = -1; i <= 2; i++)
            {
                int n = Math.Clamp(iy + j, 0, s.H - 1) * s.W + Math.Clamp(ix + i, 0, s.W - 1);
                double q = C(u - ix - i) * C(v - iy - j) * s.A[n];
                r += s.R[n] * q;
                g += s.G[n] * q;
                b += s.B[n] * q;
                a += q;
            }
            int m = y * o.W + x;
            o.A[m] = (float)a;
            if (a > 1e-6)
            {
                o.R[m] = (float)(r / a);
                o.G[m] = (float)(g / a);
                o.B[m] = (float)(b / a);
            }
        }
        return Dilate(o);
    }

    /// <summary>El color de los bordes sigue por fuera del dibujo, para que al filtrar no salga un cerco negro.</summary>
    public static Img Dilate(Img s)
    {
        var o = s.Clone();
        var has = new bool[s.W * s.H];
        for (int i = 0; i < has.Length; i++)
            has[i] = s.A[i] > 0.02f;
        for (int pass = 0; pass < 6; pass++)
        {
            var next = (bool[])has.Clone();
            for (int y = 0; y < s.H; y++)
            for (int x = 0; x < s.W; x++)
            {
                int m = y * s.W + x;
                if (has[m])
                    continue;
                float r = 0,
                    g = 0,
                    b = 0;
                int n = 0;
                for (int j = -1; j <= 1; j++)
                for (int i = -1; i <= 1; i++)
                {
                    int xx = x + i,
                        yy = y + j;
                    if ((uint)xx >= s.W || (uint)yy >= s.H || !has[yy * s.W + xx])
                        continue;
                    int q = yy * s.W + xx;
                    r += o.R[q];
                    g += o.G[q];
                    b += o.B[q];
                    n++;
                }
                if (n > 0)
                {
                    o.R[m] = r / n;
                    o.G[m] = g / n;
                    o.B[m] = b / n;
                    next[m] = true;
                }
            }
            has = next;
        }
        return o;
    }
}

static class PngA
{
    public static byte[] Encode(Img m)
    {
        int w = m.W,
            h = m.H,
            st = w * 4;
        var px = new byte[st * h];
        static byte B(float v) => (byte)Math.Clamp((int)(v + 0.5f), 0, 255);
        for (int i = 0; i < w * h; i++)
        {
            px[i * 4] = B(m.R[i]);
            px[i * 4 + 1] = B(m.G[i]);
            px[i * 4 + 2] = B(m.B[i]);
            px[i * 4 + 3] = B(m.A[i] * 255);
        }
        var raw = new byte[h * (st + 1)];
        for (int y = 0; y < h; y++)
        {
            raw[y * (st + 1)] = 4; // filtro de Paeth
            for (int x = 0; x < st; x++)
            {
                int a = x >= 4 ? px[y * st + x - 4] : 0,
                    b = y > 0 ? px[(y - 1) * st + x] : 0,
                    c = x >= 4 && y > 0 ? px[(y - 1) * st + x - 4] : 0,
                    p = a + b - c,
                    pa = Math.Abs(p - a),
                    pb = Math.Abs(p - b),
                    pc = Math.Abs(p - c);
                raw[y * (st + 1) + 1 + x] = (byte)(
                    px[y * st + x]
                    - (
                        pa <= pb && pa <= pc ? a
                        : pb <= pc ? b
                        : c
                    )
                );
            }
        }
        using var ms = new MemoryStream();
        using (var z = new ZLibStream(ms, CompressionLevel.SmallestSize, true))
            z.Write(raw);
        using var f = new MemoryStream();
        f.Write(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 });
        static byte[] Be(int v)
        {
            var b = BitConverter.GetBytes(v);
            Array.Reverse(b);
            return b;
        }
        void Chunk(string t, byte[] d)
        {
            f.Write(Be(d.Length));
            var all = System.Text.Encoding.ASCII.GetBytes(t).Concat(d).ToArray();
            f.Write(all);
            uint c = 0xffffffff;
            foreach (var q in all)
            {
                c ^= q;
                for (int k = 0; k < 8; k++)
                    c = (c & 1) != 0 ? 0xedb88320 ^ (c >> 1) : c >> 1;
            }
            f.Write(Be((int)(c ^ 0xffffffff)));
        }
        Chunk("IHDR", Be(w).Concat(Be(h)).Concat(new byte[] { 8, 6, 0, 0, 0 }).ToArray());
        Chunk("IDAT", ms.ToArray());
        Chunk("IEND", Array.Empty<byte>());
        return f.ToArray();
    }
}

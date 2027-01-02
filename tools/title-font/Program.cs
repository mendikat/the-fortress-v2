// Las letras de la presentación: dibuja el rótulo y un alfabeto con la fuente Cinzel (licencia OFL, al lado) y guarda la
// distancia de cada punto al borde de la letra, que es lo que necesita el sombreador para tallarlas y darles brillo.
// Uso, en la raíz del proyecto: dotnet run --project tools/title-font
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.IO.Compression;

const string Root = "tools/title-font/";
string dst = "Assets/Resources/title-font.bytes";
var fonts = new PrivateFontCollection();
fonts.AddFontFile(Root + "Cinzel-Black.ttf");
var black = fonts.Families[0];
var fonts2 = new PrivateFontCollection();
fonts2.AddFontFile(Root + "Cinzel-Bold.ttf");
var bold = fonts2.Families[0];
using var probe = Graphics.FromImage(new Bitmap(1, 1));
probe.TextRenderingHint = TextRenderingHint.AntiAlias;

float Advance(FontFamily f, float em, string s)
{
    using var font = new Font(f, em, Style(f), GraphicsUnit.Pixel);
    var form = new StringFormat(StringFormat.GenericTypographic) { FormatFlags = StringFormatFlags.MeasureTrailingSpaces };
    return probe.MeasureString(s, font, PointF.Empty, form).Width;
}

using var file = new MemoryStream();
using (var w = new BinaryWriter(file, System.Text.Encoding.UTF8, true))
{
    // el rótulo, con la T y la F más altas
    const float Em = 200,
        Big = 262,
        Track = 9;
    const int Span = 30,
        Pad = 40;
    var path = new GraphicsPath();
    float x = Pad,
        baseline = Pad + Big * 0.76f;
    foreach (var (ch, em) in "THE FORTRESS".Select((c, i) => (c, i is 0 or 4 ? Big : Em)))
    {
        if (ch == ' ')
        {
            x += Em * 0.3f;
            continue;
        }
        Add(path, black, em, ch.ToString(), x, baseline);
        x += Advance(black, em, ch.ToString()) + Track;
    }
    int W = ((int)x - (int)Track + Pad + 3) & ~3,
        H = ((int)baseline + Pad + 10 + 3) & ~3;
    var d = Distance(path, W, H);
    w.Write(W);
    w.Write(H);
    w.Write(Span);
    foreach (float v in d)
        w.Write((ushort)Math.Clamp((v / Span * 0.5 + 0.5) * 65535, 0, 65535));
    Console.WriteLine($"rótulo {W}x{H}");

    // el alfabeto
    const string Chars = "ABCDEFGHIJKLMNOPQRSTUVWXYZÑÁÉÍÓÚÜ0123456789.,:;-()/¡!¿?©·";
    const int Cell = 112,
        Across = 11,
        Margin = 10,
        Small = 8;
    const float Size = 76;
    int rows = (Chars.Length + Across - 1) / Across,
        aw = Across * Cell,
        ah = rows * Cell;
    var atlas = new byte[aw * ah];
    w.Write(aw);
    w.Write(ah);
    w.Write(Cell);
    w.Write(Margin);
    w.Write(Small);
    w.Write(Size);
    w.Write(Chars.Length);
    for (int i = 0; i < Chars.Length; i++)
    {
        var p = new GraphicsPath();
        string s = Chars[i].ToString();
        Add(p, bold, Size, s, Margin, Cell - Margin - 16);
        var g = Distance(p, Cell, Cell);
        for (int y = 0; y < Cell; y++)
        for (int u = 0; u < Cell; u++)
            atlas[(i / Across * Cell + y) * aw + i % Across * Cell + u] = (byte)
                Math.Clamp((g[y * Cell + u] / Small * 0.5 + 0.5) * 255, 0, 255);
        w.Write((ushort)Chars[i]);
        w.Write(Advance(bold, Size, s));
    }
    w.Write(atlas);
    if (args.Length > 0) // para mirarlos
    {
        Save(args[0] + "/logo.png", W, H, i => (byte)Math.Clamp((d[i] / Span * 0.5 + 0.5) * 255, 0, 255));
        Save(args[0] + "/letters.png", aw, ah, i => atlas[i]);
    }
}
using (var o = File.Create(dst))
using (var z = new DeflateStream(o, CompressionLevel.SmallestSize))
    z.Write(file.ToArray());
Console.WriteLine($"{dst}: {new FileInfo(dst).Length / 1024} KB");

static FontStyle Style(FontFamily f) => f.IsStyleAvailable(FontStyle.Regular) ? FontStyle.Regular : FontStyle.Bold;

static void Add(GraphicsPath p, FontFamily f, float em, string s, float x, float baseline)
{
    var st = Style(f);
    float up = em * f.GetCellAscent(st) / f.GetEmHeight(st);
    p.AddString(s, f, (int)st, em, new PointF(x, baseline - up), StringFormat.GenericTypographic);
}

// la distancia al borde, en puntos: positiva dentro. Se dibuja a x4 para que salga fina.
static float[] Distance(GraphicsPath path, int w, int h)
{
    const int K = 4;
    int W = w * K,
        H = h * K;
    using var b = new Bitmap(W, H, PixelFormat.Format32bppArgb);
    using (var g = Graphics.FromImage(b))
    {
        g.Clear(Color.Black);
        g.ScaleTransform(K, K);
        path.FillMode = FillMode.Winding;
        g.FillPath(Brushes.White, path);
    }
    var bits = b.LockBits(new Rectangle(0, 0, W, H), ImageLockMode.ReadOnly, b.PixelFormat);
    var px = new int[W * H];
    System.Runtime.InteropServices.Marshal.Copy(bits.Scan0, px, 0, px.Length);
    b.UnlockBits(bits);
    float[] Field(bool inside)
    {
        var f = new float[W * H];
        for (int i = 0; i < f.Length; i++)
            f[i] = (px[i] & 255) > 127 == inside ? 1e12f : 0;
        Parallel.For(0, W, x => Line(f, x, W, H));
        Parallel.For(0, H, y => Line(f, y * W, 1, W));
        return f;
    }
    var a = Field(true);
    var c = Field(false);
    var o = new float[w * h];
    for (int y = 0; y < h; y++)
    for (int x = 0; x < w; x++)
    {
        float s = 0;
        for (int j = 1; j <= 2; j++)
        for (int i = 1; i <= 2; i++)
        {
            int k = (y * K + j) * W + x * K + i;
            s += MathF.Sqrt(a[k]) - MathF.Sqrt(c[k]);
        }
        o[y * w + x] = s / 4 / K;
    }
    return o;
}

// transformada exacta de la distancia al cuadrado, una línea (Felzenszwalb)
static void Line(float[] f, int at, int step, int n)
{
    var v = new int[n];
    var z = new double[n + 1];
    var g = new float[n];
    for (int i = 0; i < n; i++)
        g[i] = f[at + i * step];
    int k = 0;
    z[0] = double.NegativeInfinity;
    z[1] = double.PositiveInfinity;
    for (int q = 1; q < n; q++)
    {
        double s;
        while (true)
        {
            int r = v[k];
            s = ((g[q] + (double)q * q) - (g[r] + (double)r * r)) / (2.0 * q - 2 * r);
            if (s > z[k] || k == 0)
                break;
            k--;
        }
        if (s <= z[k])
            v[k] = q;
        else
        {
            v[++k] = q;
            z[k] = s;
        }
        z[k + 1] = double.PositiveInfinity;
    }
    k = 0;
    for (int q = 0; q < n; q++)
    {
        while (z[k + 1] < q)
            k++;
        f[at + q * step] = (float)Math.Min((double)(q - v[k]) * (q - v[k]) + g[v[k]], 1e12);
    }
}

static void Save(string name, int w, int h, Func<int, byte> v)
{
    using var b = new Bitmap(w, h);
    for (int y = 0; y < h; y++)
    for (int x = 0; x < w; x++)
    {
        int c = v(y * w + x);
        b.SetPixel(x, y, Color.FromArgb(c, c, c));
    }
    b.Save(name);
}

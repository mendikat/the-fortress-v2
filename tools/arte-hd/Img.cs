using System.IO.Compression;

namespace Forge;

/// <summary>Imagen RGBA en coma flotante (0-255) donde se pinta antes de pasar a la paleta.</summary>
public sealed partial class Img
{
    public readonly int W,
        H;
    public readonly float[] R,
        G,
        B,
        A;
    public Img? Hi; // la misma imagen a x4, si quien la pinta sabe hacerla

    public Img(int w, int h, bool opaque = true)
    {
        W = w;
        H = h;
        R = new float[w * h];
        G = new float[w * h];
        B = new float[w * h];
        A = new float[w * h];
        if (opaque)
            Array.Fill(A, 1f);
    }

    public void Set(int x, int y, double r, double g, double b, double a = 1)
    {
        if ((uint)x >= W || (uint)y >= H)
            return;
        int i = y * W + x;
        Raw(i);
        if (a >= 1)
        {
            R[i] = (float)r;
            G[i] = (float)g;
            B[i] = (float)b;
            A[i] = 1;
            return;
        }
        if (a <= 0)
            return;
        R[i] = (float)(R[i] * (1 - a) + r * a);
        G[i] = (float)(G[i] * (1 - a) + g * a);
        B[i] = (float)(B[i] * (1 - a) + b * a);
        A[i] = (float)Math.Max(A[i], a);
    }

    // la copia ya lo tiene
    void Put(int x, int y, double r, double g, double b, double a)
    {
        var keep = raw;
        raw = null;
        Set(x, y, r, g, b, a);
        raw = keep;
    }

    public void SetWrap(int x, int y, double r, double g, double b, double a = 1) => Set(((x % W) + W) % W, ((y % H) + H) % H, r, g, b, a);

    public (double r, double g, double b) Get(int x, int y)
    {
        x = Math.Clamp(x, 0, W - 1);
        y = Math.Clamp(y, 0, H - 1);
        int i = y * W + x;
        return (R[i], G[i], B[i]);
    }

    public void Fill(double r, double g, double b)
    {
        for (int i = 0; i < W * H; i++)
        {
            R[i] = (float)r;
            G[i] = (float)g;
            B[i] = (float)b;
            A[i] = 1;
        }
    }

    /// <summary>Multiplica el brillo de un píxel (para sombras y relieves).</summary>
    public void Shade(int x, int y, double k, bool wrap = false)
    {
        if (wrap)
        {
            x = ((x % W) + W) % W;
            y = ((y % H) + H) % H;
        }
        if ((uint)x >= W || (uint)y >= H)
            return;
        int i = y * W + x;
        Raw(i);
        R[i] = (float)Math.Clamp(R[i] * k, 0, 255);
        G[i] = (float)Math.Clamp(G[i] * k, 0, 255);
        B[i] = (float)Math.Clamp(B[i] * k, 0, 255);
    }

    public void Rect(double x0, double y0, double x1, double y1, double r, double g, double b, double a = 1) =>
        Rect((int)Math.Round(x0), (int)Math.Round(y0), (int)Math.Round(x1), (int)Math.Round(y1), r, g, b, a);

    public void Rect(int x0, int y0, int x1, int y1, double r, double g, double b, double a = 1)
    {
        BigRect(x0, y0, x1, y1, r, g, b, a);
        for (int y = y0; y <= y1; y++)
        for (int x = x0; x <= x1; x++)
            Put(x, y, r, g, b, a);
    }

    public void Ellipse(
        double cx,
        double cy,
        double rx,
        double ry,
        Func<double, double, (double r, double g, double b)> color,
        double a = 1
    )
    {
        BigEllipse(cx, cy, rx, ry, color, a);
        for (int y = (int)Math.Floor(cy - ry); y <= (int)Math.Ceiling(cy + ry); y++)
        for (int x = (int)Math.Floor(cx - rx); x <= (int)Math.Ceiling(cx + rx); x++)
        {
            double dx = (x + 0.5 - cx) / rx,
                dy = (y + 0.5 - cy) / ry;
            double d = dx * dx + dy * dy;
            if (d > 1)
                continue;
            var c = color(dx, dy);
            Put(x, y, c.r, c.g, c.b, a);
        }
    }

    /// <summary>Polígono relleno (regla par-impar), con un color que depende de la posición.</summary>
    public void Poly((double x, double y)[] pts, Func<int, int, (double r, double g, double b)> color, double a = 1)
    {
        BigPoly(pts, color, a);
        double minY = pts.Min(p => p.y),
            maxY = pts.Max(p => p.y);
        for (int y = (int)Math.Floor(minY); y <= (int)Math.Ceiling(maxY); y++)
        {
            double sy = y + 0.5;
            var xs = new List<double>();
            for (int i = 0; i < pts.Length; i++)
            {
                var p = pts[i];
                var q = pts[(i + 1) % pts.Length];
                if ((p.y <= sy && q.y > sy) || (q.y <= sy && p.y > sy))
                    xs.Add(p.x + (sy - p.y) / (q.y - p.y) * (q.x - p.x));
            }
            xs.Sort();
            for (int k = 0; k + 1 < xs.Count; k += 2)
            for (int x = (int)Math.Round(xs[k]); x < (int)Math.Round(xs[k + 1]); x++)
            {
                var c = color(x, y);
                Put(x, y, c.r, c.g, c.b, a);
            }
        }
    }

    public void Line(double x0, double y0, double x1, double y1, double r, double g, double b, double width = 1, double a = 1)
    {
        BigLine(x0, y0, x1, y1, r, g, b, width, a);
        double len = Math.Max(Math.Abs(x1 - x0), Math.Abs(y1 - y0));
        int n = Math.Max(1, (int)Math.Ceiling(len * 2));
        for (int i = 0; i <= n; i++)
        {
            double t = i / (double)n,
                x = x0 + (x1 - x0) * t,
                y = y0 + (y1 - y0) * t;
            if (width <= 1)
                Put((int)Math.Floor(x), (int)Math.Floor(y), r, g, b, a);
            else
                for (int yy = (int)Math.Floor(y - width / 2); yy <= (int)Math.Floor(y + width / 2); yy++)
                for (int xx = (int)Math.Floor(x - width / 2); xx <= (int)Math.Floor(x + width / 2); xx++)
                    Put(xx, yy, r, g, b, a);
        }
    }

    public Img Clone()
    {
        var c = new Img(W, H, false);
        Array.Copy(R, c.R, R.Length);
        Array.Copy(G, c.G, G.Length);
        Array.Copy(B, c.B, B.Length);
        Array.Copy(A, c.A, A.Length);
        return c;
    }

    /// <summary>Copia otra imagen encima (respetando su alfa), desplazada.</summary>
    public void Draw(Img s, int ox, int oy)
    {
        BigDraw(s, ox, oy);
        for (int y = 0; y < s.H; y++)
        for (int x = 0; x < s.W; x++)
        {
            int i = y * s.W + x;
            if (s.A[i] > 0)
                Put(ox + x, oy + y, s.R[i], s.G[i], s.B[i], s.A[i]);
        }
    }

    /// <summary>A índices de la paleta, con un tramado ordenado suave para que no haya bandas.</summary>
    public byte[] Quantize(double dither = 6)
    {
        int[,] bayer =
        {
            { 0, 8, 2, 10 },
            { 12, 4, 14, 6 },
            { 3, 11, 1, 9 },
            { 15, 7, 13, 5 },
        };
        var o = new byte[W * H];
        for (int y = 0; y < H; y++)
        for (int x = 0; x < W; x++)
        {
            int i = y * W + x;
            if (A[i] < 0.5f)
            {
                o[i] = Palette.Transparent;
                continue;
            }
            double d = (bayer[y & 3, x & 3] / 15.0 - 0.5) * dither;
            o[i] = Palette.Nearest(R[i] + d, G[i] + d, B[i] + d);
        }
        return o;
    }
}

public static class Noise
{
    static int Hash(int x, int y, int seed)
    {
        unchecked
        {
            int h = x * 374761393 + y * 668265263 + seed * 1442695041;
            h = (h ^ (h >> 13)) * 1274126177;
            return h ^ (h >> 16);
        }
    }

    public static double Rand(int x, int y, int seed) => (Hash(x, y, seed) & 0xffff) / 65535.0;

    /// <summary>Ruido de valor suave, periódico con periodo p (para que las texturas empalmen).</summary>
    public static double Value(double x, double y, int p, int seed)
    {
        int x0 = (int)Math.Floor(x),
            y0 = (int)Math.Floor(y);
        double fx = x - x0,
            fy = y - y0;
        fx = fx * fx * (3 - 2 * fx);
        fy = fy * fy * (3 - 2 * fy);
        double v(int ix, int iy) => Rand(((ix % p) + p) % p, ((iy % p) + p) % p, seed);
        double a = v(x0, y0),
            b = v(x0 + 1, y0),
            c = v(x0, y0 + 1),
            d = v(x0 + 1, y0 + 1);
        return a + (b - a) * fx + (c - a) * fy + (a - b - c + d) * fx * fy;
    }

    /// <summary>Suma de octavas; cells = celdas por lado en la primera octava (la textura mide W).</summary>
    public static double Fbm(double u, double v, int cells, int octaves, int seed)
    {
        double sum = 0,
            amp = 1,
            tot = 0;
        for (int o = 0; o < octaves; o++)
        {
            int c = cells << o;
            sum += Value(u * c, v * c, c, seed + o * 31) * amp;
            tot += amp;
            amp *= 0.5;
        }
        return sum / tot;
    }
}

public static class Png
{
    public static void Save(string path, int w, int h, byte[] idx)
    {
        var raw = new byte[h * (w * 3 + 1)];
        for (int y = 0; y < h; y++)
        {
            raw[y * (w * 3 + 1)] = 0;
            for (int x = 0; x < w; x++)
            {
                int c = idx[y * w + x];
                int o = y * (w * 3 + 1) + 1 + x * 3;
                if (c == 255)
                {
                    raw[o] = 40;
                    raw[o + 1] = 40;
                    raw[o + 2] = 48;
                    continue;
                }
                raw[o] = Palette.Rgb[c * 3];
                raw[o + 1] = Palette.Rgb[c * 3 + 1];
                raw[o + 2] = Palette.Rgb[c * 3 + 2];
            }
        }
        using var ms = new MemoryStream();
        using (var z = new ZLibStream(ms, CompressionLevel.Optimal, true))
            z.Write(raw);
        using var f = File.Create(path);
        f.Write(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 });
        void Chunk(string type, byte[] data)
        {
            var len = BitConverter.GetBytes(data.Length);
            Array.Reverse(len);
            f.Write(len);
            var t = System.Text.Encoding.ASCII.GetBytes(type);
            f.Write(t);
            f.Write(data);
            uint crc = Crc(t.Concat(data).ToArray());
            var cb = BitConverter.GetBytes(crc);
            Array.Reverse(cb);
            f.Write(cb);
        }
        var hdr = new byte[13];
        var wb = BitConverter.GetBytes(w);
        Array.Reverse(wb);
        Array.Copy(wb, 0, hdr, 0, 4);
        var hb = BitConverter.GetBytes(h);
        Array.Reverse(hb);
        Array.Copy(hb, 0, hdr, 4, 4);
        hdr[8] = 8;
        hdr[9] = 2;
        Chunk("IHDR", hdr);
        Chunk("IDAT", ms.ToArray());
        Chunk("IEND", Array.Empty<byte>());
    }

    static uint Crc(byte[] d)
    {
        uint c = 0xffffffff;
        foreach (var b in d)
        {
            c ^= b;
            for (int k = 0; k < 8; k++)
                c = (c & 1) != 0 ? 0xedb88320 ^ (c >> 1) : c >> 1;
        }
        return c ^ 0xffffffff;
    }
}

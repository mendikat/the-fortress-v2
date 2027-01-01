namespace Forge;

/// <summary>
/// La copia a x4 que cada imagen lleva detrás: las figuras (elipses, polígonos, líneas, rectángulos) se calculan otra vez a esa
/// resolución y con los bordes suavizados; lo que se pinta píxel a píxel se amplía redondeando las diagonales.
/// </summary>
public sealed partial class Img
{
    const int K = 4;
    public bool Outline; // contorno oscuro al acabar (los muebles)

    // raw: píxeles escritos a mano desde la última vez
    Img? x4;
    byte[]? raw;
    bool dirty,
        plain; // plain: esta imagen ya es la copia

    void Big() // antes de pintar una figura: la copia existe y está al día
    {
        if (plain)
            return;
        if (x4 == null)
        {
            x4 = new Img(W * K, H * K, false) { plain = true };
            raw = new byte[W * H];
            for (int i = 0; i < raw.Length; i++)
                if (A[i] > 0)
                {
                    raw[i] = 1;
                    dirty = true;
                }
        }
        if (!dirty)
            return;
        dirty = false;
        var up = Up.Scale(Up.Scale(this));
        for (int y = 0; y < H; y++)
        for (int x = 0; x < W; x++)
        {
            bool own = raw![y * W + x] != 0,
                near = false;
            if (!own)
            {
                for (int j = -1; j <= 1; j++)
                for (int i = -1; i <= 1; i++)
                    if ((uint)(x + i) < W && (uint)(y + j) < H && raw[(y + j) * W + x + i] != 0)
                        near = true;
                if (!near)
                    continue;
            }
            for (int j = 0; j < K; j++)
            for (int i = 0; i < K; i++)
            {
                int n = (y * K + j) * W * K + x * K + i;
                if (!own && x4.A[n] >= up.A[n])
                    continue;
                x4.R[n] = up.R[n];
                x4.G[n] = up.G[n];
                x4.B[n] = up.B[n];
                x4.A[n] = up.A[n];
            }
        }
        Array.Clear(raw!);
    }

    void Raw(int i)
    {
        if (raw != null)
        {
            raw[i] = 1;
            dirty = true;
        }
    }

    public void Erase(int x, int y)
    {
        A[y * W + x] = 0;
        if (x4 == null)
            return;
        Big();
        for (int j = 0; j < K; j++)
        for (int i = 0; i < K; i++)
            x4.A[(y * K + j) * W * K + x * K + i] = 0;
    }

    void Blend(int X, int Y, double r, double g, double b, double a)
    {
        var m = x4!;
        if ((uint)X >= m.W || (uint)Y >= m.H || a <= 0)
            return;
        a = Math.Min(a, 1);
        int i = Y * m.W + X;
        double d = m.A[i] * (1 - a),
            o = a + d;
        m.R[i] = (float)((r * a + m.R[i] * d) / o);
        m.G[i] = (float)((g * a + m.G[i] * d) / o);
        m.B[i] = (float)((b * a + m.B[i] * d) / o);
        m.A[i] = (float)o;
    }

    void BigRect(int x0, int y0, int x1, int y1, double r, double g, double b, double a)
    {
        if (x1 < x0 || y1 < y0)
            return;
        Big();
        double X0 = x0 * K,
            Y0 = y0 * K,
            X1 = (x1 + 1) * K,
            Y1 = (y1 + 1) * K,
            side = Math.Min(X1 - X0, Y1 - Y0),
            rad = side <= 3 * K ? side * 0.38 : 1.5;
        for (int Y = (int)Y0; Y < Y1; Y++)
        for (int X = (int)X0; X < X1; X++)
        {
            double dx = Math.Max(Math.Max(X0 + rad - X - 0.5, X + 0.5 - X1 + rad), 0),
                dy = Math.Max(Math.Max(Y0 + rad - Y - 0.5, Y + 0.5 - Y1 + rad), 0);
            Blend(X, Y, r, g, b, a * Math.Clamp(rad - Math.Sqrt(dx * dx + dy * dy) + 0.5, 0, 1));
        }
    }

    void BigEllipse(double cx, double cy, double rx, double ry, Func<double, double, (double r, double g, double b)> color, double a)
    {
        Big();
        cx *= K;
        cy *= K;
        rx = Math.Max(rx * K, 1);
        ry = Math.Max(ry * K, 1);
        for (int Y = (int)(cy - ry) - 1; Y <= cy + ry + 1; Y++)
        for (int X = (int)(cx - rx) - 1; X <= cx + rx + 1; X++)
        {
            double dx = (X + 0.5 - cx) / rx,
                dy = (Y + 0.5 - cy) / ry,
                d = Math.Sqrt(dx * dx + dy * dy),
                gr = Math.Sqrt(dx * dx / rx / rx + dy * dy / ry / ry) / Math.Max(d, 1e-6),
                cov = Math.Clamp((1 - d) / Math.Max(gr, 1e-6) + 0.5, 0, 1);
            if (cov <= 0)
                continue;
            double k = d > 1 ? 1 / d : 1;
            var c = color(dx * k, dy * k);
            Blend(X, Y, c.r, c.g, c.b, a * cov);
        }
    }

    void BigPoly((double x, double y)[] pts, Func<int, int, (double r, double g, double b)> color, double a)
    {
        Big();
        const int SS = 4;
        var memo = new Dictionary<(int, int), (double r, double g, double b)>();
        (double r, double g, double b) At(int x, int y)
        {
            if (!memo.TryGetValue((x, y), out var c))
                memo[(x, y)] = c = color(x, y);
            return c;
        }
        int y0 = Math.Max((int)(pts.Min(p => p.y) * K) - 1, 0),
            y1 = Math.Min((int)(pts.Max(p => p.y) * K) + 1, H * K - 1);
        var cov = new double[W * K];
        var xs = new List<double>();
        for (int Y = y0; Y <= y1; Y++)
        {
            Array.Clear(cov);
            for (int s = 0; s < SS; s++)
            {
                double sy = (Y + (s + 0.5) / SS) / K;
                xs.Clear();
                for (int i = 0; i < pts.Length; i++)
                {
                    var p = pts[i];
                    var q = pts[(i + 1) % pts.Length];
                    if ((p.y <= sy && q.y > sy) || (q.y <= sy && p.y > sy))
                        xs.Add((p.x + (sy - p.y) / (q.y - p.y) * (q.x - p.x)) * K);
                }
                xs.Sort();
                for (int k = 0; k + 1 < xs.Count; k += 2)
                for (int X = Math.Max((int)xs[k], 0); X < Math.Min(xs[k + 1], cov.Length); X++)
                    cov[X] += Math.Max(0, Math.Min(X + 1, xs[k + 1]) - Math.Max(X, xs[k])) / SS;
            }
            for (int X = 0; X < cov.Length; X++)
            {
                if (cov[X] <= 0)
                    continue;
                double u = (X + 0.5) / K - 0.5,
                    v = (Y + 0.5) / K - 0.5;
                int ix = (int)Math.Floor(u),
                    iy = (int)Math.Floor(v);
                u -= ix;
                v -= iy;
                var (c00, c10, c01, c11) = (At(ix, iy), At(ix + 1, iy), At(ix, iy + 1), At(ix + 1, iy + 1));
                double L(double p, double q, double r, double t) => (p * (1 - u) + q * u) * (1 - v) + (r * (1 - u) + t * u) * v;
                Blend(X, Y, L(c00.r, c10.r, c01.r, c11.r), L(c00.g, c10.g, c01.g, c11.g), L(c00.b, c10.b, c01.b, c11.b), a * cov[X]);
            }
        }
    }

    void BigLine(double x0, double y0, double x1, double y1, double r, double g, double b, double width, double a)
    {
        Big();
        double o = width <= 1 ? 0.5 : 0.25,
            rad = (width <= 1 ? 0.55 : (width + 0.8) / 2) * K;
        x0 = (x0 + o) * K;
        y0 = (y0 + o) * K;
        x1 = (x1 + o) * K;
        y1 = (y1 + o) * K;
        double dx = x1 - x0,
            dy = y1 - y0,
            ll = Math.Max(dx * dx + dy * dy, 1e-9);
        for (int Y = (int)(Math.Min(y0, y1) - rad) - 1; Y <= Math.Max(y0, y1) + rad + 1; Y++)
        for (int X = (int)(Math.Min(x0, x1) - rad) - 1; X <= Math.Max(x0, x1) + rad + 1; X++)
        {
            double px = X + 0.5 - x0,
                py = Y + 0.5 - y0,
                t = Math.Clamp((px * dx + py * dy) / ll, 0, 1),
                ex = px - t * dx,
                ey = py - t * dy,
                d = Math.Sqrt(ex * ex + ey * ey),
                cov = Math.Clamp(rad - d + 0.5, 0, 1);
            if (cov <= 0)
                continue;
            double side = width >= 3 ? 1.12 - 0.34 * (ex * 0.6 + ey * 0.8) / rad * 0.9 : 1; // las gordas (brazos, mangos), redondeadas
            Blend(X, Y, r * side, g * side, b * side, a * cov);
        }
    }

    void BigDraw(Img s, int ox, int oy)
    {
        Big();
        var h = s.Final(false);
        for (int Y = 0; Y < h.H; Y++)
        for (int X = 0; X < h.W; X++)
        {
            int i = Y * h.W + X;
            Blend(X + ox * K, Y + oy * K, h.R[i], h.G[i], h.B[i], h.A[i]);
        }
    }

    /// <summary>Pinta sobre la copia con una función continua; (x, y) en píxeles de la imagen normal.</summary>
    public void Paint(double x0, double y0, double x1, double y1, Func<double, double, (double r, double g, double b, double a)> f)
    {
        Big();
        for (int Y = Math.Max((int)(y0 * K), 0); Y < Math.Min(y1 * K, H * K); Y++)
        for (int X = Math.Max((int)(x0 * K), 0); X < Math.Min(x1 * K, W * K); X++)
        {
            var c = f((X + 0.5) / K, (Y + 0.5) / K);
            Blend(X, Y, c.r, c.g, c.b, c.a);
        }
    }

    /// <summary>Solo en la imagen normal (la copia la pinta Paint).</summary>
    public void Low(int x, int y, double r, double g, double b)
    {
        if ((uint)x >= W || (uint)y >= H)
            return;
        int i = y * W + x;
        R[i] = (float)r;
        G[i] = (float)g;
        B[i] = (float)b;
        A[i] = 1;
    }

    /// <summary>La copia acabada; si nunca se ha pintado una figura, la imagen normal ampliada.</summary>
    public Img Final(bool finish = true)
    {
        Img o;
        if (Hi != null)
            o = Hi;
        else if (plain)
            o = this;
        else if (x4 == null)
            o = Up.Scale(Up.Scale(this));
        else
        {
            Big();
            o = x4;
        }
        if (!finish || !Outline)
            return o;
        var r = o.Clone();
        const int N = 3;
        for (int y = 0; y < o.H; y++)
        for (int x = 0; x < o.W; x++)
        {
            int i = y * o.W + x;
            if (o.A[i] <= 0)
                continue;
            double near = 9;
            for (int j = -N; j <= N; j++)
            for (int k = -N; k <= N; k++)
            {
                int xx = x + k,
                    yy = y + j;
                if ((uint)xx < o.W && (uint)yy < o.H && o.A[yy * o.W + xx] < 0.5f)
                    near = Math.Min(near, Math.Sqrt(j * j + k * k));
            }
            if (near > N)
                continue;
            float q = (float)(0.42 + 0.58 * Math.Clamp((near - 1.4) / (N - 1.4), 0, 1));
            r.R[i] *= q;
            r.G[i] *= q;
            r.B[i] *= q;
        }
        return r;
    }

    /// <summary>Copia con otra colocación: de cada punto de la nueva (en píxeles normales) dice de dónde sale.</summary>
    public void Remap(Img src, Func<double, double, (double x, double y)> from, double bright = 1)
    {
        var h = src.Final(false);
        if (x4 == null)
        {
            x4 = new Img(W * K, H * K, false) { plain = true };
            raw = new byte[W * H];
        }
        Array.Clear(raw!);
        dirty = false;
        for (int Y = 0; Y < H * K; Y++)
        for (int X = 0; X < W * K; X++)
        {
            var (sx, sy) = from((X + 0.5) / K, (Y + 0.5) / K);
            sx = sx * K - 0.5;
            sy = sy * K - 0.5;
            int ix = (int)Math.Floor(sx),
                iy = (int)Math.Floor(sy);
            double u = sx - ix,
                v = sy - iy,
                r = 0,
                g = 0,
                b = 0,
                a = 0;
            for (int j = 0; j < 2; j++)
            for (int i = 0; i < 2; i++)
            {
                int xx = ix + i,
                    yy = iy + j;
                if ((uint)xx >= h.W || (uint)yy >= h.H)
                    continue;
                int n = yy * h.W + xx;
                double w = (i == 0 ? 1 - u : u) * (j == 0 ? 1 - v : v) * h.A[n];
                r += h.R[n] * w;
                g += h.G[n] * w;
                b += h.B[n] * w;
                a += w;
            }
            if (a > 0.003)
                Blend(X, Y, r / a * bright, g / a * bright, b / a * bright, a);
        }
    }
}

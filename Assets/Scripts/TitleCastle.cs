using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// La fortaleza de la presentación, pieza a pieza: torres con matacanes y tejados de pizarra, murallas, puerta, torre del
/// homenaje, el puente sobre el lago, el peñasco, las montañas y los árboles. En metros, con y hacia arriba y el agua en y = 0.
/// </summary>
public sealed class TitleCastle
{
    public enum Kind
    {
        Stone,
        Rubble,
        Slate,
        Wood,
        Ground,
        Iron,
        Bark,
        Pine,
        Glass,
        Banner,
        Pennant,
        Bird,
    }

    public sealed class Piece
    {
        public readonly List<Vector3> V = new List<Vector3>(),
            N = new List<Vector3>();
        public readonly List<Vector2> U = new List<Vector2>(),
            S = new List<Vector2>();
        public readonly List<Color32> C = new List<Color32>();
        public readonly List<int> I = new List<int>();

        public int Add(Vector3 v, Vector3 n, Vector2 u, Color32 c, Vector2 s = default)
        {
            V.Add(v);
            N.Add(n);
            U.Add(u);
            C.Add(c);
            S.Add(s);
            return V.Count - 1;
        }

        public void Tri(int a, int b, int c)
        {
            I.Add(a);
            I.Add(b);
            I.Add(c);
        }

        public void Quad(int a, int b, int c, int d)
        {
            Tri(a, b, c);
            Tri(a, c, d);
        }

        public Mesh Make()
        {
            var m = new Mesh { indexFormat = IndexFormat.UInt32 };
            m.SetVertices(V);
            m.SetNormals(N);
            m.SetUVs(0, U);
            m.SetUVs(1, S);
            m.SetColors(C);
            m.SetTriangles(I, 0);
            m.bounds = new Bounds(Vector3.zero, Vector3.one * 8000); // se mueven en el sombreador y se ve casi todo siempre
            m.UploadMeshData(true);
            return m;
        }
    }

    public const float Base = 13; // la explanada
    public readonly Piece[] Pieces = new Piece[Enum.GetValues(typeof(Kind)).Length];

    /// <summary>Los fuegos: dónde, cuánto alcanzan y su tamaño.</summary>
    public readonly List<(Vector3 pos, float reach, float size)> Fires = new List<(Vector3, float, float)>();
    readonly System.Random rng = new System.Random(1348);
    Piece p; // en la que se está trabajando
    float warm; // cuánto fuego le da a lo que se ponga ahora

    float R(float a, float b) => a + (b - a) * (float)rng.NextDouble();

    static Vector3 V3(float x, float y, float z) => new Vector3(x, y, z);

    void Use(Kind k) => p = Pieces[(int)k];

    Color32 Tone(float heat = 0) =>
        new Color32((byte)(Mathf.Clamp01(Mathf.Max(heat, warm)) * 255), (byte)rng.Next(256), 255, 255);

    public TitleCastle()
    {
        for (int i = 0; i < Pieces.Length; i++)
            Pieces[i] = new Piece();
        Land();
        Castle();
        Bridge();
        Trees();
        Birds();
    }

    // ------------------------------------------------------------------ formas
    static Vector2 Flat(Vector3 v, Vector3 n) => // la textura va por metros, apoyada en cada cara
        Mathf.Abs(n.y) > 0.75f ? new Vector2(v.x, v.z)
        : Mathf.Abs(n.x) > Mathf.Abs(n.z) ? new Vector2(v.z, v.y)
        : new Vector2(v.x, v.y);

    void Face(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color32 t, Vector3 outward)
    {
        var n = Vector3.Cross(b - a, c - a);
        if (n.sqrMagnitude < 1e-8f)
            n = Vector3.Cross(c - a, d - a);
        n.Normalize();
        if (Vector3.Dot(n, outward) < 0)
            n = -n;
        p.Quad(p.Add(a, n, Flat(a, n), t), p.Add(b, n, Flat(b, n), t), p.Add(c, n, Flat(c, n), t), p.Add(d, n, Flat(d, n), t));
    }

    /// <summary>Una caja girada; top estrecha la cara de arriba.</summary>
    void Box(Vector3 c, Vector3 x, Vector3 y, Vector3 z, float top = 1, float heat = 0)
    {
        var t = Tone(heat);
        Vector3 A(int i, int j, int k) => c + y * j + (x * i + z * k) * (j > 0 ? top : 1);
        Face(A(-1, -1, 1), A(1, -1, 1), A(1, 1, 1), A(-1, 1, 1), t, z);
        Face(A(-1, -1, -1), A(1, -1, -1), A(1, 1, -1), A(-1, 1, -1), t, -z);
        Face(A(1, -1, -1), A(1, -1, 1), A(1, 1, 1), A(1, 1, -1), t, x);
        Face(A(-1, -1, -1), A(-1, -1, 1), A(-1, 1, 1), A(-1, 1, -1), t, -x);
        Face(A(-1, 1, -1), A(1, 1, -1), A(1, 1, 1), A(-1, 1, 1), t, y);
        Face(A(-1, -1, -1), A(1, -1, -1), A(1, -1, 1), A(-1, -1, 1), t, -y);
    }

    void Block(float x0, float y0, float z0, float x1, float y1, float z1, float top = 1, float heat = 0) =>
        Box(
            V3((x0 + x1) / 2, (y0 + y1) / 2, (z0 + z1) / 2),
            V3((x1 - x0) / 2, 0, 0),
            V3(0, (y1 - y0) / 2, 0),
            V3(0, 0, (z1 - z0) / 2),
            top,
            heat
        );

    /// <summary>Un cuerpo de revolución: (radio, altura) de abajo arriba. Los escalones se marcan repitiendo el punto.</summary>
    void Turned(Vector3 c, int sides, params (float r, float y)[] prof)
    {
        var t = Tone();
        float run = 0;
        for (int i = 0; i + 1 < prof.Length; i++)
        {
            var (r0, y0) = prof[i];
            var (r1, y1) = prof[i + 1];
            float len = Mathf.Sqrt((r1 - r0) * (r1 - r0) + (y1 - y0) * (y1 - y0));
            if (len < 1e-4f)
                continue;
            float nr = (y1 - y0) / len,
                ny = (r0 - r1) / len,
                wide = Mathf.Max(Mathf.Round(Mathf.Max(r0, r1) * 2 * Mathf.PI), 1);
            bool lid = Mathf.Abs(ny) > 0.9f;
            int first = p.V.Count;
            for (int s = 0; s <= sides; s++)
            {
                float a = s * Mathf.PI * 2 / sides,
                    cs = Mathf.Cos(a),
                    sn = Mathf.Sin(a);
                var n = V3(cs * nr, ny, sn * nr);
                var v0 = c + V3(cs * r0, y0, sn * r0);
                var v1 = c + V3(cs * r1, y1, sn * r1);
                float u = s * wide / sides;
                p.Add(v0, n, lid ? new Vector2(v0.x, v0.z) : new Vector2(u, p == Pieces[(int)Kind.Slate] ? run : v0.y), t);
                p.Add(v1, n, lid ? new Vector2(v1.x, v1.z) : new Vector2(u, p == Pieces[(int)Kind.Slate] ? run + len : v1.y), t);
            }
            run += len;
            for (int s = 0; s < sides; s++)
                p.Quad(first + s * 2, first + s * 2 + 2, first + s * 2 + 3, first + s * 2 + 1);
        }
    }

    void Rod(Vector3 a, Vector3 b, float ra, float rb, int sides = 6, float bend = 1)
    {
        var d = (b - a).normalized;
        var x = Vector3.Cross(d, Mathf.Abs(d.y) < 0.9f ? Vector3.up : Vector3.right).normalized;
        var z = Vector3.Cross(x, d);
        int first = p.V.Count;
        var t = Tone();
        for (int s = 0; s <= sides; s++)
        {
            float q = s * Mathf.PI * 2 / sides;
            var n = x * Mathf.Cos(q) + z * Mathf.Sin(q);
            p.Add(a + n * ra, n, new Vector2(s * 0.3f, 0), t);
            p.Add(b + n * rb, n, new Vector2(s * 0.3f, (b - a).magnitude), t);
        }
        for (int s = 0; s < sides; s++)
            p.Quad(first + s * 2, first + s * 2 + 2, first + s * 2 + 3, first + s * 2 + 1);
    }

    // ------------------------------------------------------------------ piezas del castillo
    /// <summary>Una ventana: marco de piedra que sobresale, arco en punta, parteluz y los cristales encendidos. c: centro del alféizar; n: hacia fuera.</summary>
    void Window(Vector3 c, Vector3 n, float w, float h, float lit)
    {
        var s = Vector3.Cross(Vector3.up, n).normalized;
        float hw = w / 2,
            f = Mathf.Min(0.16f + w * 0.1f, 0.42f);
        Use(Kind.Glass);
        var tone = new Color32((byte)(Mathf.Clamp01(lit) * 255), (byte)rng.Next(256), 0, 255);
        var topTone = tone;
        topTone.b = 255;
        var g = c + n * 0.05f;
        const int Arc = 7;
        int mid = p.Add(g + Vector3.up * h * 0.5f, n, new Vector2(0, h * 0.5f), tone);
        int prev = -1,
            start = -1;
        // el contorno: jambas y un arco apuntado
        var ring = new List<(float x, float y)> { (-hw, 0), (hw, 0) };
        float spring = h - w * 0.95f;
        for (int i = 0; i <= Arc; i++)
        {
            float a = i / (float)Arc * 1.2f;
            ring.Add((hw - w * 1.15f * (1 - Mathf.Cos(a)) / (1 - Mathf.Cos(1.2f)) * 0.435f, spring + w * 0.95f * Mathf.Sin(a) / Mathf.Sin(1.2f)));
        }
        for (int i = Arc - 1; i >= 0; i--)
            ring.Add((-ring[2 + i].x, ring[2 + i].y));
        foreach (var (x, y) in ring)
        {
            int k = p.Add(g + s * x + Vector3.up * y, n, new Vector2(x, y), y > h * 0.5f ? topTone : tone);
            if (prev >= 0)
                p.Tri(mid, prev, k);
            else
                start = k;
            prev = k;
        }
        p.Tri(mid, prev, start);
        Use(Kind.Stone);
        float heat = lit * 0.55f;
        for (int i = 1; i < ring.Count; i++) // el marco, dovela a dovela
        {
            var (ax, ay) = ring[i];
            var (bx, by) = ring[(i + 1) % ring.Count];
            var a = c + s * ax + Vector3.up * ay;
            var b = c + s * bx + Vector3.up * by;
            var d = b - a;
            if (d.magnitude < 0.01f)
                continue;
            var o = Vector3.Cross(d.normalized, n);
            if (Vector3.Dot(o, a + b - 2 * (c + Vector3.up * h * 0.45f)) < 0)
                o = -o;
            Box((a + b) / 2 + o * f / 2 + n * f * 0.45f, d / 2 * 1.04f, o * f / 2, n * f * 0.55f, 1, heat);
        }
        Box(c - Vector3.up * f * 0.5f + n * f * 0.8f, s * (hw + f * 1.5f), Vector3.up * f * 0.5f, n * f, 1, heat);
        if (w > 1.1f) // parteluz y travesaños
        {
            Box(c + Vector3.up * h * 0.47f + n * 0.12f, s * 0.07f, Vector3.up * h * 0.47f, n * 0.1f, 1, heat);
            for (float y = h * 0.3f; y < spring + 0.2f; y += h * 0.3f)
                Box(c + Vector3.up * y + n * 0.12f, s * hw, Vector3.up * 0.06f, n * 0.09f, 1, heat);
        }
    }

    /// <summary>Almenas entre a y b, con su remate en punta. n: hacia fuera.</summary>
    void Merlons(Vector3 a, Vector3 b, Vector3 n, float step, float h, float thick)
    {
        var d = b - a;
        float len = d.magnitude;
        int c = Mathf.Max(1, Mathf.RoundToInt(len / step));
        d /= len;
        float w = len / c * 0.29f;
        for (int i = 0; i < c; i++)
        {
            var m = a + d * (len * (i + 0.5f) / c);
            float hh = h * R(0.94f, 1.04f);
            Box(m + Vector3.up * hh / 2, d * w, Vector3.up * hh / 2, n * thick / 2);
            Box(m + Vector3.up * (hh + 0.14f), d * (w + 0.1f), Vector3.up * 0.14f, n * (thick / 2 + 0.1f), 0.55f);
        }
    }

    /// <summary>Un lienzo de muralla de a a b (por el eje), de y0 a y1; n hacia fuera.</summary>
    void Wall(Vector3 a, Vector3 b, float y0, float y1, float thick)
    {
        var d = (b - a).normalized;
        var n = Vector3.Cross(Vector3.up, d);
        float len = (b - a).magnitude,
            t = thick / 2;
        var mid = (a + b) / 2;
        mid.y = 0;
        Use(Kind.Stone);
        Box(mid + Vector3.up * (y0 + y1) / 2, d * len / 2, Vector3.up * (y1 - y0) / 2, n * t);
        Use(Kind.Rubble); // el zócalo, en talud
        float foot = (y1 - y0) * 0.24f + 2;
        Box(mid + Vector3.up * (y0 + foot / 2 - 2), d * len / 2, Vector3.up * foot / 2, n * (t + 1.3f), (t + 0.12f) / (t + 1.3f));
        Use(Kind.Stone);
        Box(mid + Vector3.up * (y0 + foot - 1.9f), d * len / 2, Vector3.up * 0.17f, n * (t + 0.26f));
        int c = Mathf.RoundToInt(len / 1.25f);
        foreach (int side in new[] { 1, -1 })
        {
            var o = n * side;
            for (int i = 0; i < c; i++) // ménsulas de los matacanes
            {
                var m = mid + d * (((i + 0.5f) / c - 0.5f) * len);
                Box(m + o * (t + 0.3f) + Vector3.up * (y1 - 0.75f), d * 0.2f, Vector3.up * 0.3f, o * 0.3f);
                Box(m + o * (t + 0.45f) + Vector3.up * (y1 - 0.25f), d * 0.24f, Vector3.up * 0.25f, o * 0.45f);
            }
            var e = mid + o * (t + 0.5f);
            Box(e + Vector3.up * (y1 + 0.55f), d * len / 2, Vector3.up * 0.55f, o * 0.42f);
            Merlons(e - d * len / 2 + Vector3.up * (y1 + 1.1f), e + d * len / 2 + Vector3.up * (y1 + 1.1f), o, 2.3f, 1.15f, 0.8f);
        }
        for (float u = 7; u < len - 5; u += 11) // contrafuertes y saeteras
        {
            var m = a + d * u;
            m.y = 0;
            Box(m + n * (t + 0.5f) + Vector3.up * (y0 + (y1 - y0) * 0.36f), d * 0.9f, Vector3.up * (y1 - y0) * 0.38f, n * 1.1f, 0.72f);
            Window(m + d * 5.2f + n * t + Vector3.up * (y0 + (y1 - y0) * 0.58f), n, 0.42f, 2.1f, R(0, 1) < 0.45f ? R(0.5f, 1) : 0.02f);
        }
    }

    /// <summary>Una torre redonda. roof: altura del tejado; 0 la deja almenada.</summary>
    void Tower(float x, float z, float r, float y0, float y1, float roof, float lit = 0.5f)
    {
        var c = V3(x, 0, z);
        int sides = Mathf.Clamp(Mathf.RoundToInt(r * 7), 20, 48);
        float h = y1 - y0,
            o = r + Mathf.Max(r * 0.17f, 0.55f);
        Use(Kind.Rubble);
        Turned(c, sides, (r * 1.32f, y0 - 3), (r * 1.06f, y0 + h * 0.17f));
        Use(Kind.Stone);
        Turned(c, sides, (r * 1.15f, y0 + h * 0.17f), (r * 1.15f, y0 + h * 0.17f + 0.4f), (r, y0 + h * 0.17f + 0.55f));
        Turned(c, sides, (r * 1.02f, y0 + h * 0.17f), (r, y1));
        for (float y = y0 + h * 0.46f; y < y1 - 4; y += h * 0.27f)
            Turned(c, sides, (r, y - 0.1f), (r + 0.25f, y), (r + 0.25f, y + 0.32f), (r, y + 0.5f));
        int n = Mathf.RoundToInt(r * 2 * Mathf.PI / 1.15f);
        for (int i = 0; i < n; i++)
        {
            float a = i * Mathf.PI * 2 / n;
            var d = V3(Mathf.Cos(a), 0, Mathf.Sin(a));
            var s = V3(-d.z, 0, d.x);
            float k = o - r;
            Box(c + d * (r + k * 0.25f) + Vector3.up * (y1 - 1.25f), s * 0.17f, Vector3.up * 0.4f, d * k * 0.3f);
            Box(c + d * (r + k * 0.42f) + Vector3.up * (y1 - 0.45f), s * 0.22f, Vector3.up * 0.45f, d * k * 0.55f);
        }
        Turned(c, sides, (r - 0.5f, y1), (o + 0.12f, y1), (o + 0.12f, y1 + 0.3f), (o, y1 + 0.4f), (o, y1 + 1.25f), (o - 0.55f, y1 + 1.25f), (o - 0.55f, y1 + 0.3f), (0, y1 + 0.3f));
        n = Mathf.RoundToInt(o * 2 * Mathf.PI / 2.1f);
        for (int i = 0; i < n; i++)
        {
            float a = (i + 0.5f) * Mathf.PI * 2 / n;
            var d = V3(Mathf.Cos(a), 0, Mathf.Sin(a));
            var s = V3(-d.z, 0, d.x);
            float w = o * Mathf.PI / n * 0.58f,
                top = roof > 0 ? 1.7f : 1.15f;
            Box(c + d * (o - 0.3f) + Vector3.up * (y1 + 1.25f + top / 2), s * w, Vector3.up * top / 2, d * 0.28f);
            if (roof <= 0)
                Box(c + d * (o - 0.3f) + Vector3.up * (y1 + 1.35f + top), s * (w + 0.1f), Vector3.up * 0.13f, d * 0.38f, 0.55f);
        }
        if (roof > 0)
        {
            Use(Kind.Wood);
            Turned(c, sides, (o - 0.9f, y1 + 0.3f), (o - 0.9f, y1 + 2.9f));
            Use(Kind.Slate);
            float y = y1 + 2.45f,
                R0 = o + 0.95f;
            Turned(c, sides, (R0 - 0.5f, y - 0.16f), (R0, y - 0.1f), (R0, y + 0.08f), (R0 * 0.86f, y + roof * 0.09f), (R0 * 0.60f, y + roof * 0.33f), (R0 * 0.30f, y + roof * 0.66f), (0.1f, y + roof));
            Spike(V3(x, y + roof, z), 2.2f + r * 0.3f, true);
            if (r > 4) // buhardillas
                for (int i = 0; i < 3; i++)
                    Dormer(c, i * 2.094f - 1.9f, R0 * 0.63f, y + roof * 0.2f, 1.1f + r * 0.06f);
        }
        int turn = rng.Next(8);
        for (float y = y0 + h * 0.3f; y < y1 - 4; y += 4.6f)
            for (int i = 0; i < 3; i++) // en espiral, como la escalera de dentro
            {
                float a = turn * 0.55f + i * 2.1f + y * 0.11f;
                var d = V3(Mathf.Cos(a), 0, Mathf.Sin(a));
                Window(c + d * (r * 1.005f) + Vector3.up * y, d, 0.55f, 2, R(0, 1) < lit ? R(0.55f, 1) : 0.02f);
            }
    }

    void Dormer(Vector3 c, float a, float r, float y, float w)
    {
        var d = V3(Mathf.Cos(a), 0, Mathf.Sin(a));
        var s = V3(-d.z, 0, d.x);
        var m = c + d * r + Vector3.up * y;
        Use(Kind.Wood);
        Box(m + Vector3.up * w * 0.5f, s * w * 0.5f, Vector3.up * w * 0.6f, d * w);
        Window(m + d * (w + 0.02f), d, w * 0.55f, w * 1.05f, R(0.6f, 1));
        Gable(m + Vector3.up * w * 1.05f, s * w * 0.75f, d * w * 1.25f, w * 0.95f, false);
    }

    /// <summary>Un tejado a dos aguas: x, medio ancho; z, media longitud.</summary>
    void Gable(Vector3 c, Vector3 x, Vector3 z, float h, bool close)
    {
        var top = c + Vector3.up * h;
        float run = Mathf.Sqrt(x.sqrMagnitude + h * h),
            len = z.magnitude * 2;
        Use(Kind.Slate);
        var t = Tone();
        foreach (int s in new[] { 1, -1 })
        {
            var n = (x.normalized * s * h + Vector3.up * x.magnitude).normalized;
            p.Quad(
                p.Add(c + x * s - z, n, new Vector2(0, 0), t),
                p.Add(c + x * s + z, n, new Vector2(len, 0), t),
                p.Add(top + z, n, new Vector2(len, run), t),
                p.Add(top - z, n, new Vector2(0, run), t)
            );
        }
        Use(Kind.Stone);
        if (close)
            foreach (int s in new[] { 1, -1 })
                Face(c - x + z * s * 0.97f, c + x + z * s * 0.97f, top + z * s * 0.97f, top + z * s * 0.97f, Tone(), z * s);
    }

    /// <summary>La aguja de hierro de un tejado, con su gallardete.</summary>
    void Spike(Vector3 at, float h, bool flag)
    {
        Use(Kind.Iron);
        Rod(at - Vector3.up * 0.6f, at + Vector3.up * h, 0.13f, 0.03f);
        Turned(at, 10, (0.02f, -0.1f), (0.34f, 0.15f), (0.34f, 0.35f), (0.02f, 0.6f));
        if (!flag)
            return;
        Use(Kind.Pennant);
        const int N = 14;
        float len = 2.2f + h * 0.55f,
            seed = R(0, 1);
        var d = V3(-0.86f, 0, 0.5f); // el viento
        int first = p.V.Count;
        for (int i = 0; i <= N; i++)
        {
            float u = i / (float)N,
                w = 0.62f * (1 - u * 0.92f);
            var m = at + Vector3.up * (h * 0.84f - u * u * 0.5f) + d * (u * len);
            var t = new Color32(0, 128, 255, 0);
            p.Add(m + Vector3.up * w, V3(0.5f, 0, 0.86f), new Vector2(0.3f, 0.8f), t, new Vector2(u * len, seed));
            p.Add(m - Vector3.up * w, V3(0.5f, 0, 0.86f), new Vector2(0.3f, 0.7f), t, new Vector2(u * len, seed));
        }
        for (int i = 0; i < N; i++)
            p.Quad(first + i * 2, first + i * 2 + 2, first + i * 2 + 3, first + i * 2 + 1);
    }

    /// <summary>Un estandarte colgado. c: centro de arriba.</summary>
    void Hang(Vector3 c, Vector3 n, float w, float h)
    {
        var s = Vector3.Cross(n, Vector3.up).normalized;
        Use(Kind.Iron);
        Rod(c - s * (w * 0.62f) + n * 0.45f, c + s * (w * 0.62f) + n * 0.45f, 0.08f, 0.08f);
        foreach (int k in new[] { 1, -1 })
            Rod(c + s * (k * w * 0.45f), c + s * (k * w * 0.45f) + n * 0.45f, 0.06f, 0.06f);
        Use(Kind.Banner);
        const int X = 8,
            Y = 22;
        float seed = R(0, 1);
        int first = p.V.Count;
        for (int j = 0; j <= Y; j++)
        for (int i = 0; i <= X; i++)
        {
            float u = i / (float)X,
                v = j / (float)Y;
            p.Add(
                c + n * 0.5f + s * ((u - 0.5f) * w) - Vector3.up * (v * h),
                n,
                new Vector2(u, 1 - v),
                new Color32(0, 128, 200, 255),
                new Vector2(v * h * 0.5f, seed)
            );
        }
        for (int j = 0; j < Y; j++)
        for (int i = 0; i < X; i++)
        {
            int k = first + j * (X + 1) + i;
            p.Quad(k, k + 1, k + X + 2, k + X + 1);
        }
    }

    /// <summary>Un pebetero de hierro con fuego.</summary>
    void Brazier(Vector3 at, float size, float reach)
    {
        Use(Kind.Iron);
        Turned(at, 12, (0.12f * size, -0.9f * size), (0.1f * size, -0.35f * size), (0.42f * size, 0), (0.5f * size, 0.22f * size), (0.42f * size, 0.22f * size), (0.2f * size, 0.05f * size));
        for (int i = 0; i < 6; i++)
        {
            float a = i * Mathf.PI / 3;
            var d = V3(Mathf.Cos(a), 0, Mathf.Sin(a));
            Rod(at + d * 0.46f * size, at + d * 0.56f * size + Vector3.up * 0.5f * size, 0.04f * size, 0.01f, 4);
        }
        Fires.Add((at + Vector3.up * 0.25f * size, reach, size));
    }

    // ------------------------------------------------------------------ el castillo
    void Castle()
    {
        const float B = Base;
        // la muralla de fuera
        Vector3 a = V3(-37, 0, -33),
            b = V3(37, 0, -33),
            c = V3(43, 0, 16),
            d = V3(24, 0, 46),
            e = V3(-26, 0, 44),
            f = V3(-43, 0, 14);
        Wall(a, V3(-13, 0, -35), B, B + 14, 3);
        Wall(V3(13, 0, -35), b, B, B + 14, 3);
        Wall(b, c, B, B + 14, 3);
        Wall(c, d, B, B + 14, 3);
        Wall(d, e, B, B + 14, 3);
        Wall(e, f, B, B + 14, 3);
        Wall(f, a, B, B + 14, 3);
        Tower(a.x, a.z, 6, B, B + 23, 15);
        Tower(b.x, b.z, 6.4f, B, B + 20, 0);
        Tower(c.x, c.z, 5.6f, B, B + 25, 15);
        Tower(d.x, d.z, 5.4f, B, B + 21, 0);
        Tower(e.x, e.z, 5.4f, B, B + 27, 16);
        Tower(f.x, f.z, 5.6f, B, B + 21, 0);

        // la segunda muralla, más alta
        Wall(V3(-27, 0, -13), V3(27, 0, -13), B, B + 21, 2.6f);
        Wall(V3(27, 0, -13), V3(30, 0, 22), B, B + 21, 2.6f);
        Wall(V3(-30, 0, 22), V3(-27, 0, -13), B, B + 21, 2.6f);
        Tower(-27, -13, 4.6f, B, B + 31, 13);
        Tower(27, -13, 4.6f, B, B + 29, 12);
        Gate();
        Keep();

        // la gran sala, con sus ventanales
        Use(Kind.Stone);
        Block(-25, B, -4, -13, B + 25, 22);
        Gable(V3(-19, B + 25, 9), V3(7, 0, 0), V3(0, 0, 13.6f), 11, true);
        for (int i = 0; i < 4; i++)
        {
            Use(Kind.Stone);
            Block(-26.2f, B, -3.6f + i * 7.6f, -12, B + 23.5f, -2.4f + i * 7.6f, 0.94f);
            Window(V3(-25.02f, B + 11, 1.2f + i * 7), V3(-1, 0, 0), 2, 9, 1);
        }
        Window(V3(-19, B + 22.5f, -4.02f), V3(0, 0, -1), 3.4f, 8.5f, 1);

        // la torre más alta y su compañera
        Tower(15, 19, 5.2f, B, B + 57, 21, 0.7f);
        Tower(-12, 25, 4, B, B + 43, 17, 0.6f);
        // torrecillas voladas, colgadas de la alta
        for (int i = 0; i < 2; i++)
        {
            float q = -2.5f + i * 1.9f,
                x = 15 + Mathf.Cos(q) * 5.6f,
                z = 19 + Mathf.Sin(q) * 5.6f,
                y = B + 41 + i * 4;
            Turret(x, z, 1.7f, y, 8, 7);
        }
    }

    /// <summary>Una garita que nace de la pared sobre una ménsula.</summary>
    void Turret(float x, float z, float r, float y, float h, float roof)
    {
        var c = V3(x, 0, z);
        Use(Kind.Stone);
        Turned(c, 18, (0.15f, y - r * 2), (r * 0.5f, y - r * 1.3f), (r * 0.62f, y - r * 1.25f), (r * 0.85f, y - r * 0.5f), (r * 1.02f, y - r * 0.45f), (r * 1.14f, y), (r * 1.14f, y + 0.25f), (r, y + 0.4f), (r, y + h), (r * 1.18f, y + h + 0.3f), (r * 1.18f, y + h + 0.6f), (r, y + h + 0.6f));
        Use(Kind.Slate);
        Turned(c, 18, (r * 1.1f, y + h + 0.5f), (r * 1.42f, y + h + 0.5f), (r * 1.42f, y + h + 0.62f), (r * 0.9f, y + h + roof * 0.3f), (r * 0.4f, y + h + roof * 0.68f), (0.06f, y + h + roof));
        Spike(V3(x, y + h + roof, z), 1.8f, false);
        for (int i = 0; i < 5; i++)
        {
            float a = i * 1.257f - 1.6f;
            var d = V3(Mathf.Cos(a), 0, Mathf.Sin(a));
            Window(c + d * (r * 1.01f) + Vector3.up * (y + h * 0.5f), d, 0.45f, 1.7f, R(0, 1) < 0.7f ? 0.9f : 0.02f);
        }
    }

    void Gate()
    {
        const float B = Base,
            Z = -38,
            W = 3.1f,
            Spring = 5;
        Tower(-9.5f, -36, 5.4f, B, B + 24, 0, 0.6f);
        Tower(9.5f, -36, 5.4f, B, B + 24, 0, 0.6f);
        Use(Kind.Stone);
        float top = B + 21;
        Vector3 Arch(float t) // de la jamba izquierda a la derecha, en punta
        {
            float a = Mathf.Abs(t) * 1.15f,
                x = W - W * (1 - Mathf.Cos(1.15f - a)) / (1 - Mathf.Cos(1.15f));
            return V3(Mathf.Sign(t) * (Mathf.Abs(t) > 0.999f ? W : W * Mathf.Sin(a) / Mathf.Sin(1.15f)), B + Spring + 4.2f * (Mathf.Cos(a) - Mathf.Cos(1.15f)) / (1 - Mathf.Cos(1.15f)) + x * 0, 0);
        }
        const int N = 16;
        foreach (float z in new[] { Z, -32f })
        {
            var o = V3(0, 0, z == Z ? -1 : 1);
            var t = Tone(z == Z ? 0 : 0.3f);
            Face(V3(-6.5f, B, z), V3(-W, B, z), V3(-W, top, z), V3(-6.5f, top, z), t, o);
            Face(V3(6.5f, B, z), V3(W, B, z), V3(W, top, z), V3(6.5f, top, z), t, o);
            for (int i = 0; i < N; i++)
            {
                Vector3 q0 = Arch(-1 + 2f * i / N),
                    q1 = Arch(-1 + 2f * (i + 1) / N);
                q0.z = q1.z = z;
                Face(q0, q1, V3(q1.x, top, z), V3(q0.x, top, z), t, o);
            }
        }
        for (int i = 0; i < N; i++) // el túnel: dentro hay fuego
        {
            Vector3 q0 = Arch(-1 + 2f * i / N),
                q1 = Arch(-1 + 2f * (i + 1) / N),
                z0 = V3(0, 0, Z),
                z1 = V3(0, 0, -32);
            Face(q0 + z0, q1 + z0, q1 + z1, q0 + z1, Tone(0.42f), V3(0, B + 3, 0) - (q0 + q1) / 2);
            // dovelas
            var d = q1 - q0;
            var o = ((q0 + q1) / 2 - V3(0, B + Spring, 0)).normalized;
            Box((q0 + q1) / 2 + z0 + o * 0.45f - Vector3.forward * 0.1f, d * 0.47f, o * 0.45f, Vector3.forward * 0.35f, 1.1f, 0.25f);
        }
        foreach (int s in new[] { 1, -1 })
        {
            Face(V3(s * W, B, Z), V3(s * W, B, -32), V3(s * W, B + Spring, -32), V3(s * W, B + Spring, Z), Tone(0.45f), V3(-s, 0, 0));
            for (float y = 0; y < Spring - 0.1f; y += 1)
                Block(s > 0 ? W : -W - (y % 2 > 0.5f ? 1.1f : 0.75f), B + y + 0.03f, Z - 0.42f, s > 0 ? W + (y % 2 > 0.5f ? 1.1f : 0.75f) : -W, B + y + 0.97f, Z + 0.2f, 1, 0.25f);
        }
        // ladronera sobre la puerta
        Block(-6.5f, top, Z, 6.5f, top + 0.4f, -32);
        for (int i = 0; i < 9; i++)
        {
            float x = -4.8f + i * 1.2f;
            Block(x - 0.22f, top - 1.4f, Z - 0.5f, x + 0.22f, top - 0.7f, Z);
            Block(x - 0.24f, top - 0.7f, Z - 0.95f, x + 0.24f, top, Z);
        }
        Block(-5.4f, top, Z - 1.05f, 5.4f, top + 1.2f, Z - 0.45f);
        Merlons(V3(-5.4f, top + 1.2f, Z - 0.75f), V3(5.4f, top + 1.2f, Z - 0.75f), Vector3.back, 2.1f, 1.2f, 0.6f);
        Window(V3(-2.6f, B + 13.5f, Z), Vector3.back, 1, 3.2f, 1);
        Window(V3(2.6f, B + 13.5f, Z), Vector3.back, 1, 3.2f, 1);

        // el rastrillo, a medio subir
        Use(Kind.Iron);
        for (int i = -5; i <= 5; i++)
        {
            float x = i * 0.56f;
            Block(x - 0.075f, B + 5.2f, Z + 1.4f, x + 0.075f, B + 11, Z + 1.56f);
            Box(V3(x, B + 4.95f, Z + 1.48f), V3(0.005f, 0, 0), Vector3.down * 0.3f, V3(0, 0, 0.005f), 1);
            Rod(V3(x, B + 5.25f, Z + 1.48f), V3(x, B + 4.65f, Z + 1.48f), 0.11f, 0.01f, 4);
        }
        for (float y = 5.9f; y < 11; y += 0.9f)
            Block(-W, B + y - 0.07f, Z + 1.36f, W, B + y + 0.07f, Z + 1.6f);
        // al otro lado del túnel, el patio lleno de luz
        Use(Kind.Glass);
        {
            var hot = new Color32(82, 0, 0, 255);
            var n = Vector3.back;
            p.Quad(
                p.Add(V3(-W, B, -31.9f), n, new Vector2(100, 0.4f), hot),
                p.Add(V3(W, B, -31.9f), n, new Vector2(100.01f, 0.4f), hot),
                p.Add(V3(W, B + 10, -31.9f), n, new Vector2(100.01f, 0.41f), new Color32(16, 0, 0, 255)),
                p.Add(V3(-W, B + 10, -31.9f), n, new Vector2(100, 0.41f), new Color32(16, 0, 0, 255))
            );
        }
        Brazier(V3(-4.9f, B + 7.4f, Z - 1.5f), 1.15f, 30);
        Brazier(V3(4.9f, B + 7.4f, Z - 1.5f), 1.15f, 30);
        Use(Kind.Iron);
        foreach (int s in new[] { 1, -1 })
        {
            Rod(V3(s * 4.9f, B + 6.5f, Z), V3(s * 4.9f, B + 6.6f, Z - 1.5f), 0.09f, 0.09f);
            Rod(V3(s * 4.9f, B + 5.2f, Z), V3(s * 4.9f, B + 6.5f, Z - 1.4f), 0.07f, 0.07f);
        }
        Hang(V3(-9.5f, B + 19, Z - 3.6f), Vector3.back, 3.6f, 10);
        Hang(V3(9.5f, B + 19, Z - 3.6f), Vector3.back, 3.6f, 10);
    }

    void Keep()
    {
        const float B = Base,
            H = 42,
            X = 11,
            Z0 = -5,
            Z1 = 16;
        Use(Kind.Rubble);
        Block(-X - 1.5f, B - 1, Z0 - 1.5f, X + 1.5f, B + 9, Z1 + 1.5f, 0.9f);
        Use(Kind.Stone);
        Block(-X, B, Z0, X, B + H, Z1);
        foreach (float y in new[] { B + 9.5f, B + 20, B + 31 })
            Block(-X - 0.3f, y, Z0 - 0.3f, X + 0.3f, y + 0.5f, Z1 + 0.3f);
        foreach (float x in new[] { -X + 1, -3.6f, 3.6f, X - 1 }) // pilastras
            Block(x - 0.9f, B, Z0 - 0.9f, x + 0.9f, B + H - 4, Z0, 0.97f);
        foreach (float z in new[] { Z0 + 1, 5.5f, Z1 - 1 })
            foreach (int s in new[] { 1, -1 })
                Block(s * X - 0.9f, B, z - 0.9f, s * X + 0.9f, B + H - 4, z + 0.9f, 0.97f);
        var corners = new[] { V3(-X, 0, Z0), V3(X, 0, Z0), V3(X, 0, Z1), V3(-X, 0, Z1) };
        for (int i = 0; i < 4; i++)
        {
            Vector3 a = corners[i],
                b = corners[(i + 1) % 4],
                d = (b - a).normalized,
                n = Vector3.Cross(Vector3.up, d);
            float len = (b - a).magnitude;
            int c = Mathf.RoundToInt(len / 1.2f);
            for (int k = 0; k < c; k++)
            {
                var m = a + d * (len * (k + 0.5f) / c);
                Box(m + n * 0.3f + Vector3.up * (B + H - 1.4f), d * 0.2f, Vector3.up * 0.4f, n * 0.35f);
                Box(m + n * 0.5f + Vector3.up * (B + H - 0.5f), d * 0.24f, Vector3.up * 0.5f, n * 0.6f);
            }
            Box((a + b) / 2 + n * 0.75f + Vector3.up * (B + H + 0.6f), d * (len / 2 + 1), Vector3.up * 0.6f, n * 0.35f);
            Merlons(a + n * 0.75f + Vector3.up * (B + H + 1.2f), b + n * 0.75f + Vector3.up * (B + H + 1.2f), n, 2.2f, 1.3f, 0.7f);
        }
        foreach (var k in corners)
            Turret(k.x, k.z, 2.5f, B + H - 11, 16, 11);
        Use(Kind.Stone); // el cuerpo de arriba, con el tejado a cuatro aguas
        Block(-X + 2.6f, B + H, Z0 + 2.6f, X - 2.6f, B + H + 5.5f, Z1 - 2.6f);
        Use(Kind.Slate);
        {
            float y = B + H + 5.3f,
                h = 14,
                x = X - 1.9f,
                z0 = Z0 + 1.9f,
                z1 = Z1 - 1.9f,
                m = (z0 + z1) / 2,
                r = 2.6f;
            void Slope(Vector3 a, Vector3 b, Vector3 c, Vector3 d)
            {
                var n = Vector3.Cross(b - a, d - a).normalized;
                if (n.y < 0)
                    n = -n;
                var u = (b - a).normalized;
                var v = Vector3.Cross(n, u);
                if (v.y < 0)
                    v = -v;
                var t = Tone();
                int A(Vector3 q) => p.Add(q, n, new Vector2(Vector3.Dot(q - a, u) + 40, Vector3.Dot(q - a, v)), t);
                p.Quad(A(a), A(b), A(c), A(d));
            }
            Vector3 f = V3(0, y + h, m - r),
                g = V3(0, y + h, m + r);
            Slope(V3(-x, y, z0), V3(x, y, z0), f, f);
            Slope(V3(-x, y, z1), V3(x, y, z1), g, g);
            Slope(V3(-x, y, z0), V3(-x, y, z1), g, f);
            Slope(V3(x, y, z0), V3(x, y, z1), g, f);
            Spike(f, 4, true);
            Spike(g, 4, false);
        }
        // la fachada: la gran vidriera y las ventanas de los pisos
        Window(V3(0, B + 21.5f, Z0), Vector3.back, 4.4f, 9, 1);
        for (int i = -1; i <= 1; i += 2)
        {
            Window(V3(i * 6.8f, B + 22, Z0), Vector3.back, 1.7f, 5.5f, 0.9f);
            Window(V3(i * 6.8f, B + 32.5f, Z0), Vector3.back, 1.3f, 4, R(0.6f, 1));
        }
        Window(V3(0, B + 32.5f, Z0), Vector3.back, 1.3f, 4, 0.85f);
        foreach (int s in new[] { 1, -1 })
            for (int i = 0; i < 4; i++)
            {
                float z = Z0 + 3.6f + i % 2 * 10;
                Window(V3(s * X, B + (i < 2 ? 22 : 32.5f), z), V3(s, 0, 0), 1.5f, i < 2 ? 5 : 4, R(0, 1) < 0.75f ? 0.95f : 0.02f);
            }
        for (int i = -1; i <= 1; i += 2)
            Window(V3(i * 3.4f, B + H + 1.5f, Z0 + 2.6f), Vector3.back, 1, 2.6f, 1);
    }

    // ------------------------------------------------------------------ el puente
    static float Deck(float z) => Mathf.Lerp(Base, 6.4f, Mathf.Clamp01((-z - 52) / 118));

    void Bridge()
    {
        const float W = 3.7f,
            From = -52,
            Span = 17,
            To = -188;
        // el último tramo es levadizo, de madera, con sus cadenas
        Use(Kind.Wood);
        for (int i = 0; i < 26; i++)
            Block(-2.9f, Base - 0.32f, -38 - 0.54f * (i + 1), 2.9f, Base - R(0.0f, 0.05f), -38 - 0.54f * i - 0.04f);
        foreach (int s in new[] { 1, -1 })
        {
            Block(s * 2.3f - 0.2f, Base - 0.8f, From, s * 2.3f + 0.2f, Base - 0.32f, -38);
            Use(Kind.Iron);
            Vector3 a = V3(s * 2.8f, Base, From + 1),
                b = V3(s * 3.6f, Base + 11, -38);
            const int Links = 40;
            for (int i = 0; i < Links; i++)
            {
                float u = (i + 0.5f) / Links;
                var m = Vector3.Lerp(a, b, u) - Vector3.up * Mathf.Sin(u * Mathf.PI) * 0.9f;
                var d = (b - a).normalized * 0.25f;
                var q = i % 2 == 0 ? V3(0.1f, 0, 0) : Vector3.Cross(d.normalized, Vector3.right) * 0.1f;
                Rod(m - d + q, m + d + q, 0.045f, 0.045f, 4);
                Rod(m - d - q, m + d - q, 0.045f, 0.045f, 4);
            }
            Use(Kind.Wood);
        }
        int n = Mathf.CeilToInt((From - To) / Span);
        for (int k = 0; k < n; k++)
        {
            float z0 = From - k * Span,
                z1 = z0 - Span,
                pier = 1.7f,
                r = Span / 2 - pier,
                mid = (z0 + z1) / 2;
            const int N = 18;
            Use(Kind.Stone);
            foreach (int s in new[] { 1, -1 })
            {
                var o = V3(s, 0, 0);
                float spring = Mathf.Max(Deck(mid) - 1.3f - r, 1.2f),
                    rise = Deck(mid) - 1.3f - spring;
                Vector3 At(int i)
                {
                    float a = Mathf.PI * i / N;
                    return V3(s * W, spring + Mathf.Sin(a) * rise, mid + Mathf.Cos(a) * r);
                }
                var t = Tone();
                for (int i = 0; i < N; i++)
                {
                    Vector3 a = At(i),
                        b = At(i + 1);
                    Face(a, b, V3(b.x, Deck(b.z), b.z), V3(a.x, Deck(a.z), a.z), t, o);
                    if (s > 0)
                        Face(a, b, V3(-b.x, b.y, b.z), V3(-a.x, a.y, a.z), t, V3(0, spring - 2, mid) - a);
                    var c = V3(0, spring, mid);
                    var u = ((a + b) / 2 - V3(a.x, spring, mid)).normalized;
                    Box((a + b) / 2 + u * 0.35f + o * 0.04f, (b - a) * 0.47f, u * 0.35f, o * 0.14f, 1.04f);
                }
                foreach (float z in new[] { z0, z1 })
                {
                    float q = z == z0 ? mid + r : mid - r;
                    Face(V3(s * W, -6, z), V3(s * W, -6, q), V3(s * W, Deck(q), q), V3(s * W, Deck(z), z), t, o);
                }
                // pretil con albardilla
                var p0 = V3(s * (W - 0.2f), Deck(z0), z0);
                var p1 = V3(s * (W - 0.2f), Deck(z1), z1);
                var run = (p1 - p0) / 2;
                Box((p0 + p1) / 2 + Vector3.up * 0.45f, run, Vector3.up * 0.55f, o * 0.27f);
                Box((p0 + p1) / 2 + Vector3.up * 1.06f, run, Vector3.up * 0.09f, o * 0.36f);
                Box((p0 + p1) / 2 - Vector3.up * 0.2f + o * 0.28f, run, Vector3.up * 0.14f, o * 0.16f);
            }
            foreach (float q in new[] { mid + r, mid - r })
                Face(V3(-W, -6, q), V3(W, -6, q), V3(W, 2, q), V3(-W, 2, q), Tone(), V3(0, 0, mid - q));
            Use(Kind.Rubble); // tajamares
            foreach (int s in new[] { 1, -1 })
            {
                var c = V3(s * W, 0, z0);
                float top = Deck(z0) - 2.6f;
                Face(c + V3(0, -6, pier), c + V3(s * 2.4f, -6, 0), c + V3(s * 2.1f, top - 1.6f, 0), c + V3(0, top, pier), Tone(), V3(s, 0, 1));
                Face(c + V3(0, -6, -pier), c + V3(s * 2.4f, -6, 0), c + V3(s * 2.1f, top - 1.6f, 0), c + V3(0, top, -pier), Tone(), V3(s, 0, -1));
            }
            Use(Kind.Stone);
            Face(V3(-W, Deck(z0), z0), V3(W, Deck(z0), z0), V3(W, Deck(z1), z1), V3(-W, Deck(z1), z1), Tone(), Vector3.up);
            // pilares con fuego en cada machón
            foreach (int s in new[] { 1, -1 })
            {
                var c = V3(s * (W - 0.1f), Deck(z0), z0);
                Box(c + Vector3.up * 1.05f, V3(0.5f, 0, 0), Vector3.up * 1.25f, V3(0, 0, 0.5f));
                Box(c + Vector3.up * 2.42f, V3(0.64f, 0, 0), Vector3.up * 0.13f, V3(0, 0, 0.64f));
                if (k < 8)
                    Brazier(c + Vector3.up * 3.05f, 0.75f, 19);
                Use(Kind.Stone);
            }
        }
    }

    // ------------------------------------------------------------------ el terreno
    static float Noise(float x, float z, float f) => Mathf.PerlinNoise(x * f + 311.7f, z * f + 173.3f) * 2 - 1;

    static float Ridge(float x, float z, float f) => 1 - Mathf.Abs(Noise(x, z, f));

    static float Step(float a, float b, float x)
    {
        x = Mathf.Clamp01((x - a) / (b - a));
        return x * x * (3 - 2 * x);
    }

    // las rocas que asoman del lago: dónde, radio y altura
    static readonly Vector4[] rocks =
    {
        new Vector4(-58, -98, 9, 4.5f),
        new Vector4(-22, -72, 5, 2.4f),
        new Vector4(34, -84, 8, 3.8f),
        new Vector4(62, -58, 12, 7),
        new Vector4(-78, -52, 14, 8),
        new Vector4(-31, -117, 3.4f, 1.3f),
        new Vector4(22, -112, 4, 1.5f),
    };

    public static float Land(float x, float z)
    {
        // el peñasco, más largo que ancho y de borde roto
        float dx = x / 1.02f,
            dz = (z - 5) / 1.0f,
            d = Mathf.Sqrt(dx * dx + dz * dz),
            edge = 57 + Noise(x, z, 0.028f) * 8 + Noise(x, z, 0.09f) * 3.5f,
            up = 1 - Step(0, 15, d - edge),
            crag = Ridge(x, z, 0.07f) * 5 + Ridge(x, z, 0.19f) * 2.2f + Noise(x, z, 0.55f) * 0.7f;
        float h = -7 + 20 * Mathf.Pow(up, 0.75f) + (crag - 3.5f) * 4 * up * (1 - up) * 1.25f;
        if (up >= 1)
            h = Base + Noise(x, z, 0.06f) * 0.25f - 0.15f;
        foreach (var r in rocks)
        {
            float q = Mathf.Sqrt((x - r.x) * (x - r.x) + (z - r.y) * (z - r.y)) / r.z;
            if (q < 1.8f)
                h = Mathf.Max(h, -5 + (r.w + 5) * (1 - Step(0.15f, 1.7f, q)) + (crag - 4) * 0.35f * (1.8f - q));
        }
        // las orillas, lejos, y las montañas
        float far = Mathf.Sqrt(x * x + (z + 30) * (z + 30)),
            bank = 235 + Noise(x, z, 0.006f) * 55 + Noise(x, z, 0.02f) * 12,
            land = Step(-10, 110, far - bank);
        h = Mathf.Max(h, -7 + land * 24 + land * (Ridge(x, z, 0.011f) * 16 + Noise(x, z, 0.035f) * 4));
        float mount = Step(430, 1500, far);
        if (mount > 0)
        {
            float m = Ridge(x, z, 0.0013f),
                s = Ridge(x, z, 0.0034f);
            h += mount * (m * m * 260 + s * s * 130 + Ridge(x, z, 0.0091f) * 52 + Ridge(x, z, 0.023f) * 17 - 60);
        }
        return h;
    }

    void Land()
    {
        Use(Kind.Ground);
        Vector3 Normal(float x, float z, float e) =>
            V3(Land(x - e, z) - Land(x + e, z), 2 * e, Land(x, z - e) - Land(x, z + e)).normalized;
        int Put(float x, float z, float e) => p.Add(V3(x, Land(x, z), z), Normal(x, z, e), default, default);
        // cerca, una malla fina; solo lo que asoma del agua
        const int N = 190;
        const float Half = 95,
            Cz = -25;
        var id = new int[(N + 1) * (N + 1)];
        for (int j = 0; j <= N; j++)
        for (int i = 0; i <= N; i++)
            id[j * (N + 1) + i] = Put(-Half + i * 2 * Half / N, Cz - Half - 5 + j * 2 * (Half + 5) / N, 0.6f);
        for (int j = 0; j < N; j++)
        for (int i = 0; i < N; i++)
        {
            int a = id[j * (N + 1) + i],
                b = id[j * (N + 1) + i + 1],
                c = id[(j + 1) * (N + 1) + i + 1],
                d = id[(j + 1) * (N + 1) + i];
            if (Mathf.Max(Mathf.Max(p.V[a].y, p.V[b].y), Mathf.Max(p.V[c].y, p.V[d].y)) > -1.5f)
                p.Quad(a, b, c, d);
        }
        // lejos, en anillos cada vez más anchos
        const int Turn = 420,
            Rings = 84;
        int first = p.V.Count;
        for (int j = 0; j <= Rings; j++)
        {
            float r = 165 * Mathf.Pow(2700 / 165f, j / (float)Rings);
            for (int i = 0; i <= Turn; i++)
            {
                float a = i % Turn * Mathf.PI * 2 / Turn;
                Put(Mathf.Cos(a) * r, Mathf.Sin(a) * r - 30, r * 0.008f);
            }
        }
        for (int j = 0; j < Rings; j++)
        for (int i = 0; i < Turn; i++)
        {
            int a = first + j * (Turn + 1) + i;
            p.Quad(a, a + 1, a + Turn + 2, a + Turn + 1);
        }
    }

    // ------------------------------------------------------------------ árboles
    void Branch(Vector3 a, Vector3 d, float len, float r, int depth)
    {
        for (int i = 0; i < 3; i++) // cada rama, quebrada
        {
            var b = a + d * (len / 3);
            float r1 = r * (1 - 0.13f * (i + 1));
            Rod(a, b, r * (1 - 0.13f * i), r1, depth > 3 ? 7 : 4);
            a = b;
            d = (d + V3(R(-0.3f, 0.3f), R(-0.12f, 0.24f), R(-0.3f, 0.3f))).normalized;
            if (depth > 0 && i > 0)
            {
                var s = (d + V3(R(-1, 1), R(-0.15f, 0.55f), R(-1, 1)) * 1.05f).normalized;
                Branch(a, s, len * R(0.55f, 0.8f), r1 * 0.62f, depth - 1);
            }
        }
        if (depth > 0)
            Branch(a, d, len * 0.72f, r * 0.58f, depth - 1);
    }

    void Pine(Vector3 at, float h)
    {
        var t = new Color32(0, (byte)rng.Next(256), 0, 0);
        int tiers = 7;
        float turn = R(0, 6);
        for (int k = 0; k < tiers; k++)
        {
            float u = k / (float)tiers,
                y = h * (0.10f + 0.82f * u),
                r = h * 0.21f * Mathf.Pow(1 - u, 0.85f) * R(0.85f, 1.12f) + 0.1f;
            int n = 7;
            for (int i = 0; i < n; i++)
            {
                float a = turn + k * 1.3f + i * Mathf.PI * 2 / n,
                    w = Mathf.PI / n * 1.15f,
                    rr = r * R(0.72f, 1.1f);
                var o = V3(Mathf.Cos(a), 0, Mathf.Sin(a));
                var nrm = (o + Vector3.up * 0.55f).normalized;
                var top = at + Vector3.up * (y + h * 0.18f);
                int q = p.Add(top, nrm, default, t),
                    l = p.Add(at + V3(Mathf.Cos(a - w), 0, Mathf.Sin(a - w)) * rr * 0.5f + Vector3.up * (y + h * 0.035f), nrm, default, t),
                    e = p.Add(at + o * rr + Vector3.up * (y - h * 0.045f), nrm, default, t),
                    g = p.Add(at + V3(Mathf.Cos(a + w), 0, Mathf.Sin(a + w)) * rr * 0.5f + Vector3.up * (y + h * 0.035f), nrm, default, t);
                p.Quad(q, l, e, g);
            }
        }
    }

    void Trees()
    {
        Use(Kind.Bark);
        foreach (var (x, z, h) in new[] { (-58f, -98f, 3.6f), (62f, -58f, 3.4f), (-76f, -50f, 3.3f), (-49f, -18f, 2.6f), (52f, 20f, 2.8f), (-45f, 32f, 2.5f) })
            Branch(V3(x, Land(x, z) - 0.5f, z), V3(R(-0.2f, 0.2f), 1, R(-0.2f, 0.2f)).normalized, h, h * 0.12f, 5);
        Use(Kind.Pine);
        int left = 1100;
        for (int i = 0; i < 9000 && left > 0; i++)
        {
            float a = R(0, Mathf.PI * 2),
                r = Mathf.Lerp(190, 620, Mathf.Pow(R(0, 1), 1.4f)),
                x = Mathf.Cos(a) * r,
                z = Mathf.Sin(a) * r - 30,
                y = Land(x, z);
            if (y < 1.5f || Noise(x, z, 0.014f) < -0.25f + 0.2f * R(-1, 1))
                continue;
            Pine(V3(x, y - 0.6f, z), R(10, 23));
            left--;
        }
        for (int i = 0; i < 60; i++) // algunos, agarrados al peñasco
        {
            float a = R(0, Mathf.PI * 2),
                x = Mathf.Cos(a) * R(55, 66),
                z = 5 + Mathf.Sin(a) * R(55, 66),
                y = Land(x, z);
            if (y > 2.5f && y < 12.5f && Mathf.Abs(x) > 13)
                Pine(V3(x, y - 0.6f, z), R(5, 11));
        }
    }

    void Birds()
    {
        Use(Kind.Bird);
        for (int i = 0; i < 26; i++)
        {
            var s = new Vector2(i + 1, 0);
            float k = R(0.8f, 1.2f);
            int P(float x, float y, float z) => p.Add(V3(x, y, z) * k, Vector3.up, default, default, s);
            foreach (int w in new[] { 1, -1 })
            {
                int a = P(0, 0, 0.35f),
                    b = P(0, 0, -0.3f),
                    c = P(w * 0.75f, 0, -0.12f),
                    d = P(w * 0.7f, 0, 0.3f),
                    e = P(w * 1.5f, 0, -0.35f);
                p.Quad(a, d, c, b);
                p.Tri(d, e, c);
            }
            p.Tri(P(0.1f, 0, 0.3f), P(-0.1f, 0, 0.3f), P(0, 0, 0.75f));
            p.Tri(P(0, 0, -0.2f), P(0.2f, 0, -0.75f), P(-0.2f, 0, -0.75f));
        }
    }
}

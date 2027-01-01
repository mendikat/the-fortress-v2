using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Los enemigos muertos, con volumen: el dibujo del enemigo, hinchado según lo lejos que queda cada punto del borde. Caen de
/// espaldas girando sobre los pies y quedan tendidos sobre un charco de sangre; las pirañas flotan panza arriba.
/// </summary>
public static partial class Decor3D
{
    static readonly Dictionary<int, (Mesh mesh, Material mat)> bodies = new Dictionary<int, (Mesh, Material)>();
    static Mesh pool;

    public static bool IsBody(Spr s) => s.Stat == Stat.Corpse || (s.Stat == Stat.Enemy && s.State == Game.EDie);

    /// <summary>El cuerpo de un tipo de enemigo; se guarda, que hacerlo cuesta.</summary>
    public static (Mesh mesh, Material mat) BodyOf(int type)
    {
        if (bodies.TryGetValue(type, out var b))
            return b;
        bool fish = type == Game.Piranha;
        int pic = fish ? T.PIRANHA : T.JAILER + type * 11;
        MatOf(T.BARREL); // que exista el material del que se copia
        var mat = new Material(solid) { mainTexture = Hd.Tex(pic), name = "Cuerpo" };
        mat.SetFloat("_UseTex", 1);
        return bodies[type] = (Inflate(pic, fish ? 7 : Spr.BodyTall, fish ? 1 : 0.4f, fish ? 1 : 0.5f), mat);
    }

    /// <summary>thick: lo que abulta por delante, en píxeles de la tesela; back: cuánto de eso abulta la espalda; dark: su color.</summary>
    static Mesh Inflate(int pic, float thick, float back, float dark)
    {
        const int R = 2; // puntos de la malla por píxel
        var tile = BuildData.Tiles[pic];
        int gw = tile.W * R,
            gh = tile.H * R,
            row = gw + 1;
        var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
        tex.LoadImage(Hd.Png(pic));
        int tw = tex.width,
            th = tex.height;
        var px = tex.GetPixels32();
        Object.Destroy(tex);
        var full = new bool[gw * gh];
        for (int y = 0; y < gh; y++)
        for (int x = 0; x < gw; x++)
            full[y * gw + x] = px[(int)((y + 0.5f) * th / gh) * tw + (int)((x + 0.5f) * tw / gw)].a > 127;
        bool Full(int x, int y) => x >= 0 && y >= 0 && x < gw && y < gh && full[y * gw + x];

        // como una membrana sujeta por el borde a la que se sopla: redondea los miembros finos menos que el tronco
        var inner = new List<int>();
        for (int y = 1; y < gh; y++)
        for (int x = 1; x < gw; x++)
            if (Full(x - 1, y - 1) && Full(x, y - 1) && Full(x - 1, y) && Full(x, y))
                inner.Add(y * row + x);
        var h = new float[row * (gh + 1)];
        for (int i = 0; i < 160; i++)
            foreach (int n in inner)
                h[n] += 1.9f * ((h[n - 1] + h[n + 1] + h[n - row] + h[n + row] + 1) / 4 - h[n]);
        float top = 0.001f;
        foreach (int n in inner)
            top = Mathf.Max(top, h[n] = Mathf.Sqrt(Mathf.Max(h[n], 0)));
        foreach (int n in inner)
            h[n] *= thick / top;

        float At(int x, int y) => h[Mathf.Clamp(y, 0, gh) * row + Mathf.Clamp(x, 0, gw)];
        var v = new List<Vector3>();
        var nn = new List<Vector3>();
        var c = new List<Color32>();
        var uv = new List<Vector2>();
        var kind = new List<Vector2>();
        var t = new List<int>();
        for (int side = 0; side < 2; side++)
        {
            float k = side == 0 ? 1 : -back;
            byte lit = (byte)(side == 0 ? 255 : 255 * dark);
            var id = new int[row * (gh + 1)];
            int Node(int x, int y)
            {
                int n = y * row + x;
                if (id[n] > 0)
                    return id[n] - 1;
                v.Add(new Vector3(tile.W / 2f - x / (float)R, y / (float)R, h[n] * k));
                float gx = (At(x + 1, y) - At(x - 1, y)) * k * R / 2,
                    gy = (At(x, y + 1) - At(x, y - 1)) * k * R / 2;
                nn.Add(new Vector3(gx, -gy, 1).normalized * Mathf.Sign(k));
                c.Add(new Color32(lit, lit, lit, 255));
                uv.Add(new Vector2(x / (float)gw, y / (float)gh));
                kind.Add(new Vector2(9, 0));
                return (id[n] = v.Count) - 1;
            }
            for (int y = 0; y < gh; y++)
            for (int x = 0; x < gw; x++)
            {
                bool near = false; // una celda más allá del borde, que el recorte fino lo hace la transparencia
                for (int j = 0; j < 9 && !near; j++)
                    near = Full(x + j % 3 - 1, y + j / 3 - 1);
                if (!near)
                    continue;
                int a = Node(x, y),
                    b = Node(x + 1, y),
                    d = Node(x + 1, y + 1),
                    e = Node(x, y + 1);
                t.AddRange(new[] { a, b, d, a, d, e });
            }
        }
        var m = new Mesh { indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
        m.SetVertices(v);
        m.SetNormals(nn);
        m.SetColors(c);
        m.SetUVs(0, uv);
        m.SetUVs(1, kind);
        m.SetTriangles(t, 0);
        m.RecalculateBounds();
        return m;
    }

    /// <summary>Un charco de borde irregular y radio 1.</summary>
    static Mesh Pool()
    {
        if (pool != null)
            return pool;
        const int N = 40;
        var v = new Vector3[N + 1];
        var nn = new Vector3[N + 1];
        var c = new Color32[N + 1];
        var k = new Vector2[N + 1];
        var t = new int[N * 3];
        for (int i = 0; i <= N; i++)
        {
            float a = i * 2 * Mathf.PI / N,
                r = i == N ? 0 : 0.84f + 0.1f * Mathf.Sin(a * 3 + 1) + 0.06f * Mathf.Sin(a * 7 + 2);
            v[i] = new Vector3(Mathf.Cos(a) * r, 0, Mathf.Sin(a) * r);
            nn[i] = Vector3.up;
            c[i] = C(92, 8, 8);
            k[i] = new Vector2(Iron, 0); // brilla como lo mojado
            if (i < N)
            {
                t[i * 3] = N;
                t[i * 3 + 1] = (i + 1) % N;
                t[i * 3 + 2] = i;
            }
        }
        pool = new Mesh { vertices = v, normals = nn, colors32 = c, uv = new Vector2[N + 1], uv2 = k, triangles = t };
        pool.RecalculateBounds();
        return pool;
    }

    static Vector3 Toward(float ang) => new Vector3(Mathf.Cos(ang * Mathf.PI / 1024), 0, -Mathf.Sin(ang * Mathf.PI / 1024));

    /// <summary>pos: el centro del cuerpo, en el suelo; unit: lo que mide un píxel; ahead: lo avanzado hacia el movimiento siguiente.</summary>
    public static void DrawBody(Spr s, Camera cam, Vector3 pos, float unit, float ahead, HdView hd, Mesh quad, bool wet)
    {
        var (mesh, mat) = BodyOf(s.Type);
        float t = s.Stat == Stat.Corpse ? 1 : Mathf.Clamp01((Game.FallClock(s) - 1 + ahead) / Game.FallTicks);
        mpb.Clear();
        mpb.SetFloat(IdExtra, s.Shade);
        Matrix4x4 at;
        if (s.Type == Game.Piranha) // se da la vuelta sobre su eje
        {
            float half = BuildData.Tiles[T.PIRANHA].H / 2f;
            at =
                Matrix4x4.TRS(
                    pos + Vector3.up * (half * unit),
                    Quaternion.LookRotation(Toward(s.Burst)) * Quaternion.Euler(180 * t, 0, 0),
                    new Vector3((s.Cstat & 4) != 0 ? -unit : unit, unit, unit)
                ) * Matrix4x4.Translate(Vector3.down * half);
            Graphics.DrawMesh(mesh, at, mat, 0, cam, 0, mpb, false, false);
            return;
        }
        float e = t * t; // cada vez más deprisa
        var dir = Toward(s.Ang);
        float tall = Spr.BodyLong * 2 * unit;
        var feet = pos - dir * (tall / 2 * t);
        var face = Toward(Mathf.LerpAngle(s.Burst * 360f / 2048, s.Ang * 360 / 2048 + 180, t) * 2048 / 360);
        at = Matrix4x4.TRS(
            feet + Vector3.up * 0.012f,
            Quaternion.LookRotation(face) * Quaternion.Euler(-90 * e, 0, 0),
            Vector3.one * unit
        );
        Graphics.DrawMesh(mesh, at, mat, 0, cam, 0, mpb, false, false);
        float wide = Spr.BodyWide * 2 * unit;
        hd.Stain(cam, quad, feet + dir * (tall / 2 * e), dir, wide * 1.7f, Mathf.Lerp(wide * 1.3f, tall * 1.25f, e));
        if (s.Stat != Stat.Corpse || wet)
            return;
        float grown = Mathf.Sqrt(Mathf.Clamp01(s.Timer / (float)Game.PoolTicks)) * 31 * unit;
        if (grown > 0)
            Graphics.DrawMesh(
                Pool(),
                Matrix4x4.TRS(
                    pos + dir * (9 * unit) + Vector3.up * 0.006f,
                    Quaternion.Euler(0, s.X * 1.7f + s.Y, 0),
                    new Vector3(grown, 1, grown)
                ),
                solid,
                0,
                cam,
                0,
                mpb,
                false,
                false
            );
    }
}

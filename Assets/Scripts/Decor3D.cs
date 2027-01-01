using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// La decoración con volumen. Lo que está de pie o cuelga del techo es un modelo; lo que va en la pared y las armas
/// del suelo, su dibujo recortado con grosor. Se modela en píxeles de la tesela (32 por metro): y hacia arriba desde la base, z
/// hacia el frente.
/// </summary>
public static partial class Decor3D
{
    const int Plain = 0,
        Wood = 1,
        Stone = 2,
        Iron = 3,
        Cloth = 4,
        Fire = 5,
        Glow = 6,
        Grass = 7,
        Side = 8;

    static readonly Dictionary<int, Mesh> meshes = new Dictionary<int, Mesh>();
    static readonly Dictionary<int, Material> mats = new Dictionary<int, Material>();
    static Material solid;
    static Mesh flame;
    static readonly MaterialPropertyBlock mpb = new MaterialPropertyBlock();
    static readonly int IdExtra = Shader.PropertyToID("_Extra"),
        IdPivot = Shader.PropertyToID("_Pivot"),
        IdPlane = Shader.PropertyToID("_Plane"),
        IdBones = Shader.PropertyToID("_Bones");

    /// <summary>Grosor de lo que se recorta de su dibujo; 0 si no es de esos.</summary>
    static float Thick(int pic) =>
        pic switch
        {
            >= T.D_OVEN and <= T.D_OVEN_C => 13,
            T.D_BOOKS => 10,
            T.D_SHELF => 8,
            T.D_ARMS => 3,
            T.D_KNIVES or T.D_TOOLS => 2.5f,
            T.D_PAINTING => 2.5f,
            T.D_TAPESTRY or T.BANNER => 1,
            T.D_CHAINS => 2,
            T.D_PRISONER => 4,
            >= T.PK_XBOW and <= T.PK_TESLA => pic == T.PK_TNT || pic == T.PK_BAZ ? 4 : 2.6f,
            _ => 0,
        };

    static bool Weapon(int pic) => pic >= T.PK_XBOW && pic <= T.PK_TESLA;

    /// <summary>Lo redondo o revuelto se gira al azar, para que no salga todo igual.</summary>
    static bool Loose(int pic) =>
        pic
            is T.D_URN
                or T.D_STALAG
                or T.D_WEEDS
                or T.D_MUSH
                or T.D_ORE
                or T.BONES
                or T.D_BONEPILE
                or T.D_STOOL
                or T.D_TREE
                or T.D_CANDLES
                or T.BARREL
                or T.D_LAMP
                or T.D_CAGE
                or T.D_MOUND;

    /// <summary>Dibuja el objeto si tiene volumen; falso si hay que dibujarlo plano.</summary>
    public static bool Draw(Spr s, int pic, Camera cam, Vector3 pos, float unit, Quaternion face, Mesh quad)
    {
        var mesh = Get(pic);
        if (mesh == null)
            return false;
        Quaternion rot;
        float a = s.Ang * Mathf.PI / 1024;
        if (Weapon(pic) || pic == T.CLOAK || pic == T.MIRROR)
        {
            rot = Quaternion.Euler(0, Time.time * 70 + s.X * 0.7f, 0);
            pos.y += 0.05f + 0.03f * Mathf.Sin(Time.time * 2 + s.Y);
        }
        else if ((s.Cstat & 48) == 16 || pic <= T.TORCH3 && pic >= T.TORCH)
            rot = Quaternion.LookRotation(new Vector3(Mathf.Cos(a), 0, -Mathf.Sin(a)));
        else if (Loose(pic))
            rot = Quaternion.Euler(0, Mathf.Repeat(s.X * 1.37f + s.Y * 2.11f, 360), 0);
        else
            rot = Quaternion.LookRotation(
                s.Turn switch
                {
                    0 => Vector3.right,
                    1 => Vector3.back,
                    2 => Vector3.left,
                    _ => Vector3.forward,
                }
            );
        mpb.Clear();
        mpb.SetFloat(IdExtra, s.Shade);
        if (pic == T.D_CASKET)
            mpb.SetFloat(IdDim, Dim);
        Graphics.DrawMesh(mesh, Matrix4x4.TRS(pos, rot, Vector3.one * unit), MatOf(pic), 0, cam, 0, mpb, false, false);
        if (pic == T.D_CASKET)
            DrawLid(Matrix4x4.TRS(pos, rot, Vector3.one * unit), cam);
        if (pic >= T.TORCH && pic <= T.TORCH3)
        { // la llama sí mira a la cámara: es solo la parte de arriba del dibujo
            var t = BuildData.Tiles[pic];
            mpb.SetFloat(IdPlane, 0);
            mpb.SetVector(IdPivot, pos);
            Graphics.DrawMesh(
                flame,
                Matrix4x4.TRS(pos + rot * new Vector3(0, 0, 3.5f * unit), face, new Vector3(t.W * unit, t.H * unit, 1)),
                Hd.Mat(pic, false),
                0,
                cam,
                0,
                mpb,
                false,
                false
            );
        }
        return true;
    }

    static Material MatOf(int pic)
    {
        if (solid == null)
            solid = new Material(Resources.Load<Shader>("FortDecorHD")) { name = "Decoración" };
        if (Thick(pic) <= 0)
            return solid;
        if (mats.TryGetValue(pic, out var m))
            return m;
        m = new Material(solid) { mainTexture = Hd.Tex(pic) };
        m.SetFloat("_UseTex", 1);
        if (pic >= T.D_OVEN && pic <= T.D_OVEN_C)
            m.SetFloat("_Fire", 3);
        if (Weapon(pic))
            m.SetFloat("_Metal", 0.35f);
        return mats[pic] = m;
    }

    public static Mesh Get(int pic)
    {
        if (meshes.TryGetValue(pic, out var m))
            return m;
        if (flame == null)
        {
            const float cut = 24f / 44;
            flame = new Mesh
            {
                vertices = new[] { new Vector3(-0.5f, cut), new Vector3(0.5f, cut), new Vector3(0.5f, 1), new Vector3(-0.5f, 1) },
                uv = new[] { new Vector2(0, 1 - cut), new Vector2(1, 1 - cut), new Vector2(1, 0), new Vector2(0, 0) },
                triangles = new[] { 0, 1, 2, 0, 2, 3 },
            };
        }
        var b = new Kit();
        float thick = Thick(pic);
        if (thick > 0)
            b.Cut(pic, thick, Weapon(pic));
        else
            Model(b, pic);
        return meshes[pic] = b.Done(BuildData.Tiles[pic].H);
    }

    // ------------------------------------------------------------------ piezas
    static Vector3 P(float x, float y, float z) => new Vector3(x, y, z);

    static Color32 C(float r, float g, float b, float k = 1) =>
        new Color32((byte)Mathf.Clamp(r * k, 0, 255), (byte)Mathf.Clamp(g * k, 0, 255), (byte)Mathf.Clamp(b * k, 0, 255), 255);

    static Color32 Mul(Color32 c, float k) => C(c.r, c.g, c.b, k);

    static readonly Color32 cWood = C(142, 94, 52),
        cDark = C(96, 62, 38),
        cIron = C(116, 120, 128),
        cBlack = C(46, 46, 52),
        cStone = C(134, 131, 126),
        cBone = C(212, 200, 168),
        cGold = C(214, 168, 60),
        cRed = C(146, 28, 26),
        cStraw = C(196, 162, 78),
        cWax = C(226, 212, 176),
        cInk = C(14, 11, 11);

    static float Rnd(float k) => Mathf.Repeat(Mathf.Sin(k * 12.9898f + 4.1f) * 43758.547f, 1);

    sealed partial class Kit
    {
        readonly List<Vector3> v = new List<Vector3>(),
            n = new List<Vector3>();
        readonly List<Color32> c = new List<Color32>();
        readonly List<Vector2> uv = new List<Vector2>(),
            k = new List<Vector2>();
        readonly List<int> t = new List<int>();

        public int Count => v.Count;

        public Mesh Done(float h)
        {
            if (v.Count == 0)
                return null;
            var m = new Mesh { indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
            m.SetVertices(v);
            m.SetNormals(n);
            m.SetColors(c);
            m.SetUVs(0, uv);
            m.SetUVs(1, k);
            m.SetTriangles(t, 0);
            m.RecalculateBounds();
            return m;
        }

        int Add(Vector3 p, Vector3 nn, Color32 col, int kind, int axis, float u = 0, float w = 0)
        {
            v.Add(p);
            n.Add(nn);
            c.Add(col);
            uv.Add(new Vector2(u, w));
            k.Add(new Vector2(kind, axis));
            return v.Count - 1;
        }

        void Tri(int a, int b, int d)
        {
            t.Add(a);
            t.Add(b);
            t.Add(d);
        }

        public void Quad(Vector3 a, Vector3 b, Vector3 d, Vector3 e, Color32 col, int kind, int axis = 0)
        {
            var nn = Vector3.Cross(b - a, d - a).normalized;
            int i = Add(a, nn, col, kind, axis);
            Add(b, nn, col, kind, axis);
            Add(d, nn, col, kind, axis);
            Add(e, nn, col, kind, axis);
            Tri(i, i + 1, i + 2);
            Tri(i, i + 2, i + 3);
        }

        /// <summary>Caja sin chaflanes, por el centro de su base: para lo que va por docenas, como los libros.</summary>
        public void Block(float x, float y0, float z, float w, float h, float d, Color32 col, int kind = Plain)
        {
            Vector3 at = P(x, y0 + h / 2, z),
                half = P(w, h, d) / 2;
            var dirs = new[] { Vector3.right, Vector3.up, Vector3.forward };
            for (int i = 0; i < 3; i++)
            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 N = dirs[i] * half[i] * s,
                    E = dirs[(i + 1) % 3] * half[(i + 1) % 3] * s,
                    F = dirs[(i + 2) % 3] * half[(i + 2) % 3];
                Quad(at + N - E - F, at + N + E - F, at + N + E + F, at + N - E + F, col, kind, h > w ? 1 : 0);
            }
        }

        /// <summary>Caja por su centro, con los cantos matados.</summary>
        public void Box(Vector3 at, Vector3 size, Color32 col, int kind, Quaternion? turn = null)
        {
            var q = turn ?? Quaternion.identity;
            var h = size / 2;
            int axis =
                size.x >= size.y && size.x >= size.z ? 0
                : size.y >= size.z ? 1
                : 2;
            float b = Mathf.Min(0.7f, Mathf.Min(h.x, Mathf.Min(h.y, h.z)) * 0.35f);
            var dirs = new[] { Vector3.right, Vector3.up, Vector3.forward };
            for (int d = 0; d < 3; d++)
            for (int s = -1; s <= 1; s += 2)
            {
                int e = (d + 1) % 3,
                    f = (d + 2) % 3;
                Vector3 N = dirs[d] * s,
                    E = dirs[e] * (h[e] - b),
                    F = dirs[f] * (h[f] - b),
                    O = N * h[d];
                int i = Add(at + q * (O - E - F), q * N, col, kind, axis);
                Add(at + q * (O + E - F), q * N, col, kind, axis);
                Add(at + q * (O + E + F), q * N, col, kind, axis);
                Add(at + q * (O - E + F), q * N, col, kind, axis);
                Tri(i, i + 1, i + 2);
                Tri(i, i + 2, i + 3);
                for (int r = -1; r <= 1; r += 2) // el chaflán hacia la cara vecina
                {
                    Vector3 M = dirs[e] * r,
                        a0 = N * h[d] + M * (h[e] - b),
                        a1 = N * (h[d] - b) + M * h[e],
                        nn = q * (N + M).normalized,
                        L = dirs[f] * (h[f] - b);
                    var lit = Mul(col, 1.12f);
                    int j = Add(at + q * (a0 - L), nn, lit, kind, axis);
                    Add(at + q * (a0 + L), nn, lit, kind, axis);
                    Add(at + q * (a1 + L), nn, lit, kind, axis);
                    Add(at + q * (a1 - L), nn, lit, kind, axis);
                    Tri(j, j + 1, j + 2);
                    Tri(j, j + 2, j + 3);
                }
            }
        }

        public void Box(float x, float y0, float z, float w, float h, float d, Color32 col, int kind, float yaw = 0) =>
            Box(P(x, y0 + h / 2, z), P(w, h, d), col, kind, Quaternion.Euler(0, yaw, 0));

        /// <summary>Cono o cilindro entre dos puntos, con tapas.</summary>
        public void Rod(Vector3 a, Vector3 b, float r0, float r1, Color32 col, int kind, int seg = 10)
        {
            var d = (b - a).normalized;
            var x = Vector3.Cross(d, Mathf.Abs(d.y) > 0.9f ? Vector3.right : Vector3.up).normalized;
            var y = Vector3.Cross(d, x);
            int axis =
                Mathf.Abs(d.x) > 0.7f ? 0
                : Mathf.Abs(d.y) > 0.55f ? 1
                : 2;
            int i = v.Count;
            float slope = (r0 - r1) / Mathf.Max((b - a).magnitude, 0.01f);
            for (int s = 0; s <= seg; s++)
            {
                float q = s * Mathf.PI * 2 / seg;
                var o = x * Mathf.Cos(q) + y * Mathf.Sin(q);
                var nn = (o + d * slope).normalized;
                Add(a + o * r0, nn, col, kind, axis);
                Add(b + o * r1, nn, col, kind, axis);
            }
            for (int s = 0; s < seg; s++)
            {
                Tri(i + s * 2, i + s * 2 + 1, i + s * 2 + 3);
                Tri(i + s * 2, i + s * 2 + 3, i + s * 2 + 2);
            }
            Disk(a, x, y, r0, -d, col, kind, seg);
            Disk(b, x, y, r1, d, col, kind, seg);
        }

        public void Disk(Vector3 p, Vector3 x, Vector3 y, float r, Vector3 nn, Color32 col, int kind, int seg = 14)
        {
            if (r < 0.05f)
                return;
            int i = Add(p, nn, col, kind, 0);
            for (int s = 0; s <= seg; s++)
            {
                float q = s * Mathf.PI * 2 / seg;
                Add(p + (x * Mathf.Cos(q) + y * Mathf.Sin(q)) * r, nn, col, kind, 0);
            }
            for (int s = 0; s < seg; s++)
                Tri(i, i + s + 1, i + s + 2);
        }

        /// <summary>Pieza de torno: perfil (radio, altura) de abajo arriba.</summary>
        public void Lathe(Vector3 at, Color32 col, int kind, int seg, params float[] p)
        {
            int rows = p.Length / 2,
                i = v.Count;
            for (int r = 0; r < rows; r++)
            {
                int a = Mathf.Max(r - 1, 0),
                    b = Mathf.Min(r + 1, rows - 1);
                float dr = p[b * 2] - p[a * 2],
                    dy = p[b * 2 + 1] - p[a * 2 + 1];
                for (int s = 0; s <= seg; s++)
                {
                    float q = s * Mathf.PI * 2 / seg;
                    var o = P(Mathf.Cos(q), 0, Mathf.Sin(q));
                    Add(
                        at + o * p[r * 2] + Vector3.up * p[r * 2 + 1],
                        (o * dy - Vector3.up * dr).normalized,
                        col,
                        kind,
                        1,
                        0,
                        r / (rows - 1f)
                    );
                }
            }
            for (int r = 0; r + 1 < rows; r++)
            for (int s = 0; s < seg; s++)
            {
                int a = i + r * (seg + 1) + s,
                    b = a + seg + 1;
                Tri(a, b, b + 1);
                Tri(a, b + 1, a + 1);
            }
        }

        /// <summary>Elipsoide; rough lo abolla y lo deja a facetas, como una roca.</summary>
        public void Ball(Vector3 at, float rx, float ry, float rz, Color32 col, int kind, float rough = 0, int seg = 12, float seed = 0)
        {
            int rows = seg / 2 + 1;
            Vector3 At(int r, int s)
            {
                float a = r * Mathf.PI / (rows - 1),
                    q = (s % seg) * Mathf.PI * 2 / seg,
                    j = 1 + (r > 0 && r < rows - 1 ? (Rnd(r * 7.7f + s % seg * 3.1f + seed) - 0.5f) * rough : 0);
                return P(Mathf.Sin(a) * Mathf.Cos(q) * rx * j, -Mathf.Cos(a) * ry * j, Mathf.Sin(a) * Mathf.Sin(q) * rz * j);
            }
            if (rough > 0)
            {
                for (int r = 0; r + 1 < rows; r++)
                for (int s = 0; s < seg; s++)
                {
                    Vector3 a = At(r, s),
                        b = At(r + 1, s),
                        d = At(r + 1, s + 1),
                        e = At(r, s + 1);
                    Face(at, a, b, d);
                    Face(at, a, d, e);
                }
                void Face(Vector3 o, Vector3 a, Vector3 b, Vector3 d)
                {
                    var nn = Vector3.Cross(b - a, d - a);
                    if (nn.sqrMagnitude < 1e-6f)
                        return;
                    nn.Normalize();
                    if (Vector3.Dot(nn, a + b + d) < 0)
                        nn = -nn;
                    int i = Add(o + a, nn, col, kind, 0);
                    Add(o + b, nn, col, kind, 0);
                    Add(o + d, nn, col, kind, 0);
                    Tri(i, i + 1, i + 2);
                }
                return;
            }
            int k0 = v.Count;
            for (int r = 0; r < rows; r++)
            for (int s = 0; s <= seg; s++)
            {
                var p = At(r, s);
                Add(at + p, P(p.x / rx / rx, p.y / ry / ry, p.z / rz / rz).normalized, col, kind, 1);
            }
            for (int r = 0; r + 1 < rows; r++)
            for (int s = 0; s < seg; s++)
            {
                int a = k0 + r * (seg + 1) + s,
                    b = a + seg + 1;
                Tri(a, b, b + 1);
                Tri(a, b + 1, a + 1);
            }
        }

        public void Ring(Vector3 at, Vector3 axis, float r, float w, Color32 col, int kind, int seg = 14)
        {
            var x = Vector3.Cross(axis, Mathf.Abs(axis.y) > 0.9f ? Vector3.right : Vector3.up).normalized;
            var y = Vector3.Cross(axis, x);
            for (int s = 0; s < seg; s++)
            {
                float a = s * Mathf.PI * 2 / seg,
                    b = (s + 1) * Mathf.PI * 2 / seg;
                Rod(at + (x * Mathf.Cos(a) + y * Mathf.Sin(a)) * r, at + (x * Mathf.Cos(b) + y * Mathf.Sin(b)) * r, w, w, col, kind, 6);
            }
        }

        public void Flame(float x, float y, float z, float s = 1) =>
            Lathe(
                P(x, y, z),
                C(255, 180, 70),
                Fire,
                8,
                0.05f,
                0,
                0.9f * s,
                0.8f * s,
                1.15f * s,
                1.9f * s,
                0.75f * s,
                3.6f * s,
                0.3f * s,
                5.2f * s,
                0.02f,
                6.4f * s
            );

        public void Candle(float x, float y, float z, float h, float r = 1.3f)
        {
            Rod(P(x, y, z), P(x, y + h, z), r, r * 0.92f, cWax, Plain, 8);
            Rod(P(x, y + h, z), P(x, y + h + 0.9f, z), 0.2f, 0.2f, cInk, Plain, 4);
            Flame(x, y + h + 0.5f, z, 0.8f);
        }

        public void Skull(float x, float y, float z, float s = 1, float yaw = 0)
        {
            var q = Quaternion.Euler(0, yaw, 0);
            var o = P(x, y, z);
            Ball(o + P(0, 3.6f * s, 0), 3.6f * s, 3.5f * s, 4.2f * s, cBone, Plain);
            Box(o + q * P(0, 1.2f * s, 2 * s), P(4, 2.6f, 3.4f) * s, Mul(cBone, 0.9f), Plain, q);
            foreach (int k in new[] { -1, 1 })
                Ball(o + q * P(k * 1.5f * s, 3.5f * s, 3.4f * s), 1.05f * s, 1.15f * s, 0.95f * s, cInk, Plain, 0, 8);
            Ball(o + q * P(0, 2.1f * s, 3.9f * s), 0.5f * s, 0.7f * s, 0.4f * s, cInk, Plain, 0, 6);
        }

        public void Bone(Vector3 a, Vector3 b, float r = 0.8f)
        {
            Rod(a, b, r, r, cBone, Plain, 7);
            foreach (var p in new[] { a, b })
                Ball(p, r * 1.6f, r * 1.5f, r * 1.6f, cBone, Plain, 0, 8);
        }

        public void Chain(Vector3 a, Vector3 b)
        {
            float len = (b - a).magnitude;
            int m = Mathf.Max(1, (int)(len / 2.6f));
            var d = (b - a) / m;
            for (int i = 0; i < m; i++)
                Ring(a + d * (i + 0.5f), i % 2 == 0 ? Vector3.right : Vector3.forward, 1.5f, 0.4f, cIron, Iron, 7);
        }

        public void Blade(Vector3 a, float w, float h, float yaw, float lean, Color32 col)
        {
            var q = Quaternion.Euler(0, yaw, 0);
            Vector3 m = a + q * P(0, h * 0.6f, lean * 0.35f),
                e = a + q * P(0, h, lean),
                s = q * P(w, 0, 0);
            var nn = (q * P(0, 0.5f, 1)).normalized;
            int i = Add(a - s, nn, Mul(col, 0.6f), Grass, 1);
            Add(a + s, nn, Mul(col, 0.6f), Grass, 1);
            Add(m + s * 0.7f, nn, col, Grass, 1);
            Add(m - s * 0.7f, nn, col, Grass, 1);
            Add(e, nn, Mul(col, 1.2f), Grass, 1);
            Tri(i, i + 1, i + 2);
            Tri(i, i + 2, i + 3);
            Tri(i + 3, i + 2, i + 4);
        }

        /// <summary>El dibujo recortado con grosor: frente (y dorso si both) con la textura y cantos con el color del borde.</summary>
        public void Cut(int pic, float thick, bool both)
        {
            var tile = BuildData.Tiles[pic];
            float W = tile.W,
                H = tile.H;
            var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            tex.LoadImage(Hd.Png(pic));
            int tw = tex.width,
                th = tex.height;
            var px = tex.GetPixels32();
            UnityEngine.Object.Destroy(tex);
            const int R = 2;
            int gw = (int)W * R,
                gh = (int)H * R;
            bool Full(int x, int y) =>
                x >= 0
                && y >= 0
                && x < gw
                && y < gh
                && px[Mathf.Min((int)((y + 0.5f) * th / gh), th - 1) * tw + Mathf.Min((int)((x + 0.5f) * tw / gw), tw - 1)].a > 127;
            float z0 = both ? -thick / 2 : 0,
                z1 = both ? thick / 2 : thick;
            var white = new Color32(255, 255, 255, 255);
            foreach (float z in both ? new[] { z1, z0 } : new[] { z1 })
            {
                var nn = z == z1 ? Vector3.forward : Vector3.back;
                int i = Add(P(W / 2, 0, z), nn, white, 9, 0, 0, 0);
                Add(P(-W / 2, 0, z), nn, white, 9, 0, 1, 0);
                Add(P(-W / 2, H, z), nn, white, 9, 0, 1, 1);
                Add(P(W / 2, H, z), nn, white, 9, 0, 0, 1);
                Tri(i, i + 1, i + 2);
                Tri(i, i + 2, i + 3);
            }
            var edge = new Color32(205, 205, 205, 255);
            void Wall(int x, int y, int dx, int dy)
            {
                float u = (x + 0.5f - dx * 0.6f) / gw,
                    w = (y + 0.5f - dy * 0.6f) / gh,
                    X = W / 2 - (x + 0.5f) / R,
                    Y = (y + 0.5f) / R,
                    h = 0.5f / R;
                var nn = P(-dx, dy, 0);
                var o = P(X, Y, 0) + nn * h;
                var s = P(dy, dx, 0) * h;
                if (dy != 0)
                    s = P(h, 0, 0);
                else
                    s = P(0, h, 0);
                int i = Add(o - s + Vector3.forward * z0, nn, edge, Side, 0, u, w);
                Add(o + s + Vector3.forward * z0, nn, edge, Side, 0, u, w);
                Add(o + s + Vector3.forward * z1, nn, edge, Side, 0, u, w);
                Add(o - s + Vector3.forward * z1, nn, edge, Side, 0, u, w);
                Tri(i, i + 1, i + 2);
                Tri(i, i + 2, i + 3);
            }
            for (int y = 0; y < gh; y++)
            for (int x = 0; x < gw; x++)
                if (Full(x, y))
                {
                    if (!Full(x - 1, y))
                        Wall(x, y, -1, 0);
                    if (!Full(x + 1, y))
                        Wall(x, y, 1, 0);
                    if (!Full(x, y - 1))
                        Wall(x, y, 0, -1);
                    if (!Full(x, y + 1))
                        Wall(x, y, 0, 1);
                }
        }
    }

    // ------------------------------------------------------------------ los modelos
    static void Model(Kit b, int pic)
    {
        switch (pic)
        {
            case >= T.TORCH and <= T.TORCH3:
                b.Rod(P(0, 1, 1.5f), P(0, 25, 3.5f), 1.1f, 1.7f, cDark, Wood);
                b.Rod(P(0, 22, 3.3f), P(0, 27, 3.6f), 2.4f, 3.4f, cBlack, Iron, 12);
                b.Ring(P(0, 14, 2.6f), Vector3.up, 2.1f, 0.5f, cIron, Iron);
                b.Box(0, 10, -1, 5, 9, 1.4f, cIron, Iron);
                b.Rod(P(0, 14, -1), P(0, 14, 1.2f), 0.8f, 0.8f, cIron, Iron, 8);
                foreach (int y in new[] { 12, 17 })
                    b.Ball(P(0, y - 0.5f, -0.2f), 0.7f, 0.7f, 0.5f, Mul(cIron, 1.3f), Iron, 0, 8);
                break;
            case T.CHEST:
                Chest(b, false);
                break;
            case T.CHEST_OPEN:
                Chest(b, true);
                break;
            case T.BARREL:
                b.Lathe(
                    P(0, 0, 0),
                    cWood,
                    Wood,
                    20,
                    0,
                    0.4f,
                    13.5f,
                    0.4f,
                    14.6f,
                    6,
                    16.6f,
                    16,
                    17.4f,
                    24,
                    16.6f,
                    32,
                    14.6f,
                    42,
                    13.6f,
                    47,
                    12.4f,
                    47,
                    12.2f,
                    45,
                    0,
                    45
                );
                foreach (var (y, r) in new[] { (5f, 14.6f), (15f, 16.7f), (33f, 16.7f), (43f, 14.6f) })
                    b.Lathe(P(0, y - 1.4f, 0), cIron, Iron, 20, r - 0.3f, 0, r + 0.5f, 0, r + 0.5f, 2.8f, r - 0.3f, 2.8f);
                for (int i = 0; i < 20; i++)
                {
                    float a = i * 18 * Mathf.Deg2Rad;
                    b.Box(
                        P(Mathf.Cos(a) * 17.1f, 24, Mathf.Sin(a) * 17.1f),
                        P(0.5f, 15, 0.7f),
                        Mul(cDark, 0.6f),
                        Wood,
                        Quaternion.Euler(0, -i * 18, 0)
                    );
                }
                break;
            case T.D_TABLE:
                foreach (int x in new[] { -1, 1 })
                foreach (int z in new[] { -1, 1 })
                    b.Box(x * 25, 0, z * 11, 4, 21, 4, cDark, Wood);
                foreach (int x in new[] { -1, 1 })
                    b.Box(x * 25, 6, 0, 2.6f, 3, 20, cDark, Wood);
                b.Box(0, 6.5f, 0, 49, 2.6f, 3, cDark, Wood);
                for (int i = 0; i < 4; i++)
                    b.Box(0, 21, -12 + i * 8, 60, 3, 7.6f, Mul(cWood, 0.92f + 0.12f * Rnd(i)), Wood);
                b.Ball(P(17, 26.5f, 2), 7, 3.8f, 4.6f, C(190, 128, 64), Plain);
                for (int i = -1; i < 2; i++)
                    b.Box(
                        P(17 + i * 3.4f, 29.9f - Mathf.Abs(i) * 0.6f, 2),
                        P(0.8f, 0.6f, 5),
                        C(118, 74, 36),
                        Plain,
                        Quaternion.Euler(0, 24, 0)
                    );
                b.Candle(3, 24, 0, 9);
                b.Lathe(P(3, 24, 0), cIron, Iron, 12, 3.4f, 0, 3.4f, 0.8f, 1.5f, 0.9f);
                b.Lathe(P(-8, 24, 5), cIron, Iron, 12, 0, 0, 2.2f, 0, 0.6f, 0.8f, 0.5f, 3, 2.2f, 5, 2.5f, 8, 2.1f, 8, 0, 6.6f);
                b.Lathe(P(-18, 24, 0), Mul(cIron, 1.2f), Iron, 16, 0, 0.2f, 6.5f, 0.3f, 8, 1.2f, 6.6f, 1, 0, 0.8f);
                b.Ball(P(-18, 26.8f, 0), 5, 2.8f, 4, C(152, 64, 46), Plain);
                b.Bone(P(-21, 27, 0), P(-27, 28.4f, 1.5f), 0.7f);
                break;
            case T.D_CAULDRON:
                b.Lathe(
                    P(0, 0, 0),
                    cBlack,
                    Iron,
                    20,
                    0,
                    8,
                    7,
                    8.6f,
                    13.4f,
                    13,
                    15.8f,
                    20,
                    15,
                    28,
                    13.6f,
                    32,
                    15.6f,
                    33.4f,
                    15.6f,
                    35,
                    13.4f,
                    35,
                    13,
                    32.4f
                );
                b.Disk(P(0, 32.6f, 0), Vector3.right, Vector3.forward, 13.3f, Vector3.up, C(98, 144, 62), Plain, 20);
                foreach (var (x, z, r) in new[] { (5f, 3f, 2.4f), (-5f, -2f, 2f), (1f, -7f, 1.6f), (-3f, 6f, 1.4f) })
                    b.Ball(P(x, 32.6f, z), r, r * 0.8f, r, C(142, 184, 88), Plain, 0, 8);
                for (int i = 0; i < 3; i++)
                {
                    float a = i * 2.094f;
                    b.Rod(
                        P(Mathf.Cos(a) * 11, 14, Mathf.Sin(a) * 11),
                        P(Mathf.Cos(a) * 15.5f, 0, Mathf.Sin(a) * 15.5f),
                        1.4f,
                        1,
                        cBlack,
                        Iron,
                        8
                    );
                }
                for (int i = 0; i < 5; i++)
                {
                    float a = i * 1.257f + 0.4f;
                    b.Rod(P(Mathf.Cos(a) * 11, 1.6f, Mathf.Sin(a) * 11), P(0, 2.6f, 0), 1.7f, 1.5f, Mul(cDark, 0.6f), Wood, 7);
                    b.Flame(Mathf.Cos(a + 0.6f) * 5.5f, 1.5f, Mathf.Sin(a + 0.6f) * 5.5f, 1.3f);
                }
                b.Flame(0, 2, 0, 1.4f);
                b.Rod(P(4, 30, 2), P(12, 45, 6), 0.9f, 1.1f, cWood, Wood, 8);
                foreach (int x in new[] { -1, 1 })
                    b.Ring(P(x * 16, 30, 0), Vector3.right, 2.4f, 0.5f, cIron, Iron, 10);
                break;
            case T.D_SACKS:
                Sack(b, 10, 0, -1, 1, 20);
                Sack(b, -10, 0, 0, 1.05f, -35);
                Sack(b, 0, 14, -3, 0.9f, 80);
                Sack(b, 1, 0, 8, 0.72f, 5);
                b.Lathe(P(12, 0, 12), C(212, 190, 128), Grass, 10, 5, 0, 2.6f, 1.2f, 0, 1.8f);
                break;
            case T.D_CRATE:
                Crate(b);
                break;
            case T.D_STOOL:
                b.Lathe(P(0, 17.6f, 0), cWood, Wood, 16, 0, 0, 8.6f, 0, 9, 0.8f, 9, 2.6f, 8.4f, 3.4f, 0, 3.2f);
                for (int i = 0; i < 3; i++)
                {
                    float a = i * 2.094f;
                    b.Rod(
                        P(Mathf.Cos(a) * 4.5f, 18, Mathf.Sin(a) * 4.5f),
                        P(Mathf.Cos(a) * 7.8f, 0, Mathf.Sin(a) * 7.8f),
                        1.3f,
                        1,
                        cDark,
                        Wood,
                        8
                    );
                }
                b.Ring(P(0, 7, 0), Vector3.up, 6.2f, 0.6f, cDark, Wood, 9);
                break;
            case T.D_BED:
                foreach (int x in new[] { -1, 1 })
                foreach (int z in new[] { -1, 1 })
                {
                    float h = x < 0 ? 40 : 24;
                    b.Box(x * 24.5f, 0, z * 13.5f, 3.4f, h, 3.4f, cDark, Wood);
                    b.Ball(P(x * 24.5f, h + 1.4f, z * 13.5f), 2.1f, 2, 2.1f, cWood, Wood, 0, 10);
                }
                b.Box(-24.5f, 14, 0, 2.2f, 23, 24, cWood, Wood);
                b.Box(24.5f, 8, 0, 2.2f, 13, 24, cWood, Wood);
                foreach (int z in new[] { -1, 1 })
                    b.Box(0, 8, z * 13.6f, 46, 5, 1.8f, cDark, Wood);
                b.Box(0, 11, 0, 46, 6, 25, C(200, 190, 170), Cloth);
                b.Box(5, 13, 0, 36, 5.6f, 27.6f, cRed, Cloth);
                b.Box(-10.5f, 16.8f, 0, 5, 2.2f, 27.8f, C(214, 206, 188), Cloth);
                b.Ball(P(-18.5f, 19, 0), 4.6f, 2.8f, 9.5f, C(222, 214, 196), Cloth);
                break;
            case T.D_CANDLES:
                b.Rod(P(0, 6, 0), P(0, 48, 0), 1, 0.9f, cIron, Iron);
                b.Ball(P(0, 34, 0), 2.6f, 2.6f, 2.6f, cIron, Iron, 0, 10);
                b.Ball(P(0, 14, 0), 1.9f, 1.6f, 1.9f, cIron, Iron, 0, 10);
                for (int i = 0; i < 3; i++)
                {
                    float a = i * 2.094f;
                    Vector3 d = P(Mathf.Cos(a), 0, Mathf.Sin(a));
                    b.Rod(P(0, 8, 0), d * 9 + P(0, 0.8f, 0), 1, 0.9f, cIron, Iron, 8);
                    b.Rod(P(0, 40, 0), d * 6 + P(0, 42.5f, 0), 0.7f, 0.7f, cIron, Iron, 7);
                    b.Rod(d * 6 + P(0, 42.5f, 0), d * 10 + P(0, 47, 0), 0.7f, 0.7f, cIron, Iron, 7);
                    Cup(b, d * 10 + P(0, 47, 0), 8 + i * 1.4f);
                }
                Cup(b, P(0, 48, 0), 11);
                break;
            case T.D_ANVIL:
                b.Rod(P(0, 0, 0), P(0, 20, 0), 11, 9.6f, cDark, Wood, 14);
                b.Ring(P(0, 5, 0), Vector3.up, 10.8f, 0.7f, cIron, Iron, 16);
                b.Ring(P(0, 16, 0), Vector3.up, 10, 0.7f, cIron, Iron, 16);
                b.Box(0, 20, 0, 18, 4, 13, cBlack, Iron);
                b.Box(0, 24, 0, 10, 5, 7.5f, cBlack, Iron);
                b.Box(3, 29, 0, 24, 7, 11, Mul(cIron, 0.75f), Iron);
                b.Rod(P(-8, 33, 0), P(-21, 34.6f, 0), 4.3f, 0.5f, Mul(cIron, 0.75f), Iron, 12);
                b.Rod(P(-4, 37.6f, -2), P(12, 37.6f, 2.5f), 0.8f, 0.8f, cWood, Wood, 8);
                b.Box(P(-5, 38.6f, -2.3f), P(4.4f, 4.4f, 8), cIron, Iron, Quaternion.Euler(0, -16, 0));
                b.Box(P(9, 36.7f, -2.4f), P(8, 1.2f, 1.6f), C(255, 120, 40), Glow, Quaternion.Euler(0, 8, 0));
                break;
            case T.D_STATUE:
                Statue(b);
                break;
            case T.D_CASKET:
                Casket(b);
                break;
            case T.D_COFFIN:
                Coffin(b);
                break;
            case T.D_CROSS:
                b.Lathe(P(0, 0, 0), C(82, 64, 44), Stone, 14, 15, 0, 12, 1.6f, 6, 3.2f, 0, 3.8f);

                {
                    var q = Quaternion.Euler(-4, 0, 5);
                    b.Box(q * P(0, 27, 0), P(6.4f, 52, 4.4f), cStone, Stone, q);
                    b.Box(q * P(0, 38, 0), P(25, 6.2f, 4.4f), cStone, Stone, q);
                    b.Ring(q * P(0, 38, 0), q * Vector3.forward, 7.6f, 1.2f, Mul(cStone, 0.9f), Stone, 16);
                }
                break;
            case T.D_TREE:
                Tree(b);
                break;
            case T.D_WEEDS:
                for (int i = 0; i < 34; i++)
                {
                    float a = Rnd(i) * 6.283f,
                        r = Rnd(i + 50) * 13;
                    b.Blade(
                        P(Mathf.Cos(a) * r, 0, Mathf.Sin(a) * r),
                        0.7f + 0.5f * Rnd(i + 9),
                        9 + 15 * Rnd(i + 90),
                        Rnd(i + 130) * 360,
                        2 + 7 * Rnd(i + 170),
                        C(82 + 40 * Rnd(i + 7), 104 + 30 * Rnd(i + 3), 46)
                    );
                }
                break;
            case T.D_CART:
                Cart(b);
                break;
            case T.D_ORE:
                foreach (
                    var (x, y, z, r) in new[]
                    {
                        (0f, 7f, 0f, 9.5f),
                        (-10f, 5f, 4f, 7.5f),
                        (10f, 5f, 3f, 7.5f),
                        (2f, 4f, 11f, 6f),
                        (-3f, 4f, -11f, 6.5f),
                    }
                )
                {
                    b.Ball(P(x, y, z), r * 1.1f, r * 0.92f, r, C(112, 104, 100), Stone, 0.35f, 9, x + y);
                    for (int i = 0; i < 4; i++)
                    {
                        float a = Rnd(i + x) * 6.28f,
                            e = 0.2f + Rnd(i + z) * 0.9f;
                        b.Ball(
                            P(x, y, z) + P(Mathf.Cos(a) * Mathf.Cos(e), Mathf.Sin(e), Mathf.Sin(a) * Mathf.Cos(e)) * r * 0.92f,
                            1.7f,
                            1.5f,
                            1.7f,
                            C(190, 104, 58),
                            Iron,
                            0.5f,
                            6,
                            i
                        );
                    }
                }
                break;
            case T.D_STALAG:
                Spike(b, 0, 0, 10, 70, 1);
                Spike(b, 10, 3, 7, 38, 2);
                Spike(b, -10, 2, 6.5f, 28, 3);
                Spike(b, 1, -9, 6, 20, 4);
                break;
            case T.D_MUSH:
                foreach (var (x, z, h, r) in new[] { (-6f, 0f, 14f, 7f), (6f, 2f, 10f, 6f), (0f, 7f, 6f, 4f), (2f, -7f, 8f, 4.6f) })
                {
                    b.Rod(P(x, 0, z), P(x * 1.1f, h, z), 1.5f, 1, C(184, 194, 168), Glow, 8);
                    b.Lathe(
                        P(x * 1.1f, h - 1, z),
                        C(64, 178, 142),
                        Glow,
                        14,
                        0.8f,
                        0.6f,
                        r,
                        0,
                        r * 0.98f,
                        1.2f,
                        r * 0.7f,
                        r * 0.5f,
                        r * 0.3f,
                        r * 0.72f,
                        0,
                        r * 0.78f
                    );
                }
                break;
            case T.D_HAY:
                b.Lathe(P(0, 0, 0), cStraw, Grass, 18, 25, 0, 24, 5, 20, 14, 13, 24, 6, 31, 0, 33);
                for (int i = 0; i < 70; i++)
                {
                    float a = Rnd(i) * 6.283f,
                        h = Rnd(i + 20) * 28,
                        r = Mathf.Lerp(25, 5, h / 31);
                    b.Blade(
                        P(Mathf.Cos(a) * r, h, Mathf.Sin(a) * r * 0.86f),
                        0.5f,
                        5 + 4 * Rnd(i + 5),
                        90 - a * Mathf.Rad2Deg,
                        5,
                        Mul(cStraw, 0.8f + 0.5f * Rnd(i + 8))
                    );
                }
                b.Rod(P(-4, 14, 14), P(-12, 46, 20), 0.9f, 0.9f, cWood, Wood, 8);
                break;
            case T.D_URN:
                b.Lathe(
                    P(0, 0, 0),
                    C(140, 96, 68),
                    Plain,
                    18,
                    0,
                    0,
                    5,
                    0,
                    5.2f,
                    1.6f,
                    3.8f,
                    3.4f,
                    7.6f,
                    8,
                    10.2f,
                    15,
                    10,
                    20,
                    7,
                    25.4f,
                    4.2f,
                    28,
                    4.2f,
                    30,
                    5.6f,
                    32.4f,
                    5,
                    33,
                    3.6f,
                    31,
                    3.4f,
                    27,
                    0,
                    26
                );
                foreach (float y in new[] { 13f, 18.6f })
                    b.Ring(P(0, y, 0), Vector3.up, 9.95f, 0.45f, C(64, 40, 30), Plain, 18);
                foreach (int x in new[] { -1, 1 })
                    b.Ring(P(x * 7.4f, 26, 0), Vector3.forward, 3, 0.7f, C(128, 86, 60), Plain, 10);
                break;
            case T.D_PEW:
                b.Box(0, 13, 1, 58, 2.6f, 13, cWood, Wood);
                b.Box(P(0, 25, -7.6f), P(56, 16, 2), cWood, Wood, Quaternion.Euler(-7, 0, 0));
                b.Box(P(0, 33.4f, -8.6f), P(59, 2.2f, 3.2f), cDark, Wood);
                b.Box(0, 5, -4, 54, 3, 1.6f, cDark, Wood);
                foreach (int x in new[] { -1, 1 })
                {
                    b.Box(x * 28.6f, 0, 0, 2.8f, 21, 15.5f, cDark, Wood);
                    b.Box(x * 28.6f, 20, -7, 2.8f, 14, 3.6f, cDark, Wood);
                    b.Rod(P(x * 28.6f, 21, -4), P(x * 28.6f, 21, 7.6f), 1.9f, 1.9f, cDark, Wood, 10);
                }
                break;
            case T.D_ALTAR:
                b.Box(0, 0, 0, 56, 3, 29, cStone, Stone);
                b.Box(0, 3, 0, 50, 21, 24, Mul(cStone, 0.94f), Stone);
                b.Box(0, 24, 0, 62, 5, 31, cStone, Stone);
                foreach (int x in new[] { -1, 1 })
                    b.Rod(P(x * 23, 3, 11), P(x * 23, 24, 11), 2.6f, 2.6f, cStone, Stone, 12);
                b.Box(0, 29, 0, 22, 0.7f, 31.6f, cRed, Cloth);
                b.Box(0, 11, 15.8f, 22, 18.6f, 0.8f, cRed, Cloth);
                b.Box(0, 14, 16.4f, 2.4f, 12, 0.6f, cGold, Iron);
                b.Box(0, 20, 16.4f, 9, 2.4f, 0.6f, cGold, Iron);
                b.Box(0, 11, 16.3f, 22, 1, 0.8f, cGold, Iron);
                b.Skull(0, 29.7f, 2, 1.25f);
                foreach (var (x, h) in new[] { (-25f, 9f), (-18f, 6f), (17f, 7f), (24f, 10f) })
                {
                    b.Lathe(P(x, 29, 0), cGold, Iron, 10, 2.8f, 0, 2.6f, 0.8f, 1.4f, 1);
                    b.Candle(x, 29.6f, 0, h, 1.5f);
                }
                break;
            case T.D_RACK:
                foreach (int x in new[] { -1, 1 })
                foreach (int z in new[] { -1, 1 })
                    b.Box(x * 27, 0, z * 12, 4.4f, 19, 4.4f, cDark, Wood);
                foreach (int z in new[] { -1, 1 })
                    b.Box(0, 18, z * 12, 64, 4, 4, cWood, Wood);
                for (int i = 0; i < 7; i++)
                    b.Box(-21 + i * 7, 19, 0, 4.6f, 2, 22, Mul(cWood, 0.8f + 0.25f * Rnd(i)), Wood);
                foreach (int x in new[] { -1, 1 })
                {
                    b.Rod(P(x * 30, 24, -13), P(x * 30, 24, 13), 3, 3, cDark, Wood, 12);
                    for (int i = 0; i < 2; i++)
                    {
                        var d = Quaternion.Euler(0, 0, 35 + i * 90) * P(0, 9, 0);
                        b.Rod(P(x * 30, 24, 14.6f) - d, P(x * 30, 24, 14.6f) + d, 0.9f, 0.9f, cWood, Wood, 7);
                    }
                    foreach (int z in new[] { -4, 4 })
                        b.Rod(P(x * 30, 26.6f, z), P(x * 16, 24, z), 0.5f, 0.5f, C(178, 154, 108), Cloth, 6);
                }
                b.Skull(-15, 21.4f, 0, 0.95f, 200);
                b.Bone(P(-9, 23, 0), P(4, 23, 0), 0.8f);
                for (int i = 0; i < 4; i++)
                    b.Ring(P(-7 + i * 2.4f, 22.6f, 0), Vector3.right, 3 - i * 0.25f, 0.45f, cBone, Plain, 9);
                foreach (int z in new[] { -2, 2 })
                {
                    b.Bone(P(5, 22.6f, z), P(15, 22.2f, z * 1.5f), 0.7f);
                    b.Bone(P(-7, 23, z), P(-14, 22, z * 3), 0.6f);
                }
                b.Lathe(P(2, 21.1f, 5), C(104, 14, 14), Plain, 12, 6, 0, 5, 0.3f, 0, 0.4f);
                break;
            case T.D_MAIDEN:
                Maiden(b);
                break;
            case T.D_CAGE:
                b.Chain(P(0, 48, 0), P(0, 84, 0));
                b.Lathe(P(0, 40, 0), Mul(cIron, 0.8f), Iron, 16, 14.4f, 0, 14, 1.6f, 9, 6, 2.4f, 8.8f, 0, 9.4f);
                b.Rod(P(0, 6, 0), P(0, 8, 0), 14.4f, 14.4f, Mul(cIron, 0.8f), Iron, 18);
                b.Ring(P(0, 24, 0), Vector3.up, 13.8f, 0.7f, cIron, Iron, 18);
                for (int i = 0; i < 12; i++)
                {
                    float a = i * Mathf.PI / 6;
                    var d = P(Mathf.Cos(a), 0, Mathf.Sin(a)) * 13.6f;
                    b.Rod(d + P(0, 7, 0), d + P(0, 41, 0), 0.6f, 0.6f, cIron, Iron, 6);
                }
                b.Skull(1, 25, 1, 1.1f, 20);
                b.Bone(P(0, 10, 0), P(0, 25, 0), 0.9f);
                for (int i = 0; i < 4; i++)
                    b.Ring(P(0, 23 - i * 2.4f, 0), Vector3.up, 3.8f - i * 0.4f, 0.5f, cBone, Plain, 9);
                b.Bone(P(2, 10, 0), P(9, 9, 5));
                b.Bone(P(-2, 10, 0), P(-8, 9, 6));
                break;
            case T.D_DUMMY:
                foreach (float y in new[] { 0f, 90f })
                    b.Box(P(0, 1.4f, 0), P(26, 2.8f, 3.4f), cDark, Wood, Quaternion.Euler(0, y, 0));
                b.Box(0, 0, 0, 3.6f, 52, 3.6f, cDark, Wood);
                b.Rod(P(-19, 43.5f, 0), P(19, 43.5f, 0), 1.7f, 1.7f, cWood, Wood);
                b.Lathe(P(0, 20, 0), cStraw, Grass, 14, 3, 0, 8, 2, 9.6f, 9, 9, 14, 9.8f, 20, 7, 27, 3, 29);
                foreach (float y in new[] { 29f, 46f })
                    b.Ring(P(0, y, 0), Vector3.up, y < 40 ? 9 : 5.4f, 0.8f, C(112, 82, 46), Cloth, 14);
                b.Ball(P(0, 57.5f, 0), 6.8f, 7.8f, 6.6f, C(182, 170, 146), Cloth, 0, 14);
                foreach (int x in new[] { -1, 1 })
                {
                    foreach (int r in new[] { -45, 45 })
                        b.Box(P(x * 2.7f, 59, 6.1f), P(3.4f, 0.7f, 0.7f), cInk, Plain, Quaternion.Euler(0, 0, r));
                    for (int i = 0; i < 12; i++)
                        b.Blade(P(x * 18, 43.5f, 0), 0.4f, 1, Rnd(i) * 360, 5, cStraw);
                }
                b.Box(P(0, 54, 6.4f), P(5, 0.6f, 0.6f), cInk, Plain);
                b.Rod(P(-8, 45, 8), P(8, 27, 10), 0.6f, 0.6f, C(72, 40, 26), Plain, 6);
                break;
            case T.D_HAMS:
                b.Rod(P(-27.5f, 38.4f, 0), P(27.5f, 38.4f, 0), 1.8f, 1.8f, cDark, Wood);
                foreach (var (x, h) in new[] { (19f, 30f), (0f, 33f), (-19f, 29f) })
                {
                    b.Rod(P(x, 38, 0), P(x, h, 0), 0.4f, 0.4f, C(176, 156, 114), Cloth, 5);
                    b.Bone(P(x, h, 0), P(x, h - 5, 0), 0.9f);
                    b.Lathe(P(x, h - 25, 0), C(128, 70, 48), Plain, 14, 0, 0, 3.4f, 0.8f, 6, 5, 6.4f, 10, 4.6f, 16, 2, 21, 1.4f, 23);
                }
                foreach (int x in new[] { -10, 10 })
                    for (int i = 0; i < 4; i++)
                        b.Ball(P(x + (i % 2) * 0.8f, 33 - i * 6.6f, 0), 2.2f, 3.5f, 2.2f, C(114, 54, 40), Plain, 0, 10);
                break;
            case T.D_LAMP:
                b.Chain(P(0, 30, 0), P(0, 48, 0));
                b.Ring(P(0, 11, 0), Vector3.up, 25, 1.9f, cDark, Wood, 24);
                b.Ring(P(0, 13, 0), Vector3.up, 25, 0.8f, cIron, Iron, 24);
                b.Box(P(0, 11, 0), P(50, 1.8f, 2.6f), cDark, Wood);
                b.Box(P(0, 11, 0), P(2.6f, 1.8f, 50), cDark, Wood);
                b.Ball(P(0, 30, 0), 1.8f, 1.8f, 1.8f, cIron, Iron, 0, 8);
                for (int i = 0; i < 4; i++)
                {
                    float a = i * Mathf.PI / 2 + 0.785f;
                    b.Rod(P(0, 30, 0), P(Mathf.Cos(a) * 25, 12, Mathf.Sin(a) * 25), 0.4f, 0.4f, cIron, Iron, 6);
                }
                for (int i = 0; i < 8; i++)
                {
                    float a = i * Mathf.PI / 4;
                    Cup(b, P(Mathf.Cos(a) * 25, 13, Mathf.Sin(a) * 25), 6 + i % 3);
                }
                break;
            case T.D_BONEPILE:
                for (int i = 0; i < 16; i++)
                {
                    float a = Rnd(i) * 6.283f,
                        r = Rnd(i + 30) * 13,
                        d = Rnd(i + 60) * 6.283f;
                    var p = P(Mathf.Cos(a) * r, 1.2f + (13 - r) * 0.35f * Rnd(i + 80), Mathf.Sin(a) * r);
                    b.Bone(p, p + P(Mathf.Cos(d) * 9, 1.5f * Rnd(i + 11), Mathf.Sin(d) * 9), 0.75f);
                }
                b.Skull(9, 1, 5, 1, 40);
                b.Skull(-9, 1, 4, 1, -30);
                b.Skull(0, 7, -1, 1.05f, 5);
                b.Skull(2, 1, -10, 0.95f, 170);
                break;
            case T.BONES:
                b.Skull(-9, 0, 2, 1, 25);
                b.Bone(P(0, 1, 4), P(13, 1, -2));
                b.Bone(P(-3, 1, -5), P(9, 1, 6));
                b.Bone(P(2, 2, -6), P(14, 1, -8), 0.7f);
                for (int i = 0; i < 4; i++)
                    b.Ring(P(-1 + i * 2.6f, 0.4f, -1), Vector3.right, 3.6f, 0.45f, cBone, Plain, 10);
                break;
            case T.D_TOMB or T.CLOAK or T.MIRROR or T.D_MOUND:
                Relic(b, pic);
                break;
            case >= T.NUMTILES_FORT:
                Furniture(b, pic);
                break;
        }
    }

    static void Cup(Kit b, Vector3 p, float h)
    {
        b.Lathe(p, cIron, Iron, 12, 0.8f, 0, 2.9f, 0.9f, 3.1f, 1.6f, 1.4f, 1.4f);
        b.Candle(p.x, p.y + 1.2f, p.z, h);
    }

    static void Sack(Kit b, float x, float y, float z, float s, float yaw)
    {
        var c = C(168, 144, 102);
        b.Lathe(
            P(x, y, z),
            c,
            Cloth,
            14,
            0,
            0,
            8 * s,
            0.4f * s,
            10.4f * s,
            5 * s,
            10.2f * s,
            11 * s,
            7 * s,
            17 * s,
            2.6f * s,
            19.6f * s,
            2.2f * s,
            20.6f * s,
            4.2f * s,
            23.4f * s,
            3 * s,
            23.6f * s,
            0,
            22 * s
        );
        b.Ring(P(x, y + 20.2f * s, z), Vector3.up, 2.7f * s, 0.6f, C(98, 70, 42), Cloth, 10);
        var q = Quaternion.Euler(0, yaw, 0);
        b.Box(P(x, y + 8 * s, z) + q * P(0, 0, 10 * s), P(5, 5, 1) * s, Mul(c, 0.78f), Cloth, q);
    }

    static void Crate(Kit b)
    {
        b.Box(0, 1, 0, 36, 37, 36, Mul(cDark, 0.62f), Wood);
        for (int f = 0; f < 4; f++)
        {
            var q = Quaternion.Euler(0, f * 90, 0);
            for (int i = 0; i < 4; i++)
                b.Box(q * P(0, 5.2f + i * 9.7f, 18.2f), P(37, 9, 1.4f), Mul(cWood, 0.86f + 0.2f * Rnd(i + f * 5)), Wood, q);
            b.Box(q * P(0, 19.8f, 19.2f), P(44, 4.2f, 1.2f), cDark, Wood, q * Quaternion.Euler(0, 0, 45));
            foreach (int y in new[] { 2, 38 })
                b.Box(q * P(0, y, 19.4f), P(40, 4, 1.6f), cDark, Wood, q);
            foreach (int x in new[] { -1, 1 })
            {
                b.Box(q * P(x * 18, 20, 19.3f), P(4, 40, 1.8f), cDark, Wood, q);
                foreach (int y in new[] { 2, 38 })
                    b.Ball(q * P(x * 18, y, 20.4f), 0.9f, 0.9f, 0.9f, cIron, Iron, 0, 8);
            }
        }
        for (int i = 0; i < 4; i++)
            b.Box(-13.6f + i * 9.1f, 38, 0, 8.6f, 1.6f, 38, Mul(cWood, 0.9f + 0.2f * Rnd(i + 40)), Wood);
        foreach (int z in new[] { -1, 1 })
            b.Box(0, 39.2f, z * 16, 38, 1.2f, 4, cDark, Wood);
    }

    static void Chest(Kit b, bool open)
    {
        var c = C(156, 92, 40);
        b.Box(0, 0, 0, 42, 18, 26, Mul(cDark, 0.7f), Wood);
        for (int i = 0; i < 3; i++)
            foreach (int z in new[] { -1, 1 })
                b.Box(0, 0.6f + i * 5.9f, z * 13, 42.6f, 5.5f, 1.4f, Mul(c, 0.9f + 0.15f * Rnd(i)), Wood);
        foreach (int x in new[] { -1, 1 })
            b.Box(x * 21, 0.4f, 0, 1.4f, 17.6f, 25, c, Wood);
        // la tapa: medio cilindro de duelas, que gira sobre la bisagra de atrás
        var hinge = P(0, 18.4f, -13);
        var q = Quaternion.Euler(open ? -105 : 0, 0, 0);
        Vector3 At(Vector3 p) => hinge + q * (p - hinge);
        for (int i = 0; i < 7; i++)
        {
            float a = (i + 0.5f) * Mathf.PI / 7;
            b.Box(
                At(P(0, 18.4f + Mathf.Sin(a) * 11.4f, Mathf.Cos(a) * 12.6f)),
                P(42.6f, 1.6f, 6),
                Mul(c, 0.92f + 0.14f * Rnd(i + 3)),
                Wood,
                q * Quaternion.Euler(90 - a * Mathf.Rad2Deg, 0, 0)
            );
        }
        foreach (int x in new[] { -1, 1 })
            for (int i = 0; i < 6; i++)
            {
                float h = i * 1.9f,
                    w = 24 * Mathf.Sqrt(Mathf.Max(0.02f, 1 - h * h / 125));
                b.Box(At(P(x * 20.4f, 19.3f + h, 0)), P(1.4f, 2, w), Mul(c, 0.8f), Wood, q);
            }
        foreach (int x in new[] { -13, 13 })
        {
            foreach (int z in new[] { -1, 1 })
                b.Box(x, 0, z * 13.7f, 3.4f, 18.4f, 1, cIron, Iron);
            for (int i = 0; i < 7; i++)
            {
                float a = (i + 0.5f) * Mathf.PI / 7;
                b.Box(
                    At(P(x, 18.4f + Mathf.Sin(a) * 12.2f, Mathf.Cos(a) * 13.4f)),
                    P(3.4f, 1.1f, 6.4f),
                    cIron,
                    Iron,
                    q * Quaternion.Euler(90 - a * Mathf.Rad2Deg, 0, 0)
                );
            }
        }
        b.Box(At(P(0, 19, 13.9f)), P(8, 8, 1.6f), cGold, Iron, q);
        if (!open)
            b.Ball(P(0, 18.6f, 14.7f), 1.2f, 1.6f, 0.6f, cInk, Plain, 0, 8);
        if (open)
        {
            b.Box(0, 17, 0, 39, 1.3f, 23, cInk, Plain);
            for (int i = 0; i < 26; i++)
                b.Lathe(
                    P((Rnd(i) - 0.5f) * 34, 18.2f + Rnd(i + 9) * 1.4f, (Rnd(i + 40) - 0.5f) * 19),
                    cGold,
                    Iron,
                    8,
                    1.9f,
                    0,
                    1.9f,
                    0.7f,
                    0,
                    0.8f
                );
        }
    }

    static void Statue(Kit b)
    {
        b.Box(0, 0, 0, 34, 13, 29, cStone, Stone);
        b.Box(0, 13, 0, 28, 4, 24, Mul(cStone, 0.92f), Stone);
        var c = Mul(cStone, 1.05f);
        // pliegues
        b.Lathe(P(0, 17, 0), c, Stone, 18, 12.6f, 0, 11.4f, 4, 9.6f, 20, 9.4f, 28, 10.6f, 34, 11, 39, 6, 44, 4, 46);
        for (int i = 0; i < 14; i++)
        {
            float a = i * Mathf.PI * 2 / 14;
            b.Rod(P(Mathf.Cos(a) * 12, 17, Mathf.Sin(a) * 12), P(Mathf.Cos(a) * 9, 43, Mathf.Sin(a) * 9), 1.5f, 0.6f, c, Stone, 6);
        }
        b.Lathe(P(0, 59, -0.6f), c, Stone, 16, 8.6f, 0, 9, 5, 8.6f, 12, 6.6f, 18, 3.4f, 23, 0, 26);
        b.Ball(P(0, 70, 4.6f), 5.2f, 7.4f, 5, C(24, 22, 24), Plain, 0, 14);
        b.Ring(P(0, 70, 6.4f), Vector3.forward, 6, 1.3f, Mul(c, 1.1f), Stone, 16);
        foreach (int x in new[] { -1, 1 })
        {
            b.Rod(P(x * 11, 55, 0), P(x * 12, 45, 6), 4.4f, 4, c, Stone);
            b.Rod(P(x * 12, 45, 6), P(x * 2.4f, 46, 13), 3.8f, 2.6f, Mul(c, 1.08f), Stone);
        }
        b.Box(0, 17, 13.4f, 3.4f, 27, 1.4f, cIron, Iron);
        b.Box(0, 43.6f, 13.4f, 14, 2.2f, 2.4f, cIron, Iron);
        b.Rod(P(0, 45, 13.4f), P(0, 51, 13.4f), 1.1f, 1.1f, cDark, Wood, 8);
        b.Ball(P(0, 52, 13.4f), 1.8f, 1.8f, 1.8f, cIron, Iron, 0, 8);
    }

    static void Coffin(Kit b)
    { // apoyado de pie en la pared
        var p = new[] { (-10f, 76f), (10f, 76f), (17.5f, 58f), (11f, 0.5f), (-11f, 0.5f), (-17.5f, 58f) };
        void Lid(float s, float z0, float z1, Color32 c, int kind)
        {
            Vector3 V(int i, float z) => P(p[i % 6].Item1 * s, 38 + (p[i % 6].Item2 - 38) * s, z);
            for (int i = 0; i < 6; i++)
                b.Quad(V(i, z1), V(i, z0), V(i + 1, z0), V(i + 1, z1), Mul(c, 0.85f), kind, 1);
            b.Quad(V(2, z1), V(1, z1), V(0, z1), V(5, z1), c, kind, 1);
            b.Quad(V(5, z1), V(4, z1), V(3, z1), V(2, z1), c, kind, 1);
        }
        Lid(1, -9, 4, cDark, Wood);
        Lid(1.02f, 4, 6, Mul(cWood, 0.85f), Wood);
        Lid(0.86f, 6, 7.4f, cWood, Wood);
        b.Box(0, 36, 8, 2.6f, 27, 1, cGold, Iron);
        b.Box(0, 53, 8, 13, 2.6f, 1, cGold, Iron);
        foreach (int x in new[] { -1, 1 })
        foreach (var (y, w) in new[] { (12f, 13f), (32f, 15.2f), (50f, 17f) })
            b.Ring(P(x * w, y, -1), Vector3.right, 2.2f, 0.5f, cIron, Iron, 9);
        foreach (var (x, y) in p)
            b.Ball(P(x * 0.9f, 38 + (y - 38) * 0.93f, 6.2f), 0.8f, 0.8f, 0.7f, cIron, Iron, 0, 7);
    }

    static void Maiden(Kit b)
    {
        var c = C(98, 96, 106);
        b.Lathe(P(0, 0, 0), c, Iron, 22, 14, 0, 14.4f, 2, 15, 14, 17.4f, 30, 17.6f, 42, 15, 54, 10, 59, 8, 60);
        b.Ball(P(0, 67, 0), 9.4f, 10.6f, 9.4f, Mul(c, 1.1f), Iron, 0, 16);
        b.Lathe(P(0, 74, 0), c, Iron, 14, 5, 0, 2, 3, 0, 4);
        // la junta de las dos hojas
        foreach (float y in new[] { 3f, 22f, 46f })
            b.Ring(
                P(0, y, 0),
                Vector3.up,
                y < 10 ? 14.6f
                    : y < 30 ? 16.4f
                    : 17,
                0.9f,
                Mul(cIron, 0.8f),
                Iron,
                22
            );
        b.Box(0, 1, 16.6f, 0.9f, 56, 2, cInk, Plain);
        foreach (int x in new[] { -1, 1 })
        {
            b.Box(P(x * 3.2f, 69, 8.8f), P(3, 1.2f, 1.6f), cInk, Plain);
            for (int i = 0; i < 5; i++)
            for (int k = 0; k < 2; k++)
            {
                float a = (90 - x * (26 + k * 34)) * Mathf.Deg2Rad,
                    y = 9 + i * 10,
                    r = 15.4f + 2.2f * Mathf.Sin(y / 60 * Mathf.PI);
                b.Ball(P(Mathf.Cos(a) * r, y, Mathf.Sin(a) * r), 1, 1, 1, Mul(cIron, 1.4f), Iron, 0, 7);
            }
        }
        b.Box(P(0, 62.6f, 8.4f), P(5, 0.9f, 1.4f), cInk, Plain);
        b.Ring(P(4, 34, 18.4f), Vector3.forward, 2.4f, 0.6f, cIron, Iron, 10);
        b.Lathe(P(0, 0.1f, 15), C(100, 12, 12), Plain, 12, 7, 0, 5, 0.2f, 0, 0.3f);
    }

    static void Cart(Kit b)
    {
        for (int i = 0; i < 4; i++)
            foreach (int z in new[] { -1, 1 })
                b.Box(
                    P(0, 14.5f + i * 5.6f, z * (10.4f + i * 1.1f)),
                    P(44 + i * 3.4f, 5.4f, 1.8f),
                    Mul(cWood, 0.8f + 0.2f * Rnd(i + z)),
                    Wood,
                    Quaternion.Euler(z * 11, 0, 0)
                );
        for (int i = 0; i < 4; i++)
            foreach (int x in new[] { -1, 1 })
                b.Box(
                    P(x * (21.5f + i * 1.7f), 14.5f + i * 5.6f, 0),
                    P(1.8f, 5.4f, 21 + i * 2.2f),
                    Mul(cWood, 0.85f),
                    Wood,
                    Quaternion.Euler(0, 0, -x * 16)
                );
        b.Box(0, 10.4f, 0, 44, 2.4f, 21, cDark, Wood);
        foreach (int z in new[] { -1, 1 })
        {
            b.Box(0, 8, z * 8, 48, 3, 3, cDark, Wood);
            foreach (int x in new[] { -1, 1 })
                b.Box(P(x * 14, 23, z * 13.4f), P(2.4f, 23, 1.2f), cIron, Iron, Quaternion.Euler(z * 11, 0, 0));
        }
        foreach (int x in new[] { -13, 13 })
        {
            b.Rod(P(x, 6.6f, -14), P(x, 6.6f, 14), 1.2f, 1.2f, cBlack, Iron, 8);
            foreach (int z in new[] { -1, 1 })
            {
                b.Rod(P(x, 6.6f, z * 11.6f), P(x, 6.6f, z * 13.6f), 6.5f, 6.5f, cIron, Iron, 16);
                b.Rod(P(x, 6.6f, z * 11), P(x, 6.6f, z * 11.7f), 7.6f, 7.6f, cIron, Iron, 16);
                b.Rod(P(x, 6.6f, z * 13.6f), P(x, 6.6f, z * 14.6f), 2, 1.5f, cBlack, Iron, 10);
            }
        }
        for (int i = 0; i < 22; i++)
        {
            float x = (Rnd(i) - 0.5f) * 42,
                z = (Rnd(i + 30) - 0.5f) * 20,
                h = 33 + 6 * (1 - Mathf.Abs(x) / 24) * (1 - Mathf.Abs(z) / 14);
            b.Ball(P(x, h - 2, z), 5.2f, 4.4f, 5, i % 3 == 0 ? C(158, 90, 58) : C(116, 102, 96), Stone, 0.4f, 8, i);
        }
    }

    static void Spike(Kit b, float x, float z, float r, float h, int seed)
    {
        var p = new List<float>();
        for (int i = 0; i <= 12; i++)
        {
            float t = i / 12f;
            p.Add(i == 12 ? 0 : r * Mathf.Pow(1 - t, 0.75f) * (0.86f + 0.28f * Rnd(i + seed * 13)) + 0.3f);
            p.Add(t * h);
        }
        b.Lathe(P(x, 0, z), C(122, 112, 100), Stone, 12, p.ToArray());
    }

    static void Tree(Kit b)
    {
        var r = new System.Random(8);
        var bark = C(74, 60, 50);
        float R() => (float)r.NextDouble();
        void Branch(Vector3 a, Vector3 d, float len, float w)
        {
            var m = a + d * len * 0.5f + P(R() - 0.5f, 0, R() - 0.5f) * len * 0.12f;
            var e = m + (d + P(R() - 0.5f, 0.1f, R() - 0.5f) * 0.4f).normalized * len * 0.5f;
            int seg =
                w > 3 ? 12
                : w > 1.2f ? 7
                : 4;
            b.Rod(a, m, w, w * 0.84f, bark, Wood, seg);
            b.Rod(m, e, w * 0.84f, w * 0.68f, bark, Wood, seg);
            if (len < 8)
                return;
            int n =
                w > 5 ? 4
                : w > 2.4f ? 3
                : 2;
            float turn = R() * 6.28f;
            for (int i = 0; i < n; i++)
            {
                float q = turn + i * 6.283f / n + (R() - 0.5f) * 0.7f;
                var side = Quaternion.FromToRotation(Vector3.up, d) * P(Mathf.Cos(q), 0, Mathf.Sin(q));
                Branch(e, (d + side * (0.62f + R() * 0.45f) + Vector3.up * 0.12f).normalized, len * (0.6f + R() * 0.17f), w * 0.6f);
            }
        }
        Branch(P(0, -1, 0), P(0.05f, 1, 0.02f).normalized, 42, 8.4f);
        for (int i = 0; i < 6; i++)
        {
            float a = i * 1.047f + R() * 0.4f;
            b.Rod(P(Mathf.Cos(a) * 4, 7, Mathf.Sin(a) * 4), P(Mathf.Cos(a) * 15, -1, Mathf.Sin(a) * 15), 3.6f, 1, bark, Wood, 8);
        }
        b.Ball(P(0.8f, 23, 7.4f), 2.4f, 4.4f, 1.6f, cInk, Plain, 0, 10);
    }
}

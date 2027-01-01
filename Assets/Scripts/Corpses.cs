using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Los enemigos muertos, con volumen: el dibujo del enemigo sin brazos, hinchado según lo lejos que queda cada punto del borde, y
/// unos brazos modelados aparte. Los mueve el esqueleto de Agony, que los tira al suelo según dónde les han dado; sueltan el arma
/// y quedan sobre un charco de sangre. Las pirañas flotan panza arriba.
/// </summary>
public static partial class Decor3D
{
    static readonly Dictionary<int, Figure> bodies = new Dictionary<int, Figure>();
    static Material limbs;
    static Mesh pool;

    public static bool IsBody(Spr s) => s.Stat == Stat.Corpse || (s.Stat == Stat.Enemy && s.State == Game.EDie);

    sealed class Figure
    {
        public Mesh Mesh,
            Arms,
            Weapon;
        public Material Mat,
            WeaponMat;
    }

    /// <summary>Lo que se dibuja de un tipo de enemigo muerto; se guarda, que hacerlo cuesta.</summary>
    static Figure FigureOf(int type)
    {
        if (bodies.TryGetValue(type, out var b))
            return b;
        MatOf(T.BARREL); // que exista el material del que se copia
        b = new Figure();
        if (type == Game.Lord)
            b = LordFigure();
        else if (type == Game.Piranha)
        {
            var tile = BuildData.Tiles[T.PIRANHA];
            b.Mat = Textured(Hd.Tex(T.PIRANHA));
            b.Mesh = Inflate(Load(Hd.Png(T.PIRANHA)), tile.W, tile.H, 7, 1, false);
        }
        else
        {
            Texture2D front = Load(Hd.BodyPng(type, 0)),
                rear = Load(Hd.BodyPng(type, 1)),
                gun = Load(Hd.BodyPng(type, 2));
            // las dos caras en una sola textura, una al lado de la otra
            var both = new Texture2D(front.width * 2, front.height, TextureFormat.RGBA32, true)
            {
                filterMode = FilterMode.Trilinear,
                wrapMode = TextureWrapMode.Clamp,
            };
            both.SetPixels32(0, 0, front.width, front.height, front.GetPixels32());
            both.SetPixels32(front.width, 0, front.width, front.height, rear.GetPixels32());
            both.Apply(true, true);
            b.Mat = Textured(both);
            b.Mat.SetFloat("_Skin", 1);
            b.Mesh = Inflate(front, 48, 80, Spr.BodyTall, 0.45f, true);
            Rig(b.Mesh);
            b.Arms = Arms(type);
            b.Weapon = Inflate(gun, 64, 40, 2.4f, 1, false);
            gun = Load(Hd.BodyPng(type, 2), true);
            b.WeaponMat = Textured(gun);
            b.WeaponMat.SetFloat("_Metal", 0.35f);
            Object.Destroy(rear);
        }
        return bodies[type] = b;
    }

    public static void Prepare(int type) => FigureOf(type);

    static Material Textured(Texture2D tex)
    {
        var m = new Material(solid) { mainTexture = tex, name = "Cuerpo" };
        m.SetFloat("_UseTex", 1);
        return m;
    }

    static Texture2D Load(byte[] png, bool mips = false)
    {
        var t = new Texture2D(2, 2, TextureFormat.RGBA32, mips) { wrapMode = TextureWrapMode.Clamp };
        t.LoadImage(png);
        return t;
    }

    /// <summary>Cuánto tira cada hueso de cada punto del cuerpo; en las articulaciones se reparte, para que se doble sin partirse.</summary>
    static void Rig(Mesh m)
    {
        static float Ramp(float a, float b, float x) => Mathf.SmoothStep(0, 1, (x - a) / (b - a));
        var at = m.vertices;
        var who = new List<Vector4>();
        var much = new List<Vector4>();
        foreach (var p in at)
        {
            bool shoulder = Mathf.Abs(p.x) > 11 && p.y < 71; // las hombreras del jefe, con el tronco
            float head = shoulder ? 0 : Ramp(50, 57, p.y),
                chest = Ramp(34, 42, p.y),
                leg = 1 - Ramp(25, 33, p.y),
                left = Ramp(-4, 4, p.x),
                shin = 1 - Ramp(12, 22, p.y);
            if (p.y > 33.5f)
            {
                who.Add(new Vector4(Agony.Pelvis, Agony.Torso, Agony.Skull, 0));
                much.Add(new Vector4(1 - chest, chest * (1 - head), chest * head, 0));
            }
            else if (p.y > 22)
            {
                who.Add(new Vector4(Agony.Pelvis, Agony.Thigh, Agony.Thigh + 2, 0));
                much.Add(new Vector4(1 - leg, leg * left, leg * (1 - left), 0));
            }
            else
            {
                who.Add(new Vector4(Agony.Thigh, Agony.Thigh + 1, Agony.Thigh + 2, Agony.Thigh + 3));
                much.Add(new Vector4(left * (1 - shin), left * shin, (1 - left) * (1 - shin), (1 - left) * shin));
            }
        }
        m.SetUVs(2, who);
        m.SetUVs(3, much);
        m.bounds = new Bounds(new Vector3(0, 30, 0), Vector3.one * 220); // tendido ocupa otro sitio
    }

    /// <summary>Los dos brazos, colgando: manga, antebrazo y mano.</summary>
    static Mesh Arms(int type)
    {
        var (cloth, trim) = type switch
        {
            Game.Jailer => (C(80, 66, 61), C(136, 142, 150)),
            Game.Guard => (C(118, 120, 126), C(136, 142, 150)),
            Game.Soldier => (C(32, 46, 102), C(136, 142, 150)),
            Game.Bomber => (C(80, 24, 24), C(136, 142, 150)),
            Game.Gunner => (C(66, 74, 46), C(52, 62, 32)),
            Game.Captain => (C(76, 82, 52), C(44, 42, 30)),
            Game.Zombie => (C(104, 88, 66), C(70, 56, 40)),
            _ => (C(54, 54, 66), C(116, 116, 132)),
        };
        bool robe = type is Game.Jailer or Game.Guard or Game.Soldier or Game.Bomber,
            bony = robe || type == Game.Gunner;
        int kind = type == Game.Lord ? Iron : Cloth;
        var rot = C(118, 128, 94); // la carne del zombi, que lleva los antebrazos al aire
        bool bare = type == Game.Zombie;
        var b = new Kit();
        var who = new List<Vector4>();
        void Part(int bone)
        {
            while (who.Count < b.Count)
                who.Add(new Vector4(bone, 0, 0, 0));
        }
        for (int i = 0; i < 2; i++)
        {
            float sx = i == 0 ? 1 : -1;
            var at = new Vector3(Agony.Shoulder.x * sx, Agony.Shoulder.y, Agony.Shoulder.z);
            Vector3 elbow = at + Vector3.down * Agony.ArmLen,
                wrist = elbow + Vector3.down * 12;
            b.Ball(at, 4.3f, 4.3f, 4.3f, cloth, kind);
            b.Rod(at, elbow, 4.1f, robe ? 4.2f : 3.5f, cloth, kind, 12);
            Part(Agony.Upper + i * 2);
            b.Ball(elbow, robe ? 4.2f : 3.5f, robe ? 4.2f : 3.5f, robe ? 4.2f : 3.5f, cloth, kind);
            b.Rod(
                elbow,
                wrist,
                robe ? 4.2f
                    : bare ? 2.4f
                    : 3.4f,
                robe ? 5.2f
                    : bare ? 2
                    : 2.9f,
                bare ? rot : cloth,
                kind,
                12
            );
            if (robe)
            {
                b.Rod(wrist + Vector3.up * 0.1f, wrist + Vector3.down * 0.15f, 4.5f, 4.5f, cInk, Plain, 12); // la boca de la manga
                b.Rod(wrist + Vector3.up * 2, wrist + Vector3.down * 2, 1.2f, 1.2f, cBone, Plain, 8);
                b.Ring(wrist + Vector3.down * 1.2f, Vector3.up, 2, 0.7f, trim, Iron, 10); // el grillete
            }
            else if (!bare)
                b.Rod(wrist, wrist + Vector3.down * 1.4f, 3.2f, 3.2f, trim, kind, 12);
            var palm = wrist + Vector3.down * 3.6f;
            Color32 skin =
                bare ? rot
                : bony ? cBone
                : type == Game.Captain ? C(48, 43, 36)
                : C(40, 40, 48);
            b.Ball(palm, bony ? 2.1f : 2.7f, 2.3f, bony ? 1.3f : 1.8f, skin, bony ? Plain : kind, 0, 10);
            for (int f = 0; f < 4; f++) // los dedos, algo doblados hacia dentro
            {
                float x = (f - 1.5f) * (bony ? 1.15f : 1.3f),
                    r = bony ? 0.5f : 0.85f;
                Vector3 k0 = palm + new Vector3(x * 0.9f, -1.5f, 0),
                    k1 = k0 + new Vector3(x * 0.15f, -2, -0.5f),
                    k2 = k1 + new Vector3(0, -1.5f, -1.2f);
                b.Rod(k0, k1, r, r, skin, bony ? Plain : kind, 6);
                b.Rod(k1, k2, r, r * 0.8f, skin, bony ? Plain : kind, 6);
            }
            Vector3 thumb = palm + new Vector3(-sx * 2, 0.6f, 0);
            b.Rod(
                thumb,
                thumb + new Vector3(-sx * 1.2f, -2.2f, -0.8f),
                bony ? 0.5f : 0.9f,
                bony ? 0.45f : 0.7f,
                skin,
                bony ? Plain : kind,
                6
            );
            Part(Agony.Upper + i * 2 + 1);
        }
        var m = b.Done(80);
        m.SetUVs(2, who);
        m.SetUVs(3, who.ConvertAll(_ => new Vector4(1, 0, 0, 0)));
        m.bounds = new Bounds(new Vector3(0, 30, 0), Vector3.one * 220);
        return m;
    }

    /// <summary>
    /// thick: lo que abulta por delante, en píxeles de la tesela; back: cuánto de eso abulta la espalda; two: la textura lleva las dos
    /// caras, la espalda a la derecha.
    /// </summary>
    static Mesh Inflate(Texture2D tex, int wide, int high, float thick, float back, bool two)
    {
        const int R = 2; // puntos de la malla por píxel
        int gw = wide * R,
            gh = high * R,
            row = gw + 1,
            tw = tex.width,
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
            var id = new int[row * (gh + 1)];
            int Node(int x, int y)
            {
                int n = y * row + x;
                if (id[n] > 0)
                    return id[n] - 1;
                v.Add(new Vector3(wide / 2f - x / (float)R, y / (float)R, h[n] * k));
                float gx = (At(x + 1, y) - At(x - 1, y)) * k * R / 2,
                    gy = (At(x, y + 1) - At(x, y - 1)) * k * R / 2;
                nn.Add(new Vector3(gx, -gy, 1).normalized * Mathf.Sign(k));
                c.Add(new Color32(255, 255, 255, 255));
                uv.Add(new Vector2(two ? (x / (float)gw + side) / 2 : x / (float)gw, y / (float)gh));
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
        pool = new Mesh
        {
            vertices = v,
            normals = nn,
            colors32 = c,
            uv = new Vector2[N + 1],
            uv2 = k,
            triangles = t,
        };
        pool.RecalculateBounds();
        return pool;
    }

    static Vector3 Toward(float ang) => new Vector3(Mathf.Cos(ang * Mathf.PI / 1024), 0, -Mathf.Sin(ang * Mathf.PI / 1024));

    static float When(Spr s, float ahead) => s.Stat == Stat.Corpse ? 1 : Mathf.Clamp01((s.Timer - 1 + ahead) / Agony.Ticks(s));

    /// <summary>De los píxeles del cuerpo al mundo: el origen, los pies cuando acabe de caer; gira poco a poco hacia donde cae.</summary>
    static Matrix4x4 Frame(Spr s, Vector3 pos, float unit, float t)
    {
        float m = Agony.Moved(s, t),
            end = s.Ang + (Agony.Prone(Agony.Kind(s)) ? 0 : 1024);
        var feet = pos - Toward(s.Ang) * (Spr.BodyLong * unit * m);
        var face = Toward(Mathf.LerpAngle(s.Burst * 360f / 2048, end * 360 / 2048, m) * 2048 / 360);
        return Matrix4x4.TRS(feet + Vector3.up * 0.012f, Quaternion.LookRotation(face), Vector3.one * unit);
    }

    /// <summary>Dónde tiene la herida ahora mismo, en el mundo; y, en píxeles, a cuánto tiene la mano más cercana.</summary>
    public static (Vector3 at, float grip) WoundOf(Spr s)
    {
        float t = When(s, 1);
        var body = Agony.Solve(s, t);
        return (Frame(s, World.Pos(s.X, s.Y, s.Z), s.Rep / 4f * World.Scale, t).MultiplyPoint3x4(body.Wound), body.Grip);
    }

    /// <summary>pos: el centro del cuerpo, en el suelo; unit: lo que mide un píxel; ahead: lo avanzado hacia el movimiento siguiente.</summary>
    public static void DrawBody(Spr s, Camera cam, Vector3 pos, float unit, float ahead, HdView hd, Mesh quad, bool wet)
    {
        var fig = FigureOf(s.Type);
        float t = When(s, ahead);
        void Put(Mesh mesh, Matrix4x4 at, Material mat) => Graphics.DrawMesh(mesh, at, mat, 0, cam, 0, mpb, false, false);
        mpb.Clear();
        mpb.SetFloat(IdExtra, s.Shade);
        if (s.Type == Game.Piranha) // se da la vuelta sobre su eje
        {
            float half = BuildData.Tiles[T.PIRANHA].H / 2f;
            Put(
                fig.Mesh,
                Matrix4x4.TRS(
                    pos + Vector3.up * (half * unit),
                    Quaternion.LookRotation(Toward(s.Burst)) * Quaternion.Euler(180 * t, 0, 0),
                    new Vector3((s.Cstat & 4) != 0 ? -unit : unit, unit, unit)
                ) * Matrix4x4.Translate(Vector3.down * half),
                fig.Mat
            );
            return;
        }
        var frame = Frame(s, pos, unit, t);
        var body = Agony.Solve(s, t);
        Vector3 wound = frame.MultiplyPoint3x4(body.Wound),
            top = frame.MultiplyPoint3x4(body.Top),
            feet = frame.MultiplyPoint3x4(body.Feet);
        if (limbs == null)
        {
            limbs = new Material(solid) { name = "Brazos" };
            limbs.SetFloat("_Skin", 1);
        }
        float drop = s.Stat == Stat.Corpse ? 1 : Mathf.Clamp01((s.Timer - 1 + ahead) / 15);
        if (s.Type == Game.Lord)
            DrawLordBody(s, cam, fig, frame, body.Bone, pos - World.Pos(s.VX, s.VY, 0) * Agony.Moved(s, t), unit, t, drop * drop);
        else
        {
            mpb.SetMatrixArray(IdBones, body.Bone);
            Put(fig.Mesh, frame, fig.Mat);
            Put(fig.Arms, frame, limbs);
        }

        mpb.Clear();
        mpb.SetFloat(IdExtra, s.Shade);
        if (Agony.Known(s) && s.Type != Game.Lord) // el arma se le cae donde estaba, a un lado
        {
            float u = drop,
                side = s.Hp % 2 == 0 ? 1 : -1;
            var start = pos - World.Pos(s.VX, s.VY, 0) * Agony.Moved(s, t);
            Put(
                fig.Weapon,
                Matrix4x4.TRS(start + Vector3.up * 0.012f, Quaternion.LookRotation(Toward(s.Burst)), Vector3.one * unit)
                    * Matrix4x4.TRS(
                        new Vector3(8 * side * u, Mathf.Lerp(37, 1.5f, u * u), 13 + 3 * u),
                        Quaternion.Euler(0, 40 * side * u, 0) * Quaternion.Euler(-90 * u, 0, 0),
                        Vector3.one
                    )
                    * Matrix4x4.Translate(new Vector3(0, -20, 0)),
                fig.WeaponMat
            );
        }
        // la mancha, de los pies a la cabeza
        var mid = (top + feet) / 2;
        mid.y = pos.y + 0.012f;
        var dir = top - feet;
        dir.y = 0;
        float wide = Spr.BodyWide * 2 * unit,
            tall = dir.magnitude;
        hd.Stain(cam, quad, mid, tall > 0.02f ? dir / tall : Toward(s.Ang), wide * 1.6f, tall * 1.1f + wide * 1.3f);
        if (s.Stat != Stat.Corpse || wet)
            return;
        float grown = Mathf.Sqrt(Mathf.Clamp01(s.Timer / (float)Game.PoolTicks)) * 27 * unit;
        if (grown > 0)
            Put(
                Pool(),
                Matrix4x4.TRS(
                    new Vector3(wound.x, pos.y + 0.006f, wound.z),
                    Quaternion.Euler(0, s.X * 1.7f + s.Y, 0),
                    new Vector3(grown, 1, grown)
                ),
                solid
            );
    }
}

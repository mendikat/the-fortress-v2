using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// La escena final: el protagonista cruza el muelle, sube a la barca y se aleja remando hacia la luna, con el castillo a la espalda.
/// Todo depende solo del segundo por el que va, así que se puede saltar a cualquier momento. La dibuja FortEndHD.
/// </summary>
public sealed class EndingScene
{
    const float Px = 1 / 32f,
        Aboard = 10, // salta a la barca
        Seat = 11.1f, // se va al banco
        Push = 13, // la barca se aparta del muelle
        Row = 15.5f, // primera palada
        Stroke = 3.1f, // lo que dura cada una
        Drive = 0.42f, // qué parte de ella va la pala en el agua
        Stand = 0.955f, // altura de la cadera, de pie
        Ankle = 2.6f * Px;
    static readonly Vector3 Moor = new Vector3(1.35f, 0, 1.6f),
        Moon = Quaternion.Euler(-13.2f, 17, 0) * Vector3.forward;

    static Material mat;
    static Mesh castle,
        pier,
        shore,
        boat,
        oar,
        lamp,
        torso,
        head,
        thigh,
        shin,
        foot,
        upper,
        fore,
        screen,
        sea,
        cape;
    static Vector3[] capeAt,
        capeN;
    static RenderTexture mirror,
        shadow;
    readonly CommandBuffer cmd = new CommandBuffer { name = "Final" };
    readonly MaterialPropertyBlock mpb = new MaterialPropertyBlock();
    readonly List<(Mesh mesh, Matrix4x4 at, float unit, bool far)> things = new List<(Mesh, Matrix4x4, float, bool)>();

    static void Build()
    {
        if (mat != null)
            return;
        mat = new Material(Resources.Load<Shader>("FortEndHD"));
        castle = Decor3D.Castle();
        pier = Decor3D.Pier();
        shore = Decor3D.Shore();
        boat = Decor3D.Boat();
        oar = Decor3D.Oar();
        lamp = Decor3D.Lamp();
        torso = Decor3D.HeroTorso();
        head = Decor3D.HeroHead();
        thigh = Decor3D.HeroThigh();
        shin = Decor3D.HeroShin();
        foot = Decor3D.HeroFoot();
        upper = Decor3D.HeroUpper();
        fore = Decor3D.HeroFore();
        screen = new Mesh
        {
            vertices = new[] { new Vector3(-1, -1), new Vector3(3, -1), new Vector3(-1, 3) },
            triangles = new[] { 0, 1, 2 },
        };
        // el mar, en abanico desde el ojo: ángulo y distancia, más fino cerca
        const int Rings = 320,
            Rays = 460;
        var p = new Vector3[(Rings + 1) * (Rays + 1)];
        var t = new int[Rings * Rays * 6];
        float r = 0.6f;
        for (int i = 0; i <= Rings; i++, r *= 1.0285f)
        for (int j = 0; j <= Rays; j++)
            p[i * (Rays + 1) + j] = new Vector3(Mathf.Lerp(-1.15f, 1.15f, j / (float)Rays), r, 0);
        for (int i = 0, n = 0; i < Rings; i++)
        for (int j = 0; j < Rays; j++)
        {
            int k = i * (Rays + 1) + j;
            foreach (int q in new[] { k, k + 1, k + Rays + 2, k, k + Rays + 2, k + Rays + 1 })
                t[n++] = q;
        }
        sea = new Mesh { indexFormat = IndexFormat.UInt32, vertices = p };
        sea.SetIndices(t, MeshTopology.Triangles, 0, false);
        MakeCape();
    }

    // ------------------------------------------------------------------ cómo se mueve todo
    static float Ease(float a, float b, float x) => Mathf.SmoothStep(0, 1, Mathf.InverseLerp(a, b, x));

    /// <summary>La altura del mar: las primeras olas de las que suma el sombreador.</summary>
    static float Sea(Vector3 p, float time)
    {
        float h = 0,
            f = 0.5f,
            w = 0.1f;
        for (int i = 0; i < 7; i++, f *= 1.21f, w *= 0.805f)
        {
            float a = 2.75f + 1.15f * Mathf.Sin(i * 12.9f);
            float q = (p.x * Mathf.Sin(a) + p.z * Mathf.Cos(a)) * f + Mathf.Sqrt(9.8f * f) * 0.8f * time + i * 1.7f;
            h += w * (Mathf.Exp(Mathf.Sin(q) - 1) - 0.466f);
        }
        return h;
    }

    /// <summary>Lo que lleva navegado, en metros.</summary>
    static float Sailed(float s)
    {
        const float Go = 0.6f;
        if (s < Push)
            return 0;
        float ramp = Row - Push;
        if (s < Row)
            return Go * (s - Push) * (s - Push) / (2 * ramp);
        float x = s - Row;
        return Go * ramp / 2
            + x
            - (1 - Go) * 6 * (1 - Mathf.Exp(-x / 6))
            + 0.07f * Mathf.Sin(x / Stroke * 2 * Mathf.PI - 0.6f) * Mathf.Min(x, 1);
    }

    static Vector3[] route; // un punto cada 25 cm; el rumbo va virando hacia la luna

    static float Heading(float d) => 14 * Mathf.SmoothStep(0, 1, d / 30);

    static Vector3 Along(float d)
    {
        if (route == null)
        {
            var r = new Vector3[1000];
            r[0] = Moor;
            for (int i = 1; i < r.Length; i++)
                r[i] = r[i - 1] + Quaternion.Euler(0, Heading(i * 0.25f), 0) * Vector3.forward * 0.25f;
            route = r;
        }
        float k = Mathf.Clamp(d * 4, 0, route.Length - 2);
        return Vector3.Lerp(route[(int)k], route[(int)k + 1], k - (int)k);
    }

    static Matrix4x4 BoatAt(float s, bool still = false)
    {
        float d = Sailed(s);
        var p = Along(d);
        var q = Quaternion.Euler(0, Heading(d), 0);
        if (still)
            return Matrix4x4.TRS(p, q, Vector3.one);
        float ahead = Sea(p + q * Vector3.forward * 1.5f, s),
            astern = Sea(p - q * Vector3.forward * 1.5f, s),
            right = Sea(p + q * Vector3.right * 0.7f, s),
            port = Sea(p - q * Vector3.right * 0.7f, s);
        float land = s > Aboard + 0.8f ? Mathf.Exp(-(s - Aboard - 0.8f) * 1.3f) * Mathf.Sin((s - Aboard - 0.8f) * 5) : 0; // se mece al saltar
        p.y = (ahead + astern + right + port) / 4 - 0.05f * Mathf.Abs(land) + 0.02f;
        float pull = s > Row ? Mathf.Sin((s - Row) / Stroke * 2 * Mathf.PI) : 0;
        return Matrix4x4.TRS(
            p,
            q
                * Quaternion.Euler(
                    -Mathf.Atan2(ahead - astern, 3) * Mathf.Rad2Deg - 0.7f * pull,
                    0,
                    Mathf.Atan2(right - port, 1.4f) * Mathf.Rad2Deg * 0.7f + 5 * land
                ),
            Vector3.one
        );
    }

    /// <summary>Hacia dónde va la pala: el ángulo a proa y lo que baja, en grados.</summary>
    static (float sweep, float dip) OarAt(float s)
    {
        const float Catch = 36,
            Finish = -31;
        float u = s < Row ? 0 : Mathf.Repeat((s - Row) / Stroke, 1),
            sweep = u < Drive ? Mathf.Lerp(Catch, Finish, Ease(0, Drive, u)) : Mathf.Lerp(Finish, Catch, Ease(Drive, 1, u)),
            deep = Ease(0, 0.07f, u) * (1 - Ease(Drive - 0.05f, Drive + 0.05f, u));
        float dip = Mathf.Lerp(12.5f, 21, deep),
            ready = Ease(Push + 0.4f, Row - 0.1f, s);
        return (Mathf.Lerp(84, sweep, ready), Mathf.Lerp(-3, dip, ready));
    }

    static Vector3 OarDir(float sx, float sweep, float dip)
    {
        float a = sweep * Mathf.Deg2Rad,
            b = dip * Mathf.Deg2Rad;
        return new Vector3(sx * Mathf.Cos(a) * Mathf.Cos(b), -Mathf.Sin(b), Mathf.Sin(a) * Mathf.Cos(b));
    }

    static Vector3 LockAt(float sx) => new Vector3(Decor3D.Lock.x * sx, Decor3D.Lock.y, Decor3D.Lock.z);

    struct Pose
    {
        public Vector3 Hip;
        public float Yaw,
            Lean,
            Nod;
        public Vector3 FootL,
            FootR, // los tobillos
            HandL,
            HandR;
        public float ToeL,
            ToeR;

        public static Pose Mix(Pose a, Pose b, float k, float left, float right) =>
            new Pose
            {
                Hip = Vector3.Lerp(a.Hip, b.Hip, k),
                Yaw = Mathf.LerpAngle(a.Yaw, b.Yaw, k),
                Lean = Mathf.Lerp(a.Lean, b.Lean, k),
                Nod = Mathf.Lerp(a.Nod, b.Nod, k),
                FootL = Vector3.Lerp(a.FootL, b.FootL, left),
                FootR = Vector3.Lerp(a.FootR, b.FootR, right),
                HandL = Vector3.Lerp(a.HandL, b.HandL, k),
                HandR = Vector3.Lerp(a.HandR, b.HandR, k),
                ToeL = Mathf.Lerp(a.ToeL, b.ToeL, left),
                ToeR = Mathf.Lerp(a.ToeR, b.ToeR, right),
            };
    }

    const float WalkFrom = -11.6f,
        WalkTo = -0.3f;

    static Pose Walking(float s)
    {
        const float Cycle = 1.36f,
            Stance = 0.6f;
        float x = Mathf.Lerp(WalkFrom, WalkTo, s / Aboard),
            phase = (x - WalkTo) / Cycle - 0.28f,
            a = phase * 2 * Mathf.PI;
        var p = new Pose
        {
            Hip = new Vector3(x, Decor3D.DeckY + Stand - 0.025f + 0.022f * Mathf.Cos(a * 2 + 2.4f), 0.01f * Mathf.Sin(a)),
            Yaw = 90,
            Lean = 3,
            Nod = -2 + 2 * Mathf.Sin(a * 2),
        };
        (Vector3, float) Foot(float u, float z)
        {
            u = Mathf.Repeat(u, 1);
            const float Reach = Cycle * Stance / 2;
            float along,
                lift = 0,
                toe;
            if (u < Stance)
            {
                float k = u / Stance;
                along = Mathf.Lerp(Reach, -Reach, k);
                toe = k < 0.18f ? -16 * (1 - k / 0.18f) : 26 * Ease(0.68f, 1, k); // entra de talón y sale de punta
                lift = 0.075f * Ease(0.7f, 1, k);
            }
            else
            {
                float k = (u - Stance) / (1 - Stance);
                along = Mathf.Lerp(-Reach, Reach, Ease(0, 1, k));
                lift = 0.075f * (1 - k) + 0.1f * Mathf.Sin(k * Mathf.PI);
                toe = Mathf.Lerp(26, -16, Ease(0, 0.9f, k));
            }
            return (new Vector3(x + along, Decor3D.DeckY + Ankle + lift, z), toe);
        }
        (p.FootL, p.ToeL) = Foot(phase, 0.09f);
        (p.FootR, p.ToeR) = Foot(phase + 0.5f, -0.09f);
        float swing = Mathf.Cos(a) * 0.2f;
        p.HandL = p.Hip + new Vector3(-swing + 0.06f, 0.02f + swing * swing * 0.8f, 0.27f);
        p.HandR = p.Hip + new Vector3(swing + 0.06f, 0.02f + swing * swing * 0.8f, -0.27f);
        return p;
    }

    static Pose Standing(Matrix4x4 b) // recién subido, a popa, guardando el equilibrio
    {
        Vector3 W(float x, float y, float z) => b.MultiplyPoint3x4(new Vector3(x, y, z));
        const float Z = -0.95f;
        return new Pose
        {
            Hip = W(0, Decor3D.FloorY + Stand - 0.12f, Z),
            Yaw = 90,
            Lean = 16,
            Nod = 4,
            FootL = W(0.02f, Decor3D.FloorY + Ankle, Z + 0.17f),
            FootR = W(0.04f, Decor3D.FloorY + Ankle, Z - 0.17f),
            HandL = W(0.22f, Decor3D.FloorY + 1.05f, Z + 0.5f),
            HandR = W(0.22f, Decor3D.FloorY + 1.05f, Z - 0.5f),
        };
    }

    static Pose Rowing(float s, Matrix4x4 b, float heading)
    {
        Vector3 W(float x, float y, float z) => b.MultiplyPoint3x4(new Vector3(x, y, z));
        var (sweep, dip) = OarAt(s);
        float ready = Ease(Push - 0.2f, Push + 0.5f, s),
            k = Mathf.InverseLerp(-31, 36, sweep) * Ease(Push + 0.4f, Row, s),
            lean = Mathf.Lerp(-13, 24, k);
        Vector3 Hand(float sx)
        {
            var grip = LockAt(sx) - OarDir(sx, sweep, dip) * Decor3D.Inboard;
            return b.MultiplyPoint3x4(Vector3.Lerp(new Vector3(sx * 0.17f, 0.66f, 0.05f), grip, ready));
        }
        return new Pose
        {
            Hip = W(0, Decor3D.BenchY + 0.13f, Decor3D.BenchZ + 0.02f),
            Yaw = 180 + heading,
            Lean = Mathf.Lerp(4, lean, Ease(Push, Row, s)),
            Nod = Mathf.Lerp(3, -lean * 0.55f, Ease(Push, Row, s)),
            // mira a popa: su izquierda es +x
            FootL = W(0.15f, Decor3D.FloorY + Ankle + 0.05f, -0.28f),
            FootR = W(-0.15f, Decor3D.FloorY + Ankle + 0.05f, -0.28f),
            HandL = Hand(1),
            HandR = Hand(-1),
            ToeL = -24,
            ToeR = -24,
        };
    }

    void Hero(float s, Matrix4x4 b)
    {
        float heading = Heading(Sailed(s));
        Pose p;
        float sit = 0;
        if (s < Aboard)
            p = Walking(s);
        else if (s < Seat)
        {
            float u = Mathf.InverseLerp(Aboard, Seat, s);
            p = Pose.Mix(Walking(Aboard), Standing(b), Ease(0.05f, 0.95f, u), Ease(0, 0.72f, u), Ease(0.3f, 1, u));
            p.Hip.y += 0.2f * Mathf.Sin(u * Mathf.PI);
            p.FootL.y += 0.3f * Mathf.Sin(Mathf.Clamp01(u / 0.72f) * Mathf.PI);
            p.FootR.y += 0.36f * Mathf.Sin(Mathf.Clamp01((u - 0.3f) / 0.7f) * Mathf.PI);
        }
        else
        {
            sit = Mathf.InverseLerp(Seat, Push, s);
            float k = Ease(0.05f, 0.9f, sit);
            p = Pose.Mix(Standing(b), Rowing(s, b, heading), k, Ease(0, 0.6f, sit), Ease(0.35f, 0.95f, sit));
            p.FootL.y += 0.1f * Mathf.Sin(Mathf.Clamp01(sit / 0.6f) * Mathf.PI);
            p.FootR.y += 0.1f * Mathf.Sin(Mathf.Clamp01((sit - 0.35f) / 0.6f) * Mathf.PI);
            p.Hip.y += 0.16f * Mathf.Sin(k * Mathf.PI); // se agacha al final, no de golpe
            sit = k;
        }
        var turn = Quaternion.Euler(0, p.Yaw, 0);
        var body = Matrix4x4.TRS(p.Hip, turn * Quaternion.Euler(p.Lean, 0, 0), Vector3.one * Px);
        var legs = Matrix4x4.TRS(p.Hip, turn, Vector3.one * Px);
        Add(torso, body);
        var neck = body.MultiplyPoint3x4(new Vector3(0, Decor3D.NeckY, 0.2f));
        Add(head, Matrix4x4.TRS(neck, turn * Quaternion.Euler(p.Lean * 0.5f + p.Nod, 0, 0), Vector3.one * Px));
        for (int i = 0; i < 2; i++)
        {
            float sx = i == 0 ? -1 : 1; // la izquierda es -x para quien mira a +z
            Vector3 ankle = i == 0 ? p.FootL : p.FootR,
                hand = i == 0 ? p.HandL : p.HandR,
                fwd = turn * Vector3.forward;
            var hip = legs.MultiplyPoint3x4(new Vector3(2.9f * sx, -0.6f, 0));
            var knee = Bend(
                hip,
                ref ankle,
                Decor3D.ThighLen * Px,
                Decor3D.ShinLen * Px,
                fwd + turn * new Vector3(0.18f * sx, 0.3f * sit, 0)
            );
            Add(thigh, Limb(hip, knee, fwd));
            Add(shin, Limb(knee, ankle, fwd));
            Add(foot, Matrix4x4.TRS(ankle, turn * Quaternion.Euler(i == 0 ? p.ToeL : p.ToeR, 5 * sx, 0), Vector3.one * Px));
            var arm = body.MultiplyPoint3x4(new Vector3(6.4f * sx, 16.3f, 0));
            var elbow = Bend(arm, ref hand, Decor3D.UpperLen * Px, Decor3D.ForeLen * Px, turn * new Vector3(0.55f * sx, -0.8f, -0.6f));
            Add(upper, Limb(arm, elbow, fwd));
            Add(fore, Limb(elbow, hand, fwd));
        }
        Cape(s, p, body, turn, sit);
    }

    static Vector3 Bend(Vector3 a, ref Vector3 to, float l0, float l1, Vector3 pole)
    {
        var d = to - a;
        float len = Mathf.Clamp(d.magnitude, Mathf.Abs(l0 - l1) + 0.02f, l0 + l1 - 0.002f);
        d.Normalize();
        to = a + d * len;
        float along = (l0 * l0 - l1 * l1 + len * len) / (2 * len);
        return a + d * along + Vector3.ProjectOnPlane(pole, d).normalized * Mathf.Sqrt(Mathf.Max(l0 * l0 - along * along, 0));
    }

    static Matrix4x4 Limb(Vector3 a, Vector3 b, Vector3 fwd) // la pieza cuelga de a y llega a b
    {
        var up = (a - b).normalized;
        var f = Vector3.ProjectOnPlane(fwd, up);
        if (f.sqrMagnitude < 0.02f)
            f = Vector3.ProjectOnPlane(Vector3.up, up);
        return Matrix4x4.TRS(a, Quaternion.LookRotation(f, up), Vector3.one * Px);
    }

    // ------------------------------------------------------------------ la capa
    const int CapeU = 30,
        CapeV = 22;

    static void MakeCape()
    {
        int n = (CapeU + 1) * (CapeV + 1);
        capeAt = new Vector3[n];
        capeN = new Vector3[n];
        var col = new Color32[n];
        var kind = new Vector2[n];
        var t = new List<int>();
        for (int i = 0; i <= CapeU; i++)
        for (int j = 0; j <= CapeV; j++)
        {
            int k = i * (CapeV + 1) + j;
            col[k] = Decor3D.CloakColor(j == CapeV || i == 0 || i == CapeU ? 1.25f : 0.95f);
            kind[k] = new Vector2(Decor3D.CloakKind, 0);
            if (i < CapeU && j < CapeV)
                t.AddRange(new[] { k, k + 1, k + CapeV + 2, k, k + CapeV + 2, k + CapeV + 1 });
        }
        cape = new Mesh
        {
            vertices = capeAt,
            normals = capeN,
            colors32 = col,
            uv = new Vector2[n],
            uv2 = kind,
        };
        cape.SetTriangles(t, 0);
        cape.MarkDynamic();
    }

    void Cape(float s, Pose p, Matrix4x4 body, Quaternion turn, float sit)
    {
        const float Length = 38 * Px;
        Vector3 back = turn * Vector3.back,
            side = turn * Vector3.right,
            top = body.MultiplyPoint3x4(new Vector3(0, 17, 0)),
            low = body.MultiplyPoint3x4(new Vector3(0, -2, 0));
        float walk = s < Aboard ? 1 : 1 - Ease(Aboard, Aboard + 1.2f, s),
            trunk = Mathf.Max(top.y - low.y, 0.1f),
            wind = 0.55f + 0.25f * Mathf.Sin(s * 0.7f);
        for (int i = 0; i <= CapeU; i++)
        for (int j = 0; j <= CapeV; j++)
        {
            float u = i / (float)CapeU,
                w = j / (float)CapeV,
                a = Mathf.Lerp(-118, 118, u) * Mathf.Deg2Rad,
                down = w * Length * Mathf.Lerp(1, 0.93f, Mathf.Abs(u * 2 - 1)),
                fold = Mathf.Sin(a * 7 + 0.6f) * 0.02f * w + Mathf.Sin(a * 12 + 2) * 0.008f * w; // los pliegues
            float flap =
                Mathf.Sin(s * 4.6f - w * 4.5f + a * 1.3f) * 0.05f * w * (walk + 0.35f * wind)
                + Mathf.Sin(s * 2.1f - w * 2.6f - a * 2) * 0.03f * w * wind;
            float rx = Mathf.Lerp(7.8f, Mathf.Lerp(10.5f, 9, sit), w) * Px + fold,
                rz = Mathf.Lerp(5.4f, 8.2f, w) * Px + fold,
                trail = (0.3f * walk + 0.05f * wind) * w * w + flap;
            // pegada al tronco hasta la cadera; de ahí, a plomo; sentado, se dobla sobre el banco y cae por detrás
            var spine = Vector3.Lerp(top, low, Mathf.Clamp01(down / trunk));
            float under = Mathf.Max(down - trunk, 0);
            spine.y = top.y - Mathf.Min(down, trunk) - under * (1 - sit);
            float lie = Mathf.Min(under, 0.13f),
                drop = Mathf.Min(Mathf.Max(under - 0.13f, 0), 0.24f);
            spine += back * (sit * (lie * 1.15f + Mathf.Max(under - 0.37f, 0) * 0.9f)) + Vector3.down * (sit * drop);
            capeAt[i * (CapeV + 1) + j] =
                spine + side * (Mathf.Sin(a) * rx) + back * (Mathf.Cos(a) * rz + trail * (0.55f + 0.45f * Mathf.Cos(a)));
        }
        for (int i = 0; i <= CapeU; i++)
        for (int j = 0; j <= CapeV; j++)
        {
            Vector3 At(int x, int y) => capeAt[Mathf.Clamp(x, 0, CapeU) * (CapeV + 1) + Mathf.Clamp(y, 0, CapeV)];
            capeN[i * (CapeV + 1) + j] = Vector3.Cross(At(i, j + 1) - At(i, j - 1), At(i + 1, j) - At(i - 1, j)).normalized;
        }
        cape.vertices = capeAt;
        cape.normals = capeN;
        things.Add((cape, Matrix4x4.identity, 1, false));
    }

    // ------------------------------------------------------------------ la cámara
    // segundo, sitio, giro, inclinación hacia abajo y campo de visión
    static readonly (float t, Vector3 at, float yaw, float down, float fov)[] shots =
    {
        (0, new Vector3(-7.2f, 1.75f, -6.6f), -7, -4.5f, 42),
        (9.5f, new Vector3(-0.9f, 1.8f, -6.1f), -1, -4, 41),
        (17, new Vector3(1.9f, 2, -5.6f), 3, -3, 40),
        (40, new Vector3(2.7f, 2.6f, 1), 5.5f, -2.6f, 38),
        (80, new Vector3(4.5f, 3.6f, 19), 6.5f, -2.6f, 35),
        (130, new Vector3(9, 4.4f, 50), 8, -3, 32),
        (179, new Vector3(15, 5.2f, 86), 9, -3.4f, 31),
    };

    static (Vector3 at, float yaw, float down, float fov) View(float s)
    {
        int n = shots.Length,
            i = 0;
        while (i < n - 2 && s > shots[i + 1].t)
            i++;
        float span = shots[i + 1].t - shots[i].t,
            u = Mathf.Clamp01((s - shots[i].t) / span);
        Vector4 Val(int k) => new Vector4(shots[k].at.x, shots[k].at.y, shots[k].at.z, shots[k].yaw);
        Vector4 Val2(int k) => new Vector4(shots[k].down, shots[k].fov);
        Vector4 Curve(Func<int, Vector4> f)
        {
            Vector4 Slope(int k) => k == 0 || k == n - 1 ? Vector4.zero : (f(k + 1) - f(k - 1)) / (shots[k + 1].t - shots[k - 1].t);
            float u2 = u * u,
                u3 = u2 * u;
            return f(i) * (2 * u3 - 3 * u2 + 1)
                + Slope(i) * (span * (u3 - 2 * u2 + u))
                + f(i + 1) * (3 * u2 - 2 * u3)
                + Slope(i + 1) * (span * (u3 - u2));
        }
        Vector4 a = Curve(Val),
            b = Curve(Val2);
        float sway = 0.25f; // en mano, apenas
        return (
            new Vector3(a.x, a.y + 0.03f * Mathf.Sin(s * 0.6f), a.z),
            a.w + sway * Mathf.Sin(s * 0.37f),
            b.x + sway * 0.6f * Mathf.Sin(s * 0.51f + 1),
            b.y
        );
    }

    // ------------------------------------------------------------------ el dibujo
    void Add(Mesh m, Matrix4x4 at, float unit = Px, bool far = false) => things.Add((m, at, unit, far));

    static readonly Vector4[] lampAt = new Vector4[2],
        lampCol = new Vector4[2],
        dips = new Vector4[8];

    void Place(float s)
    {
        things.Clear();
        var b = BoatAt(s);
        var small = Matrix4x4.Scale(Vector3.one * Px);
        Add(boat, b * small); // de lo más cercano a lo más lejano: lo tapado no se pinta
        var (sweep, dip) = OarAt(s);
        for (int i = 0; i < 2; i++)
        {
            float sx = i == 0 ? -1 : 1;
            var d = OarDir(sx, sweep, dip);
            var up = Vector3.ProjectOnPlane(Vector3.up, d).normalized;
            Add(oar, b * Matrix4x4.TRS(LockAt(sx), Quaternion.LookRotation(Vector3.Cross(d, up), up), Vector3.one * Px));
        }
        // los faroles se mecen
        Vector3 hook = b.MultiplyPoint3x4(Decor3D.Lantern + new Vector3(0, 0.15f, 0)),
            post = new Vector3(-0.44f, Decor3D.DeckY + 2, 0.58f);
        for (int i = 0; i < 2; i++)
        {
            var q = Quaternion.Euler(4 * Mathf.Sin(s * 1.9f + i * 2), 0, 5 * Mathf.Sin(s * 1.5f + i));
            var at = i == 0 ? hook : post;
            Add(lamp, Matrix4x4.TRS(at, q, Vector3.one * Px));
            float beat = 1 + 0.09f * Mathf.Sin(s * 11 + i * 3) * Mathf.Sin(s * 5.3f + i) + 0.05f * Mathf.Sin(s * 23 + i);
            lampAt[i] = at + q * Vector3.down * (6.4f * Px);
            lampCol[i] = new Vector4(1, 0.5f, 0.17f) * ((i == 0 ? 0.95f : 1.5f) * beat);
        }
        Hero(s, b);
        Add(pier, small);
        Add(shore, small);
        Add(castle, Matrix4x4.Translate(Decor3D.Rock), 1, true);

        // las ocho últimas veces que una pala ha entrado en el agua o salido de ella
        int n = Mathf.FloorToInt((s - Row) / Stroke * 2) + 1;
        for (int i = 0; i < 8; i++)
        {
            int k = n - i / 2;
            float when = Row + Stroke * (Mathf.Floor(k / 2f) + ((k & 1) != 0 ? Drive : 0.03f));
            dips[i] = new Vector4(0, 0, -1, 0);
            if (k < 0 || when > s)
                continue;
            var (a, _) = OarAt(when);
            var at = BoatAt(when, true).MultiplyPoint3x4(LockAt(i % 2 == 0 ? -1 : 1) + OarDir(i % 2 == 0 ? -1 : 1, a, 18) * 1.75f);
            dips[i] = new Vector4(at.x, at.z, s - when, 0);
        }
    }

    void DrawAll(int pass, bool far)
    {
        foreach (var (mesh, at, unit, away) in things)
        {
            if (away && !far)
                continue;
            mpb.SetFloat("_EUnit", unit);
            cmd.DrawMesh(mesh, at, mat, 0, pass, mpb);
        }
    }

    /// <summary>Dibuja el segundo s de la escena en to, sin revelar.</summary>
    public void Draw(float s, RenderTexture to)
    {
        Build();
        Place(s);
        int w = to.width,
            h = to.height;
        if (shadow == null)
            shadow = new RenderTexture(2048, 2048, 16, RenderTextureFormat.RFloat)
            {
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp,
            };
        if (mirror == null || mirror.width != w / 2 || mirror.height != h / 2)
        {
            if (mirror != null)
            {
                mirror.Release();
                UnityEngine.Object.Destroy(mirror);
            }
            mirror = new RenderTexture(w / 2, h / 2, 16, RenderTextureFormat.ARGBHalf)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
            };
        }

        var (eye, yaw, down, fov) = View(s);
        var turn = Quaternion.Euler(down, yaw, 0);
        float tall = Mathf.Tan(fov * Mathf.Deg2Rad / 2),
            wide = tall * w / h;
        var view = Matrix4x4.Scale(new Vector3(1, 1, -1)) * Matrix4x4.TRS(eye, turn, Vector3.one).inverse;
        var vp = GL.GetGPUProjectionMatrix(Matrix4x4.Perspective(fov, w / (float)h, 0.2f, 6000), true) * view;

        // la sombra de la luna, alrededor de lo que se mueve
        var boatAt = Along(Sailed(s));
        var focus = Vector3.Lerp(
            new Vector3(Mathf.Lerp(WalkFrom, WalkTo, s / Aboard), 1, 0),
            boatAt + Vector3.up * 0.5f,
            Ease(Aboard - 3, Aboard + 2, s)
        );
        const float Half = 6.5f,
            Deep = 40;
        var look = Matrix4x4.TRS(focus + Moon * (Deep / 2), Quaternion.LookRotation(-Moon), Vector3.one).inverse;
        var light = Matrix4x4.Scale(new Vector3(1 / Half, 1 / Half, 1 / Deep)) * look;

        float clock = Shader.GetGlobalFloat("_FClock"),
            under = Shader.GetGlobalFloat("_FUnder");
        float head = Heading(Sailed(s)) * Mathf.Deg2Rad;
        cmd.Clear();
        cmd.SetGlobalFloat("_FClock", s);
        cmd.SetGlobalVector("_EMoon", Moon);
        cmd.SetGlobalMatrix("_ELight", light);
        cmd.SetGlobalVector("_ERight", turn * Vector3.right * wide);
        cmd.SetGlobalVector("_EUp", turn * Vector3.up * tall);
        cmd.SetGlobalVector("_EFwd", turn * Vector3.forward);
        cmd.SetGlobalVector("_ESize", new Vector4(w, h, Ease(Push, Row + 4, s), 2 * tall / h));
        cmd.SetGlobalVector("_EBoat", new Vector4(boatAt.x, boatAt.z, Mathf.Cos(head), Mathf.Sin(head)));
        cmd.SetGlobalVectorArray("_ELamp", lampAt);
        cmd.SetGlobalVectorArray("_ELampCol", lampCol);
        cmd.SetGlobalVectorArray("_EDip", dips);

        cmd.SetRenderTarget(shadow);
        cmd.ClearRenderTarget(true, true, Color.white);
        DrawAll(3, false);
        cmd.SetGlobalTexture("_EShadow", shadow);

        // el reflejo: lo mismo, del revés
        cmd.SetRenderTarget(mirror);
        cmd.ClearRenderTarget(true, true, Color.clear);
        cmd.SetGlobalMatrix("_EVP", vp * Matrix4x4.Scale(new Vector3(1, -1, 1)));
        cmd.SetGlobalVector("_EEye", eye);
        cmd.SetGlobalFloat("_EFlip", -1);
        DrawAll(1, true);

        cmd.SetRenderTarget(to);
        cmd.ClearRenderTarget(true, true, Color.black);
        cmd.SetGlobalMatrix("_EVP", vp);
        cmd.SetGlobalFloat("_EFlip", 1);
        cmd.SetGlobalTexture("_EMirror", mirror);
        DrawAll(1, true);
        cmd.DrawMesh(sea, Matrix4x4.identity, mat, 0, 2);
        cmd.DrawMesh(screen, Matrix4x4.identity, mat, 0, 0);
        // lo que usa el resto del juego se deja como estaba
        cmd.SetGlobalFloat("_FClock", clock);
        cmd.SetGlobalFloat("_FUnder", under);
        var old = RenderTexture.active;
        Graphics.ExecuteCommandBuffer(cmd);
        RenderTexture.active = old;
    }
}

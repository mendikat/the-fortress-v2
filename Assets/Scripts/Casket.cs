using System.Collections.Generic;
using UnityEngine;

/// <summary>El ataúd en el que se despierta en el nivel 1, con la tapa aparte para poder abrirla, y los brazos del jugador.</summary>
public static partial class Decor3D
{
    /// <summary>Lo abierta que está la tapa del ataúd, en grados.</summary>
    public static float Lid;

    /// <summary>La luz que llega al ataúd y a los brazos: con la tapa cerrada, casi ninguna.</summary>
    public static float Dim = 1;
    public const float CasketTop = 18.6f; // alto de la caja, sin la tapa
    static readonly int IdDim = Shader.PropertyToID("_Dim");

    // la planta, desde la cabecera: x a lo largo, hacia los pies; z hacia la sala
    static readonly (float x, float z)[] plan = { (-36, -8), (-36, 8), (-19, 14), (36, 8.5f), (36, -8.5f), (-19, -14) };
    static readonly Color32 cGlove = C(112, 72, 42),
        cSleeve = C(70, 62, 56);
    static Mesh lid,
        forearm,
        upperArm;
    static readonly Mesh[] hands = new Mesh[9]; // de abierta a cerrada

    /// <summary>La mitad del ancho de la caja a esa distancia del centro.</summary>
    public static float CasketEdge(float x) => x < -19 ? Mathf.Lerp(8, 14, (x + 36) / 17) : Mathf.Lerp(14, 8.5f, (x + 19) / 55);

    /// <summary>Cómo gira la tapa: sobre el canto de atrás, del hombro a los pies.</summary>
    public static Quaternion LidTurn => Quaternion.AngleAxis(-Lid, new Vector3(55, 0, 5.5f).normalized);

    /// <summary>Un punto de la tapa cerrada, donde esté ahora.</summary>
    public static Vector3 OnLid(Vector3 p)
    {
        var hinge = P(-19, CasketTop, -14);
        return hinge + LidTurn * (p - hinge);
    }

    /// <summary>La planta entera a esa altura, mirando hacia arriba o hacia abajo.</summary>
    static void Floor(Kit b, float k, float y, bool up, Color32 col, int kind)
    {
        Vector3 V(int i) => P(plan[i].x * k, y, plan[i].z * k);
        void Face(int i, int j, int m, int n)
        {
            if (Vector3.Cross(V(j) - V(i), V(m) - V(i)).y > 0 == up)
                b.Quad(V(i), V(j), V(m), V(n), col, kind);
            else
                b.Quad(V(n), V(m), V(j), V(i), col, kind);
        }
        Face(0, 1, 2, 5);
        Face(5, 2, 3, 4);
    }

    /// <summary>Tablas de canto por todo el borde, de y0 a y1.</summary>
    static void Rim(Kit b, float k, float y0, float y1, float thick, Color32 col)
    {
        for (int i = 0; i < 6; i++)
        {
            Vector3 p = P(plan[i].x * k, 0, plan[i].z * k),
                q = P(plan[(i + 1) % 6].x * k, 0, plan[(i + 1) % 6].z * k),
                d = (q - p).normalized,
                mid = (p + q) / 2,
                side = P(-d.z, 0, d.x);
            if (Vector3.Dot(side, mid) > 0)
                side = -side; // hacia dentro
            b.Box(
                mid + side * thick / 2 + Vector3.up * (y0 + y1) / 2,
                P((q - p).magnitude, y1 - y0, thick),
                Mul(col, 0.92f + 0.14f * Rnd(i + y0)),
                Wood,
                Quaternion.Euler(0, -Mathf.Atan2(d.z, d.x) * Mathf.Rad2Deg, 0)
            );
        }
    }

    static void Casket(Kit b)
    {
        Rim(b, 1, 0, 9.4f, 1.7f, Mul(cWood, 0.8f));
        Rim(b, 1, 9.4f, CasketTop, 1.7f, Mul(cWood, 0.88f));
        Rim(b, 1.025f, 0, 2.2f, 1.2f, cDark);
        Floor(b, 0.97f, 1.4f, true, cDark, Wood);
        Floor(b, 0.88f, 1.9f, true, Mul(cRed, 0.75f), Cloth);
        b.Ball(P(-28.5f, 2.6f, 0), 4.6f, 1.8f, 7, Mul(cWax, 0.7f), Cloth, 0, 16);
        foreach (int z in new[] { -1, 1 })
        {
            foreach (float x in new[] { -8f, 20f })
            {
                float e = CasketEdge(x);
                b.Box(P(x, 12.6f, z * (e + 0.3f)), P(4.4f, 2.6f, 0.8f), cIron, Iron);
                b.Ring(P(x, 10.4f, z * (e + 1)), Vector3.forward, 2, 0.45f, cIron, Iron, 12);
            }
            b.Box(P(-19, 9.4f, z * 14), P(2.6f, 18, 0.9f), cBlack, Iron);
        }
    }

    static void CasketLid(Kit b)
    {
        float y = CasketTop;
        Floor(b, 1, y, false, Mul(cWood, 0.8f), Wood);
        Rim(b, 1.03f, y, y + 2.2f, 2, Mul(cWood, 0.85f));
        Floor(b, 1.01f, y + 2.1f, true, Mul(cWood, 0.9f), Wood);
        Rim(b, 0.82f, y + 2, y + 3.3f, 1.4f, cWood);
        Floor(b, 0.8f, y + 3.2f, true, cWood, Wood);
        // la cruz
        b.Box(P(2, y + 3.5f, 0), P(36, 0.9f, 2.4f), cGold, Iron);
        b.Box(P(-9, y + 3.5f, 0), P(2.4f, 0.9f, 13), cGold, Iron);
        // por dentro: las juntas de las tablas y dos travesaños
        foreach (float z in new[] { -4.4f, 4.4f })
            b.Block(1, y - 0.1f, z, 66, 0.1f, 0.3f, cInk);
        foreach (float x in new[] { -9f, 22f })
            b.Box(P(x, y - 0.5f, 0), P(2.8f, 1, CasketEdge(x) * 2 - 4.5f), cDark, Wood);
        foreach (var (x, z) in plan)
            b.Ball(P(x * 0.93f, y + 2.3f, z * 0.91f), 0.7f, 0.5f, 0.7f, cIron, Iron, 0, 7);
    }

    /// <summary>Mano izquierda enguantada, desde la muñeca: los dedos hacia z, el dorso hacia y, el pulgar hacia x.</summary>
    static void Hand(Kit b, float curl)
    {
        b.Ball(P(0, -0.15f, 1.8f), 1.45f, 0.7f, 1.9f, cGlove, Plain, 0, 14);
        b.Rod(P(0, 0, -0.5f), P(0, 0, 0.7f), 1.05f, 0.95f, Mul(cGlove, 0.85f), Plain, 14);
        b.Ball(Vector3.zero, 1.08f, 1.05f, 1.08f, Mul(cGlove, 0.85f), Plain, 0, 14); // la muñeca: tapa la junta con la manga en cualquier postura
        var x = new[] { 1.14f, 0.4f, -0.36f, -1.08f };
        var len = new[] { 2.5f, 2.85f, 2.6f, 2f };
        for (int i = 0; i < 4; i++)
        {
            var p = P(x[i], 0.08f, 3.1f - 0.12f * Mathf.Abs(i - 1));
            b.Rod(P(x[i] * 0.6f, 0.1f, 0.5f), p, 0.6f, 0.5f, cGlove, Plain, 10);
            float bend = 4 + i * 2;
            for (int k = 0; k < 3; k++)
            {
                bend +=
                    curl
                    * (
                        k == 0 ? 62
                        : k == 1 ? 78
                        : 48
                    );
                float r = 0.5f - k * 0.05f,
                    a = bend * Mathf.Deg2Rad;
                var q =
                    p
                    + P(x[i] * 0.05f, -Mathf.Sin(a), Mathf.Cos(a))
                        * (
                            len[i]
                            * (
                                k == 0 ? 0.42f
                                : k == 1 ? 0.32f
                                : 0.26f
                            )
                        );
                b.Ball(p, r * 1.06f, r * 1.06f, r * 1.06f, Mul(cGlove, 1.08f), Plain, 0, 10);
                b.Rod(p, q, r, r - 0.04f, cGlove, Plain, 10);
                p = q;
            }
            b.Ball(p, 0.37f, 0.37f, 0.37f, cGlove, Plain, 0, 10);
        }
        Vector3 t0 = P(0.9f, -0.15f, 0.9f),
            t1 = t0 + P(0.72f, -0.2f - curl * 0.5f, 0.68f).normalized * 1.7f,
            t2 = t1 + P(0.3f - curl * 0.5f, -0.2f - curl * 0.6f, 0.9f).normalized * 1.35f;
        b.Rod(t0, t1, 0.66f, 0.52f, cGlove, Plain, 10);
        b.Ball(t1, 0.54f, 0.54f, 0.54f, Mul(cGlove, 1.08f), Plain, 0, 10);
        b.Rod(t1, t2, 0.5f, 0.42f, cGlove, Plain, 10);
        b.Ball(t2, 0.42f, 0.42f, 0.42f, cGlove, Plain, 0, 10);
    }

    const float Bone = 10; // lo que miden el brazo y el antebrazo

    /// <summary>Un trozo de manga a lo largo de z, con sus arrugas.</summary>
    static Mesh Sleeve(float r0, float r1)
    {
        var b = new Kit();
        b.Ball(Vector3.zero, r0, r0, r0, cSleeve, Cloth, 0, 14);
        b.Rod(Vector3.zero, P(0, 0, Bone), r0, r1, cSleeve, Cloth, 16);
        b.Ball(P(0, 0, Bone), r1, r1, r1 * 0.7f, cSleeve, Cloth, 0, 14);
        for (int i = 0; i < 4; i++)
        {
            float k = 0.14f + 0.23f * i + 0.07f * Rnd(i + r0);
            var lean = P((Rnd(i + 3) - 0.5f) * 0.5f, (Rnd(i + 8) - 0.5f) * 0.5f, 1).normalized;
            b.Ring(P(0, 0, k * Bone), lean, Mathf.Lerp(r0, r1, k) - 0.16f, 0.34f, Mul(cSleeve, 0.94f), Cloth, 16);
        }
        return b.Done(0);
    }

    static Mesh Made(System.Action<Kit> model)
    {
        var b = new Kit();
        model(b);
        return b.Done(0);
    }

    static void Piece(Mesh m, Matrix4x4 at, Camera cam)
    {
        MatOf(T.D_CASKET);
        Graphics.DrawMesh(m, at, solid, 0, cam, 0, mpb, false, false);
    }

    static void DrawLid(Matrix4x4 box, Camera cam)
    {
        lid ??= Made(CasketLid);
        Piece(lid, box * Matrix4x4.TRS(OnLid(Vector3.zero), LidTurn, Vector3.one), cam);
    }

    /// <summary>Un brazo del hombro a la muñeca, en las medidas del ataúd. Si no llega, se estira; pole: hacia dónde cae el codo.</summary>
    public static void Arm(
        Matrix4x4 box,
        Camera cam,
        bool right,
        Vector3 shoulder,
        Vector3 wrist,
        Quaternion turn,
        float curl,
        Vector3 pole
    )
    {
        forearm ??= Sleeve(1.9f, 1.3f);
        upperArm ??= Sleeve(2.3f, 1.95f);
        int c = Mathf.RoundToInt(Mathf.Clamp01(curl) * (hands.Length - 1));
        hands[c] ??= Made(b => Hand(b, c / (hands.Length - 1f)));
        var d = wrist - shoulder;
        float len = Mathf.Max(d.magnitude, 0.1f),
            bone = Mathf.Max(Bone, len / 1.96f),
            h = Mathf.Sqrt(Mathf.Max(bone * bone - len * len / 4, 0));
        d /= len;
        var elbow = (shoulder + wrist) / 2 + Vector3.ProjectOnPlane(pole, d).normalized * h;
        mpb.Clear();
        mpb.SetFloat(IdDim, Mathf.Pow(Dim, 0.35f)); // algo más claros que la madera, para que se vean
        var size = new Vector3(1, 1, bone / Bone);
        Piece(upperArm, box * Matrix4x4.TRS(shoulder, Quaternion.LookRotation(elbow - shoulder), size), cam);
        Piece(forearm, box * Matrix4x4.TRS(elbow, Quaternion.LookRotation(wrist - elbow), size), cam);
        Piece(hands[c], box * Matrix4x4.TRS(wrist, turn, new Vector3(right ? -1.2f : 1.2f, 1.2f, 1.2f)), cam);
    }
}

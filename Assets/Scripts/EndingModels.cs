using System;
using UnityEngine;

/// <summary>
/// Los modelos de la escena final: el castillo en su peñón, el muelle, la barca con sus remos y el protagonista por piezas. El castillo
/// y el monte van en metros; lo demás, en píxeles de la tesela (32 por metro), como el resto de la decoración.
/// </summary>
public static partial class Decor3D
{
    const int Ashlar = 11, // sillares
        Hill = 12;

    sealed partial class Kit
    {
        /// <summary>Una superficie curva: at(u, v), con u y v de 0 a 1.</summary>
        public void Sheet(int nu, int nv, Func<float, float, Vector3> at, Func<float, float, Color32> col, int kind, int axis = 0)
        {
            var p = new Vector3[nu + 1, nv + 1];
            for (int i = 0; i <= nu; i++)
            for (int j = 0; j <= nv; j++)
                p[i, j] = at(i / (float)nu, j / (float)nv);
            int first = v.Count;
            for (int i = 0; i <= nu; i++)
            for (int j = 0; j <= nv; j++)
            {
                var a = p[Mathf.Min(i + 1, nu), j] - p[Mathf.Max(i - 1, 0), j];
                var b = p[i, Mathf.Min(j + 1, nv)] - p[i, Mathf.Max(j - 1, 0)];
                Add(p[i, j], Vector3.Cross(b, a).normalized, col(i / (float)nu, j / (float)nv), kind, axis);
            }
            for (int i = 0; i < nu; i++)
            for (int j = 0; j < nv; j++)
            {
                int k = first + i * (nv + 1) + j;
                Tri(k, k + 1, k + nv + 2);
                Tri(k, k + nv + 2, k + nv + 1);
            }
        }
    }

    static Mesh Make(Action<Kit> model)
    {
        var b = new Kit();
        model(b);
        return b.Done(0);
    }

    static readonly Color32 cAshlar = C(150, 148, 150),
        cSlate = C(62, 66, 84),
        cRock = C(112, 110, 112),
        cDeck = C(140, 124, 106),
        cHull = C(150, 92, 50),
        cCloak = C(62, 70, 104),
        cTunic = C(112, 78, 50),
        cBreeches = C(54, 48, 46),
        cBoot = C(58, 38, 26),
        cSkin = C(206, 158, 122),
        cPane = C(255, 176, 84),
        cRope = C(132, 112, 78);

    // ------------------------------------------------------------------ el castillo
    public static readonly Vector3 Rock = new Vector3(-104, 0, 240);
    const float Top = 27; // la altura de la explanada

    static float Heave(float x, float z, float seed) => Mathf.PerlinNoise(x + seed, z + seed * 1.7f) * 2 - 1;

    static float RockHeight(float x, float z)
    {
        float a = Mathf.Atan2(z, x),
            wide = 74 + 9 * Mathf.Sin(a * 3 + 1) + 6 * Mathf.Sin(a * 7 + 2) + 5 * Heave(x * 0.06f, z * 0.06f, 40),
            r = new Vector2(x < 0 ? x * 0.45f : x * 1.08f, z * 1.15f).magnitude / wide;
        float cliff = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(1.02f, 0.66f, r)),
            skirt = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(1.3f, 0.95f, r));
        float ledge = Mathf.Lerp(cliff, Mathf.Round(cliff * 4) / 4, 0.35f); // repisas
        float rough = Heave(x * 0.11f, z * 0.11f, 9) * 3.4f + Heave(x * 0.27f, z * 0.27f, 21) * 1.6f;
        float h =
            Top * ledge + 2.5f * skirt - 4.5f + rough * Mathf.Sin(Mathf.Clamp01(cliff) * Mathf.PI) + rough * 0.35f * skirt * (1 - cliff);
        return Mathf.Lerp(h, Top, Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.62f, 0.5f, r)));
    }

    public static Mesh Castle() =>
        Make(b =>
        {
            b.Sheet(
                230,
                150,
                (u, w) =>
                {
                    float x = Mathf.Lerp(-170, 96, u),
                        z = Mathf.Lerp(-92, 92, w);
                    return P(x, RockHeight(x, z), z);
                },
                (u, w) => C(104, 102, 108),
                Hill
            );
            void Window(float x, float y, float z, float a, float r, float w = 0.9f, float h = 2.1f)
            {
                var q = Quaternion.Euler(0, a, 0);
                var at = P(x, y, z) + q * P(0, 0, r);
                b.Box(at, P(w + 0.7f, h + 0.7f, 0.5f), C(86, 84, 88), Plain, q);
                b.Box(at + q * P(0, 0, 0.12f), P(w, h, 0.5f), cPane, Glow, q);
                b.Box(at + q * P(0, 0, 0.3f), P(0.14f, h, 0.3f), cInk, Plain, q);
            }
            void Merlons(float x, float y, float z, float r, int n)
            {
                for (int k = 0; k < n; k++)
                {
                    float a = (k + 0.5f) * 360f / n;
                    var q = Quaternion.Euler(0, a, 0);
                    b.Box(P(x, y + 0.9f, z) + q * P(0, 0, r), P(r * 3.6f / n, 1.8f, 0.8f), cAshlar, Ashlar, q);
                }
            }
            void Tower(float x, float z, float r, float h, float roof)
            {
                float y = Top - 6;
                b.Lathe(
                    P(x, y, z),
                    cAshlar,
                    Ashlar,
                    36,
                    r * 1.22f,
                    0,
                    r * 1.05f,
                    7,
                    r,
                    9,
                    r,
                    h,
                    r * 1.16f,
                    h + 1.6f,
                    r * 1.2f,
                    h + 1.7f,
                    r * 1.2f,
                    h + 3,
                    r * 1.02f,
                    h + 3,
                    0.1f,
                    h + 2.9f
                );
                for (int k = 0; k < 18; k++) // los canes que aguantan el vuelo
                {
                    var q = Quaternion.Euler(0, k * 20, 0);
                    b.Box(P(x, y + h + 0.4f, z) + q * P(0, 0, r * 1.08f), P(0.5f, 1.3f, 0.8f), Mul(cAshlar, 0.8f), Ashlar, q);
                }
                Merlons(x, y + h + 3, z, r * 1.12f, 12);
                if (roof <= 0)
                    return;
                b.Lathe(P(x, y + h + 3, z), cAshlar, Ashlar, 30, r * 0.86f, 0, r * 0.86f, 3.4f);
                b.Lathe(
                    P(x, y + h + 6, z),
                    cSlate,
                    Ashlar,
                    30,
                    r * 1.14f,
                    -0.5f,
                    r * 0.98f,
                    0.4f,
                    r * 0.6f,
                    roof * 0.38f,
                    r * 0.28f,
                    roof * 0.72f,
                    0.08f,
                    roof
                );
                b.Rod(P(x, y + h + 5 + roof, z), P(x, y + h + 10 + roof, z), 0.14f, 0.05f, cIron, Iron, 6);
                b.Quad(
                    P(x, y + h + 9.6f + roof, z),
                    P(x, y + h + 7.8f + roof, z),
                    P(x - 4, y + h + 8.3f + roof, z - 0.6f),
                    P(x - 4.4f, y + h + 8.8f + roof, z - 0.6f),
                    cRed,
                    Cloth
                );
            }
            void Wall(float x0, float z0, float x1, float z1, float h)
            {
                Vector3 a = P(x0, Top - 6, z0),
                    d = P(x1 - x0, 0, z1 - z0);
                float len = d.magnitude;
                var q = Quaternion.LookRotation(Vector3.Cross(d / len, Vector3.up));
                var mid = a + d / 2;
                b.Box(mid + Vector3.up * h / 2, P(len, h, 2.6f), cAshlar, Ashlar, q);
                b.Box(mid + Vector3.up * (h - 0.3f), P(len, 0.7f, 3.4f), Mul(cAshlar, 0.9f), Ashlar, q);
                int n = Mathf.Max(2, (int)(len / 2.6f));
                for (int k = 0; k < n; k++)
                    foreach (float s in new[] { -1.4f, 1.4f })
                        b.Box(a + d * ((k + 0.5f) / n) + Vector3.up * (h + 0.9f) + q * P(0, 0, s), P(1.4f, 1.9f, 0.6f), cAshlar, Ashlar, q);
            }
            // la muralla, por delante y por detrás
            var ring = new[]
            {
                P(-46, 0, -12),
                P(-26, 0, -25),
                P(2, 0, -29),
                P(27, 0, -19),
                P(39, 0, 4),
                P(20, 0, 26),
                P(-24, 0, 27),
                P(-46, 0, 12),
            };
            for (int i = 0; i < ring.Length; i++)
            {
                var n = ring[(i + 1) % ring.Length];
                Wall(ring[i].x, ring[i].z, n.x, n.z, 17);
            }
            Tower(-46, -12, 5, 27, 12);
            Tower(-26, -25, 4.4f, 24, 0);
            Tower(2, -29, 4.8f, 25, 0);
            Tower(27, -19, 5.4f, 30, 14);
            Tower(39, 4, 4.8f, 26, 12);
            Tower(20, 26, 4.6f, 29, 11);
            Tower(-24, 27, 4.6f, 30, 11);
            // la torre del homenaje, con sus torrecillas y la más alta
            b.Box(P(-6, Top + 13, 2), P(25, 38, 21), cAshlar, Ashlar);
            b.Box(P(-6, Top + 32.4f, 2), P(27, 1.6f, 23), Mul(cAshlar, 0.92f), Ashlar);
            for (int k = 0; k < 9; k++)
                foreach (float z in new[] { -9f, 13 })
                    b.Box(P(-18.3f + k * 3.1f, Top + 34.1f, z), P(1.7f, 2, 0.9f), cAshlar, Ashlar);
            for (int k = 0; k < 7; k++)
                foreach (float x in new[] { -19f, 7 })
                    b.Box(P(x, Top + 34.1f, -7.3f + k * 3.1f), P(0.9f, 2, 1.7f), cAshlar, Ashlar);
            foreach (float x in new[] { -18f, 6 })
                b.Box(P(x, Top + 12, -9), P(3, 36, 3), Mul(cAshlar, 0.95f), Ashlar); // contrafuertes
            Tower(7.5f, -5, 4.6f, 53, 17);
            Tower(-17.5f, 11, 3.6f, 48, 13);
            // la capilla, con su tejado a dos aguas
            b.Box(P(-31, Top + 5, 4), P(10, 12, 17), cAshlar, Ashlar);
            b.Quad(P(-36.6f, Top + 10.6f, -5), P(-31, Top + 18, -5), P(-31, Top + 18, 13), P(-36.6f, Top + 10.6f, 13), cSlate, Ashlar);
            b.Quad(P(-25.4f, Top + 10.6f, -5), P(-31, Top + 18, -5), P(-31, Top + 18, 13), P(-25.4f, Top + 10.6f, 13), cSlate, Ashlar);
            b.Quad(
                P(-36, Top + 10.8f, -4.5f),
                P(-31, Top + 17.6f, -4.5f),
                P(-26, Top + 10.8f, -4.5f),
                P(-31, Top + 10.8f, -4.5f),
                cAshlar,
                Ashlar
            );
            // lumbre en las ventanas
            foreach (var (x, y) in new[] { (-14f, 8f), (-8, 8), (-2, 8), (-14, 18), (-2, 18), (-8, 25), (-14, 25) })
                Window(x, Top + y, -8.5f, 180, 0.1f, 1.1f, 2.6f);
            foreach (var (z, y) in new[] { (4f, 12f), (9, 12), (4, 24) })
                Window(6.5f, Top + y, z, 90, 0.1f, 1.1f, 2.6f);
            Window(7.5f, Top + 41, -5, 170, 4.5f);
            Window(7.5f, Top + 33, -5, 120, 4.5f);
            Window(7.5f, Top + 22, -5, 190, 4.5f);
            Window(-17.5f, Top + 39, 11, 185, 3.5f);
            Window(27, Top + 17, -19, 172, 5.3f);
            Window(27, Top + 8, -19, 130, 5.3f);
            Window(39, Top + 14, 4, 165, 4.7f);
            Window(-46, Top + 14, -12, 160, 4.9f);
            Window(-26, Top + 11, -25, 168, 4.3f);
            Window(2, Top + 12, -29, 172, 4.7f);
            Window(-31, Top + 8, -4.4f, 180, 0.1f, 2.2f, 4);
            // y hogueras en lo alto
            foreach (var at in new[] { P(-26, Top + 22, -25), P(2, Top + 23, -29) })
            {
                b.Lathe(at, cIron, Iron, 10, 0.3f, 0, 0.3f, 1.6f, 1, 2.4f);
                b.Flame(at.x, at.y + 2.2f, at.z, 0.55f);
            }
        });

    // ------------------------------------------------------------------ el muelle
    public const float DeckY = 1;

    public static Mesh Pier() =>
        Make(b =>
        {
            const float M = 32;
            int n = 0;
            for (float x = -27; x < -0.1f; x += 0.225f, n++)
            {
                float a = Rnd(n),
                    c = Rnd(n + 300);
                b.Box(
                    P(x + 0.11f, DeckY - 0.03f + (a - 0.5f) * 0.014f, (c - 0.5f) * 0.1f) * M,
                    P(0.205f, 0.06f, 1.7f + c * 0.08f) * M,
                    Mul(cDeck, 0.72f + a * 0.5f),
                    Wood,
                    Quaternion.Euler((a - 0.5f) * 0.9f, (c - 0.5f) * 1.6f, 0)
                );
                foreach (float z in new[] { -0.62f, 0.62f }) // clavos
                    b.Ball(P(x + 0.11f, DeckY + 0.002f, z) * M, 0.5f, 0.25f, 0.5f, cBlack, Iron, 0, 6);
            }
            foreach (float z in new[] { -0.66f, 0.66f })
                b.Box(P(-13.5f, DeckY - 0.15f, z) * M, P(27, 0.18f, 0.16f) * M, Mul(cDeck, 0.6f), Wood);
            for (int k = 0; k < 11; k++)
            {
                float x = -0.25f - k * 2.5f;
                foreach (float z in new[] { -0.8f, 0.8f })
                {
                    float up =
                        z > 0 && k % 2 == 0 ? 0.55f
                        : z < 0 && k == 0 ? 0.5f
                        : -0.02f;
                    b.Rod(
                        P(x + 0.04f, -2, z * 1.08f) * M,
                        P(x, DeckY + up, z * 1.08f) * M,
                        4,
                        3.5f,
                        Mul(cDeck, 0.62f + Rnd(k + z) * 0.25f),
                        Wood,
                        14
                    );
                    if (up > 0) // soga enroscada
                        for (int j = 0; j < 3; j++)
                            b.Hoop(P(x, DeckY + up - 0.2f + j * 0.045f, z * 1.08f) * M, 4.1f, 4.1f, 0.75f, cRope, Cloth);
                }
                b.Box(P(x, DeckY - 0.3f, 0) * M, P(0.13f, 0.16f, 1.9f) * M, Mul(cDeck, 0.5f), Wood);
                b.Rod(P(x, 0.05f, -0.84f) * M, P(x, DeckY - 0.3f, 0.84f) * M, 1.5f, 1.5f, Mul(cDeck, 0.5f), Wood, 8);
                if (k < 10)
                    b.Rod(P(x, DeckY - 0.2f, -0.92f) * M, P(x - 2.5f, 0.1f, -0.92f) * M, 1.5f, 1.5f, Mul(cDeck, 0.52f), Wood, 8);
            }
            // sogas entre los postes de atrás
            for (int k = 0; k < 10; k += 2)
            {
                float x = -0.25f - k * 2.5f;
                b.Tube(
                    cRope,
                    Cloth,
                    0.7f,
                    0.7f,
                    P(x, DeckY + 0.42f, 0.86f) * M,
                    P(x - 1.3f, DeckY + 0.2f, 0.87f) * M,
                    P(x - 2.5f, DeckY + 0.13f, 0.87f) * M,
                    P(x - 3.7f, DeckY + 0.2f, 0.87f) * M,
                    P(x - 5, DeckY + 0.42f, 0.86f) * M
                );
            }
            // el poste del farol
            var post = P(-0.75f, DeckY, 0.72f) * M;
            b.Rod(post, post + P(0, 66, 0), 2, 1.5f, Mul(cDeck, 0.55f), Wood, 10);
            b.Tube(cBlack, Iron, 0.7f, 0.5f, post + P(0, 62, 0), post + P(4, 67, -2), post + P(9, 67, -4), post + P(10, 64, -4.5f));
            // un barril, unas cajas y un rollo de cuerda
            b.Lathe(P(-3.1f, DeckY, 0.5f) * M, cWood, Wood, 20, 7.4f, 0, 9, 7, 9.5f, 12, 9, 17, 7.4f, 24, 6.6f, 24, 6.6f, 23, 0.1f, 23);
            foreach (float y in new[] { 3.5f, 8, 16, 20.5f })
                b.Hoop(
                    P(-3.1f * M, DeckY * M + y, 0.5f * M),
                    y is > 5 and < 18 ? 9.3f : 8.4f,
                    y is > 5 and < 18 ? 9.3f : 8.4f,
                    0.55f,
                    cIron,
                    Iron
                );
            b.Box(P(-7.4f, DeckY + 0.27f, 0.48f) * M, P(18, 17, 16), cWood, Wood, Quaternion.Euler(0, 9, 0));
            b.Box(P(-7.3f, DeckY + 0.72f, 0.5f) * M, P(13, 11, 12), cDark, Wood, Quaternion.Euler(0, -14, 0));
            for (int j = 0; j < 5; j++)
                b.Hoop(P(-1.75f * M, DeckY * M + 0.8f + j * 1.3f, 0.52f * M), 6.4f - j * 0.25f, 6.4f - j * 0.25f, 0.85f, cRope, Cloth);
        });

    /// <summary>La orilla de la que sale el muelle y las rocas de alrededor.</summary>
    public static Mesh Shore() =>
        Make(b =>
        {
            const float M = 32;
            b.Sheet(
                70,
                70,
                (u, w) =>
                {
                    float x = Mathf.Lerp(-46, -9, u),
                        z = Mathf.Lerp(-9, 52, w),
                        edge = -15 - Mathf.Max(z, 0) * 0.16f + 2.4f * Heave(x * 0.1f, z * 0.2f, 3) + 1.2f * Heave(x * 0.5f, z * 0.5f, 8);
                    float h = Mathf.Clamp((edge - x) * 0.34f, -2, 5.5f);
                    float path = Mathf.SmoothStep(0, 1, (Mathf.Abs(z) - 1.4f) / 2.5f);
                    h += Mathf.Clamp01(h + 1) * (Heave(x * 0.35f, z * 0.35f, 5) * 0.9f + Heave(x * 0.9f, z * 0.9f, 15) * 0.4f);
                    return P(x, Mathf.Lerp(Mathf.Min(h, 0.8f), h, path), z) * M;
                },
                (u, w) => cRock,
                Stone
            );
            for (int k = 0; k < 46; k++)
            {
                float x = -12.5f - Rnd(k) * 9,
                    z = Rnd(k + 50) < 0.35f ? -1.8f - Rnd(k + 90) * 3 : 2 + Rnd(k + 90) * 24,
                    r = 0.25f + Rnd(k + 130) * Rnd(k + 170) * 1.5f;
                x -= Mathf.Max(z, 0) * 0.14f;
                b.Ball(
                    P(x, r * 0.1f, z) * M,
                    r * M,
                    r * M * (0.55f + 0.4f * Rnd(k + 7)),
                    r * M * (0.7f + 0.4f * Rnd(k + 8)),
                    Mul(cRock, 0.7f + 0.4f * Rnd(k + 9)),
                    Stone,
                    0.35f,
                    14,
                    k
                );
            }
        });

    // ------------------------------------------------------------------ la barca: la proa hacia +z, el agua a la altura 0
    public static readonly Vector3 Lock = new Vector3(0.74f, 0.6f, -0.05f), // el tolete
        Lantern = new Vector3(-0.42f, 1.2f, -1.72f);
    public const float BenchZ = 0.42f,
        BenchY = 0.38f,
        FloorY = 0.1f;

    static float Beam(float s) =>
        0.75f
        * (
            s < 0.45f
                ? Mathf.Lerp(0.78f, 1, Mathf.SmoothStep(0, 1, s / 0.45f))
                : Mathf.Pow(Mathf.Max(1 - Mathf.Pow((s - 0.45f) / 0.55f, 2.2f), 0), 0.8f)
        );

    static float Keel(float s) => -0.2f + 0.62f * Mathf.Pow(Mathf.Clamp01((s - 0.62f) / 0.38f), 2.4f);

    static float Sheer(float s) => 0.47f + 0.46f * s * s * s + 0.07f * (1 - s) * (1 - s);

    static Vector3 Hull(float s, float u, float inside)
    {
        float a = u * Mathf.PI / 2,
            k = Keel(s) + inside * 0.8f;
        return P(
            Mathf.Max(Beam(s) * Mathf.Pow(Mathf.Sin(a), 0.72f) - inside, 0),
            k + (Sheer(s) - k) * (1 - Mathf.Pow(Mathf.Max(Mathf.Cos(a), 0), 0.9f)),
            Mathf.Lerp(-1.9f, 2.25f, s) + 0.22f * u * Mathf.SmoothStep(0, 1, (s - 0.8f) / 0.2f) - 0.1f * u * Mathf.Clamp01(1 - s * 6)
        );
    }

    static float AtHeight(float s, float y, float inside) // en qué punto del costado se está a esa altura
    {
        float k = Keel(s) + inside * 0.8f,
            q = Mathf.Clamp01((y - k) / (Sheer(s) - k));
        return Mathf.Acos(Mathf.Pow(1 - q, 1 / 0.9f)) * 2 / Mathf.PI;
    }

    public static Mesh Boat() =>
        Make(b =>
        {
            const float M = 32;
            const int Strakes = 7;
            foreach (int sx in new[] { -1, 1 })
            {
                Vector3 Side(Vector3 p) => P(p.x * sx, p.y, p.z) * M;
                for (int k = 0; k < Strakes; k++) // tablas a tingladillo: cada una monta sobre la de abajo
                {
                    float u0 = k / (float)Strakes,
                        u1 = (k + 1) / (float)Strakes;
                    var c = Mul(cHull, 0.68f + 0.3f * Rnd(k * 3 + sx + 5));
                    b.Sheet(
                        44,
                        2,
                        (s, w) =>
                        {
                            var p = Hull(s, Mathf.Lerp(u0, u1, w), 0);
                            return Side(p + P(0.02f * (1 - w), -0.008f * (1 - w), 0));
                        },
                        (s, w) => Mul(c, w < 0.1f ? 0.55f : 1),
                        Wood,
                        2
                    );
                    b.Sheet(
                        44,
                        2,
                        (s, w) => Side(Hull(s, Mathf.Lerp(u0, u1, w), 0.03f + 0.006f * w)),
                        (s, w) => Mul(c, w < 0.1f ? 0.5f : 0.85f),
                        Wood,
                        2
                    );
                }
                var rail = new Vector3[12]; // la regala
                for (int i = 0; i < 12; i++)
                    rail[i] = Side(Hull(i / 11f * 0.995f, 1, 0.012f));
                b.Tube(Mul(cHull, 1.1f), Wood, 1.35f, 1.1f, rail);
                for (int k = 0; k < 9; k++) // las cuadernas
                {
                    float s = 0.06f + k * 0.1f;
                    var rib = new Vector3[6];
                    for (int i = 0; i < 6; i++)
                        rib[i] = Side(Hull(s, Mathf.Lerp(0.3f, 0.97f, i / 5f), 0.045f));
                    b.Tube(Mul(cHull, 0.6f), Wood, 0.9f, 0.8f, rib);
                }
                var at = P(Lock.x * sx, Lock.y, Lock.z) * M;
                b.Box(at + P(-0.8f * sx, -3, 0), P(2.4f, 2, 9), Mul(cHull, 0.7f), Wood);
                foreach (float z in new[] { -1.5f, 1.5f })
                    b.Rod(at + P(0, -2.4f, z), at + P(0, 2, z), 0.5f, 0.42f, cIron, Iron, 8);
            }
            // el espejo de popa
            b.Sheet(
                12,
                10,
                (x, w) =>
                {
                    var p = Hull(0, w, 0);
                    return P(p.x * (x * 2 - 1), p.y, p.z + 0.01f) * M;
                },
                (x, w) => Mul(cHull, 0.62f + 0.16f * (Mathf.FloorToInt(w * 5) % 2)),
                Wood
            );
            b.Tube(
                Mul(cHull, 1.1f),
                Wood,
                1.3f,
                1.3f,
                Hull(0, 1, 0) * M,
                P(0, Sheer(0) + 0.05f, -2.02f) * M,
                Vector3.Scale(Hull(0, 1, 0), P(-1, 1, 1)) * M
            );
            // la quilla y la roda
            var stem = new Vector3[9];
            for (int i = 0; i < 9; i++)
                stem[i] =
                    i < 6
                        ? P(0, Keel(i / 5f) - 0.02f, Mathf.Lerp(-1.9f, 2.25f, i / 5f)) * M
                        : Hull(1, (i - 5) / 3f, 0) * M + P(0, i == 8 ? 4 : 0, 0.5f);
            b.Tube(Mul(cHull, 0.55f), Wood, 1.5f, 1.3f, stem);
            // el suelo, de tablas
            for (int k = 0; k < 6; k++)
            {
                float v0 = k / 6f + 0.008f,
                    v1 = (k + 1) / 6f - 0.008f;
                var c = Mul(cHull, 0.6f + 0.25f * Rnd(k + 20));
                b.Sheet(
                    24,
                    1,
                    (s, w) =>
                    {
                        float t = Mathf.Lerp(0.01f, 0.86f, s);
                        float half = Hull(t, AtHeight(t, FloorY, 0.03f), 0.03f).x;
                        return P(half * (Mathf.Lerp(v0, v1, w) * 2 - 1), FloorY, Mathf.Lerp(-1.9f, 2.25f, t)) * M;
                    },
                    (s, w) => c,
                    Wood,
                    2
                );
            }
            foreach (var (z, y, d) in new[] { (BenchZ, BenchY, 0.28f), (-1.45f, 0.36f, 0.34f), (1.35f, 0.42f, 0.22f) })
            {
                float s = Mathf.InverseLerp(-1.9f, 2.25f, z),
                    half = Hull(s, AtHeight(s, y, 0.03f), 0.03f).x;
                b.Box(P(0, y - 0.022f, z) * M, P(half * 2, 0.045f, d) * M, Mul(cHull, 0.95f), Wood);
            }
            b.Box(P(0, FloorY + 0.07f, -0.42f) * M, P(0.9f, 0.1f, 0.07f) * M, Mul(cHull, 0.6f), Wood); // donde apoya los pies
            // el palo del farol, a popa
            var pole = P(Lantern.x, 0.2f, -1.84f) * M;
            b.Rod(pole, pole + P(0, 36, 0), 0.75f, 0.6f, cDark, Wood, 8);
            b.Tube(cBlack, Iron, 0.45f, 0.35f, pole + P(0, 35, 0), pole + P(0, 38.4f, 1), pole + P(0, 38.4f, 3.4f), pole + P(0, 37, 3.8f));
            // un hatillo y una manta a proa
            b.Ball(P(0.12f, 0.26f, 1.02f) * M, 7, 5.4f, 6, C(150, 120, 84), Cloth, 0, 18);
            b.Lathe(P(0.12f, 0.4f, 1.02f) * M, C(150, 120, 84), Cloth, 12, 2.4f, 0, 1.2f, 1.4f, 2.6f, 3.6f);
            b.Rod(P(-0.34f, 0.2f, 0.95f) * M, P(-0.18f, 0.2f, 1.4f) * M, 3.4f, 3.4f, C(104, 42, 40), Cloth, 16);
            for (int j = 0; j < 4; j++)
                b.Hoop(P(0, 0.45f, 1.36f) * M + P(0, j, 0), 4.4f - j * 0.3f, 3.4f - j * 0.3f, 0.6f, cRope, Cloth);
        });

    public const float Inboard = 0.64f;

    /// <summary>Un remo desde el tolete: el puño hacia -x y la pala hacia +x.</summary>
    public static Mesh Oar() =>
        Make(b =>
        {
            const float M = 32;
            b.Rod(P(-Inboard, 0, 0) * M, P(1.5f, 0, 0) * M, 0.95f, 0.72f, C(176, 128, 78), Wood, 12);
            b.Rod(P(-Inboard - 0.07f, 0, 0) * M, P(-Inboard + 0.1f, 0, 0) * M, 0.72f, 0.72f, cDark, Cloth, 10);
            b.Rod(P(-0.07f, 0, 0) * M, P(0.07f, 0, 0) * M, 1.3f, 1.3f, cDark, Cloth, 12);
            b.Sheet(
                16,
                12,
                (u, w) =>
                {
                    float a = w * Mathf.PI * 2,
                        h =
                            0.082f
                            * Mathf.Sqrt(Mathf.Clamp01(u * 5 + 0.08f))
                            * (u > 0.94f ? Mathf.Sqrt(Mathf.Max(1 - Mathf.Pow((u - 0.94f) / 0.06f, 2), 0)) : 1);
                    return P(1.44f + 0.62f * u, Mathf.Sin(a) * h, Mathf.Cos(a) * 0.014f - 0.02f * u) * M;
                },
                (u, w) => u > 0.78f ? C(150, 40, 34) : C(182, 136, 84),
                Wood
            );
        });

    /// <summary>Un farol que cuelga de su anilla, en el origen.</summary>
    public static Mesh Lamp() =>
        Make(b =>
        {
            b.Hoop(P(0, -0.9f, 0), 0.9f, 0, 0.18f, cBlack, Iron, true);
            b.Lathe(P(0, -4, 0), cBlack, Iron, 6, 3, 0, 2.2f, 0.9f, 0.9f, 2, 0.3f, 2.4f);
            b.Lathe(P(0, -10.6f, 0), cBlack, Iron, 6, 0.1f, 0, 2.8f, 0, 2.8f, 0.8f, 2.2f, 1);
            for (int k = 0; k < 6; k++)
            {
                float a = k * Mathf.PI / 3;
                b.Rod(
                    P(Mathf.Cos(a) * 2.5f, -10, Mathf.Sin(a) * 2.5f),
                    P(Mathf.Cos(a) * 2.5f, -4, Mathf.Sin(a) * 2.5f),
                    0.22f,
                    0.22f,
                    cBlack,
                    Iron,
                    6
                );
            }
            b.Rod(P(0, -9.6f, 0), P(0, -8.2f, 0), 0.9f, 0.8f, cWax, Plain, 10);
            b.Flame(0, -8.3f, 0, 0.62f);
        });

    // ------------------------------------------------------------------ el protagonista, por piezas: cada una cuelga de su articulación
    public const float ThighLen = 14,
        ShinLen = 14,
        UpperLen = 10,
        ForeLen = 10.5f,
        NeckY = 19.5f;

    public static Mesh HeroTorso() => // desde la cadera
        Make(b =>
        {
            b.Loft(
                cBreeches,
                Cloth,
                24,
                2.3f,
                P(0, -3.4f, 0),
                P(4.4f, 0, 3.2f),
                P(0, 0, 0),
                P(5.6f, 0, 4.2f),
                P(0, 3, 0),
                P(5.3f, 0, 3.9f)
            );
            b.Loft( // la túnica, con su vuelo
                cTunic,
                Cloth,
                28,
                2.2f,
                P(0, -6, 0.1f),
                P(6.8f, 0, 5.3f),
                P(0, -1, 0),
                P(6.1f, 0, 4.7f),
                P(0, 3.2f, 0),
                P(5.2f, 0, 3.9f),
                P(0, 9, 0.2f),
                P(6.2f, 0, 4.5f),
                P(0, 14, 0.1f),
                P(6.9f, 0, 4.5f),
                P(0, 17.4f, 0),
                P(5.6f, 0, 3.6f),
                P(0, 19.6f, 0.3f),
                P(2.4f, 0, 2.4f)
            );
            b.Loft(cBoot, Plain, 28, 2.2f, P(0, 2.2f, 0), P(5.6f, 0, 4.3f), P(0, 4.2f, 0), P(5.6f, 0, 4.3f));
            b.Box(P(0, 3.2f, 4.4f), P(2.4f, 2.2f, 0.7f), cTrim, Steel);
            b.Box(P(5.2f, 0.6f, 1.6f), P(1.8f, 4, 3), cBoot, Plain); // la bolsa
            b.Tube(cBoot, Plain, 0.5f, 0.5f, P(5.4f, 16, 2.6f), P(1.5f, 11, 4.9f), P(-3, 6, 4.5f), P(-5.4f, 3, 2));
            b.Loft( // la esclavina
                Mul(cCloak, 1.1f),
                Cloth,
                36,
                2,
                P(0, 12, -0.3f),
                P(9.2f, 0, 6.3f),
                P(0, 14.4f, -0.2f),
                P(8.7f, 0, 5.9f),
                P(0, 17.2f, -0.1f),
                P(7.3f, 0, 5.1f),
                P(0, 19.4f, 0),
                P(4.4f, 0, 4),
                P(0, 20.8f, 0),
                P(3.2f, 0, 3.3f)
            );
            b.Ball(P(0, 17.4f, 5), 0.95f, 0.95f, 0.5f, cTrim, Steel, 0, 12); // el broche
        });

    public static Mesh HeroHead() => // desde el cuello
        Make(b =>
        {
            b.Rod(P(0, -1, 0), P(0, 2, 0.2f), 1.9f, 1.8f, cSkin, Plain, 14);
            b.Ball(P(0, 4.9f, 0.6f), 2.75f, 3.5f, 3.05f, cSkin, Plain, 0, 24);
            b.Ball(P(0, 2.9f, 1.5f), 2, 1.6f, 1.9f, cSkin, Plain, 0, 18); // la mandíbula
            b.Ball(P(0, 2.5f, 1.9f), 2.15f, 1.7f, 1.95f, C(70, 46, 30), Cloth, 0, 18); // la barba
            b.Ball(P(0, 3.75f, 3.5f), 1.25f, 0.4f, 0.5f, C(66, 42, 28), Cloth, 0, 10);
            b.Tube(cSkin, Plain, 0.36f, 0.6f, P(0, 5.8f, 3.5f), P(0, 5, 3.95f), P(0, 4.35f, 4.05f)); // la nariz
            foreach (int sx in new[] { -1, 1 })
            {
                b.Ball(P(sx * 1.12f, 5.5f, 3.15f), 0.55f, 0.34f, 0.4f, C(236, 230, 220), Plain, 0, 10);
                b.Ball(P(sx * 1.1f, 5.5f, 3.42f), 0.25f, 0.27f, 0.2f, cInk, Steel, 0, 8);
                b.Box(P(sx * 1.2f, 6.25f, 3.3f), P(1.3f, 0.3f, 0.5f), C(58, 38, 26), Cloth, Quaternion.Euler(0, sx * 16, -sx * 5));
            }
            b.Ball(P(0, 6.6f, 0.2f), 3, 2.5f, 3.1f, C(66, 44, 30), Cloth, 0, 20); // el pelo
            // la capucha: una concha abierta por delante, con pico atrás
            Vector3 Hood(float u, float w, float grow)
            {
                float a = Mathf.Lerp(-142, 142, u) * Mathf.Deg2Rad, // 0, detrás
                    t = Mathf.Lerp(-0.62f, 1, w) * Mathf.PI / 2,
                    r = Mathf.Pow(Mathf.Max(Mathf.Cos(t), 0), 0.8f),
                    back = Mathf.Max(Mathf.Cos(a), 0);
                var p = P(Mathf.Sin(a) * 4.1f * r, 5 + Mathf.Sin(t) * 4.7f, 0.3f - Mathf.Cos(a) * 4.5f * r);
                p += P(0, 0.5f * Mathf.Clamp01(w) * back, -1.6f * back * r * Mathf.Clamp01(w * 1.3f)); // el pico
                p.z += 1.2f * Mathf.Clamp01(w * 1.5f - 0.5f); // se asoma sobre la frente
                return p * grow;
            }
            b.Sheet(40, 22, (u, w) => Hood(u, w, 1), (u, w) => cCloak, Cloth);
            b.Sheet(40, 22, (u, w) => Hood(u, w, 0.955f), (u, w) => Mul(cCloak, 0.5f), Cloth);
            foreach (float u in new[] { 0f, 1 }) // el ribete
            {
                var p = new Vector3[10];
                for (int i = 0; i < 10; i++)
                    p[i] = Hood(u, i / 9f, 0.98f);
                b.Tube(Mul(cCloak, 1.2f), Cloth, 0.34f, 0.34f, p);
            }
        });

    public static Mesh HeroThigh() =>
        Make(b =>
            b.Loft(
                cBreeches,
                Cloth,
                18,
                2,
                P(0, -ThighLen - 0.6f, 0.2f),
                P(2.1f, 0, 2.3f),
                P(0, -ThighLen * 0.6f, 0.1f),
                P(2.7f, 0, 2.9f),
                P(0, -3, 0),
                P(3.2f, 0, 3.5f),
                P(0, 1.2f, 0),
                P(2.8f, 0, 3.2f),
                P(0, 3, 0),
                P(1, 0, 1.4f)
            )
        );

    public static Mesh HeroShin() =>
        Make(b =>
        {
            b.Ball(P(0, 0, 0.2f), 2.25f, 2.3f, 2.5f, cBreeches, Cloth, 0, 16);
            b.Loft(cBreeches, Cloth, 16, 2, P(0, -6, -0.1f), P(2.3f, 0, 2.5f), P(0, 0, 0.1f), P(2.15f, 0, 2.35f));
            b.Loft(
                cBoot,
                Plain,
                18,
                2,
                P(0, -ShinLen - 0.5f, 0),
                P(1.8f, 0, 2),
                P(0, -9, -0.3f),
                P(2.3f, 0, 2.5f),
                P(0, -5, -0.2f),
                P(2.75f, 0, 2.95f)
            );
            b.Hoop(P(0, -5, -0.2f), 2.8f, 3, 0.4f, Mul(cBoot, 1.4f), Plain);
        });

    public static Mesh HeroFoot() => // desde el tobillo; la suela, 2,6 más abajo
        Make(b =>
        {
            b.Ball(P(0, -0.9f, -0.2f), 1.9f, 1.8f, 2.2f, cBoot, Plain, 0, 14);
            b.Ball(P(0, -1.3f, 2.4f), 1.95f, 1.35f, 3.6f, cBoot, Plain, 0, 16);
            b.Box(P(0, -2.35f, 1.6f), P(3.5f, 0.5f, 8), Mul(cBoot, 0.5f), Plain);
        });

    public static Mesh HeroUpper() =>
        Make(b =>
            b.Loft(
                cTunic,
                Cloth,
                16,
                2,
                P(0, -UpperLen - 0.4f, 0),
                P(1.75f, 0, 1.85f),
                P(0, -5, 0),
                P(2.1f, 0, 2.3f),
                P(0, 0, 0),
                P(2.4f, 0, 2.7f),
                P(0, 2, 0),
                P(1.2f, 0, 1.4f)
            )
        );

    public static Mesh HeroFore() => // con la mano cerrada en la punta
        Make(b =>
        {
            b.Ball(P(0, 0, 0), 1.85f, 1.8f, 1.95f, cTunic, Cloth, 0, 14);
            b.Loft(cTunic, Cloth, 16, 2, P(0, -5, 0), P(1.7f, 0, 1.75f), P(0, 0, 0), P(1.75f, 0, 1.85f));
            b.Loft(cBoot, Plain, 16, 2, P(0, -8.8f, 0), P(1.3f, 0, 1.4f), P(0, -4, 0), P(1.9f, 0, 1.95f)); // el brazal
            b.Ball(P(0, -ForeLen + 0.1f, 0.1f), 1.25f, 1.45f, 1.4f, cSkin, Plain, 0, 14);
            for (int f = 0; f < 4; f++)
                b.Tube(
                    cSkin,
                    Plain,
                    0.42f,
                    0.34f,
                    P(-0.95f + f * 0.62f, -ForeLen - 0.7f, -0.6f),
                    P(-0.95f + f * 0.62f, -ForeLen - 1.5f, 0.5f),
                    P(-0.95f + f * 0.6f, -ForeLen - 0.7f, 1.35f)
                );
            b.Tube(cSkin, Plain, 0.46f, 0.36f, P(1.1f, -ForeLen + 0.6f, 0.4f), P(1.4f, -ForeLen - 0.5f, 1.1f), P(0.6f, -ForeLen - 1, 1.6f));
        });

    public static Color32 CloakColor(float shade) => Mul(cCloak, shade);

    public const int CloakKind = Cloth;
}

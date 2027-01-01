using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// El Señor de la Fortaleza, modelado entero: armadura negra por placas con filos de oro, yelmo de cuernos y corona, brasas en los
/// ojos y en el pecho, una capa que cuelga y se mece de verdad y el cañón de dos bocas. Lo mueve el esqueleto de Agony, también al
/// morir. Medido, como todos los cuerpos, en píxeles de la tesela: 80 de alto, z hacia donde mira.
/// </summary>
public static partial class Decor3D
{
    const int Ember = 9, // luce con luz propia
        Steel = 10; // placa pulida

    static readonly Color32 cPlate = C(58, 58, 70),
        cPlateDark = C(36, 36, 44),
        cMail = C(52, 52, 58),
        cTrim = C(164, 116, 42),
        cEmber = C(255, 46, 14),
        cHorn = C(196, 180, 146),
        cFur = C(74, 62, 54);

    /// <summary>Piezas pegadas cada una a su hueso.</summary>
    sealed class Rigged
    {
        public readonly Kit Kit = new Kit();
        readonly List<Vector4> who = new List<Vector4>(),
            much = new List<Vector4>();

        public void On(int a, int b = 0, float k = 0) // k: cuánto tira el segundo
        {
            while (who.Count < Kit.Count)
            {
                who.Add(new Vector4(a, b, 0, 0));
                much.Add(new Vector4(1 - k, k, 0, 0));
            }
        }

        public Mesh Done()
        {
            var m = Kit.Done(80);
            m.SetUVs(2, who);
            m.SetUVs(3, much);
            m.bounds = new Bounds(new Vector3(0, 30, 0), Vector3.one * 220);
            return m;
        }
    }

    // ------------------------------------------------------------------ el cuerpo
    static Mesh LordBody()
    {
        var r = new Rigged();
        var b = r.Kit;
        const float back = Mathf.PI;

        // la cadera: cota de malla, cinto con una calavera y faldar de placas
        b.Loft(cMail, Iron, 28, 2, P(0, 27, 1), P(7, 0, 5), P(0, 31, 1), P(8.6f, 0, 6.2f), P(0, 39, 1), P(8.4f, 0, 6.4f));
        b.Loft(C(44, 30, 20), Cloth, 28, 2, P(0, 36.5f, 1), P(9, 0, 7), P(0, 40, 1), P(9, 0, 7));
        foreach (float y in new[] { 36.4f, 40.1f })
            b.Hoop(P(0, y, 1), 9.1f, 7.1f, 0.55f, cTrim, Steel);
        b.Ball(P(0, 38.2f, 8), 3.5f, 3.2f, 1.2f, cTrim, Steel, 0, 20);
        b.Skull(0, 35.6f, 7.4f, 0.55f);
        r.On(Agony.Pelvis);
        for (int i = 0; i < 2; i++)
        {
            float sx = i == 0 ? 1 : -1;
            // delante, a un lado y detrás: tres lamas que se montan
            foreach (var (a, half) in new[] { (0.62f, 0.42f), (1.57f, 0.5f), (back - 0.62f, 0.42f) })
                for (int k = 0; k < 3; k++)
                {
                    float y = 37 - k * 4.2f,
                        o = k * 0.75f;
                    b.Lame(P(0, y, 1), 9.2f + o, 7.4f + o, 10.2f + o, 8.5f + o, 5, a * sx, half * (1 - k * 0.08f), cPlate, cTrim);
                    r.On(Agony.Pelvis, Agony.Thigh + i * 2, 0.25f + k * 0.17f);
                }
        }
        // el paño de delante, rojo, entre las placas
        b.Quad(P(3.2f, 37, 8.6f), P(-3.2f, 37, 8.6f), P(-3.6f, 23, 10.2f), P(3.6f, 23, 10.2f), C(122, 16, 20), Cloth);
        b.Quad(P(3.6f, 23, 10.2f), P(-3.6f, 23, 10.2f), P(-1.4f, 17, 10.6f), P(1.4f, 17, 10.6f), C(104, 12, 16), Cloth);
        b.Rod(P(3.4f, 23.4f, 10.4f), P(-3.4f, 23.4f, 10.4f), 0.35f, 0.35f, cTrim, Steel, 6);
        r.On(Agony.Pelvis);

        // el vientre, de lamas; el peto, con quilla; y la gola
        for (int k = 0; k < 4; k++)
        {
            float y = 38.5f + k * 2.3f,
                w = 8.2f + k * 0.45f;
            b.Loft(
                k % 2 == 0 ? cPlate : cPlateDark,
                Steel,
                32,
                2.2f,
                P(0, y, 1),
                P(w + 0.7f, 0, 6.5f + k * 0.3f),
                P(0, y + 1.9f, 1),
                P(w + 0.5f, 0, 6.4f + k * 0.3f),
                P(0, y + 2.9f, 1),
                P(w - 0.3f, 0, 5.8f + k * 0.3f)
            );
        }
        b.Loft(
            cPlate,
            Steel,
            44,
            2.5f,
            P(0, 45.5f, 1),
            P(9.4f, 0, 7.2f),
            P(0, 46.8f, 1.2f),
            P(10.4f, 0, 8.1f),
            P(0, 51, 1.4f),
            P(12, 0, 9),
            P(0, 55, 1.2f),
            P(12.2f, 0, 8.6f),
            P(0, 58, 0.8f),
            P(10, 0, 7.2f),
            P(0, 60, 0.6f),
            P(6.6f, 0, 5.8f)
        );
        b.Hoop(P(0, 46, 1.1f), 10.2f, 7.9f, 0.5f, cTrim, Steel);
        b.Loft(
            cPlateDark,
            Steel,
            28,
            2,
            P(0, 57.5f, 1),
            P(7.4f, 0, 6.8f),
            P(0, 60.5f, 1),
            P(6.4f, 0, 6.2f),
            P(0, 63, 1.2f),
            P(7.4f, 0, 7.4f)
        );
        b.Hoop(P(0, 63, 1.2f), 7.4f, 7.4f, 0.5f, cTrim, Steel);
        for (float y = 47.2f; y < 50; y += 1.1f) // la quilla
            b.Ball(P(0, y, 10 - Mathf.Abs(y - 51) * 0.1f), 1, 1.1f, 1.1f, cPlate, Steel, 0, 8);
        foreach (int sx in new[] { -1, 1 })
        {
            // filos de oro del peto: del cuello al costado
            b.Tube(
                cTrim,
                Steel,
                0.42f,
                0.42f,
                P(1.5f * sx, 47.4f, 9.6f),
                P(5 * sx, 49.4f, 9.7f),
                P(8.6f * sx, 53, 8.2f),
                P(9.4f * sx, 57, 5.2f)
            );
            // respiraderos: dentro arde
            for (int k = 0; k < 3; k++)
                b.Box(
                    P(sx * (4.6f + k * 0.5f), 48.2f + k * 1.6f, 9.25f - k * 0.1f),
                    P(3, 0.95f, 1.5f),
                    cInk,
                    Plain,
                    Quaternion.Euler(0, sx * 16, sx * 22)
                );
        }
        b.Hoop(P(0, 54.2f, 9.6f), 3.6f, 0, 0.75f, cTrim, Steel, true);
        for (int k = 0; k < 8; k++) // los rayos del medallón
        {
            float a = k * Mathf.PI / 4;
            var d = P(Mathf.Cos(a), Mathf.Sin(a), 0);
            b.Rod(P(0, 54.2f, 9.6f) + d * 3.8f, P(0, 54.2f, 9.5f) + d * (k % 2 == 0 ? 6.4f : 5.2f), 0.7f, 0.05f, cTrim, Steel, 6);
        }
        b.Ball(P(0, 54.2f, 8.6f), 3.3f, 3.3f, 1.3f, cInk, Plain, 0, 16);
        // la piel del cuello, de donde sale la capa
        for (int k = 0; k < 26; k++)
        {
            float a = Mathf.Lerp(-2.25f, 2.25f, k / 25f);
            b.Ball(
                P(
                    Mathf.Sin(a) * (10.2f + Rnd(k) * 1.2f),
                    59 + Rnd(k + 40) * 1.4f - Mathf.Abs(Mathf.Cos(a / 2)) * 1.2f,
                    0.4f - Mathf.Cos(a) * 7.6f
                ),
                2.6f,
                2.3f,
                2.5f,
                Mul(cFur, 0.75f + Rnd(k + 9) * 0.5f),
                Cloth,
                0.5f,
                10,
                k
            );
        }
        r.On(Agony.Torso);

        // las hombreras: tres lamas, filo de oro, pinchos y, en una, una calavera
        foreach (int sx in new[] { -1, 1 })
        {
            var tilt = Quaternion.Euler(0, 0, -sx * 24);
            for (int k = 2; k >= 0; k--)
            {
                var at = P(sx * (14 + k * 1.3f), 56.5f - k * 2.9f, 1);
                float w = 7.4f - k * 0.35f;
                b.Dome(at, tilt, w, 5.4f - k * 0.5f, w + 0.8f, k == 1 ? cPlateDark : cPlate, k == 1 ? cPlate : cTrim);
            }
            for (int k = 0; k < 3; k++)
            {
                float z = (k - 1) * 4.6f;
                var root = P(sx * (14.6f + (k == 1 ? 1.6f : 0.4f)), 60.2f, 1 + z);
                b.Lathe(root, cTrim, Steel, 12, 1.9f, -0.6f, 1.9f, 0.3f, 1.3f, 0.6f);
                b.Tube(
                    cHorn,
                    Plain,
                    1.35f,
                    0.08f,
                    root,
                    root + P(sx * 1.6f, 3.2f, z * 0.1f),
                    root + P(sx * 2.4f, k == 1 ? 8.4f : 5.6f, z * 0.3f),
                    root + P(sx * 2.2f, k == 1 ? 12.5f : 8, z * 0.5f)
                );
            }
            b.Skull(sx * 14.5f, 52.6f, 6, 0.95f, sx * 16);
        }
        r.On(Agony.Torso);

        for (int i = 0; i < 2; i++)
            Leg(i);
        void Leg(int i)
        {
            float sx = i == 0 ? 1 : -1,
                x = 5.3f * sx;
            b.Loft(
                cPlate,
                Steel,
                24,
                2.2f,
                P(x, 15.5f, 2),
                P(4.3f, 0, 4.6f),
                P(x, 20, 2),
                P(5, 0, 5.4f),
                P(x, 27, 2),
                P(5.4f, 0, 5.8f),
                P(x * 0.96f, 32, 1.6f),
                P(4.6f, 0, 5)
            );
            b.Hoop(P(x, 20.6f, 2), 5.15f, 5.55f, 0.45f, cTrim, Steel);
            b.Tube(cTrim, Steel, 0.35f, 0.35f, P(x, 21, 7.6f), P(x, 25, 7.9f), P(x, 29, 7.4f));
            r.On(Agony.Thigh + i * 2);
            // rodillera de pico, greba con arista y escarpe de garras
            b.Ball(P(x, 17, 3.4f), 4.7f, 4.5f, 4.9f, cPlate, Steel, 0, 20);
            b.Hoop(P(x, 17, 7), 2.7f, 0, 0.45f, cTrim, Steel, true);
            b.Tube(cHorn, Plain, 1.3f, 0.06f, P(x, 17.3f, 7.6f), P(x, 18.4f, 10), P(x, 20.6f, 11.8f));
            b.Loft(
                cPlate,
                Steel,
                24,
                2.2f,
                P(x, 3, 1.4f),
                P(3.5f, 0, 3.8f),
                P(x, 6, 1.6f),
                P(3.7f, 0, 4.1f),
                P(x, 11, 1.2f),
                P(4.7f, 0, 5),
                P(x, 15, 1.8f),
                P(4.5f, 0, 4.9f),
                P(x, 16, 2),
                P(3.8f, 0, 4.2f)
            );
            b.Tube(cPlate, Steel, 0.9f, 0.5f, P(x, 15, 6.4f), P(x, 10, 6.4f), P(x, 5, 5.5f));
            foreach (float y in new[] { 5f, 14.6f })
                b.Hoop(P(x, y, 1.6f), y < 9 ? 3.9f : 4.8f, y < 9 ? 4.3f : 5.2f, 0.42f, cTrim, Steel);
            b.Ball(P(x, 2.7f, 0), 3.9f, 2.7f, 4, cPlateDark, Steel, 0, 16);
            for (int k = 0; k < 4; k++)
                b.Ball(
                    P(x + sx * k * 0.25f, 3 - k * 0.35f, 3 + k * 2.3f),
                    4 - k * 0.2f,
                    3 - k * 0.38f,
                    2.5f,
                    k % 2 == 0 ? cPlate : cPlateDark,
                    Steel,
                    0,
                    18
                );
            for (int k = -1; k <= 1; k++)
                b.Tube(
                    cHorn,
                    Plain,
                    0.85f,
                    0.06f,
                    P(x + k * 2.1f + sx * 0.8f, 1.9f, 10.6f - Mathf.Abs(k)),
                    P(x + k * 2.5f + sx * 0.9f, 1.9f, 13 - Mathf.Abs(k)),
                    P(x + k * 2.6f + sx, 0.5f, 14.4f - Mathf.Abs(k))
                );
            r.On(Agony.Thigh + 1 + i * 2);
        }

        // el yelmo
        b.Loft(
            cPlate,
            Steel,
            36,
            2.1f,
            P(0, 60.5f, 2.4f),
            P(4.4f, 0, 5),
            P(0, 63, 2.2f),
            P(6, 0, 6.7f),
            P(0, 67, 2),
            P(6.9f, 0, 7.6f),
            P(0, 71, 1.8f),
            P(6.9f, 0, 7.6f),
            P(0, 74, 1.6f),
            P(6, 0, 6.6f),
            P(0, 76.6f, 1.4f),
            P(3.8f, 0, 4.2f),
            P(0, 77.8f, 1.4f),
            P(0.4f, 0, 0.5f)
        );
        foreach (int sx in new[] { -1, 1 })
        {
            // las cuencas, hundidas en negro, bajo un ceño inclinado
            b.Ball(P(sx * 3.1f, 68.6f, 7.4f), 2.7f, 1.55f, 1.9f, cInk, Plain, 0, 16);
            b.Ball(P(sx * 3.1f, 68.5f, 8.6f), 1.2f, 0.5f, 0.5f, C(60, 10, 8), Plain, 0, 10); // el ojo, apagado
            b.Box(P(sx * 3.5f, 70.5f, 8.5f), P(5.8f, 1.5f, 2.4f), cPlate, Steel, Quaternion.Euler(0, sx * 24, sx * 20));
            b.Box(P(sx * 4.3f, 65.6f, 7.2f), P(3.8f, 2.6f, 2.4f), cPlate, Steel, Quaternion.Euler(0, sx * 38, -sx * 16)); // los pómulos
            b.Tube(cTrim, Steel, 0.4f, 0.4f, P(sx * 0.9f, 69.9f, 10), P(sx * 3.8f, 71.6f, 9.2f), P(sx * 6.6f, 73, 6), P(sx * 7.2f, 73, 2));
            // los cuernos: salen a los lados, suben y se echan adelante
            var horn = new[]
            {
                P(sx * 6, 72, 1.5f),
                P(sx * 9.6f, 72.6f, 0.4f),
                P(sx * 13, 74.6f, -0.4f),
                P(sx * 15.2f, 78.4f, 0),
                P(sx * 15.6f, 83, 2),
                P(sx * 14.2f, 87, 5),
            };
            b.Tube(cHorn, Plain, 2.5f, 0.1f, horn);
            b.Tube(cTrim, Steel, 2.9f, 2.7f, P(sx * 6, 72, 1.5f), P(sx * 7.4f, 72.1f, 1));
            for (int k = 1; k < 9; k++) // los anillos del cuerno
            {
                float u = k / 11f;
                var at = Along(horn, u);
                b.Tube(Mul(cHorn, 0.72f), Plain, 2.5f * (1 - u) + 0.28f, 2.5f * (1 - u) + 0.12f, at, Along(horn, u + 0.02f));
            }
        }
        b.Box(P(0, 67.6f, 9.6f), P(1.5f, 6, 2.2f), cPlate, Steel, Quaternion.Euler(-8, 0, 0)); // el nasal
        b.Ball(P(0, 64.6f, 7.2f), 3, 2.1f, 2.1f, cInk, Plain, 0, 14); // la boca, tras una reja de colmillos
        for (int k = -2; k <= 2; k++)
            b.Tube(
                cPlate,
                Steel,
                0.5f,
                0.28f,
                P(k * 1.35f, 66.8f, 9.3f - Mathf.Abs(k) * 0.55f),
                P(k * 1.3f, 64.6f, 9.9f - Mathf.Abs(k) * 0.6f),
                P(k * 1.05f, 62.2f, 9.2f - Mathf.Abs(k) * 0.5f)
            );
        b.Ball(P(0, 61.8f, 7.6f), 3.1f, 1.3f, 2.2f, cPlate, Steel, 0, 16);
        b.Hoop(P(0, 74.2f, 1.6f), 6.2f, 6.8f, 0.7f, cTrim, Steel); // y la corona
        for (int k = 0; k < 9; k++)
        {
            float a = k * Mathf.PI * 2 / 9;
            var at = P(Mathf.Sin(a) * 6.1f, 74.2f, 1.6f + Mathf.Cos(a) * 6.7f);
            b.Rod(at, at + P(Mathf.Sin(a) * 0.9f, k == 0 ? 6.4f : 4.2f, Mathf.Cos(a) * 0.9f), 0.95f, 0.05f, cTrim, Steel, 6);
        }
        r.On(Agony.Skull);
        return r.Done();
    }

    static Mesh LordArms()
    {
        var r = new Rigged();
        var b = r.Kit;
        for (int i = 0; i < 2; i++)
        {
            float sx = i == 0 ? 1 : -1;
            var at = new Vector3(Agony.Shoulder.x * sx, Agony.Shoulder.y, Agony.Shoulder.z);
            Vector3 elbow = at + Vector3.down * Agony.ArmLen,
                wrist = elbow + Vector3.down * 12;
            b.Ball(at, 4.6f, 4.6f, 4.6f, cMail, Iron, 0, 16);
            b.Rod(at, elbow, 4, 3.5f, cMail, Iron, 16);
            b.Loft(
                cPlate,
                Steel,
                22,
                2.2f,
                elbow + P(0, 3, 0),
                P(4.2f, 0, 4.4f),
                elbow + P(0, 7, 0),
                P(4.9f, 0, 5),
                elbow + P(0, 11, 0),
                P(4.5f, 0, 4.6f)
            );
            b.Hoop(elbow + P(0, 3.2f, 0), 4.3f, 4.5f, 0.42f, cTrim, Steel);
            r.On(Agony.Upper + i * 2);
            b.Ball(elbow, 4.3f, 4.1f, 4.4f, cPlateDark, Steel, 0, 18); // el codal, con su pincho
            b.Tube(cHorn, Plain, 1.4f, 0.06f, elbow + P(sx * 2, 0, -3), elbow + P(sx * 3.6f, 1, -6.4f), elbow + P(sx * 3.8f, 3.2f, -9));
            b.Loft(
                cPlate,
                Steel,
                22,
                2.2f,
                wrist + P(0, -0.6f, 0),
                P(3.9f, 0, 3.9f),
                wrist + P(0, 1, 0),
                P(3.2f, 0, 3.3f),
                wrist + P(0, 6, 0),
                P(4.2f, 0, 4.3f),
                wrist + P(0, 9.5f, 0),
                P(4.9f, 0, 5)
            );
            foreach (float y in new[] { -0.5f, 9.3f })
                b.Hoop(wrist + P(0, y, 0), y < 0 ? 4 : 5, y < 0 ? 4 : 5.1f, 0.45f, cTrim, Steel);
            for (int k = 0; k < 3; k++) // las cuchillas del antebrazo
                b.Tube(
                    cPlate,
                    Steel,
                    1.1f,
                    0.05f,
                    wrist + P(sx * 3.4f, 2 + k * 2.7f, -0.5f),
                    wrist + P(sx * 6.4f, 3.4f + k * 2.7f, -1.4f),
                    wrist + P(sx * 7.8f, 5.6f + k * 2.7f, -1.8f)
                );
            var palm = wrist + Vector3.down * 3.6f;
            b.Ball(palm, 3.2f, 2.9f, 2.3f, cPlateDark, Steel, 0, 14);
            for (int f = 0; f < 4; f++) // el puño
            {
                float x = (f - 1.5f) * 1.45f;
                Vector3 k0 = palm + P(x, -1.9f, 0.3f),
                    k1 = k0 + P(0, -2.1f, 1),
                    k2 = k1 + P(0, -0.2f, 2.1f),
                    k3 = k2 + P(0, 1.9f, 0.5f);
                b.Ball(k0 + P(0, 0.2f, -0.9f), 0.9f, 0.9f, 0.9f, cTrim, Steel, 0, 8);
                b.Tube(cPlate, Steel, 0.95f, 0.75f, k0, k1, k2, k3);
            }
            b.Tube(
                cPlate,
                Steel,
                1.05f,
                0.8f,
                palm + P(-sx * 2.4f, 0.6f, 0.6f),
                palm + P(-sx * 2.8f, -1.4f, 2.4f),
                palm + P(-sx * 1.4f, -2.6f, 3.6f)
            );
            r.On(Agony.Upper + 1 + i * 2);
        }
        return r.Done();
    }

    /// <summary>Lo que arde mientras vive: los ojos, la boca, el medallón y los respiraderos.</summary>
    static Mesh LordEmbers()
    {
        var r = new Rigged();
        var b = r.Kit;
        b.Ball(P(0, 54.2f, 9.3f), 2.5f, 2.5f, 1.2f, cEmber, Ember, 0, 16);
        foreach (int sx in new[] { -1, 1 })
            for (int k = 0; k < 3; k++)
                b.Box(
                    P(sx * (4.6f + k * 0.5f), 48.2f + k * 1.6f, 9.5f - k * 0.1f),
                    P(2.3f, 0.42f, 1.35f),
                    C(255, 70, 16),
                    Ember,
                    Quaternion.Euler(0, sx * 16, sx * 22)
                );
        r.On(Agony.Torso);
        foreach (int sx in new[] { -1, 1 })
            b.Box(P(sx * 3.1f, 68.6f, 9.1f), P(3, 0.85f, 0.9f), cEmber, Ember, Quaternion.Euler(0, sx * 18, sx * 20));
        b.Ball(P(0, 64.5f, 8.2f), 2.5f, 1.5f, 1.2f, C(190, 34, 10), Ember, 0, 12);
        r.On(Agony.Skull);
        return r.Done();
    }

    /// <summary>El cañón: se agarra por el origen y apunta hacia z.</summary>
    static Mesh LordCannon()
    {
        var b = new Kit();
        b.Box(P(0, 0, 0), P(8, 6.4f, 13), cPlateDark, Steel);
        b.Box(P(0, 3.4f, -1), P(5, 1.6f, 9), cPlate, Steel);
        b.Box(P(0, 0.2f, -8.6f), P(4.4f, 5, 5.4f), cPlate, Steel);
        foreach (float z in new[] { -5f, 5.6f })
            b.Box(P(0, 0, z), P(8.6f, 7, 0.9f), cTrim, Steel);
        foreach (int sx in new[] { -1, 1 })
        {
            float x = sx * 2.5f;
            b.Rod(P(x, 0, 6), P(x, 0, 27), 1.75f, 1.75f, cPlate, Steel, 18);
            foreach (float z in new[] { 10f, 15f, 20f })
                b.Rod(P(x, 0, z), P(x, 0, z + 1.1f), 2.35f, 2.35f, z == 15 ? cTrim : cPlateDark, Steel, 18);
            // las bocas, acampanadas y huecas
            b.Rod(P(x, 0, 25), P(x, 0, 29), 1.9f, 2.9f, cPlateDark, Steel, 20);
            b.Hoop(P(x, 0, 29), 2.6f, 0, 0.5f, cTrim, Steel, true);
            b.Disk(P(x, 0, 29.1f), Vector3.right, Vector3.up, 2.2f, Vector3.forward, cInk, Plain, 16);
            for (int k = 0; k < 4; k++) // los tornillos de la caja
                b.Ball(P(sx * 4.1f, k < 2 ? 2 : -2, k % 2 == 0 ? -3.6f : 4.2f), 0.5f, 0.5f, 0.5f, cTrim, Steel, 0, 8);
        }
        b.Rod(P(-3.4f, -3.6f, -1), P(3.4f, -3.6f, -1), 3.1f, 3.1f, cPlateDark, Iron, 20); // el tambor
        b.Hoop(P(-3.5f, -3.6f, -1), 2.9f, 0, 0.35f, cTrim, Steel, true);
        b.Tube(cWood, Wood, 1.1f, 1.3f, P(0, -2, -6), P(0, -5, -7.2f), P(0, -8, -7.6f));
        b.Tube(cWood, Wood, 1.2f, 1.1f, P(0, -1.6f, 12), P(0, -4.6f, 12), P(0, -7, 11.4f));
        b.Box(P(0, 3.9f, 21), P(0.6f, 2.2f, 1.6f), cTrim, Steel); // la mira
        b.Skull(0, 3.3f, 3.4f, 0.62f);
        return b.Done(20);
    }

    /// <summary>El fogonazo de las dos bocas.</summary>
    static Mesh LordFlash()
    {
        var b = new Kit();
        foreach (int sx in new[] { -1, 1 })
        {
            var at = P(sx * 2.5f, 0, 29);
            b.Ball(at + P(0, 0, 3), 2.6f, 2.6f, 4.6f, C(255, 210, 120), Ember, 0, 12);
            for (int k = 0; k < 7; k++)
            {
                float a = k * Mathf.PI * 2 / 7 + sx;
                var d = P(Mathf.Cos(a), Mathf.Sin(a), 0.9f + Rnd(k + sx) * 0.8f);
                b.Rod(at + d, at + d * (5 + Rnd(k * 3 + sx) * 3), 1.1f, 0.05f, C(255, 130, 36), Ember, 6);
            }
        }
        return b.Done(20);
    }

    static Vector3 Along(Vector3[] p, float u)
    {
        float q = Mathf.Clamp01(u) * (p.Length - 1);
        int i = Mathf.Min((int)q, p.Length - 2);
        Vector3 a = p[Mathf.Max(i - 1, 0)],
            b = p[i],
            c = p[i + 1],
            d = p[Mathf.Min(i + 2, p.Length - 1)];
        float t = q - i;
        return 0.5f * (2 * b + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * (t * t) + (3 * b - a - 3 * c + d) * (t * t * t));
    }

    // ------------------------------------------------------------------ cómo está en cada momento
    sealed class Living
    {
        public Vector3 Last; // dónde estaba y cómo iba, para el paso
        public Vector2 Way = new Vector2(0, 1);
        public float Yaw,
            Walk,
            Aim,
            Kick,
            Hurt,
            Time = -1;
        public int Hp,
            Burst;
        public Matrix4x4 Gun; // respecto del cuerpo; al morir, de donde se le cae
        public Cape Cape;
    }

    static readonly Dictionary<Spr, Living> lords = new Dictionary<Spr, Living>();
    static Mesh embers,
        blaze;
    static Material hot;

    static Living LivingOf(Spr s, Vector3 pos)
    {
        if (!lords.TryGetValue(s, out var l))
        {
            if (lords.Count > 8) // los de niveles anteriores
                lords.Clear();
            lords[s] = l = new Living
            {
                Last = pos,
                Hp = s.Hp,
                Yaw = s.Ang * 360 / 2048,
                Gun = Matrix4x4.TRS(new Vector3(6, 37, 15), Quaternion.Euler(16, -24, 0), Vector3.one),
            };
        }
        return l;
    }

    /// <summary>Dibuja al jefe vivo. Dice false si s no lo es.</summary>
    public static bool DrawLord(Game g, Spr s, Camera cam, Vector3 pos, float unit)
    {
        if (s.Type != Game.Lord || s.Stat != Stat.Enemy)
            return false;
        var fig = FigureOf(s.Type);
        var l = LivingOf(s, pos);
        float now = g.SmoothClock / Game.Tps,
            dt = l.Time < 0 || now < l.Time ? 0 : Mathf.Min(now - l.Time, 0.1f);
        l.Time = now;
        float Go(float from, float to, float speed) => Mathf.Lerp(to, from, Mathf.Exp(-speed * dt));

        // en cuanto te ha visto, no deja de mirarte aunque ande hacia otro lado
        var eye = cam.transform.position - pos;
        bool alert = g.BossAwake || s.State != Game.EWander,
            aim = s.State is Game.EAim or Game.EFire;
        float want = alert ? Mathf.Atan2(-eye.z, eye.x) * Mathf.Rad2Deg : s.Ang * 360 / 2048;
        l.Yaw = Mathf.LerpAngle(want, l.Yaw, Mathf.Exp(-7 * dt));
        var turn = Quaternion.LookRotation(Toward(l.Yaw * 2048 / 360));
        if (dt > 0)
        {
            var v = Quaternion.Inverse(turn) * (pos - l.Last) / dt;
            v.y = 0;
            float speed = v.magnitude;
            l.Walk = Go(l.Walk, speed is > 0.3f and < 12 && !aim ? 1 : 0, 6);
            if (speed > 0.3f)
                l.Way = Vector2.Lerp(new Vector2(v.x, v.z) / speed, l.Way, Mathf.Exp(-6 * dt));
            l.Last = pos;
        }
        l.Aim = Go(l.Aim, aim ? 1 : 0, 9);
        bool fire = s.State == Game.EFire && s.Pic % 11 == (T.JAILER + 5) % 11;
        if (s.State == Game.EFire && s.Burst != l.Burst)
            l.Kick = 1;
        l.Burst = s.Burst;
        l.Kick = Go(l.Kick, 0, 13);
        if (s.Hp < l.Hp)
            l.Hurt = Mathf.Min(1, l.Hurt + 0.25f + (l.Hp - s.Hp) / 90f);
        l.Hp = s.Hp;
        l.Hurt = Go(l.Hurt, 0, 5);

        float high = pos.y + 46 * unit,
            pitch = Mathf.Atan2(high - cam.transform.position.y, new Vector2(eye.x, eye.z).magnitude) * Mathf.Rad2Deg;
        var frame = Matrix4x4.TRS(pos + Vector3.up * 0.012f, turn, Vector3.one * unit);
        // a quien tiene encima no le mete las bocas en la cara: las levanta
        float far = new Vector2(eye.x, eye.z).magnitude / unit,
            crowd = Mathf.Clamp01((72 - far) / 26);
        var bones = Agony.Stand(
            g.SmoothClock * Mathf.PI * 2 / Game.LordStride,
            l.Walk,
            l.Way,
            l.Aim,
            l.Kick,
            l.Hurt,
            now,
            Mathf.Clamp(pitch, -35, 35) * (1 - crowd),
            crowd,
            out l.Gun
        );
        l.Cape ??= new Cape();
        Armor(s, cam, fig, frame, bones, unit, pos.y, l, 1.5f + 0.35f * Mathf.Sin(now * 3.1f) + l.Hurt * 2.5f + (aim ? 0.9f : 0));
        mpb.Clear();
        mpb.SetFloat(IdExtra, s.Shade);
        Graphics.DrawMesh(fig.Weapon, frame * l.Gun, fig.WeaponMat, 0, cam, 0, mpb, false, false);
        if (fire)
        {
            mpb.SetFloat(IdFire, 3.2f);
            Graphics.DrawMesh(
                blaze,
                frame
                    * l.Gun
                    * Matrix4x4.Translate(new Vector3(0, 0, 29))
                    * Matrix4x4.Scale(Vector3.one * (0.7f + 0.5f * Rnd(s.Burst)))
                    * Matrix4x4.Translate(new Vector3(0, 0, -29)),
                hot,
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

    static readonly int IdFire = Shader.PropertyToID("_Fire");

    /// <summary>La armadura, las brasas (con su fuerza) y la capa, con el esqueleto ya puesto.</summary>
    static void Armor(Spr s, Camera cam, Figure fig, Matrix4x4 frame, Matrix4x4[] bones, float unit, float floor, Living l, float glow)
    {
        mpb.Clear();
        mpb.SetFloat(IdExtra, s.Shade);
        mpb.SetMatrixArray(IdBones, bones);
        Graphics.DrawMesh(fig.Mesh, frame, fig.Mat, 0, cam, 0, mpb, false, false);
        Graphics.DrawMesh(fig.Arms, frame, fig.Mat, 0, cam, 0, mpb, false, false);
        if (glow > 0.02f)
        {
            mpb.SetFloat(IdFire, glow);
            Graphics.DrawMesh(embers, frame, fig.Mat, 0, cam, 0, mpb, false, false);
        }
        l.Cape ??= new Cape();
        l.Cape.Update(frame, bones, unit, floor + 0.02f);
        mpb.Clear();
        mpb.SetFloat(IdExtra, s.Shade);
        Graphics.DrawMesh(l.Cape.Mesh, Matrix4x4.identity, solid, 0, cam, 0, mpb, false, false);
    }

    static Figure LordFigure()
    {
        var skin = new Material(solid) { name = "Señor" };
        skin.SetFloat("_Skin", 1);
        hot = new Material(solid) { name = "Fogonazo" };
        embers = LordEmbers();
        blaze = LordFlash();
        return new Figure
        {
            Mesh = LordBody(),
            Arms = LordArms(),
            Weapon = LordCannon(),
            Mat = skin,
            WeaponMat = solid,
        };
    }

    /// <summary>El jefe muriendo o muerto: se apaga, suelta el cañón y la capa cae con él.</summary>
    static void DrawLordBody(
        Spr s,
        Camera cam,
        Figure fig,
        Matrix4x4 frame,
        Matrix4x4[] bones,
        Vector3 start,
        float unit,
        float t,
        float drop
    )
    {
        var l = LivingOf(s, start);
        float glow = Mathf.Clamp01(1 - t * 1.25f) * (1.4f + 1.2f * Mathf.PerlinNoise(t * 60, 3));
        Armor(s, cam, fig, frame, bones, unit, start.y, l, glow);
        mpb.Clear();
        mpb.SetFloat(IdExtra, s.Shade);
        var lie = Matrix4x4.TRS(new Vector3(15, 4.2f, 15), Quaternion.Euler(4, -52, 86), Vector3.one);
        var gun = Matrix4x4.TRS(
            Vector3.Lerp(l.Gun.GetColumn(3), lie.GetColumn(3), drop) + Vector3.up * (Mathf.Sin(drop * Mathf.PI) * 2),
            Quaternion.Slerp(l.Gun.rotation, lie.rotation, drop),
            Vector3.one
        );
        Graphics.DrawMesh(
            fig.Weapon,
            Matrix4x4.TRS(start + Vector3.up * 0.012f, Quaternion.LookRotation(Toward(s.Burst)), Vector3.one * unit) * gun,
            fig.WeaponMat,
            0,
            cam,
            0,
            mpb,
            false,
            false
        );
    }

    /// <summary>Una tela de nudos unidos por hilos, sujeta a los hombros: cuelga, se mece y no atraviesa el cuerpo ni el suelo.</summary>
    sealed class Cape
    {
        const int W = 13,
            H = 15;
        const float Long = 52;
        readonly Vector3[] at = new Vector3[W * H],
            was = new Vector3[W * H],
            nor = new Vector3[W * H * 2],
            show = new Vector3[W * H * 2];
        public readonly Mesh Mesh = new Mesh { name = "Capa" };
        bool set;
        float left,
            calm;
        int frameDone = -1;

        static float Wide(int r) => Mathf.Lerp(25, 42, Mathf.Sqrt(r / (H - 1f)));

        // el borde de abajo, en jirones
        static float Drop(int c, int r) => r / (H - 1f) * Long * (1 - 0.13f * Rnd(c * 5.3f) * Mathf.Pow(r / (H - 1f), 6));

        static Vector3 Hung(int c, int r)
        {
            float u = c / (W - 1f) * 2 - 1;
            return new Vector3(u * Wide(r) / 2, 58.5f - Mathf.Abs(u) * 1.5f - Drop(c, r), -7.4f + u * u * 3.5f - r * 0.55f);
        }

        public Cape()
        {
            var col = new Color32[W * H * 2];
            var kind = new Vector2[W * H * 2];
            var uv = new Vector2[W * H * 2];
            var tri = new List<int>();
            for (int k = 0; k < 2; k++) // por fuera granate con cenefa de oro; por dentro, oscura
            for (int r = 0; r < H; r++)
            for (int c = 0; c < W; c++)
            {
                int i = k * W * H + r * W + c;
                bool hem = k == 0 && (c == 0 || c == W - 1);
                col[i] = hem ? C(176, 120, 44) : Mul(k == 0 ? C(92, 10, 16) : C(40, 8, 12), 1.05f - 0.4f * r / (H - 1f));
                kind[i] = new Vector2(Plain, 0);
                if (r + 1 < H && c + 1 < W)
                {
                    int w = k == 0 ? 1 : W,
                        h = k == 0 ? W : 1;
                    tri.AddRange(new[] { i, i + w, i + W + 1, i, i + W + 1, i + h });
                }
            }
            Mesh.MarkDynamic();
            Mesh.vertices = show;
            Mesh.normals = nor;
            Mesh.colors32 = col;
            Mesh.uv = uv;
            Mesh.uv2 = kind;
            Mesh.SetTriangles(tri, 0);
        }

        public void Update(Matrix4x4 frame, Matrix4x4[] bones, float unit, float floor)
        {
            if (frameDone == Time.frameCount)
                return;
            frameDone = Time.frameCount;
            var torso = frame * bones[Agony.Torso];
            var first = torso.MultiplyPoint3x4(Hung(W / 2, 0));
            if (!set || (first - at[W / 2]).sqrMagnitude > 1)
            {
                set = true;
                calm = 0;
                for (int i = 0; i < at.Length; i++)
                    at[i] = was[i] = torso.MultiplyPoint3x4(Hung(i % W, i / W));
                for (int k = 0; k < 40; k++)
                    Step(frame, bones, torso, unit, floor);
            }
            else
            {
                calm = (first - at[W / 2]).sqrMagnitude < 1e-8f ? calm + Time.deltaTime : 0;
                if (calm > 4) // el muerto, cuando ya está quieta
                    return;
                left = Mathf.Min(left + Time.deltaTime, 0.05f);
                for (; left > 0; left -= 1 / 90f)
                    Step(frame, bones, torso, unit, floor);
            }
            int n = at.Length;
            var mid = Vector3.zero;
            for (int i = 0; i < n; i++)
            {
                int c = i % W,
                    r = i / W;
                var nn = Vector3
                    .Cross(
                        at[r * W + Mathf.Min(c + 1, W - 1)] - at[r * W + Mathf.Max(c - 1, 0)],
                        at[Mathf.Min(r + 1, H - 1) * W + c] - at[Mathf.Max(r - 1, 0) * W + c]
                    )
                    .normalized;
                nor[i] = nn;
                nor[i + n] = -nn;
                show[i] = at[i] + nn * 0.006f;
                show[i + n] = at[i] - nn * 0.006f;
                mid += at[i];
            }
            Mesh.vertices = show;
            Mesh.normals = nor;
            Mesh.bounds = new Bounds(mid / n, Vector3.one * 9);
        }

        static readonly (int bone, Vector3 a, Vector3 b, float r)[] solids =
        {
            (Agony.Torso, new Vector3(-5, 53, 0.5f), new Vector3(5, 53, 0.5f), 8.3f),
            (Agony.Torso, new Vector3(-13, 54, 1), new Vector3(13, 54, 1), 6.4f),
            (Agony.Torso, new Vector3(-3, 44, 1), new Vector3(3, 44, 1), 8.4f),
            (Agony.Pelvis, new Vector3(-4, 34, 1), new Vector3(4, 34, 1), 9.6f),
            (Agony.Skull, new Vector3(0, 66, 2), new Vector3(0, 71, 2), 8),
            (Agony.Thigh, new Vector3(5.3f, 28, 2), new Vector3(5.3f, 18, 2), 6.6f),
            (Agony.Thigh + 2, new Vector3(-5.3f, 28, 2), new Vector3(-5.3f, 18, 2), 6.6f),
            (Agony.Thigh + 1, new Vector3(5.3f, 15, 2), new Vector3(5.3f, 3, 1), 5.6f),
            (Agony.Thigh + 3, new Vector3(-5.3f, 15, 2), new Vector3(-5.3f, 3, 1), 5.6f),
        };
        static readonly Vector3[] from = new Vector3[9],
            to = new Vector3[9];

        void Step(Matrix4x4 frame, Matrix4x4[] bones, Matrix4x4 torso, float unit, float floor)
        {
            const float dt = 1 / 90f;
            for (int k = 0; k < solids.Length; k++)
            {
                var m = frame * bones[solids[k].bone];
                from[k] = m.MultiplyPoint3x4(solids[k].a);
                to[k] = m.MultiplyPoint3x4(solids[k].b);
            }
            var behind = frame.MultiplyVector(Vector3.back).normalized;
            float t = Time.time,
                gust = Mathf.PerlinNoise(t * 0.5f, 7) * 1.6f;
            for (int i = W; i < at.Length; i++)
            {
                var v = (at[i] - was[i]) * 0.982f;
                was[i] = at[i];
                float q = Mathf.PerlinNoise(at[i].x * 1.3f + t * 0.9f, at[i].z * 1.3f + i / W * 0.35f - t * 1.1f) - 0.5f;
                at[i] += v + (Vector3.down * 8 + behind * (gust + q * 5)) * (dt * dt);
            }
            for (int c = 0; c < W; c++)
                at[c] = torso.MultiplyPoint3x4(Hung(c, 0));
            for (int pass = 0; pass < 7; pass++)
            {
                for (int r = 0; r < H; r++)
                for (int c = 0; c < W; c++)
                {
                    int i = r * W + c;
                    if (r + 1 < H)
                        Pull(i, i + W, (Drop(c, r + 1) - Drop(c, r)) * unit, r == 0);
                    if (c + 1 < W && r > 0)
                        Pull(i, i + 1, Wide(r) / (W - 1) * unit, false);
                }
            }
            for (int i = W; i < at.Length; i++)
            {
                for (int k = 0; k < solids.Length; k++)
                {
                    var d = to[k] - from[k];
                    var near = from[k] + d * Mathf.Clamp01(Vector3.Dot(at[i] - from[k], d) / d.sqrMagnitude);
                    var o = at[i] - near;
                    float r = solids[k].r * unit,
                        m = o.sqrMagnitude;
                    if (m >= r * r || m < 1e-9f)
                        continue;
                    at[i] = near + o * (r / Mathf.Sqrt(m));
                }
                if (at[i].y < floor)
                {
                    at[i].y = floor;
                    was[i] = Vector3.Lerp(was[i], at[i], 0.6f); // el suelo la frena
                }
            }
        }

        void Pull(int a, int b, float len, bool held)
        {
            var d = at[b] - at[a];
            float m = d.magnitude;
            if (m < 1e-6f)
                return;
            d *= (m - len) / m;
            if (held)
                at[b] -= d;
            else
            {
                at[a] += d * 0.5f;
                at[b] -= d * 0.5f;
            }
        }
    }

    // ------------------------------------------------------------------ piezas que solo usa él
    sealed partial class Kit
    {
        /// <summary>Secciones unidas: pares de centro y radios (x, z). power: 2, elipse; más, tirando a caja.</summary>
        public void Loft(Color32 col, int kind, int seg, float power, params Vector3[] p)
        {
            int rows = p.Length / 2,
                i = v.Count;
            Vector3 At(int r, int s)
            {
                float q = s * Mathf.PI * 2 / seg,
                    x = Mathf.Cos(q),
                    z = Mathf.Sin(q);
                float X = Mathf.Sign(x) * Mathf.Pow(Mathf.Abs(x), 2 / power),
                    Z = Mathf.Sign(z) * Mathf.Pow(Mathf.Abs(z), 2 / power);
                return p[r * 2] + new Vector3(X * p[r * 2 + 1].x, 0, Z * p[r * 2 + 1].z);
            }
            for (int r = 0; r < rows; r++)
            for (int s = 0; s <= seg; s++)
            {
                Vector3 around = At(r, s + 1) - At(r, s - 1),
                    up = At(Mathf.Min(r + 1, rows - 1), s) - At(Mathf.Max(r - 1, 0), s);
                var nn = Vector3.Cross(up, around).normalized;
                if (Vector3.Dot(nn, At(r, s) - p[r * 2]) < 0)
                    nn = -nn;
                Add(At(r, s), nn, col, kind, 1);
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

        /// <summary>Un tubo que se afina a lo largo de una curva que pasa por los puntos.</summary>
        public void Tube(Color32 col, int kind, float r0, float r1, params Vector3[] p)
        {
            const int Seg = 12;
            int rows = (p.Length - 1) * 5 + 1,
                i = v.Count;
            var side = Vector3.zero;
            for (int r = 0; r < rows; r++)
            {
                float u = r / (rows - 1f);
                var d = (Along(p, u + 0.02f) - Along(p, u - 0.02f)).normalized;
                side = Vector3.ProjectOnPlane(r == 0 ? (Mathf.Abs(d.y) > 0.9f ? Vector3.right : Vector3.up) : side, d).normalized;
                var other = Vector3.Cross(d, side);
                float w = Mathf.Lerp(r0, r1, u);
                for (int s = 0; s <= Seg; s++)
                {
                    float q = s * Mathf.PI * 2 / Seg;
                    var o = side * Mathf.Cos(q) + other * Mathf.Sin(q);
                    Add(Along(p, u) + o * w, o, col, kind, 1);
                }
            }
            for (int r = 0; r + 1 < rows; r++)
            for (int s = 0; s < Seg; s++)
            {
                int a = i + r * (Seg + 1) + s,
                    b = a + Seg + 1;
                Tri(a, b, b + 1);
                Tri(a, b + 1, a + 1);
            }
            Disk(
                p[0],
                Vector3.ProjectOnPlane(Vector3.up, p[1] - p[0]).normalized,
                Vector3.Cross(p[1] - p[0], Vector3.up).normalized,
                r0,
                (p[0] - p[1]).normalized,
                col,
                kind,
                12
            );
            var e = (p[^1] - p[^2]).normalized;
            Disk(p[^1], Vector3.ProjectOnPlane(Vector3.up, e).normalized, Vector3.Cross(e, Vector3.up).normalized, r1, e, col, kind, 12);
        }

        /// <summary>Un cordón en elipse, tumbado; o de pie y redondo, mirando al frente, si upright.</summary>
        public void Hoop(Vector3 at, float rx, float rz, float w, Color32 col, int kind, bool upright = false)
        {
            int seg = upright ? 24 : 36,
                i = v.Count;
            const int Around = 8;
            for (int s = 0; s <= seg; s++)
            {
                float q = s * Mathf.PI * 2 / seg;
                Vector3 o = upright ? new Vector3(Mathf.Cos(q), Mathf.Sin(q), 0) : new Vector3(Mathf.Cos(q), 0, Mathf.Sin(q)),
                    c = at + (upright ? o * rx : new Vector3(o.x * rx, 0, o.z * rz)),
                    h = upright ? Vector3.forward : Vector3.up;
                for (int k = 0; k <= Around; k++)
                {
                    float a = k * Mathf.PI * 2 / Around;
                    var nn = o * Mathf.Cos(a) + h * Mathf.Sin(a);
                    Add(c + nn * w, nn, col, kind, 0);
                }
            }
            for (int s = 0; s < seg; s++)
            for (int k = 0; k < Around; k++)
            {
                int a = i + s * (Around + 1) + k,
                    b = a + Around + 1;
                Tri(a, b, b + 1);
                Tri(a, b + 1, a + 1);
            }
        }

        /// <summary>Una placa curvada que cuelga: un trozo de cono alrededor del cuerpo, con el filo de abajo en otro metal.</summary>
        public void Lame(
            Vector3 top,
            float rx0,
            float rz0,
            float rx1,
            float rz1,
            float tall,
            float mid,
            float half,
            Color32 col,
            Color32 edge
        )
        {
            const int N = 12;
            int i = v.Count;
            Vector3 At(int s, int r)
            {
                float u = s / (float)N * 2 - 1,
                    a = mid + u * half,
                    down = r == 0 ? 0 : tall * (1 - 0.22f * u * u);
                return top + new Vector3(Mathf.Sin(a) * (r == 0 ? rx0 : rx1), -down, Mathf.Cos(a) * (r == 0 ? rz0 : rz1));
            }
            for (int r = 0; r < 2; r++)
            for (int s = 0; s <= N; s++)
            {
                float a = mid + (s / (float)N * 2 - 1) * half;
                Add(At(s, r), new Vector3(Mathf.Sin(a), 0.2f, Mathf.Cos(a)).normalized, col, kind: Steel, 0);
            }
            for (int s = 0; s < N; s++)
            {
                Tri(i + s, i + s + 1, i + N + 2 + s);
                Tri(i + s, i + N + 2 + s, i + N + 1 + s);
            }
            for (int s = 0; s < N; s++)
                Rod(At(s, 1), At(s + 1, 1), 0.27f, 0.27f, edge, Steel, 6);
        }

        /// <summary>Media cáscara girada, con un cordón en el borde.</summary>
        public void Dome(Vector3 at, Quaternion turn, float rx, float ry, float rz, Color32 col, Color32 edge)
        {
            const int Seg = 28,
                Rows = 9;
            int i = v.Count;
            for (int r = 0; r <= Rows; r++)
            for (int s = 0; s <= Seg; s++)
            {
                float a = r * Mathf.PI * 0.56f / Rows,
                    q = s * Mathf.PI * 2 / Seg;
                var p = new Vector3(Mathf.Sin(a) * Mathf.Cos(q) * rx, Mathf.Cos(a) * ry, Mathf.Sin(a) * Mathf.Sin(q) * rz);
                Add(at + turn * p, turn * new Vector3(p.x / rx / rx, p.y / ry / ry, p.z / rz / rz).normalized, col, Steel, 1);
            }
            for (int r = 0; r < Rows; r++)
            for (int s = 0; s < Seg; s++)
            {
                int a = i + r * (Seg + 1) + s,
                    b = a + Seg + 1;
                Tri(a, b, b + 1);
                Tri(a, b + 1, a + 1);
            }
            for (int s = 0; s < Seg; s++)
                Rod(v[i + Rows * (Seg + 1) + s], v[i + Rows * (Seg + 1) + s + 1], 0.33f, 0.33f, edge, Steel, 6);
        }
    }
}

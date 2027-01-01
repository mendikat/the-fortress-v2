using UnityEngine;

/// <summary>Los modelos de la lápida que tapa un paso secreto, la capa de invisibilidad, el espejo y la tierra que remueve un zombi.</summary>
public static partial class Decor3D
{
    static void Relic(Kit b, int pic)
    {
        switch (pic)
        {
            case T.D_TOMB:
            {
                var moss = C(86, 100, 62);
                b.Box(0, 0, 0, 42, 5, 14, Mul(cStone, 0.8f), Stone);
                b.Box(0, 5, -1, 35, 40, 7, cStone, Stone);
                b.Rod(P(0, 45, -4.5f), P(0, 45, 2.5f), 17.5f, 17.5f, cStone, Stone, 32);
                b.Ring(P(0, 45, 2.7f), Vector3.forward, 14.5f, 0.8f, Mul(cStone, 0.75f), Stone, 32);
                b.Box(0, 36, 2.8f, 3, 20, 1.4f, Mul(cStone, 1.2f), Stone);
                b.Box(0, 47, 2.8f, 12, 3, 1.4f, Mul(cStone, 1.2f), Stone);
                for (int i = 0; i < 4; i++) // el epitafio
                    b.Box(0, 29 - i * 5, 2.7f, 24 - i % 2 * 7, 1.3f, 0.5f, Mul(cStone, 0.45f), Plain);
                b.Ball(P(-14, 6, 4), 6, 3, 3, moss, Stone, 0.4f);
                b.Ball(P(13, 6, 4.4f), 4, 2.2f, 2.6f, moss, Stone, 0.4f);
                break;
            }
            case T.D_MOUND:
            {
                Color32 earth = C(70, 50, 33),
                    pit = C(16, 11, 8);
                b.Lathe(P(0, 0, 0), pit, Plain, 20, 15, 0.4f, 0, 0.5f); // el hoyo
                for (int i = 0; i < 46; i++) // los terrones, amontonados alrededor
                {
                    float a = i * 2.4f,
                        far = 13 + Rnd(i) * 11,
                        r = Mathf.Lerp(4.2f, 1.4f, (far - 13) / 11) * (0.7f + 0.6f * Rnd(i + 50));
                    b.Ball(
                        P(Mathf.Cos(a) * far, r * 0.3f, Mathf.Sin(a) * far),
                        r * 1.3f,
                        r,
                        r * 1.2f,
                        Mul(earth, 0.7f + 0.6f * Rnd(i + 90)),
                        Stone,
                        0.5f,
                        8,
                        i
                    );
                }
                for (int i = 0; i < 9; i++) // y alguna piedra
                {
                    float a = i * 2.1f + 0.6f,
                        far = 16 + Rnd(i + 20) * 9;
                    b.Ball(P(Mathf.Cos(a) * far, 1.4f, Mathf.Sin(a) * far), 2.2f, 1.6f, 1.9f, Mul(cStone, 0.7f), Stone, 0.4f, 8, i + 7);
                }
                break;
            }
            case T.CLOAK:
            {
                Color32 cloth = C(70, 46, 128),
                    trim = C(150, 190, 255);
                b.Lathe(P(0, 0, 0), cloth, Cloth, 20, 11, 0, 10, 5, 7.5f, 14, 6.5f, 20, 7, 22, 5.6f, 26, 2.6f, 29, 0, 30);
                for (int i = 0; i < 9; i++) // los pliegues
                {
                    float a = i * Mathf.PI * 2 / 9;
                    b.Rod(
                        P(Mathf.Cos(a) * 11, 0.5f, Mathf.Sin(a) * 11),
                        P(Mathf.Cos(a) * 6.4f, 20, Mathf.Sin(a) * 6.4f),
                        1.5f,
                        0.7f,
                        Mul(cloth, 1.15f),
                        Cloth,
                        6
                    );
                }
                b.Ball(P(0, 24, 4.6f), 3.6f, 4, 2.4f, C(12, 8, 22), Plain);
                b.Ring(P(0, 1, 0), Vector3.up, 11.3f, 0.6f, trim, Glow, 24);
                b.Ring(P(0, 20, 0), Vector3.up, 7.2f, 0.7f, trim, Glow, 20);
                break;
            }
            case T.MIRROR:
                b.Rod(P(0, 15, -1), P(0, 15, 1), 11, 11, C(150, 200, 235), Iron, 28);
                b.Ball(P(0, 15, 0), 7.5f, 7.5f, 2.4f, C(190, 228, 255), Glow);
                b.Ring(P(0, 15, 0), Vector3.forward, 11.6f, 1.7f, cGold, Iron, 28);
                for (int i = 0; i < 8; i++)
                {
                    float a = i * Mathf.PI / 4;
                    b.Ball(P(Mathf.Cos(a) * 12.2f, 15 + Mathf.Sin(a) * 12.2f, 0), 1.9f, 1.9f, 1.9f, Mul(cGold, 1.2f), Iron);
                }
                break;
        }
    }
}

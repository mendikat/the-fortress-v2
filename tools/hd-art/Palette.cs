namespace Forge;

/// <summary>
/// Paleta de 256 colores en rampas de 16 tonos (de oscuro a claro), el 255 transparente, y las tablas
/// que pide el motor: 32 niveles de sombra (palookup) y la de transparencias (transluc).
/// </summary>
public static class Palette
{
    public const byte Transparent = 255;
    public const int Shades = 32;

    // Rampas: color oscuro y color claro; los 16 tonos se interpolan con un poco de curva
    static readonly (string name, (int r, int g, int b) dark, (int r, int g, int b) light)[] Ramps =
    {
        ("gris", (6, 6, 7), (236, 236, 232)),
        ("piedra", (14, 15, 20), (168, 172, 180)), // piedra fría, azulada
        ("arenisca", (24, 19, 13), (214, 196, 160)), // piedra cálida
        ("madera", (22, 12, 5), (196, 136, 78)),
        ("cuero", (14, 8, 5), (132, 88, 56)),
        ("rojo", (24, 2, 2), (232, 72, 52)),
        ("fuego", (60, 14, 0), (255, 236, 150)),
        ("oro", (40, 26, 4), (255, 222, 96)),
        ("musgo", (6, 14, 4), (132, 168, 76)),
        ("azul", (4, 6, 26), (110, 148, 236)),
        ("piel", (40, 18, 10), (248, 200, 160)),
        ("hierro", (10, 12, 15), (190, 200, 210)),
        ("tierra", (18, 12, 6), (150, 118, 80)),
        ("vino", (18, 4, 14), (176, 84, 148)),
        ("verde", (2, 18, 10), (90, 230, 140)),
    };

    public static int Ramp(string name) => Array.FindIndex(Ramps, r => r.name == name) * 16;

    public static readonly byte[] Rgb = Build(); // 768 bytes, 0-255

    static byte[] Build()
    {
        var p = new byte[768];
        for (int r = 0; r < Ramps.Length; r++)
        {
            var (_, d, l) = Ramps[r];
            for (int i = 0; i < 16; i++)
            {
                double t = i / 15.0;
                t = Math.Pow(t, 0.9);
                int c = r * 16 + i;
                p[c * 3] = (byte)(d.r + (l.r - d.r) * t);
                p[c * 3 + 1] = (byte)(d.g + (l.g - d.g) * t);
                p[c * 3 + 2] = (byte)(d.b + (l.b - d.b) * t);
            }
        }
        // 240-254: colores sueltos
        (int, int, int)[] extra =
        {
            (0, 0, 0),
            (255, 255, 255),
            (255, 0, 0),
            (0, 200, 0),
            (255, 255, 0),
            (0, 120, 255),
            (255, 128, 0),
            (120, 0, 0),
            (0, 80, 0),
            (40, 40, 40),
            (90, 90, 90),
            (150, 150, 150),
            (200, 160, 40),
            (60, 30, 10),
            (255, 250, 220),
        };
        for (int i = 0; i < extra.Length; i++)
        {
            p[(240 + i) * 3] = (byte)extra[i].Item1;
            p[(240 + i) * 3 + 1] = (byte)extra[i].Item2;
            p[(240 + i) * 3 + 2] = (byte)extra[i].Item3;
        }
        p[255 * 3] = 255;
        p[255 * 3 + 1] = 0;
        p[255 * 3 + 2] = 255;
        return p;
    }

    static readonly Dictionary<int, byte> cache = new();

    /// <summary>El color de la paleta (0-254) más cercano.</summary>
    public static byte Nearest(double r, double g, double b)
    {
        int ir = Math.Clamp((int)Math.Round(r), 0, 255),
            ig = Math.Clamp((int)Math.Round(g), 0, 255),
            ib = Math.Clamp((int)Math.Round(b), 0, 255);
        int key = (ir << 16) | (ig << 8) | ib;
        lock (cache)
            if (cache.TryGetValue(key, out var hit))
                return hit;
        int best = 0;
        long bestD = long.MaxValue;
        for (int c = 0; c < 255; c++)
        {
            long dr = ir - Rgb[c * 3],
                dg = ig - Rgb[c * 3 + 1],
                db = ib - Rgb[c * 3 + 2];
            // el ojo pesa más el verde; la "redmean" aproxima bien
            long rm = (ir + Rgb[c * 3]) / 2;
            long d = ((512 + rm) * dr * dr >> 8) + 4 * dg * dg + ((767 - rm) * db * db >> 8);
            if (d < bestD)
            {
                bestD = d;
                best = c;
            }
        }
        lock (cache)
            cache[key] = (byte)best;
        return (byte)best;
    }

    /// <summary>PALETTE.DAT: paleta (0-63), número de sombras, tablas de sombra y de transparencias.</summary>
    public static byte[] PaletteDat()
    {
        var o = new List<byte>();
        foreach (var v in Rgb)
            o.Add((byte)(v >> 2));
        o.Add(Shades);
        o.Add(0);
        for (int s = 0; s < Shades; s++)
        for (int c = 0; c < 256; c++)
        {
            if (c == 255)
            {
                o.Add(255);
                continue;
            }
            // se oscurece hacia el negro, con un poco de tinte cálido en la penumbra (antorchas)
            double k = 1.0 - s / (double)Shades;
            k = Math.Pow(k, 1.15);
            double r = Rgb[c * 3] * k,
                g = Rgb[c * 3 + 1] * k * 0.97,
                b = Rgb[c * 3 + 2] * k * 0.92;
            o.Add(Nearest(r, g, b));
        }
        for (int a = 0; a < 256; a++)
        for (int b2 = 0; b2 < 256; b2++)
        {
            if (a == 255 || b2 == 255)
            {
                o.Add((byte)(a == 255 ? b2 : a));
                continue;
            }
            o.Add(
                Nearest(
                    (Rgb[a * 3] + Rgb[b2 * 3]) / 2.0,
                    (Rgb[a * 3 + 1] + Rgb[b2 * 3 + 1]) / 2.0,
                    (Rgb[a * 3 + 2] + Rgb[b2 * 3 + 2]) / 2.0
                )
            );
        }
        return o.ToArray();
    }
}

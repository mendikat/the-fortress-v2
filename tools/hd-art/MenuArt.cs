namespace Forge;

/// <summary>
/// El menú de pausa: la capucha del monje tenebroso se cierra sobre la pantalla y las opciones se leen en la negrura
/// de dentro, en letra de lápida, bajo dos ojos de ascua que vigilan la opción elegida.
/// </summary>
public static class MenuArt
{
    // el orden es el de bigchars en FORT.C
    public const string Chars = "ABCDEFGHIJKLMNÑOPQRSTUVWXYZÁÉÍÓÚ:";
    const int Top = 4,
        Full = 14; // 4 filas para los acentos; las letras se trazan a 14 de alto...
    static readonly int[] Rows = { 0, 1, 3, 5, 6, 7, 8, 9, 11, 12, 13 }; // ...y se quedan en 11, quitando filas sin travesaños
    static int Body => Rows.Length;

    /// <summary>¿Está pintado el punto (x, y) de la letra? Capitales romanas: astas de 2 con remates y travesaños de 1.</summary>
    static (int w, Func<double, double, bool> f) Shape(char ch)
    {
        const double B = Full,
            L = B - 1;
        static Func<double, double, bool> Box(double x0, double y0, double x1, double y1) =>
            (x, y) => x >= x0 && x < x1 && y >= y0 && y < y1;
        static Func<double, double, bool> H(double y, double x0, double x1) => Box(x0, y, x1, y + 1);
        // asta con remate arriba (t) y abajo (b)
        static Func<double, double, bool> V(double x, double y0, double y1, bool t = true, bool b = true) =>
            (px, py) =>
                (px >= x && px < x + 2 && py >= y0 && py < y1)
                || (px >= x - 1 && px < x + 3 && ((t && py >= y0 && py < y0 + 1) || (b && py >= y1 - 1 && py < y1)));
        static Func<double, double, bool> D(double x0, double y0, double x1, double y1, double g = 2) =>
            (px, py) =>
            {
                if (py < Math.Min(y0, y1) || py >= Math.Max(y0, y1))
                    return false;
                double x = x0 + (x1 - x0) * (py - y0) / (y1 - y0);
                return px >= x && px < x + g;
            };
        // anillo elíptico; q: cuadrantes 1 arriba-izda, 2 arriba-dcha, 4 abajo-izda, 8 abajo-dcha
        static Func<double, double, bool> R(double cx, double cy, double rx, double ry, int q) =>
            (px, py) =>
            {
                double dx = px - cx,
                    dy = py - cy;
                if ((q & ((dy < 0 ? 1 : 4) << (dx < 0 ? 0 : 1))) == 0)
                    return false;
                return dx * dx / (rx * rx) + dy * dy / (ry * ry) <= 1
                    && dx * dx / ((rx - 2.1) * (rx - 2.1)) + dy * dy / ((ry - 1.2) * (ry - 1.2)) > 1;
            };
        static (int, Func<double, double, bool>) U(int w, params Func<double, double, bool>[] p) => (w, (x, y) => p.Any(f => f(x, y)));
        return ch switch
        {
            'A' or 'Á' => U(12, D(5, 0, 1, B, 1.6), D(5, 0, 9, B, 2.3), H(9, 3, 9), H(L, 0, 4), H(L, 8, 12)),
            'B' => U(10, V(1, 0, B), H(0, 1, 6), H(6, 1, 6), H(L, 1, 6), R(5.5, 3.5, 3.5, 3.5, 10), R(5.5, 10, 4.5, 4, 10)),
            'C' => U(10, R(5.5, 7, 5.5, 7, 5), R(5.5, 5, 4, 5, 2), Box(8, 1, 9.5, 4), H(L, 5, 8), H(L - 1, 7, 9), H(L - 2, 8.5, 10)),
            'D' => U(11, V(1, 0, B), H(0, 1, 6), H(L, 1, 6), R(5, 7, 6, 7, 10)),
            'E' or 'É' => U(9, V(1, 0, B), H(0, 1, 9), H(6, 1, 7), H(L, 1, 9), Box(8, 0, 9, 3), Box(8, 11, 9, B), Box(6, 5, 7, 8)),
            'F' => U(9, V(1, 0, B), H(0, 1, 9), H(6, 1, 7), Box(8, 0, 9, 3), Box(6, 5, 7, 8)),
            'G' => U(11, R(5.5, 7, 5.5, 7, 5), R(5.5, 5, 4, 5, 2), R(5.5, 9, 4, 5, 8), Box(8, 1, 9.5, 4), Box(8, 8, 10, 13), H(8, 6.5, 11)),
            'H' => U(12, V(1, 0, B), V(9, 0, B), H(6, 2, 10)),
            'I' or 'Í' => U(4, V(1, 0, B)),
            'J' => U(7, V(4, 0, 10, true, false), R(3, 10, 3, 4, 12)),
            'K' => U(11, V(1, 0, B), D(8, 0, 3, 8, 1.6), D(4, 5, 8.5, B, 2.3), H(0, 7, 11), H(L, 7.5, 11)),
            'L' => U(9, V(1, 0, B), H(L, 1, 9), Box(8, 10, 9, B)),
            'M' => U(14, V(1, 0, B), V(11, 0, B), D(2, 0, 6, 11, 2), D(10.5, 0, 6.5, 11, 1.6)),
            'N' or 'Ñ' => U(12, V(1, 0, B, true, true), V(9, 0, B, true, false), D(1.5, 0, 8.7, B, 2.2)),
            'O' or 'Ó' => U(11, R(5.5, 7, 5.5, 7, 15)),
            'P' => U(10, V(1, 0, B), H(0, 1, 6), H(7, 1, 6), R(5.5, 4, 4.5, 4, 10)),
            'Q' => U(12, R(5.5, 6.5, 5.5, 6.5, 15), D(5, 9.5, 9.5, B, 2)),
            'R' => U(11, V(1, 0, B), H(0, 1, 6), H(6.4, 1, 6), R(5.3, 3.7, 4.3, 3.7, 10), D(4.5, 7, 8.5, B, 2.2), H(L, 8, 11)),
            'S' => U(
                9,
                R(4.5, 3.8, 4.2, 3.8, 5),
                R(4.5, 3.8, 3.8, 3.8, 2),
                R(4.5, 10, 4.5, 4, 10),
                R(4.5, 10, 4, 4, 4),
                D(2.5, 5.8, 4.8, 7.8, 2.4),
                Box(7, 1, 8.3, 4),
                Box(0.2, 10, 1.5, 13)
            ),
            'T' => U(10, V(4, 0, B, false, true), H(0, 0, 10), Box(0, 0, 1, 3), Box(9, 0, 10, 3)),
            'U' or 'Ú' => U(12, V(1, 0, 9, true, false), V(9, 0, 9, true, false), R(6, 9, 5, 5, 12)),
            'V' => U(12, D(1, 0, 5, B, 2.3), D(9, 0, 5.3, B, 1.6), H(0, 0, 4), H(0, 8, 12)),
            'W' => U(16, D(1, 0, 4, B, 2.2), D(7, 0, 4.3, B, 1.5), D(7, 0, 10, B, 2.2), D(13, 0, 10.3, B, 1.5), H(0, 0, 4), H(0, 12, 16)),
            'X' => U(12, D(1, 0, 8.5, B, 2.3), D(9, 0, 1, B, 1.6), H(0, 0, 4), H(0, 8, 12), H(L, 0, 4), H(L, 7.5, 12)),
            'Y' => U(12, D(1, 0, 5, 7, 2.2), D(9, 0, 5.3, 7, 1.6), V(5, 7, B, false, true), H(0, 0, 4), H(0, 8, 12)),
            'Z' => U(10, H(0, 0, 10), H(L, 0, 10), D(7.5, 0, 0.3, B, 2.2), Box(0, 0, 1, 3), Box(9, 11, 10, B)),
            ':' => U(3, Box(0.5, 4, 2.5, 6), Box(0.5, 10, 2.5, 12)),
            _ => throw new Exception("Falta la letra " + ch),
        };
    }

    /// <summary>Una letra tallada en hueso o encendida como una brasa, con el borde negro para que se lea sobre cualquier fondo.</summary>
    public static Img Glyph(char ch, bool lit)
    {
        var (w, f) = Shape(ch);
        var ink = new bool[w, Top + Body];
        for (int y = 0; y < Body; y++)
        for (int x = 0; x < w; x++)
        {
            int n = 0;
            for (int k = 0; k < 16; k++)
                if (f(x + (k % 4 + 0.5) / 4, Rows[y] + (k / 4 + 0.5) / 4))
                    n++;
            ink[x, Top + y] = n >= 7;
        }
        int c = w / 2;
        if ("ÁÉÍÓÚ".Contains(ch))
            foreach (var (x, y) in new[] { (c - 1, 2), (c, 2), (c, 1), (c + 1, 1), (c + 1, 0) })
                if (x < w)
                    ink[x, y] = true;
        if (ch == 'Ñ')
            for (int x = 3; x < w - 3; x++)
                ink[x, x < c ? 1 : 2] = true;
        var img = new Img(w + 2, Top + Body + 2, false); // un píxel de margen alrededor, para el borde
        for (int y = 0; y < Top + Body; y++)
        for (int x = 0; x < w; x++)
            if (ink[x, y])
                for (int dy = 0; dy < 3; dy++)
                for (int dx = 0; dx < 3; dx++)
                    img.Set(x + dx, y + dy, 0, 0, 0);
        for (int y = 0; y < Top + Body; y++)
        for (int x = 0; x < w; x++)
            if (ink[x, y])
            {
                double t = Math.Clamp((y - Top) / (double)(Body - 1), 0, 1),
                    wear = 0.9 + 0.1 * Noise.Rand(x + ch * 7, y, 19);
                if (lit)
                    img.Set(x + 1, y + 1, 255, 240 - 120 * t, 160 - 130 * t); // brasa: el corazón arriba, el rojo abajo
                else
                    img.Set(x + 1, y + 1, (226 - 40 * t) * wear, (214 - 46 * t) * wear, (186 - 50 * t) * wear);
            }
        return img;
    }

    /// <summary>La capucha vista desde muy cerca: paño en capas alrededor de un hueco negro en ojiva; las esquinas quedan libres.</summary>
    public static Img Hood()
    {
        var img = new Img(320, 200, false);
        for (int y = 0; y < 200; y++)
        {
            // media anchura del hueco
            double hole = 118 * Math.Pow(Math.Min(1, (y + 14) / 112.0), 0.45) - (y > 98 ? Math.Pow((y - 98) / 100.0, 2) * 34 : 0);
            double outer = 172 * Math.Sqrt((y + 24) / 120.0);
            for (int x = 0; x < 320; x++)
            {
                double dx = x + 0.5 - 160;
                int side = dx < 0 ? 0 : 1;
                double ax = Math.Abs(dx);
                double h = hole + 1.6 * Math.Sin(y * 0.11 + side * 2) + 0.8 * Noise.Rand(side, y / 2, 23); // la orla, gastada
                double o = outer + 5 * Math.Sin(y * 0.06 + side * 1.7);
                if (ax > o)
                    continue;
                double d = ax - h;
                if (d < 0)
                {
                    img.Set(x, y, 0, 0, 0);
                    continue;
                }
                // capas de paño que caen siguiendo la orla: cada pliegue sube poco a poco y se hunde de golpe
                double ph = d / (11 + y * 0.05) + 0.35 * Math.Sin(y * 0.045 + side * 2.1) + 0.12 * Math.Sin(y * 0.17 + d * 0.1);
                double saw = ph - Math.Floor(ph),
                    v = 0.22 + 0.95 * Math.Pow(1 - saw, 1.4) * Math.Min(1, saw * 9);
                v *= side == 0 ? 1.0 : 0.62; // la luz viene de la izquierda
                v *= 0.9 + 0.2 * Noise.Rand(x, y / 3, 8); // la trama
                if (d < 4)
                    // dobladillo, con sus puntadas
                    v = (side == 0 ? 1.25 : 0.8) * (((y + side * 2) % 6) < 2 && d is > 1.5 and < 3 ? 0.45 : 1);
                else if (d < 6)
                    v = 0.12;
                v *= Math.Clamp((o - ax) / 9, 0.2, 1) * (1 - 0.25 * y / 200);
                img.Set(x, y, 84 * v, 68 * v, 62 * v);
            }
        }
        return img;
    }

    /// <summary>Un ojo de ascua, rasgado hacia el centro; el otro es su reflejo.</summary>
    public static Img Eye(bool right)
    {
        const int W = 25,
            HT = 13;
        var img = new Img(W, HT, false);
        for (int y = 0; y < HT; y++)
        for (int x = 0; x < W; x++)
        {
            double u = ((right ? W - 1 - x : x) - 12) / 12.0,
                v = (y - 6 - u * 2.6) / 6.0; // la punta de dentro, más baja
            double d = Math.Abs(v) / Math.Max(0.05, 0.62 * (1 - u * u));
            double hot = 1 - Math.Sqrt(u * u * 1.5 + v * v * 5);
            if (d < 1)
            {
                if (hot > 0.55)
                    img.Set(x, y, 255, 236, 170);
                else if (hot > 0.2)
                    img.Set(x, y, 250, 128, 40);
                else
                    img.Set(x, y, 176, 34, 16);
            }
            else if (d < 1.9 && u * u < 0.9 && ((x + y) & 1) == 0)
                img.Set(x, y, 74, 10, 8); // el resplandor, tramado
        }
        return img;
    }

    /// <summary>Una vela del menú de volumen: encendida cuenta, apagada no.</summary>
    public static Img Candle(bool lit)
    {
        var img = new Img(9, 20, false);
        for (int y = 9; y < 20; y++)
        for (int x = 2; x < 7; x++)
        {
            double v =
                (lit ? 1 : 0.42)
                * (
                    x == 2 ? 0.7
                    : x == 3 ? 1.05
                    : x == 6 ? 0.45
                    : 0.85
                )
                * (lit ? 1.15 - (y - 9) * 0.045 : 1);
            if (y == 9 && (x == 2 || x == 6))
                continue; // el borde, derretido
            img.Set(x, y, 226 * v, 206 * v, 164 * v);
        }
        img.Rect(1, 12, 1, 15, 190 * (lit ? 0.8 : 0.32), 172 * (lit ? 0.8 : 0.32), 136 * (lit ? 0.8 : 0.32)); // un chorretón de cera
        img.Rect(4, 7, 4, 8, 60, 50, 46); // la mecha
        if (lit)
        {
            string[] s = { "...r.....", "...r.....", "...oo....", "..oyo....", "..oywo...", "..oywo...", "...oyo...", "....o...." };
            for (int y = 0; y < s.Length; y++)
            for (int x = 0; x < 9; x++)
                switch (s[y][x])
                {
                    case 'r':
                        img.Set(x, y, 176, 40, 16);
                        break;
                    case 'o':
                        img.Set(x, y, 246, 120, 34);
                        break;
                    case 'y':
                        img.Set(x, y, 255, 206, 96);
                        break;
                    case 'w':
                        img.Set(x, y, 255, 246, 210);
                        break;
                }
        }
        return img;
    }

    /// <summary>Se añade detrás de todo lo demás, para no mover los números que guardan las partidas.</summary>
    public static void Build(Art art)
    {
        var veil = new Img(8, 8);
        veil.Fill(0, 0, 0);
        art.Add("MENUDARK", veil, dither: 0);
        art.Add("MENUHOOD", Hood(), dither: 5);
        art.Add("MENUEYEL", Eye(false), dither: 0);
        art.Add("MENUEYER", Eye(true), dither: 0);
        var spark = new Img(2, 2);
        spark.Fill(200, 70, 24);
        spark.Set(0, 0, 255, 170, 70);
        art.Add("MENUSPARK", spark, dither: 0);
        art.Add("MENUCANDLE", Candle(false), dither: 0);
        art.Add("MENUCANDLEL", Candle(true), dither: 0);
        foreach (bool lit in new[] { false, true })
        {
            int i = 0;
            foreach (char ch in Chars)
            {
                art.Add((lit ? "BIGFONTL" : "BIGFONT") + (i == 0 ? "" : "_" + i), Glyph(ch, lit), dither: 0);
                i++;
            }
        }
    }
}

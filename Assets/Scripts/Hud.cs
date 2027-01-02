using System;
using UnityEngine;

/// <summary>
/// El marcador y las pantallas. Las medidas son las del lienzo de 320x200 del juego original; lo dibuja la tarjeta gráfica, a la
/// resolución de la pantalla.
/// </summary>
public sealed class Hud
{
    const string Chars = " ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789.,:;!?-+/()'\"%ÑÁÉÍÓÚÜ¡¿=_<>*#";
    readonly Game g;
    readonly MenuView menu;

    // dónde empieza el lienzo y cuánto mide cada punto en la pantalla
    float left,
        ux,
        uy;
    bool armed,
        flame;
    float dusk; // cuánto se ha apagado la presentación detrás del menú
    float ink = 1; // lo opaco que se pinta

    public Hud(Game game)
    {
        g = game;
        menu = new MenuView(game);
    }

    void Pic(float x, float y, int pic, float zoom = 1, float bright = 1, int bottom = 200, bool center = false, int shade = 0)
    {
        var t = BuildData.Tiles[pic];
        float w = t.W * zoom,
            h = t.H * zoom;
        if (center)
        {
            x -= w / 2;
            y -= h / 2;
        }
        float x0 = Mathf.Max(x, 0),
            x1 = Mathf.Min(x + w, 320),
            y0 = Mathf.Max(y, 0),
            y1 = Mathf.Min(y + h, bottom);
        if (x1 <= x0 || y1 <= y0)
            return;
        var r = new Rect(left + x0 * ux, y0 * uy, (x1 - x0) * ux, (y1 - y0) * uy);
        var uv = Rect.MinMaxRect((x0 - x) / w, 1 - (y1 - y) / h, (x1 - x) / w, 1 - (y0 - y) / h);
        if (armed)
        {
            var c = g.HandLight;
            Hd.Weapon.SetColor("_Tint", new Color(c.r, c.g, c.b, 1));
            Hd.Weapon.SetFloat("_Own", flame ? 1 : 0);
            Graphics.DrawTexture(r, Hd.Tex(pic), uv, 0, 0, 0, 0, new Color(1, 1, 1, g.CloakTime > 0 ? 0.35f : 1), Hd.Weapon);
            return;
        }
        float k = Mathf.Clamp01((1 - Mathf.Clamp(shade, 0, 32) / 32f) * bright);
        var old = GUI.color;
        GUI.color = new Color(k, k, k, ink);
        GUI.DrawTextureWithTexCoords(r, Hd.Tex(pic), uv, true);
        GUI.color = old;
    }

    void Text(float x, float y, string s, bool white, bool center)
    {
        if (center)
            x -= s.Length * 3;
        foreach (char ch in s.ToUpperInvariant())
        {
            int c = Chars.IndexOf(ch);
            if (c > 0)
                Pic(x, y, (white ? T.FONTW : T.FONT) + c);
            x += 6;
        }
    }

    void Box(int x, int y, int w, int h, int color)
    {
        Fill(new Rect(left + x * ux, y * uy, w * ux, h * uy), BuildData.Pal[color]);
    }

    static void Fill(Rect r, Color c)
    {
        var o = GUI.color;
        GUI.color = c;
        GUI.DrawTexture(r, Texture2D.whiteTexture);
        GUI.color = o;
    }

    public void Draw()
    {
        float sw = Screen.width,
            sh = Screen.height,
            w = Mathf.Min(sw, sh * 4 / 3),
            viewH = sh * 168 / 200;
        left = (sw - w) / 2;
        ux = w / 320;
        uy = sh / 200;
        if (g.Menu != Game.Page.None)
        {
            dusk = 1;
            menu.Draw();
            return;
        }
        if (g.State == Game.Mode.Over || g.State == Game.Mode.Complete)
        {
            dusk = 1;
            menu.Results();
            return;
        }
        menu.Closed();
        bool show = g.State == Game.Mode.Play || g.State == Game.Mode.Pause;
        if (show)
        {
            GUI.DrawTexture(new Rect(0, 0, sw, viewH), Hd.Develop(), ScaleMode.StretchToFill, false);
            if (g.PainFlash > 0)
                Fill(new Rect(0, 0, sw, viewH), new Color(0.75f, 0, 0, 0.3f));
            if (g.Waking)
                Fill(new Rect(0, 0, sw, viewH), new Color(0, 0, 0, g.WakeFade));
            var old = GUI.color;
            GUI.color = new Color(0.26f, 0.25f, 0.24f);
            float m = sh - viewH;
            GUI.DrawTextureWithTexCoords(new Rect(0, viewH, sw, m), Hd.Tex(T.WALL_ASHLAR), new Rect(0, 0, sw / (m * 2), 0.5f), false);
            GUI.color = old;
        }
        else
        {
            Fill(new Rect(0, 0, sw, sh), Color.black);
            if (g.State != Game.Mode.Ending)
            {
                dusk = Mathf.MoveTowards(dusk, 0, Time.unscaledDeltaTime * 2.5f); // al cerrar el menú vuelve la luz
                float k = g.Stage.Fade * Mathf.Lerp(1, 0.42f, dusk);
                var old = GUI.color;
                GUI.color = new Color(k, k, k);
                GUI.DrawTexture(new Rect(0, 0, sw, sh), Hd.Develop(), ScaleMode.StretchToFill, false);
                GUI.color = old;
                Presentation(sw, sh);
            }
        }
        Compose();
    }

    static Texture2D halo;
    public static Texture2D Halo // una mancha de luz redonda; su corte por el medio sirve para los rayos
    {
        get
        {
            if (halo != null)
                return halo;
            const int N = 64;
            var p = new Color32[N * N];
            for (int y = 0; y < N; y++)
            for (int x = 0; x < N; x++)
            {
                float a = Mathf.Clamp01(1 - new Vector2(x + 0.5f - N / 2, y + 0.5f - N / 2).magnitude / (N / 2));
                p[y * N + x] = new Color32(255, 255, 255, (byte)(255 * a * a));
            }
            halo = new Texture2D(N, N, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            halo.SetPixels32(p);
            halo.Apply();
            return halo;
        }
    }

    static void StartLight()
    {
        Hd.Bolt.mainTexture = Halo;
        Hd.Bolt.SetPass(0);
        GL.Begin(GL.TRIANGLES);
    }

    static void Corner(Vector2 p, float u, float v)
    {
        GL.TexCoord2(u, v);
        GL.Vertex3(p.x, p.y, 0);
    }

    void Glow(float x, float y, float size, Color c) // un resplandor redondo
    {
        StartLight();
        GL.Color(c);
        Vector2 p = new Vector2(left + x * ux, y * uy),
            r = new Vector2(size * uy, 0),
            u = new Vector2(0, size * uy);
        Corner(p - r - u, 0, 0);
        Corner(p + r - u, 1, 0);
        Corner(p + r + u, 1, 1);
        Corner(p - r - u, 0, 0);
        Corner(p + r + u, 1, 1);
        Corner(p - r + u, 0, 1);
        GL.End();
    }

    // un rayo: halo azul ancho, cuerpo celeste y alma blanca, afinándose hacia la punta si es una rama
    void Bolt(Vector2[] path, float size, float force)
    {
        int n = path.Length;
        var p = new Vector2[n];
        for (int i = 0; i < n; i++)
            p[i] = new Vector2(left + path[i].x * ux, path[i].y * uy);
        StartLight();
        foreach (
            var (wide, c) in new[]
            {
                (26f, new Color(0.1f, 0.25f, 0.9f, 0.3f)),
                (9f, new Color(0.2f, 0.45f, 1, 0.6f)),
                (3.4f, new Color(0.75f, 0.9f, 1, 1)),
            }
        )
        {
            GL.Color(new Color(c.r, c.g, c.b, c.a * force));
            Vector2 Side(int i)
            {
                var d = (p[Math.Min(i + 1, n - 1)] - p[Math.Max(i - 1, 0)]).normalized;
                return new Vector2(-d.y, d.x) * (wide * size * uy * 0.5f * (size < 0.7f ? 1 - 0.8f * i / (n - 1) : 1));
            }
            for (int i = 0; i + 1 < n; i++)
            {
                Vector2 a = p[i],
                    b = p[i + 1],
                    q = Side(i),
                    s = Side(i + 1);
                Corner(a - q, 0, 0.5f);
                Corner(a + q, 1, 0.5f);
                Corner(b + s, 1, 0.5f);
                Corner(a - q, 0, 0.5f);
                Corner(b + s, 1, 0.5f);
                Corner(b - s, 0, 0.5f);
            }
        }
        GL.End();
    }

    /// <summary>Un camino quebrado de a a b: cada punto se aparta al azar, menos en los extremos.</summary>
    static Vector2[] Jagged(System.Random r, Vector2 a, Vector2 b, int parts, float wild)
    {
        var p = new Vector2[parts + 1];
        var d = (b - a).normalized;
        var side = new Vector2(-d.y, d.x);
        float bend = ((float)r.NextDouble() * 2 - 1) * wild;
        for (int i = 0; i <= parts; i++)
        {
            float t = i / (float)parts,
                k = Mathf.Sin(t * Mathf.PI);
            p[i] = Vector2.Lerp(a, b, t) + side * (k * bend + Mathf.Min(k * 2, 1) * ((float)r.NextDouble() * 2 - 1) * wild * 0.55f);
        }
        return p;
    }

    void Lightning(Vector2 from, Vector2 to)
    {
        var r = new System.Random((int)(Time.time * 32));
        float Rn(float a, float b) => a + (b - a) * (float)r.NextDouble();
        float k = Rn(0.7f, 1);
        Glow(from.x, from.y, 44 * k, new Color(0.15f, 0.35f, 1, 0.6f));
        Glow(from.x, from.y, 15 * k, new Color(0.8f, 0.92f, 1, 1));
        Glow(to.x, to.y, 30 * k, new Color(0.15f, 0.35f, 1, 0.45f));
        for (int j = 0; j < 4; j++)
        {
            var p = Jagged(r, from, to, 12, j == 0 ? 5 : 15);
            Bolt(p, j == 0 ? 1.7f : 0.8f, j == 0 ? 1 : 0.7f);
            for (int b = 0; b < 2; b++) // ramas que se pierden en el aire
            {
                int i = 2 + r.Next(8);
                var d = (p[i + 1] - p[i]).normalized;
                float a = Rn(0.4f, 1.1f) * (r.Next(2) * 2 - 1),
                    c = Mathf.Cos(a),
                    s = Mathf.Sin(a);
                Bolt(Jagged(r, p[i], p[i] + new Vector2(d.x * c - d.y * s, d.x * s + d.y * c) * Rn(16, 46), 6, 6), 0.45f, 0.8f);
            }
        }
        // las que saltan de la bobina; las del blanco van en el mapa (HdView)
        for (int j = 0; j < 4; j++)
        {
            float a = Rn(0, 6.283f);
            Bolt(Jagged(r, from, from + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * Rn(10, 24), 5, 4), 0.4f, 0.9f);
        }
    }

    static Texture2D duskTex;
    static Texture2D Dusk // de transparente, arriba, a opaco
    {
        get
        {
            if (duskTex != null)
                return duskTex;
            duskTex = new Texture2D(1, 64, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < 64; y++)
                duskTex.SetPixel(0, y, new Color(1, 1, 1, Mathf.SmoothStep(1, 0, y / 63f)));
            duskTex.Apply();
            return duskTex;
        }
    }

    /// <summary>Lo que va sobre la presentación: las bandas de cine, el rótulo y los textos.</summary>
    void Presentation(float sw, float sh)
    {
        var s = g.Stage;
        float now = s.Now,
            u = Mathf.Min(sh, sw * 0.62f) / 100, // para que quepa en pantallas estrechas
            band = sh * 0.085f,
            mid = sw / 2;
        Fill(new Rect(0, 0, sw, band), Color.black);
        Fill(new Rect(0, sh - band, sw, band), Color.black);
        float In(float at, float secs) => Mathf.SmoothStep(0, 1, (now - at) / secs);
        float a = In(TitleStage.LogoAt, 2.6f),
            b = In(TitleStage.LogoAt + 1.8f, 1.6f),
            c = In(TitleStage.LogoAt + 3, 1.2f);
        Color Gold(float k) => new Color(0.93f, 0.72f, 0.40f, k);
        Color Pale(float k) => new Color(0.84f, 0.86f, 0.92f, k);
        if (a > 0)
        {
            var old = GUI.color; // el agua se oscurece bajo los textos
            GUI.color = new Color(0, 0, 0, a * 0.8f);
            GUI.DrawTexture(new Rect(0, sh - 44 * u, sw, 44 * u), Dusk, ScaleMode.StretchToFill, true);
            GUI.color = old;
            // entra despacio, creciendo; al rojo primero y luego se enfría. El destello pasa cada nueve segundos.
            float q = now - TitleStage.LogoAt,
                heat = Mathf.Exp(-q * 0.5f) * 0.9f + 0.10f + 0.05f * Mathf.Sin(now * 2.3f),
                glint = Mathf.Repeat(q - 2.2f, 9) / 1.7f;
            TitleText.Logo(new Vector2(mid, sh - 29.5f * u), 104 * u * (0.94f + 0.06f * Mathf.Min(a + q * 0.004f, 1.15f)), a, heat, glint, s.Flash);
        }
        TitleText.Line(new Vector2(mid, sh - 17.6f * u), "LA FUGA DEL CASTILLO", 3.5f * u, 0.42f - 0.08f * b, Gold(b));
        float blink = 0.78f + 0.22f * Mathf.Cos(now * 2.6f);
        // al principio, pequeño, para quien no quiera esperar
        float early = In(1.5f, 1) * (1 - In(TitleStage.LogoAt - 0.8f, 0.6f));
        TitleText.Line(new Vector2(mid, sh - 3.4f * u), "ENTER: MENÚ", 2 * u, 0.2f, Pale(early * 0.55f));
        TitleText.Line(new Vector2(mid, sh - 11.2f * u), "PULSA ENTER PARA EMPEZAR", 2.8f * u, 0.2f, Pale(c * blink));
        TitleText.Line(new Vector2(mid, sh - 3.4f * u), "© 2026-2027 JON URRUTIA, JAVI URRUTIA", 2.2f * u, 0.16f, Pale(c * 0.8f));
        if (sw > sh * 1.3f)
        {
            float side = sw * 0.14f;
            TitleText.Line(new Vector2(side, sh - 3.4f * u), "C: CARGAR PARTIDA", 2.2f * u, 0.14f, Gold(c * 0.85f));
            TitleText.Line(new Vector2(sw - side, sh - 3.4f * u), "RÉCORD: " + Options.Record, 2.2f * u, 0.14f, Gold(c * 0.85f));
        }
    }

    void Compose()
    {
        long t = Game.Clock;
        if (g.State == Game.Mode.Title)
            return;
        if (g.State == Game.Mode.Ending)
        {
            Ending();
            return;
        }
        if (g.State == Game.Mode.Play)
        {
            if (!g.Waking)
                Weapon();
            else if (g.WakeTime > 1 && g.WakeTime < 5)
                Text(160, 154, "ENTER: SALTAR LA ESCENA", false, true);
            Bar(t);
        }
    }

    // ------------------------------------------------------------------ las letras grandes del final (bigtext de FORT.C)
    const string BigChars = "ABCDEFGHIJKLMNÑOPQRSTUVWXYZÁÉÍÓÚ:";

    void BigText(float y, string s, bool lit, int shade, int bottom, float mid = 160) // centrado; y: borde de arriba de las letras, sin contar el acento
    {
        int w = 0;
        foreach (char ch in s)
        {
            int c = BigChars.IndexOf(ch);
            w += c < 0 ? 6 : BuildData.Tiles[T.BIGFONT + c].W - 1;
        }
        float x = mid - w / 2;
        foreach (char ch in s)
        {
            int c = BigChars.IndexOf(ch);
            if (c < 0)
            {
                x += 6;
                continue;
            }
            Pic(x, y - 5, (lit ? T.BIGFONTL : T.BIGFONT) + c, 1, 1, bottom, false, shade);
            x += BuildData.Tiles[T.BIGFONT + c].W - 1;
        }
    }

    // ------------------------------------------------------------------ el final: los créditos sobre la escena (EndingScene)
    static readonly (int y, bool big, string text)[] credits =
    {
        (0, true, "THE FORTRESS"),
        (20, false, "LA FUGA DEL CASTILLO"),
        (70, false, "PROGRAMMER"),
        (82, true, "JON URRUTIA"),
        (126, false, "ARCHITECT"),
        (138, true, "JAVI URRUTIA"),
        (224, false, "\"LA LIBERTAD NO TIENE PRECIO NI DUEÑO."),
        (238, false, "ES EL ÚLTIMO REFUGIO DEL ALMA"),
        (252, false, "Y LA ÚNICA BANDERA"),
        (266, false, "QUE MERECE LA PENA DEFENDER,"),
        (280, false, "INCLUSO CUANDO TODO PARECE PERDIDO\""),
        (400, true, "FIN"),
    };

    void Ending()
    {
        float s = g.EndingTime,
            end = Game.EndingLength;
        var all = new Rect(0, 0, Screen.width, Screen.height);
        GUI.DrawTexture(all, Hd.Develop(), ScaleMode.StretchToFill, false);
        float show = Mathf.SmoothStep(0, 1, s / 3) * Mathf.SmoothStep(0, 1, (end - s) / 6); // entra y sale en negro
        if (show < 1)
            Fill(all, new Color(0, 0, 0, 1 - show));
        if (s < 12)
            return;
        for (int i = 0; i < credits.Length; i++) // los créditos suben; el último se queda arriba
        {
            var (at, big, text) = credits[i];
            float y = 200 + at - (s - 13) * 7.5f;
            if (i == credits.Length - 1)
                y = Mathf.Max(y, 40);
            ink = show * Mathf.Clamp01((y - 4) / 22) * Mathf.Clamp01((192 - y) / 22); // se deshacen por arriba y por abajo
            if (ink <= 0)
                continue;
            Line(0.8f, 0.9f, 31); // la sombra, para que se lean sobre la luna y las olas
            Line(0, 0, 0);
            void Line(float dx, float dy, int shade)
            {
                if (big)
                {
                    BigText(y + dy, text, true, shade, 200, 160 + dx);
                    return;
                }
                float x = 160 - text.Length * 3 + dx;
                foreach (char ch in text)
                {
                    int c = Chars.IndexOf(ch);
                    if (c > 0)
                        Pic(x, y + dy, T.FONTW + c, shade: shade);
                    x += 6;
                }
            }
        }
        ink = 1;
    }

    static readonly int[] wvx =  { 0, T.WVX1, T.WVX2, T.WVX3, T.WVX4, T.WVX5, T.WVX6, T.WVX7, T.WVX8, T.WVX9 },
        drop =  { 0, 42, 18, 16, 16, 16, 16, 24, 16, 12 };

    void Weapon()
    {
        int w = g.Weapon;
        float bob = g.Moving ? Mathf.Sin(g.SmoothClock * 0.24f) * 8 : 0,
            x = wvx[w] + bob;
        float y = 168 - BuildData.Tiles[T.WV_XBOW + (w - 1) * 2].H - 10 + drop[w] + Mathf.Abs(bob) / 2;
        if (g.ReloadTime > 0)
            y += g.ReloadLeft * 3;
        y += g.Raise * 6;
        if (g.Health <= 0)
            y += 80;
        bool fire = g.FireTime > 0 && g.FireTime > g.FireRate - (w == Game.MG ? 2 : 5);
        if (w == Game.XBow && g.Mag[w] == 0)
            fire = true;
        if (w == Game.Tnt && g.FireTime > 0)
            y += 60;
        if (w == Game.Tnt && g.Ammo[4] == 0)
            y += 200;
        if (w == Game.Bazooka && g.Mag[w] == 0 && g.ReloadTime <= 0)
            fire = true;
        if (w == Game.Tesla)
            fire = g.TeslaBolt > 0;
        if (w == Game.Knife)
            fire = g.FireTime > g.FireRate - 6;
        fire |= g.ShotFlash;
        bool flash = fire && w != Game.XBow && w != Game.Knife;
        if (flash && w != Game.Tnt && w != Game.Bazooka)
            y += 3;
        // el retroceso la echa hacia abajo y hacia quien la lleva
        float back = g.SmoothKick,
            near = 1 + back * 0.07f;
        y += back * 15;
        x -= BuildData.Tiles[T.WV_XBOW + (w - 1) * 2].W * (near - 1) / 2;
        flame = flash;
        armed = true;
        Pic(x, y, T.WV_XBOW + (w - 1) * 2 + (fire ? 1 : 0), near, flash ? 1.2f : 1 - g.Here.FloorShade / 80f, 168);
        armed = false;
        if (w == Game.Tesla && fire && g.Health > 0)
            Lightning(new Vector2(x + T.TESLAMX - T.WVX8, y + T.TESLAMY - T.WVY8), new Vector2(160, 84));
        if (g.Health > 0)
            Pic(160, 84, T.CROSSHAIR, 1, 1, 168, true);
    }

    /// <summary>
    /// El plano, arriba a la izquierda, con las medallas que faltan; las que quedan fuera se asoman al borde, hacia donde están.
    /// Dice si deja sitio a su derecha.
    /// </summary>
    bool Mini()
    {
        const int S = MiniMap.Size;
        var m = g.Map;
        var w = g.W;
        float px = g.X / World.Cell,
            py = g.Y / World.Cell;
        float pulse = 0.75f + 0.25f * Mathf.Sin(Time.time * 5);
        // en la esquina de verdad de la pantalla
        float k = uy,
            x0 = Mathf.Max(5 * uy, 0),
            y0 = 5 * uy,
            size = S * k;
        var box = new Rect(x0, y0, size, size);
        var mid = new Vector2(x0 + size / 2, y0 + size / 2);
        var old = GUI.color;
        Fill(new Rect(x0 - k, y0 - k, size + 2 * k, size + 2 * k), MiniMap.Frame);
        Fill(box, new Color(0.03f, 0.035f, 0.055f));
        GUI.color = Color.white;
        float half = S / 2f;
        float u0 = Mathf.Max(px - half, 0),
            u1 = Mathf.Min(px + half, w.W),
            v0 = Mathf.Max(py - half, 0),
            v1 = Mathf.Min(py + half, w.H);
        if (u1 > u0 && v1 > v0)
            GUI.DrawTextureWithTexCoords(
                new Rect(mid.x + (u0 - px) * k, mid.y + (v0 - py) * k, (u1 - u0) * k, (v1 - v0) * k),
                m.Tex,
                Rect.MinMaxRect(u0 / w.W, 1 - v1 / w.H, u1 / w.W, 1 - v0 / w.H),
                true
            );
        void Mark(float x, float y, Texture tex, float r, Color c)
        {
            float e = half - 3.5f,
                dx = x - px,
                dy = y - py;
            bool far = Mathf.Abs(dx) > e || Mathf.Abs(dy) > e;
            if (far)
            {
                float q = e / Mathf.Max(Mathf.Abs(dx), Mathf.Abs(dy));
                dx *= q;
                dy *= q;
                r *= 0.8f;
            }
            GUI.color = c;
            GUI.DrawTexture(new Rect(mid.x + (dx - r) * k, mid.y + (dy - r) * k, 2 * r * k, 2 * r * k), tex, ScaleMode.ScaleToFit, true);
        }
        foreach (var s in w.Sprites)
            if (s.Stat == Stat.Chest && !s.Dead)
            {
                float x = s.X / World.Cell,
                    y = s.Y / World.Cell;
                Mark(x, y, Halo, 6 * pulse, new Color(1, 0.75f, 0.2f, 0.75f));
                Mark(x, y, Hd.Tex(T.PIECE), 3.6f, Color.white);
            }
        if (g.Pieces >= g.NumPieces)
        {
            Mark(m.ExitX + 0.5f, m.ExitY + 0.5f, Halo, 9 * pulse, new Color(1, 0.4f, 0.1f, 1));
            Mark(m.ExitX + 0.5f, m.ExitY + 0.5f, Halo, 3, Color.white);
        }
        if (g.TargetLevel == g.Level)
        {
            Mark(g.TargetX, g.TargetY, Halo, 7 * pulse, new Color(0.2f, 1, 0.9f, 0.8f));
            Mark(g.TargetX, g.TargetY, MiniMap.Pin, 4, Color.white);
        }
        var back = GUI.matrix;
        GUIUtility.RotateAroundPivot(g.Ang * 360 / 2048, mid);
        GUI.color = Color.white;
        GUI.DrawTexture(new Rect(mid.x - 3.2f * k, mid.y - 3.2f * k, 6.4f * k, 6.4f * k), MiniMap.Arrow);
        GUI.matrix = back;
        GUI.color = old;
        return left > x0 + size;
    }

    void Bar(long t)
    {
        bool play = g.State == Game.Mode.Play && !g.Waking;
        if (play && g.Air < Game.AirMax && g.Health > 0)
        {
            bool low = g.Air < Game.AirMax / 4;
            int n = 100 * g.Air / Game.AirMax;
            Text(160, 132, "OXÍGENO", !(low && (t & 32) != 0), true);
            Box(109, 142, 103, 5, 240);
            Box(110, 142, n, 5, low ? 90 : 152);
        }
        if (play && g.Boss != null && g.BossAwake && !g.BossDead)
        {
            Text(160, 143, "EL SEÑOR DE LA FORTALEZA", false, true);
            Box(69, 153, 183, 5, 240);
            Box(70, 153, 180 * Math.Max(g.Boss.Hp, 0) / Game.BossHp, 5, 90);
        }
        Pic(0, 168, T.STATUSBAR);
        Text(30, 180, g.Health.ToString(), true, false);
        Text(52, 180, "X" + g.Lives, false, false);
        for (int i = 0; i < g.NumPieces; i++)
            Pic(82 + i * 12.6f, 177, i < g.Pieces ? T.PIECE : T.PIECE_OFF, 0.5f);
        Text(198, 180, g.AmmoText, true, false);
        Text(226, 172, g.WeaponSlot.ToString(), false, false);
        Text(279, 180, g.Score.ToString("000000"), false, true);
        if (!play)
            return;
        if (g.DevMode)
            Text(238, 16, "DESARROLLADOR", false, false);
        // el escudo y el doblador, debajo del plano si no caben a su lado
        bool aside = Mini();
        int y = aside ? 4 : 12 + MiniMap.Size;
        if (g.Armor > 0)
        {
            Pic(4, y, T.SHIELD, 0.37f);
            Text(22, y + 4, g.Armor.ToString(), true, false);
            y += 20;
        }
        if (g.DoubleTime > 0)
        {
            Pic(4, y, T.DOUBLER, 0.5f);
            Text(22, y + 4, "X2 " + g.DoubleTime / Game.Tps, (g.DoubleTime / 10 & 1) != 0, false);
            y += 20;
        }
        if (g.CloakTime > 0)
        {
            Text(4, y + 4, "INVISIBLE " + (g.CloakTime + Game.Tps - 1) / Game.Tps, (g.CloakTime / 10 & 1) != 0, false);
            y += 14;
        }
        if (g.MirrorTime > 0)
            Text(4, y + 4, "REBOTE " + (g.MirrorTime + Game.Tps - 1) / Game.Tps, (g.MirrorTime / 10 & 1) != 0, false);
        int s = g.LevelClock / Game.Tps;
        string c = $"{s / 60}:{s % 60:00}";
        Text(316 - c.Length * 6, 4, c, false, false);
        if (g.State == Game.Mode.Play && Time.time < g.MessageUntil)
            Text(160, 20, g.Message, true, true);
    }
}

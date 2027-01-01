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

    // dónde empieza el lienzo y cuánto mide cada punto en la pantalla
    float left,
        ux,
        uy;
    bool armed,
        flame;

    public Hud(Game game)
    {
        g = game;
    }

    void Pic(
        float x,
        float y,
        int pic,
        float zoom = 1,
        float bright = 1,
        int bottom = 200,
        bool center = false,
        int shade = 0,
        bool blend = false
    )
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
        GUI.color = new Color(k, k, k, blend ? 0.5f : 1);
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
        bool show = g.State == Game.Mode.Play || g.State == Game.Mode.Pause;
        if (show)
        {
            GUI.DrawTexture(new Rect(0, 0, sw, viewH), Hd.Develop(), ScaleMode.StretchToFill, false);
            if (g.PainFlash > 0)
                Fill(new Rect(0, 0, sw, viewH), new Color(0.75f, 0, 0, 0.3f));
            if (g.Waking)
                Fill(new Rect(0, 0, sw, viewH), new Color(0, 0, 0, g.WakeFade));
            if (g.State == Game.Mode.Pause)
                Fill(new Rect(0, 0, sw, viewH), new Color(0, 0, 0, 0.6f));
            var old = GUI.color;
            GUI.color = new Color(0.26f, 0.25f, 0.24f);
            float m = sh - viewH;
            GUI.DrawTextureWithTexCoords(new Rect(0, viewH, sw, m), Hd.Tex(T.WALL_ASHLAR), new Rect(0, 0, sw / (m * 2), 0.5f), false);
            GUI.color = old;
        }
        else
        {
            Fill(new Rect(0, 0, sw, sh), Color.black);
            if (g.State != Game.Mode.Ending && left > 1) // a los lados, el mismo castillo en penumbra
            {
                var old = GUI.color;
                GUI.color = new Color(0.22f, 0.22f, 0.24f);
                float cut = sw / sh > 1.6f ? 1.6f / (sw / sh) : 1;
                GUI.DrawTextureWithTexCoords(new Rect(0, 0, sw, sh), Hd.Tex(T.TITLE), new Rect(0, (1 - cut) / 2, 1, cut), false);
                GUI.color = old;
            }
        }
        Compose();
    }

    static Texture2D halo;
    static Texture2D Halo // una mancha de luz redonda; su corte por el medio sirve para los rayos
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

    void Compose()
    {
        long t = Game.Clock;
        if (g.State == Game.Mode.Title)
        {
            if (g.Menu != Game.Page.None)
            {
                Pic(0, 0, T.TITLE, shade: 16);
                MenuScreen(t, 200);
                return;
            }
            Pic(0, 0, T.TITLE);
            Text(160, 24, "THE FORTRESS", true, true);
            Text(160, 36, "LA FUGA DEL CASTILLO", false, true);
            if ((t / 140 & 1) != 0)
                Text(160, 150, "PULSA ENTER PARA EMPEZAR", true, true);
            Text(160, 136, "C: CARGAR PARTIDA", false, true);
            Text(160, 166, "RÉCORD: " + Options.Record, false, true);
            Text(160, 178, "(C) 2026-2027 JON URRUTIA, JAVI URRUTIA", true, true);
            return;
        }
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
        else if (g.State == Game.Mode.Pause)
        {
            MenuScreen(t, 168);
            Bar(t);
        }
        else
            Pic(0, 0, T.TITLE, shade: 16);
        if (g.State == Game.Mode.Over)
        {
            Text(160, 70, "FIN DE LA PARTIDA", true, true);
            Text(160, 96, "PUNTOS: " + g.Score, false, true);
            if (g.NewRecord)
                Text(160, 112, "¡NUEVO RÉCORD!", true, true);
            Text(160, 132, "PULSA ENTER", true, true);
        }
        else if (g.State == Game.Mode.Complete)
        {
            int s = g.LevelClock / Game.Tps;
            Text(160, 36, g.ExitText, true, true);
            Text(160, 60, $"TIEMPO: {s / 60}:{s % 60:00}   BONO: {g.Bonus}", false, true);
            Text(160, 74, $"ENEMIGOS: {g.Kills} DE {g.NumEnemies}   BONO: {g.KillBonus}", false, true);
            Text(160, 88, $"ZONAS SECRETAS: {g.Secrets} DE {g.NumSecrets}", false, true);
            Text(160, 109, "PUNTOS: " + g.Score, true, true);
            if (g.Level + 1 < Game.LevelNames.Length)
                Text(160, 144, "SIGUIENTE: " + Game.LevelNames[g.Level + 1], false, true);
            else
                Text(160, 144, "¡LA FORTALEZA ES TUYA! ¡ERES LIBRE!", true, true);
            Text(160, 156, "PULSA ENTER", true, true);
        }
    }

    // ------------------------------------------------------------------ los menús (menuback, bigtext y volumemenu de FORT.C)
    const string BigChars = "ABCDEFGHIJKLMNÑOPQRSTUVWXYZÁÉÍÓÚ:";

    static int Wave(long t) => Mathf.FloorToInt(2 * Mathf.Sin((t & 2047) * Mathf.PI / 1024) * 0.999f); // de -2 a 1

    void BigText(int y, string s, bool lit, int shade, int bottom, int mid = 160) // centrado; y: borde de arriba de las letras, sin contar el acento
    {
        int w = 0;
        foreach (char ch in s)
        {
            int c = BigChars.IndexOf(ch);
            w += c < 0 ? 6 : BuildData.Tiles[T.BIGFONT + c].W - 1;
        }
        int x = mid - w / 2;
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

    static readonly string[] keysNow =
        {
            "WASD: MOVERSE   RATÓN: MIRAR",
            "BOTÓN IZQ.: DISPARAR   E: ABRIR",
            "ESPACIO: SALTAR   CTRL: AGACHARSE",
            "MAYÚS: CORRER   R: RECARGAR",
        },
        keysOld =
        {
            "FLECHAS: MOVERSE   , Y .: DE LADO",
            "CTRL: DISPARAR   ESPACIO: ABRIR",
            "A: SALTAR   Z: AGACHARSE",
            "RE/AV PÁG: MIRAR   R: RECARGAR",
        };

    /// <summary>El mapa del nivel, en grande, con su panel al lado.</summary>
    void MapScreen(long t)
    {
        const int mid = 259;
        var m = g.SeenMap;
        var a = m.Area;
        var b = g.MapBox;
        var old = GUI.color;
        bool here = g.SeenLevel == g.Level;
        float k = b.height * uy / a.height, // lo que mide una celda en la pantalla
            pulse = 0.75f + 0.25f * Mathf.Sin(Time.unscaledTime * 5);
        var box = new Rect(left + b.x * ux, b.y * uy, a.width * k, a.height * k);
        Fill(new Rect(box.x - uy, box.y - uy, box.width + 2 * uy, box.height + 2 * uy), MiniMap.Frame);
        Fill(box, new Color(0.03f, 0.035f, 0.055f));
        GUI.color = Color.white;
        float mw = g.SeenWorld.W,
            mh = g.SeenWorld.H;
        // el margen puede salirse del plano: se dibuja solo lo que hay
        float u0 = Mathf.Max(a.xMin, 0),
            u1 = Mathf.Min(a.xMax, mw),
            v0 = Mathf.Max(a.yMin, 0),
            v1 = Mathf.Min(a.yMax, mh);
        GUI.DrawTextureWithTexCoords(
            new Rect(box.x + (u0 - a.x) * k, box.y + (v0 - a.y) * k, (u1 - u0) * k, (v1 - v0) * k),
            m.Tex,
            Rect.MinMaxRect(u0 / mw, 1 - v1 / mh, u1 / mw, 1 - v0 / mh),
            true
        );
        void Disc(Vector2 p, Texture tex, float r, Color c)
        {
            GUI.color = c;
            GUI.DrawTexture(new Rect(p.x - r * uy, p.y - r * uy, 2 * r * uy, 2 * r * uy), tex, ScaleMode.ScaleToFit, true);
        }
        Vector2 At(float cx, float cy) => new Vector2(box.x + (cx - a.x) * k, box.y + (cy - a.y) * k);
        Vector2 Key(int y) => new Vector2(left + (mid - 45) * ux, (y + 4) * uy);
        void Chest(Vector2 p)
        {
            Disc(p, Halo, 6 * pulse, new Color(1, 0.75f, 0.2f, 0.75f));
            Disc(p, Hd.Tex(T.PIECE), 3.6f, Color.white);
        }
        void Exit(Vector2 p)
        {
            Disc(p, Halo, 9 * pulse, new Color(1, 0.4f, 0.1f, 1));
            Disc(p, Halo, 3, Color.white);
        }
        void Target(Vector2 p)
        {
            Disc(p, Halo, 7 * pulse, new Color(0.2f, 1, 0.9f, 0.8f));
            Disc(p, MiniMap.Pin, 4, Color.white);
        }
        void Player(Vector2 p, float ang)
        {
            var was = GUI.matrix;
            GUIUtility.RotateAroundPivot(ang * 360 / 2048, p);
            Disc(p, MiniMap.Arrow, 4, Color.white);
            GUI.matrix = was;
        }
        bool exit = g.DevMode || g.Pieces >= Game.NumPieces;
        foreach (var s in g.SeenWorld.Sprites)
            if (s.Stat == Stat.Chest && !s.Dead)
                Chest(At(s.X / World.Cell, s.Y / World.Cell));
        if (exit)
            Exit(At(m.ExitX + 0.5f, m.ExitY + 0.5f));
        if (g.TargetLevel == g.SeenLevel)
            Target(At(g.TargetX, g.TargetY));
        if (here)
            Player(At(g.X / World.Cell, g.Y / World.Cell), g.Ang);
        // la marca: una cruz con el centro libre
        {
            var p = At(g.MarkX, g.MarkY);
            var c = new Color(0.3f, 1, 0.9f, pulse);
            foreach (var (dx, dy) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) })
                Fill(
                    new Rect(
                        p.x + (dx * 4.5f - (dx != 0 ? 2.5f : 0.5f)) * uy,
                        p.y + (dy * 4.5f - (dy != 0 ? 2.5f : 0.5f)) * uy,
                        (dx != 0 ? 5 : 1) * uy,
                        (dy != 0 ? 5 : 1) * uy
                    ),
                    c
                );
        }

        float canvas = left;
        left += (Game.MapMid - mid) * ux; // el panel, pegado a la derecha de la pantalla
        BigText(12, g.MenuTitle, false, 3, 168, mid);
        var name = Game.LevelNames[g.SeenLevel].Split(new[] { ": " }, StringSplitOptions.None);
        Text(mid, 30, name[0], true, true);
        int cut = name[1].Length > 18 ? name[1].LastIndexOf(' ', 18) : -1; // en dos líneas si no cabe
        Text(mid, 41, cut < 0 ? name[1] : name[1].Substring(0, cut), false, true);
        if (cut >= 0)
            Text(mid, 50, name[1].Substring(cut + 1), false, true);
        int row = 62;
        if (here)
        {
            Player(Key(row), 0);
            GUI.color = old;
            Text(mid - 35, row, "TÚ", false, false);
            row += 10;
        }
        Chest(Key(row));
        GUI.color = old;
        Text(mid - 35, row, here ? $"COFRES: {Game.NumPieces - g.Pieces}" : "COFRES", false, false);
        row += 10;
        if (exit)
        {
            Exit(Key(row));
            GUI.color = old;
            Text(mid - 35, row, "SALIDA", false, false);
            row += 10;
        }
        if (g.TargetLevel == g.SeenLevel)
        {
            Target(Key(row));
            GUI.color = old;
            Text(mid - 35, row, "DESTINO", false, false);
        }
        GUI.color = old;
        var items = g.MenuItems;
        for (int i = 0; i < items.Length; i++)
        {
            bool on = i == g.Sel;
            Text(mid, g.RowY(i), on || (g.DevMode && i == 0) ? $"< {items[i]} >" : items[i], on, true);
        }
        Text(mid, 148, "ELIGE EL SITIO CON", false, true);
        Text(mid, 157, "UN CLIC O CON WASD", false, true);
        left = canvas;
    }

    void MenuScreen(long t, int bottom)
    {
        if (g.Menu == Game.Page.Map)
        {
            MapScreen(t);
            return;
        }
        Pic(0, 0, T.MENUHOOD, 1, 1, bottom);
        for (int i = 0; i < 6; i++) // pavesas que suben despacio y se apagan
        {
            long n = t + i * 611;
            int m = 1500 + i * 170;
            float x = 80 + (n / m * 89 + i * 53) % 160 + Mathf.Sin((n * 2 & 2047) * Mathf.PI / 1024) * 4;
            n %= m;
            Pic(x, 160 - n * 140 / m, T.MENUSPARK, 1, 1, bottom, false, (int)(n * 26 / m));
        }
        var items = g.MenuItems;
        int sel = g.Sel,
            look = g.Menu == Game.Page.Volume || g.Menu == Game.Page.Controls ? sel * 2 : Math.Min(sel, 5);
        if (t % 1500 > 36) // los ojos miran la opción elegida y parpadean cada cinco segundos
        {
            int s = 3 + Wave(t * 3);
            Pic(125, 12 + look, T.MENUEYEL, shade: s);
            Pic(170, 12 + look, T.MENUEYER, shade: s);
        }
        BigText(34, g.MenuTitle, false, 3, bottom);
        if (g.Menu == Game.Page.Load || g.Menu == Game.Page.Save)
        {
            for (int i = 0; i < items.Length; i++)
            {
                string s = $"{i + 1}. {items[i] ?? "- VACÍA -"}";
                Text(160, g.RowY(i), i == sel ? $"> {s} <" : s, i == sel, true);
            }
            bool notice = Time.unscaledTime < g.NoticeUntil;
            Text(160, 148, notice ? g.Notice : "FLECHAS Y ENTER - ESC PARA VOLVER", notice, true);
            return;
        }
        for (int i = 0; i < items.Length; i++)
            BigText(g.RowY(i), items[i], i == sel, i == sel ? 1 + Wave(t * 5) : 8, bottom); // la elegida arde
        if (g.State == Game.Mode.Title && Time.unscaledTime < g.NoticeUntil)
            Text(160, 172, g.Notice, true, true);
        if (g.Menu == Game.Page.Records)
        {
            if (Options.Records.Count == 0)
                Text(160, 90, "AÚN NO HAY NINGUNO", false, true);
            for (int i = 0; i < Options.Records.Count; i++)
            {
                var r = Options.Records[i];
                Text(160, 56 + i * 12, $"{i + 1}.  {r.score:000000}  NIVEL {r.level + 1}  {r.date}", i == 0, true);
            }
        }
        if (g.Menu == Game.Page.Pause && sel == 6)
            Text(160, 158, "TODAS LAS ARMAS E INVENCIBLE", false, true);
        if (g.Menu == Game.Page.Volume)
        {
            for (int i = 0; i < 2; i++)
            for (int j = 0, v = i == 0 ? Options.Effects : Options.Music; j < Options.MaxVol; j++)
                Pic(
                    100 + j * 12,
                    69 + i * 40,
                    j < v ? T.MENUCANDLEL : T.MENUCANDLE,
                    shade: i != sel ? 9
                        : j < v && (t / 9 + j * 5) % 7 == 0 ? 3
                        : 0
                );
            if (sel < 2)
                Text(160, 156, "IZQUIERDA Y DERECHA", false, true);
        }
        if (g.Menu == Game.Page.Controls)
        {
            // la barra: un surco con marcas y una vela que se corre
            int x = Game.SliderX + (Options.Sens - 1) * Game.SliderW / (Options.MaxSens - 1);
            for (int i = 0; i < Options.MaxSens; i++)
                Box(Game.SliderX + i * Game.SliderW / (Options.MaxSens - 1), 83, 1, i == Options.DefSens - 1 ? 5 : 2, 241);
            Box(Game.SliderX - 2, 77, Game.SliderW + 5, 5, 241);
            Box(Game.SliderX - 1, 78, Game.SliderW + 3, 3, 240);
            Box(Game.SliderX - 1, 78, x - Game.SliderX + 1, 3, 90);
            Pic(x - 4, 67, T.MENUCANDLEL, shade: sel == 0 ? ((t / 9) % 7 == 0 ? 3 : 0) : 9);
            Text(232, 76, Options.Sens.ToString(), sel == 0, false);
            var k = Options.Classic ? keysOld : keysNow;
            for (int i = 0; i < k.Length; i++)
                Text(160, 108 + i * 10, k[i], false, true);
        }
    }

    // ------------------------------------------------------------------ el final (ending de FORT.C): la barca se aleja hacia la luna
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
        const float Horizon = 112,
            MoonX = 232,
            BoatX = 150;
        float s = g.EndingTime,
            end = Game.EndingLength;
        long t = (long)(s * 280);
        int shade =
            s < 3 ? 31 - (int)(s * 31 / 3)
            : s > end - 6 ? Mathf.Min((int)((s - end + 6) * 32 / 6), 31)
            : 0; // entra y sale en negro
        Pic(0, 0, T.END_SKY, shade: shade);
        foreach (var (pic, y, x) in new[] { (T.END_CLOUDB, 34, t * 470 / 65536f), (T.END_CLOUDA, 2, t * 1000 / 65536f + 170) })
            for (int k = 0; k < 2; k++)
                Pic(k * 512 - x % 512, y, pic, shade: shade, blend: true);
        Pic(0, Horizon, T.END_SEA + (int)(t / 28 % 24), shade: shade);
        Pic(0, 40, T.END_LAND, shade: shade);
        Pic(0, 148, T.END_PIER, shade: shade);

        // d es la distancia (1 = junto al muelle): todo mengua hacia el punto de fuga, bajo la luna
        float f = s > 12 ? Mathf.Min(s - 12, 145) / 145 : 0,
            d = 1 + 9 * (f / 4 + f * f * 3 / 4);
        int row = (int)(t / 90 & 7),
            boat,
            half;
        if (s < 10.5f)
        {
            boat = T.END_BOAT;
            half = 1;
        }
        else if (d < 2)
        {
            boat = T.END_ROWL0 + row;
            half = 1;
        }
        else if (d < 4)
        {
            boat = T.END_ROWM0 + row;
            half = 2;
        }
        else
        {
            boat = T.END_ROWS0 + row;
            half = 4;
        }
        float z = half / d,
            bx = MoonX + (BoatX - MoonX) / d,
            by = Horizon + 56 / d + Mathf.Sin((t * 3 & 2047) * Mathf.PI / 1024) / d;
        Pic(bx - 56f / half * z, by - 44f / half * z, boat, z, shade: shade);

        if (s < 10.5f) // el protagonista anda por el muelle y salta a la barca
        {
            float x = -20 + s * 14.2f,
                y = 158;
            int pic = T.END_WALK0 + (int)(t / 32 % 6);
            if (s >= 10)
            {
                float i = (s - 10) * 512;
                x = 122 + i * 28 / 256;
                y = 158 + i * 8 / 256 - i * (256 - i) / 2048;
                pic = T.END_WALK0 + 1;
            }
            Pic(x - 15, y - 42, pic, shade: shade);
        }
        if (s < 12)
            return;
        for (int i = 0; i < credits.Length; i++) // los créditos suben; el último se queda arriba
        {
            float y = 200 + credits[i].y - Mathf.Floor((s - 12) * 22);
            if (i == credits.Length - 1)
                y = Mathf.Max(y, 18);
            if (y <= -20 || y >= 200)
                continue;
            int w = credits[i].big ? 12 : 6;
            float x = 160 - credits[i].text.Length * w / 2;
            foreach (char ch in credits[i].text)
            {
                int c = Chars.IndexOf(ch);
                if (c > 0)
                {
                    Pic(x + 1, y + 1, T.FONTW + c, w / 6, shade: 31);
                    Pic(x, y, (credits[i].big ? T.FONTW : T.FONT) + c, w / 6, shade: shade);
                }
                x += w;
            }
        }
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
        if (g.Pieces >= Game.NumPieces)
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
        for (int i = 0; i < Game.NumPieces; i++)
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

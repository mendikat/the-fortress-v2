using System;
using UnityEngine;

/// <summary>El marcador y las pantallas, pintados píxel a píxel en un lienzo de 320x200 como en el juego original.</summary>
public sealed class Hud
{
    const string Chars = " ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789.,:;!?-+/()'\"%ÑÁÉÍÓÚÜ¡¿=_<>*#";
    readonly Game g;
    readonly Color32[] px = new Color32[320 * 200];
    readonly Texture2D tex = new Texture2D(320, 200, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
    int frame = -1;

    public Hud(Game game) { g = game; }

    void Put(int x, int y, Color32 c) { if (x >= 0 && y >= 0 && x < 320 && y < 200) px[(199 - y) * 320 + x] = c; }

    void Pic(float x, float y, int pic, float zoom = 1, float bright = 1, int bottom = 200, bool center = false, int shade = 0, bool blend = false)
    {
        if (Hd.On) { PicHd(x, y, pic, zoom, bright, bottom, center, shade, blend); return; }
        shade = Mathf.Clamp(shade, 0, BuildData.ShadeTab.Length / 256 - 1) * 256;
        var t = BuildData.Tiles[pic]; int w = Mathf.RoundToInt(t.W * zoom), h = Mathf.RoundToInt(t.H * zoom);
        int x0 = Mathf.RoundToInt(center ? x - w / 2f : x), y0 = Mathf.RoundToInt(center ? y - h / 2f : y);
        for (int j = Math.Max(0, -y0); j < h && y0 + j < bottom; j++)
            for (int i = Math.Max(0, -x0); i < w && x0 + i < 320; i++)
            {
                int c = t.Pix[Math.Min((int)(j / zoom), t.H - 1) * t.W + Math.Min((int)(i / zoom), t.W - 1)];
                if (c == 255) continue;
                Color32 p = BuildData.Pal[BuildData.ShadeTab[shade + c]];
                if (blend && y0 + j < 200) p = Color32.Lerp(px[(199 - y0 - j) * 320 + x0 + i], p, 0.5f);
                if (bright != 1) p = new Color32((byte)Math.Min(p.r * bright, 255), (byte)Math.Min(p.g * bright, 255), (byte)Math.Min(p.b * bright, 255), 255);
                Put(x0 + i, y0 + j, p);
            }
    }

    void Text(float x, float y, string s, bool white, bool center)
    {
        if (center) x -= s.Length * 3;
        foreach (char ch in s.ToUpperInvariant()) { int c = Chars.IndexOf(ch); if (c > 0) Pic(x, y, (white ? T.FONTW : T.FONT) + c); x += 6; }
    }

    void Box(int x, int y, int w, int h, int color)
    {
        if (Hd.On) { Fill(new Rect(left + x * ux, y * uy, w * ux, h * uy), BuildData.Pal[color]); return; }
         for (int j = 0; j < h; j++) for (int i = 0; i < w; i++) Put(x + i, y + j, BuildData.Pal[color]);
    }

    void Line(float x0, float y0, float x1, float y1, int color)
    {
        int n = Mathf.Max(1, Mathf.CeilToInt(Mathf.Max(Mathf.Abs(x1 - x0), Mathf.Abs(y1 - y0))));
        for (int i = 0; i <= n; i++) Put(Mathf.RoundToInt(Mathf.Lerp(x0, x1, i / (float)n)), Mathf.RoundToInt(Mathf.Lerp(y0, y1, i / (float)n)), BuildData.Pal[color]);
    }

    static void Fill(Rect r, Color c) { var o = GUI.color; GUI.color = c; GUI.DrawTexture(r, Texture2D.whiteTexture); GUI.color = o; }

    public void Draw()
    {
        float sw = Screen.width, sh = Screen.height, w = Mathf.Min(sw, sh * 4 / 3), viewH = sh * 168 / 200;
        if (Hd.On) { DrawHd(sw, sh, w, viewH); return; }
        if (frame != Time.frameCount) { frame = Time.frameCount; Array.Clear(px, 0, px.Length); Compose(); tex.SetPixels32(px); tex.Apply(false); }
        if (g.State != Game.Mode.Play && g.State != Game.Mode.Pause) Fill(new Rect(0, 0, sw, sh), Color.black);
        else
        {
            if (g.Underwater) Fill(new Rect(0, 0, sw, viewH), new Color(0.05f, 0.16f, 0.42f, 0.42f));
            if (g.PainFlash > 0) Fill(new Rect(0, 0, sw, viewH), new Color(0.75f, 0, 0, 0.4f));
            if (g.State != Game.Mode.Play) Fill(new Rect(0, 0, sw, viewH), new Color(0, 0, 0, 0.65f));
            if (g.State == Game.Mode.Pause) { Fill(new Rect(0, 0, (sw - w) / 2, viewH), Color.black); Fill(new Rect((sw + w) / 2, 0, (sw - w) / 2, viewH), Color.black); }
            Fill(new Rect(0, viewH, sw, sh - viewH), new Color(0.1f, 0.1f, 0.11f));
        }
        GUI.DrawTexture(new Rect((sw - w) / 2, 0, w, sh), tex, ScaleMode.StretchToFill, true);
    }

    // ------------------------------------------------------------------ lo mismo, con las teselas a x4 y dibujado por la tarjeta gráfica
    float left, ux, uy; bool armed, flame;

    void PicHd(float x, float y, int pic, float zoom, float bright, int bottom, bool center, int shade, bool blend)
    {
        var t = BuildData.Tiles[pic]; float w = t.W * zoom, h = t.H * zoom; if (center) { x -= w / 2; y -= h / 2; }
        float x0 = Mathf.Max(x, 0), x1 = Mathf.Min(x + w, 320), y0 = Mathf.Max(y, 0), y1 = Mathf.Min(y + h, bottom); if (x1 <= x0 || y1 <= y0) return;
        var r = new Rect(left + x0 * ux, y0 * uy, (x1 - x0) * ux, (y1 - y0) * uy); var uv = Rect.MinMaxRect((x0 - x) / w, 1 - (y1 - y) / h, (x1 - x) / w, 1 - (y0 - y) / h);
        if (armed)
        {
            var c = g.HandLight; Hd.Weapon.SetColor("_Tint", new Color(c.r, c.g, c.b, 1)); Hd.Weapon.SetFloat("_Own", flame ? 1 : 0); Graphics.DrawTexture(r, Hd.Tex(pic), uv, 0, 0, 0, 0, Color.white, Hd.Weapon); return;
        }
        float k = Mathf.Clamp01((1 - Mathf.Clamp(shade, 0, 32) / 32f) * bright); var old = GUI.color; GUI.color = new Color(k, k, k, blend ? 0.5f : 1); GUI.DrawTextureWithTexCoords(r, Hd.Tex(pic), uv, true); GUI.color = old;
    }

    static Texture2D halo;
    static Texture2D Halo                                   // una mancha de luz redonda; su corte por el medio sirve para los rayos
    {
        get
        {
            if (halo != null) return halo; const int N = 64; var p = new Color32[N * N];
            for (int y = 0; y < N; y++) for (int x = 0; x < N; x++) { float a = Mathf.Clamp01(1 - new Vector2(x + 0.5f - N / 2, y + 0.5f - N / 2).magnitude / (N / 2)); p[y * N + x] = new Color32(255, 255, 255, (byte)(255 * a * a)); }
            halo = new Texture2D(N, N, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp }; halo.SetPixels32(p); halo.Apply(); return halo;
        }
    }
    static void StartLight() { Hd.Bolt.mainTexture = Halo; Hd.Bolt.SetPass(0); GL.Begin(GL.TRIANGLES); }
    static void Corner(Vector2 p, float u, float v) { GL.TexCoord2(u, v); GL.Vertex3(p.x, p.y, 0); }

    void Glow(float x, float y, float size, Color c)        // un resplandor redondo
    {
        StartLight(); GL.Color(c); Vector2 p = new Vector2(left + x * ux, y * uy), r = new Vector2(size * uy, 0), u = new Vector2(0, size * uy);
        Corner(p - r - u, 0, 0); Corner(p + r - u, 1, 0); Corner(p + r + u, 1, 1); Corner(p - r - u, 0, 0); Corner(p + r + u, 1, 1); Corner(p - r + u, 0, 1); GL.End();
    }

    void Bolt(Vector2[] path, float size, float force)      // un rayo: halo azul ancho, cuerpo celeste y alma blanca, afinándose hacia la punta si es una rama
    {
        int n = path.Length; var p = new Vector2[n]; for (int i = 0; i < n; i++) p[i] = new Vector2(left + path[i].x * ux, path[i].y * uy);
        StartLight();
        foreach (var (wide, c) in new[] { (26f, new Color(0.1f, 0.25f, 0.9f, 0.3f)), (9f, new Color(0.2f, 0.45f, 1, 0.6f)), (3.4f, new Color(0.75f, 0.9f, 1, 1)) })
        {
            GL.Color(new Color(c.r, c.g, c.b, c.a * force));
            Vector2 Side(int i) { var d = (p[Math.Min(i + 1, n - 1)] - p[Math.Max(i - 1, 0)]).normalized; return new Vector2(-d.y, d.x) * (wide * size * uy * 0.5f * (size < 0.7f ? 1 - 0.8f * i / (n - 1) : 1)); }
            for (int i = 0; i + 1 < n; i++)
            {
                Vector2 a = p[i], b = p[i + 1], q = Side(i), s = Side(i + 1);
                Corner(a - q, 0, 0.5f); Corner(a + q, 1, 0.5f); Corner(b + s, 1, 0.5f); Corner(a - q, 0, 0.5f); Corner(b + s, 1, 0.5f); Corner(b - s, 0, 0.5f);
            }
        }
        GL.End();
    }

    /// <summary>Un camino quebrado de a a b: cada punto se aparta al azar, menos en los extremos.</summary>
    static Vector2[] Jagged(System.Random r, Vector2 a, Vector2 b, int parts, float wild)
    {
        var p = new Vector2[parts + 1]; var d = (b - a).normalized; var side = new Vector2(-d.y, d.x); float bend = ((float)r.NextDouble() * 2 - 1) * wild;
        for (int i = 0; i <= parts; i++) { float t = i / (float)parts, k = Mathf.Sin(t * Mathf.PI); p[i] = Vector2.Lerp(a, b, t) + side * (k * bend + Mathf.Min(k * 2, 1) * ((float)r.NextDouble() * 2 - 1) * wild * 0.55f); }
        return p;
    }

    void Lightning(Vector2 from, Vector2 to)
    {
        var r = new System.Random((int)(Time.time * 32)); float Rn(float a, float b) => a + (b - a) * (float)r.NextDouble();
        void Draw(Vector2[] p, float size, float force)
        {
            if (Hd.On) { Bolt(p, size, force); return; }
            int w = size > 0.9f ? 2 : size > 0.5f ? 1 : 0;
            for (int i = 0; i + 1 < p.Length; i++) for (int o = -w; o <= w; o++) { Line(p[i].x + o, p[i].y, p[i + 1].x + o, p[i + 1].y, 152); Line(p[i].x, p[i].y + o, p[i + 1].x, p[i + 1].y + o, 152); }
            for (int i = 0; i + 1 < p.Length; i++) { Line(p[i].x, p[i].y, p[i + 1].x, p[i + 1].y, 241); if (w > 1) Line(p[i].x + 1, p[i].y, p[i + 1].x + 1, p[i + 1].y, 241); }
        }
        if (Hd.On) { float k = Rn(0.7f, 1); Glow(from.x, from.y, 44 * k, new Color(0.15f, 0.35f, 1, 0.6f)); Glow(from.x, from.y, 15 * k, new Color(0.8f, 0.92f, 1, 1)); Glow(to.x, to.y, 30 * k, new Color(0.15f, 0.35f, 1, 0.45f)); }
        for (int j = 0; j < 4; j++)
        {
            var p = Jagged(r, from, to, 12, j == 0 ? 5 : 15); Draw(p, j == 0 ? 1.7f : 0.8f, j == 0 ? 1 : 0.7f);
            for (int b = 0; b < 2; b++)                     // ramas que se pierden en el aire
            {
                int i = 2 + r.Next(8); var d = (p[i + 1] - p[i]).normalized; float a = Rn(0.4f, 1.1f) * (r.Next(2) * 2 - 1), c = Mathf.Cos(a), s = Mathf.Sin(a);
                Draw(Jagged(r, p[i], p[i] + new Vector2(d.x * c - d.y * s, d.x * s + d.y * c) * Rn(16, 46), 6, 6), 0.45f, 0.8f);
            }
        }
        for (int j = 0; j < 4; j++) { float a = Rn(0, 6.283f); Draw(Jagged(r, from, from + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * Rn(10, 24), 5, 4), 0.4f, 0.9f); }      // las que saltan de la bobina
        if (!Hd.On) for (int j = 0; j < 7; j++) { float a = Rn(0, 6.283f); Draw(Jagged(r, to, to + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * Rn(8, 24), 5, 4), 0.4f, 1); }  // en los mejorados, estas van en el mapa (HdView)
    }

    void DrawHd(float sw, float sh, float w, float viewH)
    {
        left = (sw - w) / 2; ux = w / 320; uy = sh / 200; bool show = g.State == Game.Mode.Play || g.State == Game.Mode.Pause;
        if (show)
        {
            GUI.DrawTexture(new Rect(0, 0, sw, viewH), Hd.Develop(), ScaleMode.StretchToFill, false);
            if (g.PainFlash > 0) Fill(new Rect(0, 0, sw, viewH), new Color(0.75f, 0, 0, 0.3f));
            if (g.State == Game.Mode.Pause) Fill(new Rect(0, 0, sw, viewH), new Color(0, 0, 0, 0.6f));
            var old = GUI.color; GUI.color = new Color(0.26f, 0.25f, 0.24f); float m = sh - viewH; GUI.DrawTextureWithTexCoords(new Rect(0, viewH, sw, m), Hd.Tex(T.WALL_ASHLAR), new Rect(0, 0, sw / (m * 2), 0.5f), false); GUI.color = old;
        }
        else
        {
            Fill(new Rect(0, 0, sw, sh), Color.black);
            if (g.State != Game.Mode.Ending && left > 1)            // a los lados, el mismo castillo en penumbra
            { var old = GUI.color; GUI.color = new Color(0.22f, 0.22f, 0.24f); float cut = sw / sh > 1.6f ? 1.6f / (sw / sh) : 1; GUI.DrawTextureWithTexCoords(new Rect(0, 0, sw, sh), Hd.Tex(T.TITLE), new Rect(0, (1 - cut) / 2, 1, cut), false); GUI.color = old; }
        }
        Compose();
    }

    void Compose()
    {
        long t = Game.Clock;
        if (g.State == Game.Mode.Title)
        {
            if (g.Menu != Game.Page.None) { Pic(0, 0, T.TITLE, shade: 16); MenuScreen(t, 200); return; }
            Pic(0, 0, T.TITLE);
            Text(160, 24, "THE FORTRESS", true, true); Text(160, 36, "LA FUGA DEL CASTILLO", false, true);
            if ((t / 140 & 1) != 0) Text(160, 150, "PULSA ENTER PARA EMPEZAR", true, true);
            Text(160, 136, "C: CARGAR PARTIDA", false, true); Text(160, 166, "RÉCORD: " + Options.Record, false, true);
            Text(160, 178, "(C) 2026-2027 JON URRUTIA, JAVI URRUTIA", true, true);
            return;
        }
        if (g.State == Game.Mode.Ending) { Ending(); return; }
        if (g.State == Game.Mode.Play) { Weapon(); Bar(t); }
        else if (g.State == Game.Mode.Pause) { MenuScreen(t, 168); Bar(t); }
        else Pic(0, 0, T.TITLE, shade: 16);
        if (g.State == Game.Mode.Over)
        {
            Text(160, 70, "FIN DE LA PARTIDA", true, true); Text(160, 96, "PUNTOS: " + g.Score, false, true); if (g.NewRecord) Text(160, 112, "¡NUEVO RÉCORD!", true, true);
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
            if (g.Level + 1 < Game.LevelNames.Length) Text(160, 144, "SIGUIENTE: " + Game.LevelNames[g.Level + 1], false, true);
            else Text(160, 144, "¡LA FORTALEZA ES TUYA! ¡ERES LIBRE!", true, true);
            Text(160, 156, "PULSA ENTER", true, true);
        }
    }

    // ------------------------------------------------------------------ los menús (menuback, bigtext y volumemenu de FORT.C)
    const string BigChars = "ABCDEFGHIJKLMNÑOPQRSTUVWXYZÁÉÍÓÚ:";
    static int Wave(long t) => Mathf.FloorToInt(2 * Mathf.Sin((t & 2047) * Mathf.PI / 1024) * 0.999f);      // de -2 a 1

    void BigText(int y, string s, bool lit, int shade, int bottom)     // centrado; y: borde de arriba de las letras, sin contar el acento
    {
        int w = 0;
        foreach (char ch in s) { int c = BigChars.IndexOf(ch); w += c < 0 ? 6 : BuildData.Tiles[T.BIGFONT + c].W - 1; }
        int x = 160 - w / 2;
        foreach (char ch in s)
        {
            int c = BigChars.IndexOf(ch); if (c < 0) { x += 6; continue; }
            Pic(x, y - 5, (lit ? T.BIGFONTL : T.BIGFONT) + c, 1, 1, bottom, false, shade); x += BuildData.Tiles[T.BIGFONT + c].W - 1;
        }
    }

    static readonly string[] keysNow = { "WASD: MOVERSE   RATÓN: MIRAR", "BOTÓN IZQ.: DISPARAR   E: ABRIR", "ESPACIO: SALTAR   CTRL: AGACHARSE", "MAYÚS: CORRER   R: RECARGAR" },
        keysOld = { "FLECHAS: MOVERSE   , Y .: DE LADO", "CTRL: DISPARAR   ESPACIO: ABRIR", "A: SALTAR   Z: AGACHARSE", "RE/AV PÁG: MIRAR   R: RECARGAR" };

    void MenuScreen(long t, int bottom)
    {
        Pic(0, 0, T.MENUHOOD, 1, 1, bottom);
        for (int i = 0; i < 6; i++)                  // pavesas que suben despacio y se apagan
        {
            long n = t + i * 611; int m = 1500 + i * 170;
            float x = 80 + (n / m * 89 + i * 53) % 160 + Mathf.Sin((n * 2 & 2047) * Mathf.PI / 1024) * 4; n %= m;
            Pic(x, 160 - n * 140 / m, T.MENUSPARK, 1, 1, bottom, false, (int)(n * 26 / m));
        }
        var items = g.MenuItems; int sel = g.Sel, look = g.Menu == Game.Page.Volume || g.Menu == Game.Page.Controls ? sel * 2 : Math.Min(sel, 5);
        if (t % 1500 > 36)                           // los ojos miran la opción elegida y parpadean cada cinco segundos
        {
            int s = 3 + Wave(t * 3); Pic(125, 12 + look, T.MENUEYEL, shade: s); Pic(170, 12 + look, T.MENUEYER, shade: s);
        }
        BigText(34, g.MenuTitle, false, 3, bottom);
        if (g.Menu == Game.Page.Load || g.Menu == Game.Page.Save)
        {
            for (int i = 0; i < items.Length; i++)
            {
                string s = $"{i + 1}. {items[i] ?? "- VACÍA -"}"; Text(160, g.RowY(i), i == sel ? $"> {s} <" : s, i == sel, true);
            }
            Text(160, 148, "FLECHAS Y ENTER - ESC PARA VOLVER", false, true); return;
        }
        for (int i = 0; i < items.Length; i++) BigText(g.RowY(i), items[i], i == sel, i == sel ? 1 + Wave(t * 5) : 8, bottom);     // la elegida arde
        if (g.State == Game.Mode.Title && Time.unscaledTime < g.NoticeUntil) Text(160, 172, g.Notice, true, true);
        if (g.Menu == Game.Page.Records)
        {
            if (Options.Records.Count == 0) Text(160, 90, "AÚN NO HAY NINGUNO", false, true);
            for (int i = 0; i < Options.Records.Count; i++) { var r = Options.Records[i]; Text(160, 56 + i * 12, $"{i + 1}.  {r.score:000000}  NIVEL {r.level + 1}  {r.date}", i == 0, true); }
        }
        if (g.Menu == Game.Page.Pause && sel == 6) Text(160, 158, "TODAS LAS ARMAS E INVENCIBLE", false, true);
        if (g.Menu == Game.Page.Volume)
        {
            for (int i = 0; i < 2; i++)
                for (int j = 0, v = i == 0 ? Options.Effects : Options.Music; j < Options.MaxVol; j++)
                    Pic(100 + j * 12, 69 + i * 40, j < v ? T.MENUCANDLEL : T.MENUCANDLE, shade: i != sel ? 9 : j < v && (t / 9 + j * 5) % 7 == 0 ? 3 : 0);
            if (sel < 2) Text(160, 156, "IZQUIERDA Y DERECHA", false, true);
        }
        if (g.Menu == Game.Page.Controls)
        {
            // la barra: un surco con marcas y una vela que se corre
            int x = Game.SliderX + (Options.Sens - 1) * Game.SliderW / (Options.MaxSens - 1);
            for (int i = 0; i < Options.MaxSens; i++) Box(Game.SliderX + i * Game.SliderW / (Options.MaxSens - 1), 83, 1, i == Options.DefSens - 1 ? 5 : 2, 241);
            Box(Game.SliderX - 2, 77, Game.SliderW + 5, 5, 241); Box(Game.SliderX - 1, 78, Game.SliderW + 3, 3, 240); Box(Game.SliderX - 1, 78, x - Game.SliderX + 1, 3, 90);
            Pic(x - 4, 67, T.MENUCANDLEL, shade: sel == 0 ? ((t / 9) % 7 == 0 ? 3 : 0) : 9);
            Text(232, 76, Options.Sens.ToString(), sel == 0, false);
            var k = Options.Classic ? keysOld : keysNow;
            for (int i = 0; i < k.Length; i++) Text(160, 108 + i * 10, k[i], false, true);
        }
    }

    // ------------------------------------------------------------------ el final (ending de FORT.C): la barca se aleja hacia la luna
    static readonly (int y, bool big, string text)[] credits = { (0, true, "THE FORTRESS"), (20, false, "LA FUGA DEL CASTILLO"), (70, false, "PROGRAMMER"), (82, true, "JON URRUTIA"),
        (126, false, "ARCHITECT"), (138, true, "JAVI URRUTIA"),
        (224, false, "\"LA LIBERTAD NO TIENE PRECIO NI DUEÑO."), (238, false, "ES EL ÚLTIMO REFUGIO DEL ALMA"), (252, false, "Y LA ÚNICA BANDERA"), (266, false, "QUE MERECE LA PENA DEFENDER,"), (280, false, "INCLUSO CUANDO TODO PARECE PERDIDO\""),
        (400, true, "FIN") };

    void Ending()
    {
        const float Horizon = 112, MoonX = 232, BoatX = 150;
        float s = g.EndingTime, end = Game.EndingLength; long t = (long)(s * 280);
        int shade = s < 3 ? 31 - (int)(s * 31 / 3) : s > end - 6 ? Mathf.Min((int)((s - end + 6) * 32 / 6), 31) : 0;           // entra y sale en negro
        Pic(0, 0, T.END_SKY, shade: shade);
        foreach (var (pic, y, x) in new[] { (T.END_CLOUDB, 34, t * 470 / 65536f), (T.END_CLOUDA, 2, t * 1000 / 65536f + 170) })
            for (int k = 0; k < 2; k++) Pic(k * 512 - x % 512, y, pic, shade: shade, blend: true);
        Pic(0, Horizon, T.END_SEA + (int)(t / 28 % 24), shade: shade); Pic(0, 40, T.END_LAND, shade: shade); Pic(0, 148, T.END_PIER, shade: shade);

        // d es la distancia (1 = junto al muelle): todo mengua hacia el punto de fuga, bajo la luna
        float f = s > 12 ? Mathf.Min(s - 12, 145) / 145 : 0, d = 1 + 9 * (f / 4 + f * f * 3 / 4); int row = (int)(t / 90 & 7), boat, half;
        if (s < 10.5f) { boat = T.END_BOAT; half = 1; }
        else if (d < 2) { boat = T.END_ROWL0 + row; half = 1; }
        else if (d < 4) { boat = T.END_ROWM0 + row; half = 2; }
        else { boat = T.END_ROWS0 + row; half = 4; }
        float z = half / d, bx = MoonX + (BoatX - MoonX) / d, by = Horizon + 56 / d + Mathf.Sin((t * 3 & 2047) * Mathf.PI / 1024) / d;
        Pic(bx - 56f / half * z, by - 44f / half * z, boat, z, shade: shade);

        if (s < 10.5f)                               // el protagonista anda por el muelle y salta a la barca
        {
            float x = -20 + s * 14.2f, y = 158; int pic = T.END_WALK0 + (int)(t / 32 % 6);
            if (s >= 10) { float i = (s - 10) * 512; x = 122 + i * 28 / 256; y = 158 + i * 8 / 256 - i * (256 - i) / 2048; pic = T.END_WALK0 + 1; }
            Pic(x - 15, y - 42, pic, shade: shade);
        }
        if (s < 12) return;
        for (int i = 0; i < credits.Length; i++)     // los créditos suben; el último se queda arriba
        {
            float y = 200 + credits[i].y - Mathf.Floor((s - 12) * 22); if (i == credits.Length - 1) y = Mathf.Max(y, 18);
            if (y <= -20 || y >= 200) continue;
            int w = credits[i].big ? 12 : 6; float x = 160 - credits[i].text.Length * w / 2;
            foreach (char ch in credits[i].text)
            {
                int c = Chars.IndexOf(ch);
                if (c > 0) { Pic(x + 1, y + 1, T.FONTW + c, w / 6, shade: 31); Pic(x, y, (credits[i].big ? T.FONTW : T.FONT) + c, w / 6, shade: shade); }
                x += w;
            }
        }
    }

    static readonly int[] wvx = { 0, T.WVX1, T.WVX2, T.WVX3, T.WVX4, T.WVX5, T.WVX6, T.WVX7, T.WVX8, T.WVX9 }, drop = { 0, 42, 18, 16, 16, 16, 16, 24, 16, 12 };

    void Weapon()
    {
        int w = g.Weapon;
        float bob = g.Moving ? Mathf.Sin((Hd.On ? g.SmoothClock : g.LevelClock) * 0.24f) * 8 : 0, x = wvx[w] + bob;
        float y = 168 - BuildData.Tiles[T.WV_XBOW + (w - 1) * 2].H - 10 + drop[w] + Mathf.Abs(bob) / 2;
        if (g.ReloadTime > 0) y += g.ReloadLeft * 3;
        y += g.Raise * 6; if (g.Health <= 0) y += 80;
        bool fire = g.FireTime > 0 && g.FireTime > g.FireRate - (w == Game.MG ? 2 : 5);
        if (w == Game.XBow && g.Mag[w] == 0) fire = true;
        if (w == Game.Tnt && g.FireTime > 0) y += 60;
        if (w == Game.Tnt && g.Ammo[4] == 0) y += 200;
        if (w == Game.Bazooka && g.Mag[w] == 0 && g.ReloadTime <= 0) fire = true;
        if (w == Game.Tesla) fire = g.TeslaBolt > 0;
        if (w == Game.Knife) fire = g.FireTime > g.FireRate - 6;
        bool flash = fire && w != Game.XBow && w != Game.Knife;
        if (flash && w != Game.Tnt && w != Game.Bazooka) y += 3;
        flame = flash; armed = true; Pic(x, y, T.WV_XBOW + (w - 1) * 2 + (fire ? 1 : 0), 1, flash ? 1.2f : 1 - g.Here.FloorShade / 80f, 168); armed = false;
        if (w == Game.Tesla && fire && g.Health > 0)
            Lightning(new Vector2(x + T.TESLAMX - T.WVX8, y + T.TESLAMY - T.WVY8), new Vector2(160, 84));
        if (g.Health > 0) Pic(160, 84, T.CROSSHAIR, 1, 1, 168, true);
    }

    /// <summary>El plano, arriba a la izquierda, con las medallas que faltan; las que quedan fuera se asoman al borde, hacia donde están. Dice si deja sitio a su derecha.</summary>
    bool Mini(long t)
    {
        const int R = MiniMap.Half, S = MiniMap.Size; var m = g.Map; var w = g.W; float px = g.X / World.Cell, py = g.Y / World.Cell; bool lit = (t & 64) != 0; float pulse = 0.75f + 0.25f * Mathf.Sin(Time.time * 5);
        if (!Hd.On)
        {
            const int O = 5; int cx = Mathf.FloorToInt(px), cy = Mathf.FloorToInt(py); void Dot(int x, int y, Color32 c, int r) { for (int j = -r; j <= r; j++) for (int i = -r; i <= r; i++) if (Mathf.Abs(i) + Mathf.Abs(j) <= r) Put(O + R + x + i, O + R + y + j, c); }
            for (int j = -1; j <= S; j++) for (int i = -1; i <= S; i++) { if (i < 0 || j < 0 || i == S || j == S) { Put(O + i, O + j, MiniMap.Frame); continue; } var c = m.At(cx + i - R, cy + j - R); Put(O + i, O + j, c.a == 0 ? MiniMap.Back : c); }
            foreach (var s in w.Sprites) if (s.Stat == Stat.Chest && !s.Dead) Dot(Mathf.Clamp(Mathf.FloorToInt(s.X / World.Cell) - cx, -R + 2, R - 2), Mathf.Clamp(Mathf.FloorToInt(s.Y / World.Cell) - cy, -R + 2, R - 2), lit ? MiniMap.Gold : new Color32(190, 140, 30, 255), 2);
            if (g.Pieces >= Game.NumPieces) Dot(Mathf.Clamp(m.ExitX - cx, -R + 2, R - 2), Mathf.Clamp(m.ExitY - cy, -R + 2, R - 2), lit ? MiniMap.Open : MiniMap.Gold, 2);
            float a = g.Ang * Mathf.PI / 1024; Dot(0, 0, Color.white, 1); for (int i = 2; i < 5; i++) Put(O + R + Mathf.RoundToInt(Mathf.Cos(a) * i), O + R + Mathf.RoundToInt(Mathf.Sin(a) * i), Color.white); return false;
        }
        float k = uy, x0 = Mathf.Max(5 * uy, 0), y0 = 5 * uy, size = S * k; var box = new Rect(x0, y0, size, size); var mid = new Vector2(x0 + size / 2, y0 + size / 2); var old = GUI.color;      // en la esquina de verdad de la pantalla
        Fill(new Rect(x0 - k, y0 - k, size + 2 * k, size + 2 * k), MiniMap.Frame); Fill(box, new Color(0.03f, 0.035f, 0.055f)); GUI.color = Color.white; float half = S / 2f;
        float u0 = Mathf.Max(px - half, 0), u1 = Mathf.Min(px + half, w.W), v0 = Mathf.Max(py - half, 0), v1 = Mathf.Min(py + half, w.H);
        if (u1 > u0 && v1 > v0) GUI.DrawTextureWithTexCoords(new Rect(mid.x + (u0 - px) * k, mid.y + (v0 - py) * k, (u1 - u0) * k, (v1 - v0) * k), m.Tex, Rect.MinMaxRect(u0 / w.W, 1 - v1 / w.H, u1 / w.W, 1 - v0 / w.H), true);
        void Mark(float x, float y, Texture tex, float r, Color c) { float e = half - 3.5f, dx = x - px, dy = y - py; bool far = Mathf.Abs(dx) > e || Mathf.Abs(dy) > e; if (far) { float q = e / Mathf.Max(Mathf.Abs(dx), Mathf.Abs(dy)); dx *= q; dy *= q; r *= 0.8f; } GUI.color = c; GUI.DrawTexture(new Rect(mid.x + (dx - r) * k, mid.y + (dy - r) * k, 2 * r * k, 2 * r * k), tex, ScaleMode.ScaleToFit, true); }
        foreach (var s in w.Sprites) if (s.Stat == Stat.Chest && !s.Dead) { float x = s.X / World.Cell, y = s.Y / World.Cell; Mark(x, y, Halo, 6 * pulse, new Color(1, 0.75f, 0.2f, 0.75f)); Mark(x, y, Hd.Tex(T.PIECE), 3.6f, Color.white); }
        if (g.Pieces >= Game.NumPieces) { Mark(m.ExitX + 0.5f, m.ExitY + 0.5f, Halo, 9 * pulse, new Color(1, 0.4f, 0.1f, 1)); Mark(m.ExitX + 0.5f, m.ExitY + 0.5f, Halo, 3, Color.white); }
        var back = GUI.matrix; GUIUtility.RotateAroundPivot(g.Ang * 360 / 2048, mid); GUI.color = Color.white; GUI.DrawTexture(new Rect(mid.x - 3.2f * k, mid.y - 3.2f * k, 6.4f * k, 6.4f * k), MiniMap.Arrow); GUI.matrix = back; GUI.color = old;
        return left > x0 + size;
    }

    void Bar(long t)
    {
        bool play = g.State == Game.Mode.Play;
        if (play && g.Air < Game.AirMax && g.Health > 0)
        {
            bool low = g.Air < Game.AirMax / 4; int n = 100 * g.Air / Game.AirMax;
            Text(160, 132, "OXÍGENO", !(low && (t & 32) != 0), true);
            Box(109, 142, 103, 5, 240); Box(110, 142, n, 5, low ? 90 : 152);
        }
        if (play && g.Boss != null && g.BossAwake && !g.BossDead)
        {
            Text(160, 143, "EL SEÑOR DE LA FORTALEZA", false, true);
            Box(69, 153, 183, 5, 240); Box(70, 153, 180 * Math.Max(g.Boss.Hp, 0) / Game.BossHp, 5, 90);
        }
        Pic(0, 168, T.STATUSBAR);
        Text(30, 180, g.Health.ToString(), true, false); Text(52, 180, "X" + g.Lives, false, false);
        for (int i = 0; i < Game.NumPieces; i++) Pic(82 + i * 12.6f, 177, i < g.Pieces ? T.PIECE : T.PIECE_OFF, 0.5f);
        Text(198, 180, g.AmmoText, true, false); Text(226, 172, g.WeaponSlot.ToString(), false, false); Text(279, 180, g.Score.ToString("000000"), false, true);
        if (!play) return;
        if (g.DevMode) Text(238, 16, "DESARROLLADOR", false, false);
        bool aside = Mini(t); int y = aside ? 4 : 12 + MiniMap.Size;        // el escudo y el doblador, debajo del plano si no caben a su lado
        if (g.Armor > 0) { Pic(4, y, T.SHIELD, 0.37f); Text(22, y + 4, g.Armor.ToString(), true, false); y += 20; }
        if (g.DoubleTime > 0) { Pic(4, y, T.DOUBLER, 0.5f); Text(22, y + 4, "X2 " + g.DoubleTime / Game.Tps, (g.DoubleTime / 10 & 1) != 0, false); }
        int s = g.LevelClock / Game.Tps; string c = $"{s / 60}:{s % 60:00}"; Text(316 - c.Length * 6, 4, c, false, false);
        if (g.State == Game.Mode.Play && Time.time < g.MessageUntil) Text(160, 20, g.Message, true, true);
    }
}

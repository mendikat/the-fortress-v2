using System;
using UnityEngine;

/// <summary>Los menús: a la izquierda, la lista; a la derecha, en un panel de cristal, lo que se abre. Las medidas están en MenuLayout.cs.</summary>
public sealed class MenuView
{
    enum Icon
    {
        Play,
        Load,
        Save,
        Sound,
        Controls,
        Crown,
        Exit,
        Place,
        Gear,
        Back,
        Clock,
        Heart,
        Shield,
        Star,
        Bolt,
        Tip,
        Swords,
        Key,
        Target,
        Arrow,
        Empty,
    }

    static readonly Color gold = new Color(0.93f, 0.72f, 0.40f),
        pale = new Color(0.84f, 0.86f, 0.92f),
        hot = new Color(1, 0.90f, 0.72f),
        dim = new Color(0.56f, 0.57f, 0.63f),
        ember = new Color(1, 0.46f, 0.14f),
        glass = new Color(0.035f, 0.038f, 0.055f, 0.62f);

    readonly Game g;
    Material mat;
    RenderTexture soft; // lo de detrás, desenfocado
    float u, // la medida de todo: Game.U
        open, // de 0 a 1, lo que ha entrado el menú
        side, // lo que ha entrado el panel de la derecha
        told, // los segundos que llevan a la vista los resultados
        blur,
        navY,
        alpha = 1; // lo opaco que se pinta
    readonly float[] lit = new float[12], // lo encendida que está cada opción
        navLit = new float[12],
        bands = new float[48],
        heard = new float[1024];
    Game.Page page,
        nav;
    static float Dt => Mathf.Min(Time.unscaledDeltaTime, 0.05f);

    public MenuView(Game game)
    {
        g = game;
    }

    /// <summary>Sin menú: la próxima vez vuelve a entrar desde el principio.</summary>
    public void Closed()
    {
        open = side = told = 0;
        page = nav = Game.Page.None;
    }

    // ------------------------------------------------------------------ las piezas
    void Quad(Rect r, int pass, Color c, Texture tex = null, bool screen = true)
    {
        float sw = Screen.width,
            sh = Screen.height;
        var uv = screen ? Rect.MinMaxRect(r.x / sw, 1 - r.yMax / sh, r.xMax / sw, 1 - r.y / sh) : new Rect(0, 0, 1, 1);
        Graphics.DrawTexture(r, tex != null ? tex : Texture2D.whiteTexture, uv, 0, 0, 0, 0, c, mat, pass);
    }

    static Rect Grow(Rect r, float by) => new Rect(r.x - by, r.y - by, r.width + 2 * by, r.height + 2 * by);

    void Shape(Rect r, float round, float line)
    {
        mat.SetVector("_Mid", new Vector4(r.center.x, Screen.height - r.center.y));
        mat.SetVector("_Box", new Vector4(r.width / 2, r.height / 2, round, line));
        mat.SetFloat("_Alpha", alpha);
    }

    void Glass(Rect r, float round, Color fill, Color edge, float glow = 0)
    {
        Shape(r, round * u, Mathf.Max(1, u * 0.14f));
        mat.SetColor("_Edge", edge);
        mat.SetFloat("_Glow", glow);
        Quad(Grow(r, 5 * u), 1, fill);
    }

    /// <summary>Una tarjeta: on, lo elegida que está, de 0 a 1.</summary>
    void Card(Rect r, float on)
    {
        var edge = Color.Lerp(new Color(0.5f, 0.52f, 0.6f, 0.28f), new Color(ember.r, ember.g, ember.b, 0.95f), on);
        Glass(r, 1, new Color(0.06f, 0.062f, 0.08f, 0.55f), edge, on * 0.8f);
        if (on > 0.01f)
            Blade(r, on, 1);
    }

    /// <summary>La brasa que enciende lo elegido.</summary>
    void Blade(Rect r, float on, float round = 0.3f)
    {
        Shape(r, round * u, 0);
        Quad(Grow(r, 3 * u), 2, new Color(1, 1, 1, on));
    }

    void Draw(Icon i, float x, float y, float size, Color c, float glow = 0, float turn = 0)
    {
        Shape(new Rect(x - size / 2 * u, y - size / 2 * u, size * u, size * u), 0, 0);
        mat.SetFloat("_Icon", (int)i);
        mat.SetFloat("_Turn", turn * Mathf.PI / 2);
        mat.SetFloat("_Glow", glow);
        c.a *= alpha;
        Quad(new Rect(x - size * u, y - size * u, 2 * size * u, 2 * size * u), 4, c);
    }

    /// <summary>Un texto en la línea base y. align: 0, empieza en x; 1, acaba en x. wide: si no cabe, mengua.</summary>
    void Text(string s, float x, float y, float em, Color c, float align = 0, float space = 0.06f, float wide = 0)
    {
        em *= u;
        if (wide > 0)
            em *= Mathf.Min(1, wide / TitleText.Width(s, em, space));
        c.a *= alpha;
        TitleText.Line(new Vector2(x, y), s, em, space, c, align);
    }

    void Rule(float x, float y, float wide, Color c, bool left = false) // una línea que nace en x y se apaga hacia un lado
    {
        var r = new Rect(left ? x - wide : x, Mathf.Round(y), wide, Mathf.Max(1, Mathf.Round(u * 0.14f)));
        Shape(r, 0, 0);
        mat.SetFloat("_Turn", left ? 1 : 0);
        Quad(r, 7, c);
    }

    /// <summary>Una tecla dibujada, con su borde izquierdo en x. Devuelve lo que ocupa.</summary>
    float Cap(string s, float x, float y, float tall, bool draw = true)
    {
        float em = tall * 0.44f;
        int arrow = s.Length == 1 ? "→↑←↓".IndexOf(s[0]) : -1;
        float w = arrow >= 0 ? tall * u : Mathf.Max(tall * u, TitleText.Width(s, em * u, 0.05f) + tall * 0.75f * u);
        if (!draw)
            return w;
        var r = new Rect(x, y - tall / 2 * u, w, tall * u);
        Glass(new Rect(r.x, r.y + 0.35f * u, r.width, r.height), 0.7f, new Color(0.02f, 0.02f, 0.03f, 0.9f), new Color(0.4f, 0.38f, 0.38f, 0.35f));
        Glass(r, 0.7f, new Color(0.17f, 0.17f, 0.20f, 0.92f), new Color(0.78f, 0.72f, 0.64f, 0.75f));
        if (arrow >= 0)
            Draw(Icon.Arrow, r.center.x, r.center.y, tall * 0.55f, hot, 0, arrow);
        else
            Text(s, r.center.x, r.center.y + em * 0.36f * u, em, hot, 0.5f, 0.05f);
        return w;
    }

    static float Ease(float t) => 1 - Mathf.Pow(1 - Mathf.Clamp01(t), 3);

    // ------------------------------------------------------------------ el fondo
    /// <summary>haze: lo desenfocado que se ve; light: la luz que le queda; shade: hasta dónde llega la sombra de la izquierda.</summary>
    void Backdrop(bool pause, float haze, float light, float shade)
    {
        float sw = Screen.width,
            sh = Screen.height;
        var scene = Hd.Develop();
        // la partida se veía sobre la barra de estado: se agranda hasta llenar la pantalla, sin deformarla
        float crop = Mathf.Min(1, sw / sh * scene.height / scene.width);
        var window = new Vector4(crop, 1, (1 - crop) / 2, 0);
        int w = Mathf.Max((int)sw / 4, 32),
            h = Mathf.Max((int)sh / 4, 18);
        if (soft == null || soft.width != w || soft.height != h)
        {
            if (soft != null)
            {
                soft.Release();
                UnityEngine.Object.Destroy(soft);
            }
            soft = new RenderTexture(w, h, 0, RenderTextureFormat.ARGB32) { name = "Menú", filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
        }
        var old = RenderTexture.active;
        RenderTexture Temp(int k)
        {
            var r = RenderTexture.GetTemporary(w / k, h / k, 0, RenderTextureFormat.ARGB32);
            r.filterMode = FilterMode.Bilinear;
            r.wrapMode = TextureWrapMode.Clamp;
            return r;
        }
        RenderTexture a = Temp(1),
            b = Temp(2),
            c = Temp(4);
        mat.SetVector("_Crop", window);
        Graphics.Blit(scene, a, mat, 8);
        mat.SetVector("_Crop", new Vector4(1, 1, 0, 0));
        Graphics.Blit(a, b, mat, 8);
        Graphics.Blit(b, c, mat, 8);
        Graphics.Blit(c, b, mat, 9);
        Graphics.Blit(b, soft, mat, 9);
        RenderTexture.ReleaseTemporary(a);
        RenderTexture.ReleaseTemporary(b);
        RenderTexture.ReleaseTemporary(c);
        RenderTexture.active = old;

        blur = Mathf.MoveTowards(blur, haze, Dt * 4);
        mat.SetTexture("_Soft", soft);
        mat.SetVector("_Crop", window);
        mat.SetVector("_Screen", new Vector4(sw, sh, u, 0));
        mat.SetFloat("_Clock", Time.unscaledTime % 3600);
        mat.SetFloat("_Blur", blur * Ease(open));
        mat.SetFloat("_Dim", (pause ? 1 : g.Stage.Fade) * Mathf.Lerp(1, light, Ease(open)));
        mat.SetFloat("_Side", shade);
        mat.SetFloat("_Alpha", Ease(open));
        Quad(new Rect(0, 0, sw, sh), 0, Color.white, scene);
    }

    // ------------------------------------------------------------------ la pantalla entera
    void Begin()
    {
        u = Game.U;
        open = Mathf.Min(open + Dt * 2.6f, 1);
        if (mat != null)
            return;
        mat = new Material(Resources.Load<Shader>("FortMenuHD"));
        mat.SetTexture("_Clouds", Weather.Clouds);
    }

    public void Draw()
    {
        Begin();
        bool pause = g.State == Game.Mode.Pause;
        told = 0;
        if (page != g.Menu)
        {
            page = g.Menu;
            side = 0;
            Array.Clear(lit, 0, lit.Length);
        }
        side = Mathf.Min(side + Dt * 3, 1);
        for (int i = 0; i < lit.Length; i++)
            lit[i] = Mathf.Lerp(lit[i], i == g.Sel ? 1 : 0, 1 - Mathf.Exp(-Dt * 16));
        alpha = 1;
        bool sub = g.Menu != g.NavPage;
        Backdrop(
            pause,
            sub ? 1 : pause ? 0.6f : 0,
            sub ? 0.7f : pause ? 0.85f : 0.95f,
            g.Menu == Game.Page.Map ? 0.25f : (Game.NavX + 82) / Game.Wide
        );
        if (page == Game.Page.Map)
            Map();
        else
        {
            Navigation(pause);
            alpha = Ease(side);
            float from = (1 - alpha) * 5 * u; // entra desde la derecha
            switch (page)
            {
                case Game.Page.Pause:
                    Progress(from);
                    break;
                case Game.Page.Volume:
                    Volume(from);
                    break;
                case Game.Page.Controls:
                    Controls(from);
                    break;
                case Game.Page.Load:
                case Game.Page.Save:
                    Slots(from);
                    break;
                case Game.Page.Records:
                    Records(from);
                    break;
            }
        }
        alpha = Ease(open);
        Footer(pause);
        Notice();
        alpha = 1;
    }

    static readonly Icon[] mainIcons = { Icon.Play, Icon.Load, Icon.Save, Icon.Sound, Icon.Controls, Icon.Crown, Icon.Exit },
        pauseIcons = { Icon.Play, Icon.Place, Icon.Save, Icon.Load, Icon.Sound, Icon.Controls, Icon.Gear, Icon.Exit };

    void Navigation(bool pause)
    {
        var p = g.NavPage;
        bool here = p == page;
        int sel = g.NavSel;
        var items = g.Items(p);
        float x0 = Game.NavX * u,
            y0 = Game.NavY * u,
            goal = g.NavRow(sel).y;
        if (nav != p)
        {
            nav = p;
            navY = goal;
            Array.Clear(navLit, 0, navLit.Length);
        }
        navY = Mathf.Lerp(navY, goal, 1 - Mathf.Exp(-Dt * 20));
        alpha = Ease(open * 1.4f);
        float now = Time.unscaledTime;
        TitleText.Logo(
            new Vector2(x0 + 29.5f * u, y0 + 15.5f * u),
            62 * u,
            alpha,
            0.12f + 0.05f * Mathf.Sin(now * 2.3f),
            Mathf.Repeat(now, 9) / 1.7f,
            pause ? 0 : g.Stage.Flash
        );
        if (pause)
            Text("PAUSA", x0 + 29.5f * u, y0 + 26.5f * u, 2.6f, gold, 0.5f, 0.5f);
        else
            Text("LA FUGA DEL CASTILLO", x0 + 29.5f * u, y0 + 26.5f * u, 2.1f, gold, 0.5f, 0.34f);
        var row = g.NavRow(0);
        alpha = Ease(open * 1.2f) * (here ? 1 : 0.55f);
        Blade(new Rect(row.x, navY + 0.35f * u, row.width, row.height - 0.7f * u), 1);
        for (int i = 0; i < items.Length; i++)
        {
            var r = g.NavRow(i);
            navLit[i] = Mathf.Lerp(navLit[i], i == sel ? 1 : 0, 1 - Mathf.Exp(-Dt * 16));
            float on = navLit[i],
                inn = Ease(open * 2.2f - i * 0.12f), // entran una tras otra
                x = r.x + (on * 1.4f - (1 - inn) * 8) * u,
                mid = r.center.y;
            bool usable = g.Usable(p, i);
            alpha = inn * (usable ? 1 : 0.42f) * (here || i == sel ? 1 : 0.5f);
            var c = Color.Lerp(pale, hot, on);
            Draw((p == Game.Page.Pause ? pauseIcons : mainIcons)[i], x + 4.4f * u, mid, 2.7f + 0.3f * on, Color.Lerp(dim, gold, on), 0.5f * on);
            int cut = items[i].IndexOf(": ");
            string s = cut < 0 ? items[i] : items[i].Substring(0, cut);
            Text(s, x + 8.6f * u, mid + 1.02f * u, 2.75f + 0.15f * on, c, 0, 0.07f, 45 * u);
            if (cut >= 0)
                Switch(r.xMax - 9 * u, mid, g.DevMode);
        }
        alpha = 1;
    }

    void Switch(float x, float y, bool on)
    {
        var r = new Rect(x, y - 1.35f * u, 5.4f * u, 2.7f * u);
        Glass(r, 1.35f, on ? new Color(0.85f, 0.36f, 0.08f, 0.95f) : new Color(0.1f, 0.1f, 0.13f, 0.85f), on ? hot : dim, on ? 0.6f : 0);
        float k = 0.95f * u,
            cx = on ? r.xMax - 1.35f * u : r.x + 1.35f * u;
        Glass(new Rect(cx - k, y - k, 2 * k, 2 * k), 0.95f, on ? new Color(1, 0.95f, 0.85f, 1) : new Color(0.55f, 0.56f, 0.6f, 1), Color.clear);
    }

    /// <summary>El panel de la derecha con su título. Devuelve dónde está.</summary>
    Rect Panel(Icon icon, string title, string note, float from)
    {
        var p = g.Pane;
        p.x += from;
        Glass(p, 1.6f, glass, new Color(0.75f, 0.66f, 0.55f, 0.5f));
        Draw(icon, p.x + 7.4f * u, p.y + 6.6f * u, 4, gold, 0.5f);
        Text(title, p.x + 11.6f * u, p.y + 8 * u, 4, hot, 0, 0.1f);
        if (note != "")
            Text(note, p.xMax - 5 * u, p.y + 7.8f * u, 1.8f, dim, 1, 0.12f);
        Rule(p.x + 5 * u, p.y + 11.4f * u, p.width - 10 * u, new Color(ember.r, ember.g, ember.b, 0.8f));
        return p;
    }

    void BackButton(int i, float from)
    {
        var r = g.Row(i);
        r.x += from;
        Card(r, lit[i]);
        Draw(Icon.Back, r.x + 4.2f * u, r.center.y, 2.5f, Color.Lerp(dim, gold, lit[i]));
        Text("VOLVER", r.x + 8 * u, r.center.y + 0.95f * u, 2.5f, Color.Lerp(pale, hot, lit[i]), 0, 0.1f);
    }

    static string Clock(int ticks)
    {
        int s = ticks / Game.Tps;
        return s >= 3600 ? $"{s / 3600}:{s / 60 % 60:00}:{s % 60:00}" : $"{s / 60}:{s % 60:00}";
    }

    static (string number, string name) Level(int i)
    {
        var s = Game.LevelNames[i];
        int cut = s.IndexOf(": ");
        return (s.Substring(0, cut), s.Substring(cut + 2));
    }

    // ------------------------------------------------------------------ en la pausa, cómo va la partida
    void Progress(float from)
    {
        var (number, name) = Level(g.Level);
        var p = Panel(Icon.Shield, number, "TU FUGA", from);
        float x = p.x + 5 * u,
            wide = p.width - 10 * u;
        Text(name, x, p.y + 19 * u, 4.6f, pale, 0, 0.06f, wide);
        void Gauge(float y, Icon icon, string label, float v, Color c)
        {
            Draw(icon, x + 1.6f * u, y, 3.2f, c, 0.5f);
            Text(label, x + 5 * u, y - 0.3f * u, 1.9f, dim, 0, 0.14f);
            Text(Mathf.CeilToInt(Mathf.Max(v, 0)).ToString(), x + wide, y - 0.1f * u, 2.8f, hot, 1);
            var r = new Rect(x + 5 * u, y + 1 * u, wide - 5 * u, 1 * u);
            Glass(r, 0.5f, new Color(0.02f, 0.02f, 0.03f, 0.9f), new Color(0.5f, 0.5f, 0.55f, 0.4f));
            if (v > 0)
                Glass(new Rect(r.x, r.y, Mathf.Max(r.width * Mathf.Min(v / 100, 1), u), r.height), 0.5f, c, Color.clear, 0);
        }
        Gauge(p.y + 27 * u, Icon.Heart, "SALUD", g.Health, new Color(0.90f, 0.22f, 0.13f));
        Gauge(p.y + 34.5f * u, Icon.Shield, "ARMADURA", g.Armor, new Color(0.38f, 0.60f, 0.92f));
        var tiles = new[]
        {
            (Icon.Clock, "TIEMPO", Clock(g.LevelClock)),
            (Icon.Star, "PUNTOS", g.Score.ToString()),
            (Icon.Heart, "VIDAS", g.Lives.ToString()),
            (Icon.Crown, "MEDALLAS", $"{g.Pieces}/{g.NumPieces}"),
            (Icon.Swords, "ENEMIGOS", $"{g.Kills}/{g.NumEnemies}"),
            (Icon.Key, "SECRETOS", $"{g.Secrets}/{g.NumSecrets}"),
        };
        float gap = 2 * u,
            w = (wide - 2 * gap) / 3,
            h = 15 * u;
        for (int i = 0; i < tiles.Length; i++)
        {
            var (icon, label, value) = tiles[i];
            var r = new Rect(x + i % 3 * (w + gap), p.y + 41 * u + i / 3 * (h + gap), w, h);
            Card(r, 0);
            Draw(icon, r.x + 3.6f * u, r.y + 3.9f * u, 2.6f, gold, 0.3f);
            Text(label, r.x + 6.4f * u, r.y + 4.6f * u, 1.7f, dim, 0, 0.1f, w - 7.5f * u);
            Text(value, r.x + 2.3f * u, r.y + 12 * u, 4.4f, pale, 0, 0.04f, w - 4 * u);
        }
    }

    // ------------------------------------------------------------------ nivel superado y fin de la partida
    public void Results()
    {
        Begin();
        told += Mathf.Min(Time.unscaledDeltaTime, 0.25f);
        alpha = 1;
        Backdrop(false, 0.55f, 0.6f, 0.00001f);
        bool won = g.State == Game.Mode.Complete,
            last = g.Level + 1 >= Game.LevelNames.Length;
        float In(float at) => Ease((told - at) * 2.2f); // cada cosa entra a su tiempo
        var tint = won ? gold : new Color(0.92f, 0.24f, 0.14f);
        var (number, name) = Level(g.Level);
        float w = 104 * u,
            h = (won ? 76 : 70) * u;
        alpha = In(0);
        var p = new Rect((Screen.width - w) / 2, (Screen.height - h) / 2 - 2 * u + (1 - alpha) * 5 * u, w, h);
        float mid = p.center.x,
            x = p.x + 7 * u,
            wide = w - 14 * u;
        Glass(p, 1.8f, glass, new Color(tint.r, tint.g, tint.b, 0.7f), 0.45f);
        Draw(won ? Icon.Crown : Icon.Swords, mid, p.y + 8.5f * u, 6, tint, 0.9f);
        Text(won ? number + " SUPERADO" : $"{number}: {name}", mid, p.y + 16.5f * u, 2, tint, 0.5f, 0.3f, wide);
        Text(won ? g.ExitText : "FIN DE LA PARTIDA", mid, p.y + 23.4f * u, won ? 4 : 5.2f, hot, 0.5f, 0.05f, wide);
        Rule(mid, p.y + 26.6f * u, wide / 2, new Color(ember.r, ember.g, ember.b, 0.8f));
        Rule(mid, p.y + 26.6f * u, wide / 2, new Color(ember.r, ember.g, ember.b, 0.8f), true);

        int secrets = g.NumSecrets - g.Secrets;
        string Bonus(int n) => n > 0 ? "BONO: " + n : "SIN BONO";
        var tiles = new[]
        {
            (Icon.Clock, "TIEMPO", Clock(g.LevelClock), Bonus(g.Bonus), g.Bonus > 0),
            (Icon.Swords, "ENEMIGOS", $"{g.Kills}/{g.NumEnemies}", Bonus(g.KillBonus), g.KillBonus > 0),
            (Icon.Key, "SECRETOS", $"{g.Secrets}/{g.NumSecrets}", secrets > 0 ? "TE FALTAN: " + secrets : "TODOS", secrets <= 0),
        };
        float gap = 2 * u,
            tw = (wide - 2 * gap) / 3,
            th = (won ? 18 : 14) * u;
        for (int i = 0; i < tiles.Length; i++)
        {
            var (icon, label, value, note, good) = tiles[i];
            alpha = In(0.3f + i * 0.16f);
            var r = new Rect(x + i * (tw + gap), p.y + 30.5f * u + (1 - alpha) * 3 * u, tw, th);
            Card(r, 0);
            Draw(icon, r.x + 3.6f * u, r.y + 3.9f * u, 2.6f, gold, 0.3f);
            Text(label, r.x + 6.4f * u, r.y + 4.6f * u, 1.7f, dim, 0, 0.1f, tw - 7.5f * u);
            Text(value, r.x + 2.3f * u, r.y + 11.5f * u, 4.4f, pale, 0, 0.04f, tw - 4 * u);
            if (won)
                Text(note, r.x + 2.3f * u, r.y + 15.9f * u, 1.7f, good ? gold : dim, 0, 0.1f, tw - 4 * u);
        }

        // los puntos suben hasta el total, con los bonos ya dentro
        alpha = In(0.8f);
        float y = p.y + (won ? 60.5f : 56.5f) * u,
            k = Ease((told - 0.9f) / 1.1f);
        int from = won ? g.Score - g.Bonus - g.KillBonus : 0,
            score = Mathf.RoundToInt(Mathf.Lerp(from, g.Score, k));
        Text("PUNTOS", mid, y - 6.3f * u, 1.8f, dim, 0.5f, 0.3f);
        Text(score.ToString(), mid, y, 6.4f, Color.Lerp(hot, gold, 1 - k), 0.5f, 0.04f);
        alpha = In(1.3f);
        y = p.yMax - 5.2f * u;
        if (won)
        {
            string next = last ? "¡LA FORTALEZA ES TUYA! ¡ERES LIBRE!" : "SIGUIENTE: " + Level(g.Level + 1).name;
            Text(next, mid, y, 2.3f, last ? gold : pale, 0.5f, 0.1f, wide);
        }
        else if (g.NewRecord)
        {
            float n = TitleText.Width("¡NUEVO RÉCORD!", 2.5f * u, 0.12f);
            var r = new Rect(mid - n / 2 - 5.5f * u, y - 4 * u, n + 11 * u, 6 * u);
            Glass(r, 3, new Color(0.20f, 0.13f, 0.05f, 0.85f), gold, 0.6f + 0.3f * Mathf.Sin(Time.unscaledTime * 4));
            Draw(Icon.Crown, r.x + 4 * u, r.center.y, 2.6f, gold, 0.7f);
            Text("¡NUEVO RÉCORD!", r.x + 7 * u, r.center.y + 0.9f * u, 2.5f, hot, 0, 0.12f);
        }
        else
            Text("RÉCORD: " + Options.Record, mid, y, 2.3f, dim, 0.5f, 0.12f);

        // la tecla para seguir
        alpha = In(1.5f) * (0.8f + 0.2f * Mathf.Cos(Time.unscaledTime * 2.6f));
        string what = won && !last ? "SIGUIENTE NIVEL" : won ? "CONTINUAR" : "VOLVER AL MENÚ";
        float cap = Cap("ENTER", 0, 0, 4, false),
            all = cap + 1.4f * u + TitleText.Width(what, 2.2f * u, 0.12f);
        y = (p.yMax + Screen.height) / 2;
        Cap("ENTER", mid - all / 2, y, 4);
        Text(what, mid - all / 2 + cap + 1.4f * u, y + 0.8f * u, 2.2f, pale, 0, 0.12f);
        alpha = 1;
    }

    // ------------------------------------------------------------------ volumen
    void Slider(int i, float from, Icon icon, string label, string value, float v, int ticks)
    {
        var r = g.Row(i);
        r.x += from;
        float on = lit[i];
        Card(r, on);
        Draw(icon, r.x + 5 * u, r.y + 4 * u, 3, Color.Lerp(dim, gold, on), 0.5f * on);
        Text(label, r.x + 8.6f * u, r.y + 5 * u, 2.8f, Color.Lerp(pale, hot, on), 0, 0.09f);
        Text(value, r.xMax - 4 * u, r.y + 5.3f * u, 3.8f, Color.Lerp(pale, hot, on), 1, 0.02f);
        var b = g.Bar(i);
        b.x += from;
        Shape(new Rect(b.x, b.center.y - u, b.width, 2 * u), 0, 0);
        mat.SetFloat("_Value", v);
        mat.SetFloat("_Ticks", ticks);
        mat.SetFloat("_On", on);
        Quad(Grow(b, 2.5f * u), 3, Color.white);
    }

    void Volume(float from)
    {
        Panel(Icon.Sound, "VOLUMEN", "", from);
        int top = Options.MaxVol;
        Slider(0, from, Icon.Bolt, "EFECTOS", Options.Effects.ToString(), Options.Effects / (float)top, top + 1);
        Slider(1, from, Icon.Sound, "MÚSICA", Options.Music.ToString(), Options.Music / (float)top, top + 1);
        // lo que suena ahora mismo, de grave a agudo
        AudioListener.GetSpectrumData(heard, 0, FFTWindow.BlackmanHarris);
        for (int i = 0; i < bands.Length; i++)
        {
            int a = (int)Mathf.Pow(2, 1 + i * 7.4f / bands.Length),
                b = Mathf.Max(a + 1, (int)Mathf.Pow(2, 1 + (i + 1) * 7.4f / bands.Length));
            float m = 0;
            for (int k = a; k < b; k++)
                m = Mathf.Max(m, heard[k]);
            float h = Mathf.Clamp01((Mathf.Log10(m * (1 + i * 0.25f) + 1e-6f) + 4.2f) / 3.4f);
            bands[i] = h > bands[i] ? Mathf.Lerp(bands[i], h, 0.6f) : Mathf.Max(h, bands[i] - Dt * 1.1f);
        }
        var p = g.Pane;
        var r = new Rect(p.x + from + 5 * u, p.y + 49 * u, p.width - 10 * u, 16 * u);
        Shape(r, 0, 0);
        mat.SetFloatArray("_Bands", bands);
        Quad(r, 6, Color.white);
        BackButton(2, from);
    }

    // ------------------------------------------------------------------ sensibilidad y teclas
    static readonly (string[] keys, string what)[] keysNow =
        {
            (new[] { "W", "A", "S", "D" }, "MOVERSE"),
            (new[] { "RATÓN" }, "MIRAR"),
            (new[] { "CLIC" }, "DISPARAR"),
            (new[] { "E" }, "ABRIR"),
            (new[] { "ESPACIO" }, "SALTAR"),
            (new[] { "CTRL" }, "AGACHARSE"),
            (new[] { "MAYÚS" }, "CORRER"),
            (new[] { "R" }, "RECARGAR"),
        },
        keysOld =
        {
            (new[] { "↑", "↓", "←", "→" }, "MOVERSE"),
            (new[] { "RE PÁG", "AV PÁG" }, "MIRAR"),
            (new[] { "CTRL" }, "DISPARAR"),
            (new[] { "ESPACIO" }, "ABRIR"),
            (new[] { "A" }, "SALTAR"),
            (new[] { "Z" }, "AGACHARSE"),
            (new[] { ",", "." }, "DE LADO"),
            (new[] { "R" }, "RECARGAR"),
        };

    void Controls(float from)
    {
        var p = Panel(Icon.Controls, "CONTROLES", "", from);
        Slider(0, from, Icon.Target, "SENSIBILIDAD", Options.Sens.ToString(), (Options.Sens - 1) / (Options.MaxSens - 1f), Options.MaxSens);
        var r = g.Row(1);
        r.x += from;
        Card(r, lit[1]);
        Draw(Icon.Controls, r.x + 5 * u, r.center.y, 3, Color.Lerp(dim, gold, lit[1]), 0.5f * lit[1]);
        Text("TECLAS", r.x + 8.6f * u, r.center.y + 1 * u, 2.8f, Color.Lerp(pale, hot, lit[1]), 0, 0.09f);
        for (int i = 0; i < 2; i++)
        {
            bool classic = i == 1,
                on = Options.Classic == classic;
            var k = g.KeySet(classic);
            k.x += from;
            Glass(k, 1, on ? new Color(0.72f, 0.29f, 0.07f, 0.9f) : new Color(0.03f, 0.03f, 0.04f, 0.6f), on ? gold : new Color(0.4f, 0.4f, 0.45f, 0.4f));
            Text(classic ? "CLÁSICAS" : "ESTÁNDAR", k.center.x, k.center.y + 0.8f * u, 2.1f, on ? hot : dim, 0.5f, 0.08f);
        }
        var keys = Options.Classic ? keysOld : keysNow;
        float half = (p.width - 10 * u) / 2;
        for (int i = 0; i < keys.Length; i++)
        {
            float x = p.x + 5 * u + i % 2 * half,
                y = p.y + (43 + i / 2 * 6.3f) * u;
            foreach (string k in keys[i].keys)
                x += Cap(k, x, y, 4.3f) + 0.5f * u;
            Text(keys[i].what, x + 1.2f * u, y + 0.8f * u, 2.1f, pale, 0, 0.08f);
        }
        BackButton(2, from);
    }

    // ------------------------------------------------------------------ las partidas guardadas
    void Slots(float from)
    {
        bool save = page == Game.Page.Save;
        Panel(save ? Icon.Save : Icon.Load, save ? "GUARDAR" : "CARGAR", $"{Game.NumSlots} RANURAS", from);
        for (int i = 0; i < Game.NumSlots; i++)
        {
            var s = g.Slots[i];
            var r = g.Row(i);
            float on = lit[i],
                inn = Ease(side * 1.7f - i * 0.14f);
            r.x += from + (1 - inn) * 6 * u;
            alpha = inn;
            Card(r, on);
            Text((i + 1).ToString(), r.x + 4.2f * u, r.center.y + 1.5f * u, 4, Color.Lerp(dim, gold, on), 0.5f);
            var shot = new Rect(r.x + 8 * u, r.y + 1 * u, (r.height - 2 * u) * 16 / 9, r.height - 2 * u);
            float x = shot.xMax + 3 * u,
                room = r.xMax - x - 3 * u;
            if (s?.Picture != null)
            {
                float k = (s.Changed ? 0.4f : 0.85f) + 0.15f * on;
                mat.SetVector("_Box", new Vector4(shot.width / 2, shot.height / 2, 0.7f * u, 0));
                mat.SetColor("_Edge", new Color(0.8f, 0.7f, 0.58f, 0.35f + 0.5f * on));
                Quad(shot, 5, new Color(k, k, k, alpha), s.Picture, false);
            }
            else
            {
                Glass(shot, 0.7f, new Color(0.02f, 0.02f, 0.03f, 0.7f), new Color(0.5f, 0.5f, 0.55f, 0.25f));
                Draw(s == null ? Icon.Empty : Icon.Shield, shot.center.x, shot.center.y, 4, new Color(dim.r, dim.g, dim.b, 0.5f));
            }
            if (s == null)
            {
                Text("VACÍA", x, r.center.y + 0.9f * u, 2.6f, save && i == g.Sel ? hot : dim, 0, 0.12f);
                continue;
            }
            var faint = Color.Lerp(dim, pale, on);
            var (number, name) = Level(s.Level);
            Text(number, x, r.y + 3.5f * u, 1.7f, Color.Lerp(dim, gold, 0.4f + 0.6f * on), 0, 0.16f);
            Text(name, x, r.y + 6.4f * u, 2.5f, s.Changed ? dim : Color.Lerp(pale, hot, on), 0, 0.05f, room);
            Draw(Icon.Clock, x + 0.9f * u, r.y + 8.7f * u, 1.7f, faint);
            Text(Clock(s.Clock), x + 2.6f * u, r.y + 9.3f * u, 1.7f, faint);
            Text(
                s.Changed ? "DE OTRA VERSIÓN" : s.When.ToString("dd'/'MM'/'yyyy  HH':'mm"),
                r.xMax - 3 * u,
                r.y + 9.3f * u,
                1.7f,
                s.Changed ? ember : faint,
                1
            );
        }
        alpha = Ease(side);
    }

    // ------------------------------------------------------------------ los récords
    void Records(float from)
    {
        var p = Panel(Icon.Crown, "RÉCORDS", "", from);
        var list = Options.Records;
        float x = p.x + 5 * u,
            wide = p.width - 10 * u;
        if (list.Count == 0)
        {
            Draw(Icon.Crown, p.center.x, p.y + 34 * u, 12, new Color(dim.r, dim.g, dim.b, 0.35f));
            Text("AÚN NO HAY NINGUNO", p.center.x, p.y + 46 * u, 2.6f, pale, 0.5f, 0.12f);
            Text("ESCAPA DE LA FORTALEZA PARA ESTRENAR LA TABLA", p.center.x, p.y + 50 * u, 1.7f, dim, 0.5f, 0.1f, wide);
        }
        for (int i = 0; i < list.Count; i++)
        {
            var (score, level, date) = list[i];
            float inn = Ease(side * 1.8f - i * 0.1f),
                y = p.y + (i == 0 ? 14 : 18.5f + i * 5.6f) * u,
                h = (i == 0 ? 8.6f : 5) * u;
            alpha = inn;
            var r = new Rect(x + (1 - inn) * 6 * u, y, wide, h);
            var c = i == 0 ? gold : i == 1 ? new Color(0.78f, 0.82f, 0.88f) : i == 2 ? new Color(0.80f, 0.50f, 0.30f) : dim;
            if (i == 0)
            {
                Glass(r, 1, new Color(0.20f, 0.13f, 0.05f, 0.75f), gold, 0.7f);
                Draw(Icon.Crown, r.x + 4.5f * u, r.center.y, 3.6f, gold, 0.8f);
            }
            else
            {
                Glass(r, 0.7f, new Color(0.06f, 0.062f, 0.08f, 0.5f), new Color(c.r, c.g, c.b, 0.3f));
                Text((i + 1).ToString(), r.x + 4.5f * u, r.center.y + 0.85f * u, 2.4f, c, 0.5f);
            }
            float em = i == 0 ? 4 : 2.5f;
            Text(score.ToString(), r.x + 9 * u, r.center.y + em * 0.36f * u, em, i == 0 ? hot : pale, 0, 0.04f);
            Text(date, r.xMax - 3 * u, r.center.y + 0.65f * u, 1.8f, dim, 1);
            float from2 = r.x + wide * 0.33f;
            string place = level >= 0 && level < Game.LevelNames.Length ? Game.LevelNames[level] : $"NIVEL {level + 1}";
            Text(place, from2, r.center.y + 0.7f * u, 1.9f, i == 0 ? gold : pale, 0, 0.05f, r.xMax - 17 * u - from2);
        }
        alpha = Ease(side);
        BackButton(0, from);
    }

    // ------------------------------------------------------------------ el mapa
    static void Disc(Vector2 p, Texture tex, float r, Color c)
    {
        GUI.color = c;
        GUI.DrawTexture(new Rect(p.x - r, p.y - r, 2 * r, 2 * r), tex, ScaleMode.ScaleToFit, true);
    }

    void Map()
    {
        alpha = Ease(side);
        var pane = g.MapPane;
        var s = g.MapSide;
        Glass(pane, 1.6f, new Color(0.02f, 0.024f, 0.038f, 0.84f), new Color(0.75f, 0.66f, 0.55f, 0.5f));
        Glass(s, 1.6f, glass, new Color(0.75f, 0.66f, 0.55f, 0.5f));
        float x = s.x + 4 * u,
            wide = s.width - 8 * u;
        Draw(Icon.Place, x + 1.8f * u, s.y + 5.4f * u, 3.6f, gold, 0.5f);
        Text("MAPA", x + 5.4f * u, s.y + 6.8f * u, 3.8f, hot, 0, 0.1f);
        Rule(x, s.y + 9.6f * u, wide, new Color(ember.r, ember.g, ember.b, 0.8f));
        var old = GUI.color;
        if (g.SeenEnding)
        {
            float h = Mathf.Min(pane.height - 4 * u, (pane.width - 4 * u) * 0.75f),
                w = h / 0.75f;
            var r = new Rect(pane.center.x - w / 2, pane.center.y - h / 2, w, h);
            var film = g.EndingPreview();
            mat.SetVector("_Box", new Vector4(w / 2, h / 2, u, 0));
            mat.SetColor("_Edge", new Color(0.8f, 0.7f, 0.58f, 0.4f));
            Quad(r, 5, new Color(1, 1, 1, alpha), film, false);
            Text("EL FINAL", x, s.y + 15 * u, 1.9f, gold, 0, 0.16f);
            Text("RUMBO A LA LIBERTAD", x, s.y + 19 * u, 2.7f, pale, 0, 0.05f, wide);
        }
        else
            Plan(x, s.y, wide);
        GUI.color = old;
        var items = g.MenuItems;
        for (int i = 0; i < items.Length; i++)
        {
            var r = g.Row(i);
            bool level = g.DevMode && i == 0;
            float on = lit[i];
            Card(r, on);
            var c = Color.Lerp(pale, hot, on);
            if (level)
            {
                Draw(Icon.Tip, r.x + 3 * u, r.center.y, 2.2f, Color.Lerp(dim, gold, on), 0.5f * on, 2);
                Draw(Icon.Tip, r.xMax - 3 * u, r.center.y, 2.2f, Color.Lerp(dim, gold, on), 0.5f * on);
                Text(items[i], r.center.x, r.center.y + 0.85f * u, 2.3f, c, 0.5f, 0.08f);
                continue;
            }
            var icon = i == items.Length - 1 ? Icon.Back : items[i] == "TELETRANSPORTAR" ? Icon.Bolt : Icon.Target;
            Draw(icon, r.x + 3.4f * u, r.center.y, 2.3f, Color.Lerp(dim, gold, on), 0.5f * on);
            Text(items[i], r.x + 6.4f * u, r.center.y + 0.85f * u, 2.3f, c, 0, 0.06f, r.width - 8 * u);
        }
    }

    /// <summary>El plano, lo que hay en él y, al lado, qué es cada cosa.</summary>
    void Plan(float x, float top, float wide)
    {
        var m = g.SeenMap;
        var a = m.Area;
        var box = g.MapBox;
        bool here = g.SeenLevel == g.Level,
            exit = g.DevMode || g.Pieces >= g.NumPieces;
        float k = box.height / a.height, // lo que mide una celda en la pantalla
            pulse = 0.75f + 0.25f * Mathf.Sin(Time.unscaledTime * 5),
            z = u * 0.62f; // lo que mide una unidad de los dibujos
        float mw = g.SeenWorld.W,
            mh = g.SeenWorld.H;
        // el margen puede salirse del plano: se dibuja solo lo que hay
        float u0 = Mathf.Max(a.xMin, 0),
            u1 = Mathf.Min(a.xMax, mw),
            v0 = Mathf.Max(a.yMin, 0),
            v1 = Mathf.Min(a.yMax, mh);
        GUI.color = new Color(1, 1, 1, alpha);
        GUI.DrawTextureWithTexCoords(
            new Rect(box.x + (u0 - a.x) * k, box.y + (v0 - a.y) * k, (u1 - u0) * k, (v1 - v0) * k),
            m.Tex,
            Rect.MinMaxRect(u0 / mw, 1 - v1 / mh, u1 / mw, 1 - v0 / mh),
            true
        );
        Vector2 At(float cx, float cy) => new Vector2(box.x + (cx - a.x) * k, box.y + (cy - a.y) * k);
        void Chest(Vector2 p)
        {
            Disc(p, Hud.Halo, 6 * z * pulse, new Color(1, 0.75f, 0.2f, 0.75f * alpha));
            Disc(p, Hd.Tex(T.PIECE), 3.6f * z, new Color(1, 1, 1, alpha));
        }
        void Exit(Vector2 p)
        {
            Disc(p, Hud.Halo, 9 * z * pulse, new Color(1, 0.4f, 0.1f, alpha));
            Disc(p, Hud.Halo, 3 * z, new Color(1, 1, 1, alpha));
        }
        void Target(Vector2 p)
        {
            Disc(p, Hud.Halo, 7 * z * pulse, new Color(0.2f, 1, 0.9f, 0.8f * alpha));
            Disc(p, MiniMap.Pin, 4 * z, new Color(1, 1, 1, alpha));
        }
        void Player(Vector2 p, float ang)
        {
            var was = GUI.matrix;
            GUIUtility.RotateAroundPivot(ang * 360 / 2048, p);
            Disc(p, MiniMap.Arrow, 4 * z, new Color(1, 1, 1, alpha));
            GUI.matrix = was;
        }
        foreach (var s in g.SeenWorld.Sprites)
            if (s.Stat == Stat.Chest && !s.Dead)
                Chest(At(s.X / World.Cell, s.Y / World.Cell));
        if (exit)
            Exit(At(m.ExitX + 0.5f, m.ExitY + 0.5f));
        if (g.TargetLevel == g.SeenLevel)
            Target(At(g.TargetX, g.TargetY));
        if (here)
            Player(At(g.X / World.Cell, g.Y / World.Cell), g.Ang);
        // la marca: una mira que late
        var mark = At(g.MarkX, g.MarkY);
        Draw(Icon.Target, mark.x, mark.y, 4.6f + 0.5f * pulse, new Color(0.3f, 1, 0.9f, pulse), 0.6f);

        var (number, name) = Level(g.SeenLevel);
        Text(number, x, top + 15 * u, 1.9f, gold, 0, 0.16f);
        Text(name, x, top + 19 * u, 2.7f, pale, 0, 0.05f, wide);
        float row = top + 26 * u;
        void Line(Action<Vector2> draw, string what, string count = "")
        {
            draw(new Vector2(x + 2 * u, row));
            Text(what, x + 6 * u, row + 0.75f * u, 2, pale, 0, 0.1f);
            Text(count, x + wide, row + 0.75f * u, 2, gold, 1, 0.05f);
            row += 5.6f * u;
        }
        if (here)
            Line(p => Player(p, 0), "TÚ");
        if (!here || g.NumPieces > 0)
            Line(Chest, "COFRES", here ? $"{g.Pieces}/{g.NumPieces}" : "");
        if (exit)
            Line(Exit, "SALIDA");
        if (g.TargetLevel == g.SeenLevel)
            Line(Target, "DESTINO");
    }

    // ------------------------------------------------------------------ el pie y los avisos
    void Footer(bool pause)
    {
        float y = Screen.height - 4.6f * u,
            x = Screen.width - Game.NavX * u;
        void Keys(string what, params string[] caps)
        {
            x -= TitleText.Width(what, 1.7f * u, 0.1f);
            Text(what, x, y + 0.6f * u, 1.7f, dim, 0, 0.1f);
            x -= 1 * u;
            for (int i = caps.Length - 1; i >= 0; i--)
            {
                x -= Cap(caps[i], 0, 0, 3.1f, false);
                Cap(caps[i], x, y, 3.1f);
                x -= 0.4f * u;
            }
            x -= 2.2f * u;
        }
        bool map = page == Game.Page.Map,
            bars = (page == Game.Page.Volume && g.Sel < 2) || (page == Game.Page.Controls && g.Sel < 2) || (map && g.DevMode && g.Sel == 0);
        Keys(page == Game.Page.Pause ? "SEGUIR" : "VOLVER", "ESC");
        if (!bars)
            Keys("ACEPTAR", "ENTER");
        else
            Keys("CAMBIAR", "←", "→");
        Keys("ELEGIR", "↑", "↓");
        if (map)
        {
            if (!g.SeenEnding)
                Keys("MOVER LA MARCA", "W", "A", "S", "D");
            return;
        }
        string hint = g.Hint;
        float left = Game.NavX * u;
        Text(hint, left, y + 0.7f * u, 1.9f, gold, 0, 0.1f, x - left - 2 * u);
    }

    void Notice()
    {
        float left = g.NoticeUntil - Time.unscaledTime;
        if (left <= 0)
            return;
        float a = Ease(Mathf.Min((3 - left) * 5, left * 3)),
            w = TitleText.Width(g.Notice, 2.1f * u, 0.1f) + 12 * u;
        alpha = a;
        var r = new Rect((Screen.width - w) / 2, (1.2f + 0.8f * a) * u, w, 6 * u);
        Glass(r, 3, new Color(0.16f, 0.07f, 0.03f, 0.9f), ember, 0.9f);
        Draw(Icon.Star, r.x + 4 * u, r.center.y, 2.2f, gold, 0.6f);
        Text(g.Notice, r.x + 7.4f * u, r.center.y + 0.75f * u, 2.1f, hot, 0, 0.1f);
    }
}

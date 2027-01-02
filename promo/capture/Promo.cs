using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using UnityEngine;

/// <summary>Las tomas del vídeo promocional: Fortress.exe -prueba carpeta -solo promo -tomas a,b,c -ffmpeg ruta.
/// Cada toma sale a 60 fotogramas por segundo exactos, sin marcador ni sonido, en un .mp4.
/// No forma parte del juego: hooks.mjs lo añade a una copia del proyecto.</summary>
public sealed partial class AutoTest
{
    public static bool PromoOn;
    public static bool PromoWeapon;
    public static float PromoText = -1; // segundo del vídeo cuyos textos se pintan; -1, no son ellos
    public static Color PromoPaper; // y sobre qué fondo
    public static Action<Transform> PromoCam;

    const int Fps = 60;
    string ffmpeg;
    Vector3 camAt;
    float camYaw;

    static string Arg(string name)
    {
        var a = Environment.GetCommandLineArgs();
        int k = Array.IndexOf(a, name);
        return k >= 0 && k + 1 < a.Length ? a[k + 1] : "";
    }

    delegate bool EachWindow(IntPtr window, IntPtr extra);

    [DllImport("user32.dll")]
    static extern bool EnumThreadWindows(uint thread, EachWindow each, IntPtr extra);

    [DllImport("user32.dll")]
    static extern bool SetWindowPos(IntPtr window, IntPtr after, int x, int y, int w, int h, uint flags);

    [DllImport("kernel32.dll")]
    static extern uint GetCurrentThreadId();

    [AOT.MonoPInvokeCallback(typeof(EachWindow))]
    static bool Away(IntPtr window, IntPtr _)
    {
        SetWindowPos(window, (IntPtr)1, -20000, 0, 0, 0, 0x0011); // al fondo, sin cambiar de tamaño ni activarla
        return true;
    }

    IEnumerator PromoTakes()
    {
        EnumThreadWindows(GetCurrentThreadId(), Away, IntPtr.Zero); // fuera de la pantalla, para no estorbar
        PromoOn = true;
        ffmpeg = Arg("-ffmpeg");
        Options.Music = Options.Effects = 0;
        GetComponent<Sfx>().Volumes();
        AudioListener.volume = 0;
        g.Stage.Storms = g.Stage.Adaptive = false;
        QualitySettings.vSyncCount = 0;
        Time.captureFramerate = Fps;
        for (int i = 0; i < 20; i++)
            yield return null;
        foreach (string t in Arg("-tomas").Split(','))
        {
            PromoCam = null;
            PromoWeapon = false;
            PromoText = -1;
            g.K = default;
            UnityEngine.Random.InitState(7);
            switch (t)
            {
                // la presentación del juego
                case "agua":
                    yield return Castle(t, 0.9f, 5.2f, 2.7f);
                    break;
                case "puente":
                    yield return Castle(t, 7.6f, 3.2f, -1);
                    break;
                case "castillo":
                    yield return Castle(t, 15.5f, 4, 1.17f);
                    break;
                // el final del juego
                case "muelle":
                    yield return Escape(t, 8.2f, 2.5f);
                    break;
                case "barca":
                    yield return Escape(t, 30.5f, 2.5f);
                    break;
                case "luna":
                    yield return Escape(t, 100.5f, 2.5f);
                    break;
                case "ataud":
                    yield return Coffin(t);
                    break;
                case "zombis":
                    yield return Graves(t);
                    break;
                case "jefe":
                    yield return Boss(t);
                    break;
                case "carcel":
                    yield return View(t, 0, 22, 2, 1.2f, 0.3f);
                    break;
                case "espiral":
                    yield return View(t, 0, 23, 2, 1.2f, 0.3f);
                    break;
                case "arena":
                    yield return View(t, 1, 25, 2, 1.4f, 0.3f);
                    break;
                case "biblioteca":
                    yield return View(t, 2, 26, 2, 1.4f, 0.3f);
                    break;
                case "puerto":
                    yield return View(t, 3, 27, 2, 1.4f, 0.3f);
                    break;
                case "granpuente":
                    yield return View(t, 3, 28, 2, 1.4f, 0.3f);
                    break;
                case "catacumbas":
                    yield return View(t, 4, 5, 2, 1.4f, 0.3f);
                    break;
                case "zigurat":
                    yield return View(t, 4, 30, 2, 1.4f, 0.3f);
                    break;
                case "abadia":
                    yield return View(t, 5, 16, 2, 1.4f, 0.3f);
                    break;
                case "cantera":
                    yield return View(t, 6, 18, 2, 1.4f, 0.3f);
                    break;
                case "jardines":
                    yield return View(t, 7, 15, 2, 1.4f, 0.3f);
                    break;
                case "salon":
                    yield return View(t, 7, 8, 2, 1.4f, 0.3f);
                    break;
                case "combate":
                    yield return Fight(t, 2, 3, Game.MG, 1.5f);
                    break;
                case "cohete":
                    yield return Fight(t, 1, 25, Game.Bazooka, 1.5f);
                    break;
                case "tesla":
                    yield return Fight(t, 0, 9, Game.Tesla, 1.5f);
                    break;
                case "escopeta":
                    yield return Fight(t, 4, 5, Game.Shot2, 1.5f);
                    break;
                // los textos de todo el vídeo, sobre negro y sobre blanco: de la diferencia sale la transparencia
                case "textos-negro-1":
                case "textos-negro-2":
                case "textos-blanco-1":
                case "textos-blanco-2":
                    PromoPaper = t.Contains("negro") ? Color.black : Color.white;
                    yield return Record(t, 15, i => PromoText = g.Stage.Now = i / (float)Fps + (t.EndsWith("2") ? 15 : 0));
                    PromoText = -1;
                    break;
                default:
                    Log("MAL   no hay ninguna toma " + t);
                    break;
            }
        }
    }

    /// <summary>La presentación desde el segundo from; storm: a cuánto de empezar la toma cae un rayo.</summary>
    IEnumerator Castle(string name, float from, float secs, float storm)
    {
        var s = g.Stage;
        s.Now = 0;
        yield return null;
        yield return Record(name, secs, i =>
        {
            s.Now = from + i / (float)Fps;
            if (i == Mathf.RoundToInt(storm * Fps))
                s.Strike(-0.25f);
        });
    }

    IEnumerator Escape(string name, float from, float secs)
    {
        g.StartEnding();
        yield return null;
        yield return Record(name, secs, i => g.EndingStart = Time.time - from - i / (float)Fps);
    }

    IEnumerator Coffin(string name)
    {
        g.NewGame();
        g.Wake();
        while (g.WakeTime < 2.6f)
            yield return null;
        yield return Record(name, 3, i => { });
        g.EndWake();
    }

    void Calm(int level)
    {
        g.NewGame(level);
        GetComponent<Sfx>().StopLevel();
        foreach (var e in g.W.Sprites)
            if (e.Stat == Stat.Enemy)
                e.Timer = 100000;
    }

    static float Ease(float t) => t * t * (3 - 2 * t);

    /// <summary>La cámara sale de los ojos del jugador y avanza dist metros, side de lado, high hacia arriba.</summary>
    IEnumerator Dolly(
        string name,
        float secs,
        float dist,
        float side,
        float high,
        float pitch0,
        float pitch1,
        float yaw0,
        float yaw1,
        Action<int> each
    )
    {
        yield return null;
        camAt = World.Pos(g.X, g.Y, g.Z);
        camYaw = 90 + g.Ang * 360 / 2048;
        float n = 0,
            all = secs * Fps;
        PromoCam = c =>
        {
            float k = n / all;
            c.position = camAt + Quaternion.Euler(0, camYaw, 0) * new Vector3(side * (k - 0.5f), high, dist * k);
            c.rotation = Quaternion.Euler(-Mathf.Lerp(pitch0, pitch1, k), camYaw + Mathf.Lerp(yaw0, yaw1, k), 0);
        };
        yield return Record(name, secs, i =>
        {
            n = i;
            g.Health = 100;
            each?.Invoke(i);
        });
    }

    IEnumerator View(string name, int level, int zone, float secs, float dist, float side)
    {
        Calm(level);
        Scenic(zone);
        yield return Ticks(20);
        yield return Dolly(name, secs, dist, side, 0, 2, 1, -4, 4, null);
    }

    /// <summary>Los muertos del cementerio se levantan, varios a la vez.</summary>
    IEnumerator Graves(string name)
    {
        Calm(Game.Cemetery);
        if (!Grave(760, out var z, out float x, out float y))
        {
            Log("MAL   sin sitio para " + name);
            yield break;
        }
        Go(x, y, Face(z.X - x, z.Y - y));
        var cast = new List<Spr> { z };
        foreach (var s in g.W.Sprites) // los acompañantes, alrededor y algo más atrás
        {
            if (cast.Count == 5)
                break;
            if (s.Stat != Stat.Enemy || s.Type != Game.Zombie || !Game.Buried(s) || s == z)
                continue;
            for (int n = 0; n < 40; n++)
            {
                float a = (g.Ang + (cast.Count % 2 == 0 ? 1 : -1) * (70 + n * 9)) * Mathf.PI / 1024,
                    d = 760 + cast.Count * 170 + n * 12,
                    sx = x + Mathf.Cos(a) * d,
                    sy = y + Mathf.Sin(a) * d;
                int k = g.W.SectAt(sx, sy);
                if (
                    k < 0
                    || !Clear(sx, sy)
                    || cast.Exists(c => Dist(c.X - sx, c.Y - sy) < 260)
                    || !g.W.CanSee(x, y, g.Z, sx, sy, g.W.Sectors[k].Floor - 4000)
                )
                    continue;
                float under = s.Z - g.W.Sectors[s.Sect].Floor;
                s.X = s.OldX = sx;
                s.Y = s.OldY = sy;
                s.Sect = k;
                s.Z = s.OldZ = g.W.Sectors[k].Floor + under;
                cast.Add(s);
                break;
            }
        }
        g.W.Sprites.RemoveAll(s => s.Stat == Stat.Enemy && !cast.Contains(s)); // que no se cruce nadie
        Log("ZOMBIS " + cast.Count);
        yield return Ticks(10);
        yield return Dolly(name, 2.8f, 0.35f, 0.2f, -0.75f, -2, 5, 2, -2, i =>
        {
            for (int k = 0; k < cast.Count; k++)
                if (i == k * 9)
                    cast[k].Timer = 0;
        });
    }

    /// <summary>El Señor viene hacia la cámara, que retrocede mirándolo desde abajo.</summary>
    IEnumerator Boss(string name)
    {
        Calm(7);
        foreach (var o in g.W.Sprites)
            if (o.Stat == Stat.Enemy && o != g.Boss)
                o.Dead = true;
        var e = g.Boss;
        if (e == null || !Near(e, 1500, out float x, out float y))
        {
            Log("MAL   sin sitio para " + name);
            yield break;
        }
        Go(x, y, Face(e.X - x, e.Y - y));
        yield return Ticks(20);
        float ang = Face(e.X - x, e.Y - y);
        int shoot = Mathf.RoundToInt(2.6f * Fps),
            n = 0;
        g.BossAwake = true;
        camAt = World.Pos(g.X, g.Y, g.Z);
        float yaw = 90 + ang * 360 / 2048;
        PromoCam = c =>
        {
            var at = World.Pos(e.X, e.Y, e.Z) + Vector3.up * 1.9f;
            var flat = Quaternion.Euler(0, yaw, 0);
            c.position = camAt + flat * new Vector3(0.25f, -0.7f, 0.9f - 0.85f * n / Fps);
            c.rotation = Quaternion.LookRotation(at - c.position);
        };
        yield return Record(name, 3.6f, i =>
        {
            n = i;
            g.Health = 100;
            if (i < shoot)
            {
                e.State = Game.EWander;
                e.Timer = e.Cool = 100000;
                e.Ang = Face(g.X - e.X, g.Y - e.Y);
            }
            else if (i == shoot)
            {
                e.State = Game.EAim;
                e.Timer = 24;
            }
        });
    }

    /// <summary>Trae enemigos a la vista, delante del jugador y repartidos en abanico.</summary>
    List<Spr> Cast(int[] types, float near, float far)
    {
        var w = g.W;
        var cast = new List<Spr>();
        var pool = w.Sprites.FindAll(s => s.Stat == Stat.Enemy && s.Type is not (Game.Piranha or Game.Lord or Game.Zombie));
        for (int i = 0; i < types.Length; i++)
        {
            var e = pool.Find(s => s.Type == types[i] && !cast.Contains(s)) ?? pool.Find(s => !cast.Contains(s));
            if (e == null)
                break;
            bool put = false;
            for (int n = 0; n < 60 && !put; n++)
            {
                float off = ((i * 2 + 1f) / types.Length - 1) * 130 + (n % 7 - 3) * 14,
                    a = (g.Ang + off) * Mathf.PI / 1024,
                    d = Mathf.Lerp(near, far, (i * 3 + n) % 5 / 4f),
                    x = g.X + Mathf.Cos(a) * d,
                    y = g.Y + Mathf.Sin(a) * d;
                int k = w.SectAt(x, y);
                if (
                    k < 0
                    || w.Sectors[k].Deep
                    || w.Sectors[k].Moves
                    || !Clear(x, y)
                    || !w.CanSee(g.X, g.Y, g.Z, x, y, w.Sectors[k].Floor - 4000)
                )
                    continue;
                if (cast.Exists(c => Dist(c.X - x, c.Y - y) < 260))
                    continue;
                e.X = e.OldX = x;
                e.Y = e.OldY = y;
                e.Z = e.OldZ = w.Sectors[k].Floor;
                e.Sect = k;
                e.Ang = Face(g.X - x, g.Y - y);
                e.Timer = 25 + i * 12;
                put = true;
            }
            if (put)
                cast.Add(e);
        }
        w.Sprites.RemoveAll(s => s.Stat == Stat.Enemy && !cast.Contains(s));
        Log($"REPARTO {cast.Count} de {types.Length}");
        return cast;
    }

    /// <summary>Un tiroteo de verdad: la puntería va de un enemigo a otro.</summary>
    IEnumerator Fight(string name, int level, int zone, int weapon, float secs)
    {
        Calm(level);
        Scenic(zone);
        float x0 = g.X,
            y0 = g.Y,
            a0 = g.Ang;
        yield return Ticks(20);
        Go(x0, y0, a0);
        bool rocket = weapon == Game.Bazooka;
        var cast = Cast(
            rocket
                ? new[] { Game.Soldier, Game.Guard, Game.Soldier }
                : new[] { Game.Soldier, Game.Guard, Game.Bomber, Game.Jailer, Game.Gunner },
            rocket ? 1300 : 800,
            1700
        );
        Arm(weapon);
        PromoWeapon = true;
        float turn = 0;
        Spr best = null;
        yield return Record(name, secs, i =>
        {
            g.Health = 100;
            g.Mag[weapon] = Mathf.Max(g.Mag[weapon], weapon == Game.Bazooka ? 0 : 2);
            if (best == null || best.Dead || best.State == Game.EDie)
            {
                best = null;
                foreach (var s in cast)
                    if (!s.Dead && s.State != Game.EDie && g.W.CanSee(g.X, g.Y, g.Z, s.X, s.Y, s.Z - 4000))
                        if (best == null || Turn(s) < Turn(best))
                            best = s;
            }
            g.K = default;
            if (best == null)
                return;
            float goal = Mathf.DeltaAngle(g.Ang * 360 / 2048, Face(best.X - g.X, best.Y - g.Y) * 360 / 2048);
            turn = Mathf.Lerp(turn, Mathf.Clamp(goal * 11, -200, 200), 0.25f);
            g.Ang = Mathf.Repeat(g.Ang + turn / Fps * 2048 / 360, 2048);
            float high = (g.Z - (best.Z - 300 * 16)) / 16;
            g.Pitch = Mathf.Lerp(g.Pitch, Mathf.Atan2(high, Dist(best.X - g.X, best.Y - g.Y)) * Mathf.Rad2Deg, 0.12f);
            g.K.Fire = i > 15 && Mathf.Abs(goal) < 4;
        });
        g.K = default;
    }

    float Turn(Spr s) => Mathf.Abs(Mathf.DeltaAngle(Face(s.X - g.X, s.Y - g.Y) * 360 / 2048, g.Ang * 360 / 2048));

    IEnumerator Record(string name, float secs, Action<int> each)
    {
        int w = Screen.width,
            h = Screen.height,
            frames = Mathf.RoundToInt(secs * Fps);
        var info = new ProcessStartInfo(
            ffmpeg,
            $"-v error -y -f rawvideo -pix_fmt rgb24 -s {w}x{h} -r {Fps} -i - -vf vflip -c:v libx264rgb -preset superfast -crf 8 \"{Path.Combine(dir, name + ".mp4")}\""
        )
        {
            UseShellExecute = false,
            RedirectStandardInput = true,
            CreateNoWindow = true,
        };
        using var p = Process.Start(info);
        var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
        for (int i = 0; i < frames; i++)
        {
            each(i);
            yield return new WaitForEndOfFrame();
            tex.ReadPixels(new Rect(0, 0, w, h), 0, 0, false);
            p.StandardInput.BaseStream.Write(tex.GetRawTextureData(), 0, w * h * 3);
            yield return null;
        }
        p.StandardInput.Close();
        while (!p.HasExited)
            yield return null;
        Destroy(tex);
        Log($"TOMA  {name}: {frames} fotogramas, {w}x{h}");
    }
}

public sealed partial class Hud
{
    // desde qué segundo del vídeo y hasta cuál se ve cada texto
    static readonly (float From, float To, string Text)[] promoLines =
    {
        (0.45f, 2.45f, "EN UN MUNDO DE TINIEBLAS"),
        (2.75f, 4.85f, "SE ALZA UNA FORTALEZA MALDITA"),
        (5.15f, 7.15f, "DE LA QUE NADIE HA ESCAPADO"),
        (7.5f, 9.55f, "DESPIERTAS EN TU PROPIA TUMBA"),
        (9.95f, 11.9f, "Y NO ESTÁS SOLO"),
        (12.12f, 14.3f, "OCHO NIVELES"),
        (14.46f, 16.7f, "NUEVE ARMAS"),
        (17, 19, "UN SEÑOR QUE TE AGUARDA"),
        (19.6f, 21.35f, "ENCUENTRA LA SALIDA"),
        (21.6f, 23.65f, "DEJA ATRÁS LAS SOMBRAS"),
        (23.85f, 25.9f, "Y SERÁS LIBRE"),
    };
    const float PromoLogo = 26.1f,
        PromoHit = 27.27f; // el último golpe de la música

    /// <summary>La imagen sin marcador. Devuelve si se está grabando.</summary>
    bool Promo()
    {
        if (!AutoTest.PromoOn)
            return false;
        float sw = Screen.width,
            sh = Screen.height;
        var all = new Rect(0, 0, sw, sh);
        if (AutoTest.PromoText >= 0)
        {
            Fill(all, AutoTest.PromoPaper);
            PromoTexts(AutoTest.PromoText, sw, sh);
            return true;
        }
        Fill(all, Color.black);
        GUI.DrawTexture(all, Hd.Develop(), ScaleMode.StretchToFill, false);
        if (g.State == Game.Mode.Play && AutoTest.PromoWeapon)
        {
            uy = sh / 168;
            ux = uy * 200 / 240;
            left = (sw - 320 * ux) / 2;
            Weapon();
        }
        return true;
    }

    void PromoTexts(float now, float sw, float sh)
    {
        float u = sh / 100,
            band = sh * 0.085f,
            mid = sw / 2;
        float In(float at, float secs) => Mathf.SmoothStep(0, 1, (now - at) / secs);
        var old = GUI.color;
        void Shade(float k, float high)
        {
            GUI.color = new Color(0, 0, 0, k);
            GUI.DrawTexture(new Rect(0, sh - high * u, sw, high * u), Dusk, ScaleMode.StretchToFill, true);
            GUI.color = old;
        }
        foreach (var (from, to, text) in promoLines)
        {
            if (now < from || now > to)
                continue;
            float a = In(from, 0.35f) * (1 - In(to - 0.3f, 0.3f)),
                q = now - from;
            bool sky = text == "Y SERÁS LIBRE"; // abajo lo taparía el reflejo de la luna
            float em = text.Length < 16 ? 8.5f : 6;
            if (!sky)
                Shade(a * 0.7f, 38);
            // las letras llegan abiertas, se juntan de golpe y luego se separan muy despacio
            float space = 0.16f + 0.5f * Mathf.Exp(-q * 7) + 0.018f * q;
            TitleText.Line(new Vector2(mid, sh - (sky ? 54 : 16) * u), text, em * u, space, new Color(0.97f, 0.84f, 0.60f, a));
        }
        float l = In(PromoLogo, 0.7f);
        if (l > 0)
        {
            Shade(l * 0.8f, 52);
            float q = now - PromoLogo,
                hit = now < PromoHit ? 0 : Mathf.Exp(-(now - PromoHit) * 5);
            TitleText.Logo(
                new Vector2(mid, sh - 33 * u),
                128 * u * (0.95f + 0.02f * q),
                l,
                0.12f + 0.9f * Mathf.Exp(-q * 0.9f) + 0.4f * hit,
                (now - PromoHit) / 1.5f,
                hit
            );
            float b = In(PromoHit, 0.5f);
            TitleText.Line(
                new Vector2(mid, sh - 16.5f * u),
                "LA FUGA DEL CASTILLO",
                4.4f * u,
                0.42f - 0.08f * b,
                new Color(0.93f, 0.72f, 0.40f, b)
            );
        }
        Fill(new Rect(0, 0, sw, band), Color.black);
        Fill(new Rect(0, sh - band, sw, band), Color.black);
    }
}

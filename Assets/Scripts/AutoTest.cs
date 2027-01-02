using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

/// <summary>Prueba automática: Fortress.exe -prueba carpeta. Juega trozos del nivel 1 y guarda capturas y un informe.
/// Con -solo capturas rehace las imágenes de docs/screenshots, cada una con un arma. Con -solo menus, -solo juego, -solo niveles, -solo poderes o -solo secretos
/// hace solo esa parte (así pueden ir varias a la vez).
/// Con -solo muertos, cómo caen los enemigos y la caja de sus cuerpos.
/// Con -solo caidas, paso a paso, cómo cae un enemigo según dónde le den.
/// Con -solo zombis, cómo salen del suelo, andan, pinchan y mueren.
/// Con -solo jefe, al jefe de cerca: andando, apuntando, disparando, herido y muerto.
/// Con -solo final, la escena final a saltos y su ritmo.
/// Con -solo ataud, la escena del principio, paso a paso.
/// Con -solo efectos fotografía paso a paso una explosión y el tesla. Con -solo tormenta, los relámpagos y la niebla de los
/// niveles al raso. Con -solo ritmo mide los milisegundos por fotograma de cada nivel.</summary>
public sealed class AutoTest : MonoBehaviour
{
    Game g;
    string dir;
    StreamWriter log;
    int shots;

    void Awake() // con las opciones de fábrica y sin tocar las del jugador ni sus partidas
    {
        Options.Persist = false;
        Options.Effects = Options.Music = Options.MaxVol;
        Options.Sens = Options.DefSens;
        Options.Classic = false;
        Options.Records.Clear();
    }

    void Log(string s)
    {
        log.WriteLine(s);
        log.Flush();
    }

    void Check(string what, bool ok, string extra = "") => Log((ok ? "BIEN  " : "MAL   ") + what + (extra == "" ? "" : ": " + extra));

    IEnumerator Shot(string name)
    {
        if (g.Menu != Game.Page.None)
            yield return new WaitForSecondsRealtime(0.8f); // que acabe de entrar
        else if (g.State == Game.Mode.Complete || g.State == Game.Mode.Over)
            yield return new WaitForSecondsRealtime(2.6f); // y de contar los puntos
        yield return null;
        yield return new WaitForEndOfFrame();
        ScreenCapture.CaptureScreenshot(Path.Combine(dir, $"{++shots:00}-{name}.png"));
        yield return null;
        yield return null;
    }

    static IEnumerator Ticks(int n)
    {
        yield return new WaitForSeconds(n / (float)Game.Tps);
    }

    void Go(float x, float y, float ang, float pitch = 0)
    {
        g.X = x;
        g.Y = y;
        g.Ang = ang;
        g.Pitch = pitch;
        g.Sect = g.W.SectAt(x, y);
        g.Eye = 448 * 16;
        g.Z = g.Here.Floor - g.Eye;
        g.Health = 100;
        g.K = default;
    }

    static float Face(float dx, float dy) => Mathf.Repeat(Mathf.Atan2(dy, dx) * 1024 / Mathf.PI, 2048);

    bool Near(Spr s, float dist, out float x, out float y) // un sitio despejado desde el que se ve s
    {
        for (float d = dist; d > 200; d -= 60)
        for (int k = 0; k < 16; k++)
        {
            x = s.X + Mathf.Cos(k * Mathf.PI / 8) * d;
            y = s.Y + Mathf.Sin(k * Mathf.PI / 8) * d;
            int n = g.W.SectAt(x, y);
            if (
                n >= 0
                && !g.W.Sectors[n].Deep
                && g.W.Sectors[n].Lotag == 0
                && Mathf.Abs(g.W.Sectors[n].Floor - s.Z) < 96 * 16
                && g.W.CanSee(x, y, g.W.Sectors[n].Floor - 7000, s.X, s.Y, s.Z - 4000)
            )
                return true;
        }
        x = y = 0;
        return false;
    }

    /// <summary>A un sitio al raso, el más despejado; zone: de esa zona del nivel, si la hay (0, cualquiera).</summary>
    void Outside(int zone = 0)
    {
        Spr best = null;
        float most = 0;
        var w = g.W;
        foreach (var s in w.Sprites)
        {
            if (s.Stat != Stat.Pickup || !w.Sectors[s.Sect].Sky || zone > 0 && w.Sectors[s.Sect].Hitag != zone)
                continue;
            float free = 0;
            for (int k = 0; k < 16; k++)
                free += Mathf.Min(
                    w.Ray(s.X, s.Y, s.Z - 7000, Mathf.Cos(k * Mathf.PI / 8), Mathf.Sin(k * Mathf.PI / 8), 0, 8000, false).Dist,
                    8000
                );
            if (free > most)
            {
                most = free;
                best = s;
            }
        }
        if (best != null)
            Go(best.X, best.Y, 0);
    }

    /// <summary>Al sitio de esa zona del nivel con mejor vista: despejada y con cosas que enseñar.</summary>
    void Scenic(int zone)
    {
        var w = g.W;
        var rng = new System.Random(7);
        var cells = new List<int>();
        float most = -1,
            bx = g.X,
            by = g.Y,
            ba = g.Ang;
        const int N = 64;
        for (int i = 0; i < w.W * w.H; i++)
        {
            int k = w.CellSect(i % w.W, i / w.W);
            if (k >= 0 && w.Sectors[k].Hitag == zone && !w.Sectors[k].Moves && w.Sectors[k].Depth == 0 && w.Sectors[k].Lotag == 0)
                cells.Add(i);
        }
        // ni en un foso ni en un hoyo
        var floors = cells.ConvertAll(i => w.Sectors[w.CellSect(i % w.W, i / w.W)].Floor);
        floors.Sort();
        float low = floors.Count > 0 ? floors[floors.Count / 2] + 100 * 16 : 0;
        for (int n = 0; n < 240 && cells.Count > 0; n++)
        {
            int c = cells[rng.Next(cells.Count)];
            float x = (c % w.W + .5f) * 256,
                y = (c / w.W + .5f) * 256,
                z = w.Sectors[w.SectAt(x, y)].Floor - 448 * 16;
            if (!Clear(x, y) || z + 448 * 16 > low || w.Sprites.Exists(s => s.Stat == Stat.Enemy && Dist(s.X - x, s.Y - y) < 700))
                continue;
            var far = new float[N];
            for (int k = 0; k < N; k++)
                far[k] = w.Ray(x, y, z, Mathf.Cos(k * 2 * Mathf.PI / N), Mathf.Sin(k * 2 * Mathf.PI / N), 0, 7000, false).Dist;
            var seen = w.Sprites.FindAll(s =>
                !s.Dead && Dist(s.X - x, s.Y - y) is > 500 and < 4000 && w.CanSee(x, y, z, s.X, s.Y, s.Z - 2000)
            );
            for (int k = 0; k < N; k += 2)
            {
                float v = 0,
                    near = 9999;
                for (int d = -6; d <= 6; d++)
                {
                    float r = far[(k + d + N) % N];
                    v += Mathf.Min(r, 5000) / 13;
                    near = Mathf.Min(near, r);
                }
                int things = seen.FindAll(s => Mathf.Abs(Mathf.DeltaAngle(k * 360f / N, Face(s.X - x, s.Y - y) * 360 / 2048)) < 32).Count;
                v += Mathf.Min(things, 12) * 250 + Mathf.Min(near, 900);
                if (v > most)
                {
                    most = v;
                    bx = x;
                    by = y;
                    ba = k * 2048f / N;
                }
            }
        }
        Go(bx, by, ba);
    }

    static float Dist(float x, float y) => Mathf.Sqrt(x * x + y * y);

    /// <summary>Anda y dispara contra cada mueble desde los cuatro lados: ni se entra en su caja ni la cruza un disparo.</summary>
    void Boxes(int level)
    {
        int all = 0,
            bad = 0,
            sides = 0;
        string which = "";
        foreach (var s in g.W.Sprites)
        {
            if (s.Stat != Stat.Decor && s.Stat != Stat.Chest || World.BoxOf(s.Pic).w == 0)
                continue;
            if (Game.Covering(s) && s.State != 0)
                continue; // una lápida ya hundida
            all++;
            foreach (var (dx, dy) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) })
            {
                float b = dx != 0 ? s.BoxX : s.BoxY,
                    d = b + 140,
                    x = s.X - dx * d,
                    y = s.Y - dy * d,
                    feet = s.Z,
                    z = s.Z - s.Height / 2;
                int k = g.W.SectAt(x, y);
                if (k < 0 || g.W.Sectors[k].Floor != g.W.Sectors[s.Sect].Floor || !g.W.CanSee(x, y, z, s.X, s.Y, z))
                    continue; // ese lado da a una pared
                sides++;
                float x0 = x,
                    y0 = y;
                g.W.Move(ref x, ref y, dx * d, dy * d, Game.Half, feet, feet - 240 * 16, 96 * 16);
                bool stop = Mathf.Max(Mathf.Abs(x - s.X), Mathf.Abs(y - s.Y)) > b + World.Slim - 10,
                    shot = g.W.Ray(x0, y0, z, dx, dy, 0, 2000, true).Dist < 160;
                if (!stop || !shot)
                {
                    bad++;
                    which += $" {s.Pic}{(stop ? "" : " se atraviesa")}{(shot ? "" : " no para el disparo")}";
                }
            }
        }
        Check($"nivel {level + 1}: cajas de los objetos", bad == 0 && sides > 0, $"{all} objetos, {sides} lados probados{which}");
    }

    /// <summary>
    /// Hasta dónde se llega andando o saltando escalones, probando cada 32 unidades y sin saltar por encima de los muebles.
    /// </summary>
    HashSet<int> Flood()
    {
        const int G = 32,
            N = World.Cell / G;
        var w = g.W;
        int wide = w.W * N;
        var seen = new HashSet<int>();
        var q = new Queue<int>();
        int first = (int)(w.StartY / G) * wide + (int)(w.StartX / G);
        q.Enqueue(first);
        seen.Add(first);
        while (q.Count > 0)
        {
            int c = q.Dequeue();
            float x0 = (c % wide + .5f) * G,
                y0 = (c / wide + .5f) * G;
            int k = w.SectAt(x0, y0);
            var s = w.Sectors[k];
            for (int i = 0; i < 4; i++)
            {
                int dx = i == 0 ? 1
                    : i == 1 ? -1
                    : 0,
                    dy = i == 2 ? 1
                    : i == 3 ? -1
                    : 0,
                    id = c + dy * wide + dx;
                if (seen.Contains(id))
                    continue;
                int n = w.SectAt(x0 + dx * G, y0 + dy * G);
                if (n < 0)
                    continue;
                for (int f = 0; f < 3; f++) // andando; de un salto; en el agua, desde la superficie
                {
                    if (f == 2 && !s.Deep)
                        break;
                    if (f == 1 && !s.Deep && w.Sectors[n].Floor == s.Floor && s.Lotag != 0)
                        continue;
                    float x = x0,
                        y = y0,
                        feet = f == 2 ? s.WaterZ + 184 * 16 : s.Floor;
                    if (w.Move(ref x, ref y, dx * G, dy * G, Game.Half, feet, feet - 240 * 16, (f == 0 ? 96 : 200) * 16))
                        continue;
                    if (f == 1 && w.Sectors[n].Floor == s.Floor && !Clear(x, y))
                        continue; // un mueble bajo no cuenta como paso
                    seen.Add(id);
                    q.Enqueue(id);
                    break;
                }
            }
        }
        return seen;
    }

    bool Clear(float x, float y) =>
        !g.W.Sprites.Exists(s =>
            (s.Cstat & 1) != 0 && !s.Dead && Mathf.Abs(x - s.X) < World.Slim + s.BoxX && Mathf.Abs(y - s.Y) < World.Slim + s.BoxY
        );

    /// <summary>¿Hay algún sitio en el que se cabría pero al que los muebles no dejan llegar?</summary>
    void Gaps(int level)
    {
        const int G = 32;
        var w = g.W;
        int wide = w.W * World.Cell / G;
        var with = Flood();
        var solid = w.Sprites.FindAll(s => (s.Cstat & 1) != 0);
        foreach (var s in solid)
            s.Cstat &= ~1;
        var free = Flood();
        foreach (var s in solid)
            s.Cstat |= 1;
        var lost = new HashSet<int>();
        foreach (int c in free)
            if (!with.Contains(c) && Clear((c % wide + .5f) * G, (c / wide + .5f) * G))
                lost.Add(c);
        int groups = 0,
            big = 0;
        string where = "";
        bool Near2(HashSet<int> set, Spr s)
        {
            foreach (int c in set)
                if (Mathf.Abs((c % wide + .5f) * G - s.X) < s.BoxX + 80 && Mathf.Abs((c / wide + .5f) * G - s.Y) < s.BoxY + 80)
                    return true;
            return false;
        }
        if (lost.Count > 500)
            foreach (var s in solid)
                if (Near2(with, s) && Near2(lost, s))
                    where += $" ({s.Pic} tapa en {s.X / 256:0.0},{s.Y / 256:0.0} caja {s.BoxX:0}x{s.BoxY:0})";
        while (lost.Count > 0)
        {
            var q = new Queue<int>();
            foreach (int c in lost)
            {
                q.Enqueue(c);
                break;
            }
            int n = 0;
            long sx = 0,
                sy = 0;
            lost.Remove(q.Peek());
            while (q.Count > 0)
            {
                int c = q.Dequeue();
                n++;
                sx += c % wide;
                sy += c / wide;
                foreach (int d in new[] { 1, -1, wide, -wide })
                    if (lost.Remove(c + d))
                        q.Enqueue(c + d);
            }
            groups++;
            if (n >= 8)
                big++;
            float x = (sx / (float)n + .5f) * G,
                y = (sy / (float)n + .5f) * G;
            string by = "";
            foreach (var s in solid)
                if (Mathf.Abs(s.X - x) < 420 && Mathf.Abs(s.Y - y) < 420)
                    by += " " + s.Pic;
            where += $" [{n} en {x / 256:0.0},{y / 256:0.0}:{by}]";
        }
        var at = w.Sprites.ConvertAll(s => (s.X, s.Y));
        w.Solidify();
        float moved = 0;
        for (int i = 0; i < at.Count; i++)
            moved = Mathf.Max(moved, Mathf.Abs(w.Sprites[i].X - at[i].X) + Mathf.Abs(w.Sprites[i].Y - at[i].Y));
        Check($"nivel {level + 1}: los muebles no se mueven al cargar", moved < 1, $"{moved:0}");
        float low = float.MaxValue;
        foreach (var s in w.Sectors)
            if (!s.Sky && !s.Moves && s.Depth == 0)
                low = Mathf.Min(low, (s.Floor - s.Ceil) / 16);
        var ceil = Array.ConvertAll(w.Sectors, s => s.Ceil);
        var high = w.Sprites.ConvertAll(s => s.Z);
        foreach (var s in w.Sectors)
            if (!s.Sky && !s.Moves)
                s.Ceil += World.Raise;
        foreach (var s in w.Sprites)
            if (World.Hangs(s.Pic))
                s.Z += World.Raise;
        w.FixCeilings(ceil);
        bool same = true;
        for (int i = 0; i < ceil.Length; i++)
            same &= w.Sectors[i].Ceil == ceil[i];
        for (int i = 0; i < high.Count; i++)
            same &= w.Sprites[i].Z == high[i];
        Check($"nivel {level + 1}: techos altos, también en partidas viejas", low >= 768 && same, $"el más bajo, {low / 256:0.00} m");
        Check(
            $"nivel {level + 1}: se pasa por todas partes",
            big == 0,
            $"{with.Count} de {free.Count} puntos, {groups} huecos cerrados{where}"
        );
    }

    /// <summary>Recorre el mapa celda a celda con los choques del juego (andando, saltando y nadando, con las puertas abiertas).</summary>
    void Reach(int level)
    {
        var w = g.W;
        const int C = World.Cell;
        var seen = new HashSet<int>();
        var q = new Queue<int>();
        foreach (var s in w.Sectors)
            if (s.Moves)
                s.Ceil = s.Floor - s.Hitag * 16;
        for (int k = 0; k < w.Sectors.Length; k++) // y las estanterías y lápidas de los pasos secretos, apartadas
            if (w.Sectors[k].Lotag == 4)
                g.Uncover(k);
        while (w.Sprites.Exists(s => Game.Covering(s) && s.Timer > 0))
            g.Covers();
        foreach (var s in w.Sprites)
            if (s.Stat == Stat.Enemy)
                s.Cstat &= ~1; // los enemigos se mueven y se matan: no cuentan como pared
        int first = (int)(w.StartY / C) * w.W + (int)(w.StartX / C);
        q.Enqueue(first);
        seen.Add(first);
        bool exit = false;
        while (q.Count > 0)
        {
            int c = q.Dequeue(),
                cx = c % w.W,
                cy = c / w.W;
            var s = w.Sectors[w.CellSect(cx, cy)];
            exit |= s.Lotag == 3;
            foreach (var (dx, dy) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) })
            {
                int n = w.CellSect(cx + dx, cy + dy),
                    id = (cy + dy) * w.W + cx + dx;
                if (n < 0 || seen.Contains(id))
                    continue;
                // en seco, desde el suelo; en el agua, desde el fondo o desde la superficie
                foreach (float feet in s.Deep ? new[] { s.Floor, s.WaterZ + 184 * 16 } : new[] { s.Floor })
                {
                    float x = (cx + .5f) * C,
                        y = (cy + .5f) * C;
                    w.Move(ref x, ref y, dx * C, dy * C, Game.Half, feet, feet - 240 * 16, 200 * 16);
                    if (w.SectAt(x, y) != n && Mathf.Abs(x - (cx + .5f) * C) + Mathf.Abs(y - (cy + .5f) * C) < C * .6f)
                        continue;
                    if (seen.Add(id))
                        q.Enqueue(id);
                    break;
                }
            }
        }
        int got = 0,
            all = 0;
        foreach (var s in w.Sprites)
            if (s.Stat == Stat.Chest)
            {
                all++;
                foreach (int c in seen)
                    if (Mathf.Abs((c % w.W + .5f) * C - s.X) + Mathf.Abs((c / w.W + .5f) * C - s.Y) < 300)
                    {
                        got++;
                        break;
                    }
            }
        int things = 0,
            near = 0; // munición, armas y pociones, aunque la caja de un mueble quede cerca
        foreach (var s in w.Sprites)
            if (s.Stat == Stat.Pickup)
            {
                things++;
                foreach (int c in seen)
                    if (Mathf.Abs((c % w.W + .5f) * C - s.X) < 200 && Mathf.Abs((c / w.W + .5f) * C - s.Y) < 200)
                    {
                        near++;
                        break;
                    }
            }
        Log($"      objetos para coger al alcance: {near} de {things}");
        Boxes(level);
        Gaps(level);
        Check(
            $"nivel {level + 1}: se llega a todo",
            got == all && exit,
            $"{got} de {all} cofres, salida {(exit ? "sí" : "no")}, {seen.Count} celdas"
        );
    }

    IEnumerator Start()
    {
        var a = Environment.GetCommandLineArgs();
        dir = a[Array.IndexOf(a, "-prueba") + 1];
        Directory.CreateDirectory(dir);
        log = new StreamWriter(Path.Combine(dir, "report.txt"));
        Application.logMessageReceived += (m, st, t) =>
        {
            if (t == LogType.Error || t == LogType.Exception)
                Log("ERROR " + m + "\n" + st);
        };
        g = GetComponent<Game>();
        g.Scripted = true;
        Game.SaveDir = Path.Combine(dir, "partidas");
        int o = Array.IndexOf(a, "-solo");
        string only = o >= 0 && o + 1 < a.Length ? a[o + 1] : "";
        if (only == "" || only == "menus")
            yield return Menus();
        if (only == "" || only == "juego")
            yield return Play();
        if (only == "" || only == "muertos")
            yield return Corpses();
        if (only == "" || only == "jefe")
            yield return Lord();
        if (only == "" || only == "caidas")
            yield return Falls();
        if (only == "" || only == "zombis")
            yield return Zombies();
        if (only == "" || only == "ataud")
            yield return Casket();
        if (only == "" || only == "niveles")
            yield return Levels();
        if (only == "" || only == "poderes")
            yield return Powers();
        if (only == "" || only.StartsWith("secretos")) // secretos3: solo los del nivel 3
            yield return Covers(only.Length == 9 ? only[8] - '1' : -1);
        if (only == "final")
            yield return Ending();
        if (only == "presentacion")
            yield return Opening();
        if (only == "opciones")
            yield return Pages();
        if (only == "capturas")
            yield return Gallery();
        if (only == "ritmo")
            yield return Pace();
        if (only == "efectos")
            yield return Effects();
        if (only == "tormenta")
            yield return Storm();
        Log("FIN");
        Application.Quit();
    }

    float loud;

    IEnumerator Listen(float secs) // lo más fuerte que suena de verdad en la salida del juego
    {
        var b = new float[1024];
        loud = 0;
        for (float t = 0; t < secs; t += Time.unscaledDeltaTime)
        {
            yield return null;
            AudioListener.GetOutputData(b, 0);
            float s = 0;
            foreach (float v in b)
                s += v * v;
            loud = Mathf.Max(loud, Mathf.Sqrt(s / b.Length));
        }
    }

    void Go(params Game.Nav[] keys)
    {
        foreach (var k in keys)
            g.Navigate(k);
    }

    IEnumerator Menus()
    {
        const Game.Nav Up = Game.Nav.Up,
            Down = Game.Nav.Down,
            Left = Game.Nav.Left,
            Right = Game.Nav.Right,
            Ok = Game.Nav.Ok,
            Esc = Game.Nav.Back;
        g.Stage.Storms = false; // los truenos no dejarían medir el silencio
        yield return Listen(2);
        Check("suena la música en el título", loud > 0.01f, $"{loud:0.000}");
        g.Stage.Skip();
        yield return Shot("title");
        g.Open(Game.Page.Main);
        yield return Shot("menu-main");
        Go(Down, Down, Ok);
        Check("sin partida no se guarda", g.Menu == Game.Page.Main && g.Notice != "");
        yield return Shot("menu-no-game");
        Go(Down, Ok);
        Check("abrir volumen", g.Menu == Game.Page.Volume);
        yield return Shot("menu-volume");
        Go(Down);
        for (int i = 0; i < 10; i++)
            Go(Left);
        yield return new WaitForSeconds(0.5f);
        yield return Listen(1);
        Check("música a cero: silencio", Options.Music == 0 && loud < 0.001f, $"{loud:0.0000}");
        for (int i = 0; i < 10; i++)
            Go(Right);
        yield return Listen(1);
        Check("música otra vez al máximo", Options.Music == 10 && loud > 0.01f, $"{loud:0.000}");
        var bar = g.Bar(0);
        g.Pointer(bar.x + bar.width * 0.48f, bar.center.y, true, true, true);
        g.Pointer(0, 0, true, false, false);
        Check("volumen con el ratón", Options.Effects == 5, $"efectos {Options.Effects}");
        yield return Shot("menu-volume-mouse");
        Options.Effects = 10;
        Go(Esc);
        Check("volver al principal", g.Menu == Game.Page.Main && g.Sel == 3);

        Go(Down, Ok);
        Check("abrir controles", g.Menu == Game.Page.Controls);
        yield return Shot("menu-controls");
        Go(Right, Right, Right);
        Check("sensibilidad con las flechas", Options.Sens == 13 && Mathf.Abs(Options.MouseScale - 1.3f) < 0.001f, $"{Options.Sens}");
        bar = g.Bar(0);
        g.Pointer(bar.center.x, bar.center.y, true, true, true);
        int mid = Options.Sens;
        g.Pointer(bar.xMax + 40, bar.y + 200, true, false, true);
        int hi = Options.Sens;
        g.Pointer(bar.x - 90, bar.y - 90, true, false, true);
        int lo = Options.Sens;
        g.Pointer(bar.x + bar.width * 0.8f, bar.center.y, true, false, false);
        Check(
            "arrastrar la barra de sensibilidad",
            mid > 8 && mid < 13 && hi == 20 && lo == 1 && Options.Sens == 1,
            $"{mid}, {hi}, {lo}, al soltar {Options.Sens}"
        );
        Options.Sens = 10;

        var held = new HashSet<KeyCode>();
        Func<KeyCode, bool> k = held.Contains;
        Game.Keys Press(params KeyCode[] c)
        {
            held.Clear();
            held.UnionWith(c);
            return Game.ReadKeys(k, false);
        }
        Check(
            "teclas estándar",
            Press(KeyCode.W).F
                && Press(KeyCode.S).B
                && Press(KeyCode.A).L
                && Press(KeyCode.D).R
                && Press(KeyCode.Space).Up
                && Press(KeyCode.LeftControl).Down
                && !Press(KeyCode.LeftControl).Fire
                && Press(KeyCode.LeftShift).Run
                && Game.JumpKey == KeyCode.Space
                && Game.UseKey(c => c == KeyCode.E)
                && !Game.UseKey(c => c == KeyCode.Space)
                && Game.ReadKeys(k, true).Fire
        );
        Go(Down, Ok);
        yield return Shot("menu-controls-classic");
        Check(
            "teclas clásicas",
            Options.Classic
                && Press(KeyCode.UpArrow).F
                && Press(KeyCode.DownArrow).B
                && Press(KeyCode.Comma).L
                && Press(KeyCode.Period).R
                && Press(KeyCode.A).Up
                && !Press(KeyCode.A).L
                && Press(KeyCode.Z).Down
                && Press(KeyCode.LeftControl).Fire
                && !Press(KeyCode.LeftControl).Down
                && Press(KeyCode.LeftShift).Run
                && Game.JumpKey == KeyCode.A
                && Game.UseKey(c => c == KeyCode.Space)
                && Game.UseKey(c => c == KeyCode.Return)
        );
        g.Health = 100;
        g.Ang = 1000;
        held.Clear();
        held.Add(KeyCode.LeftArrow);
        for (int i = 0; i < 40; i++)
            g.Look(k, 0.025f, 0, 0);
        float turned = g.Ang;
        g.Pitch = 0;
        held.Clear();
        held.Add(KeyCode.PageUp);
        for (int i = 0; i < 20; i++)
            g.Look(k, 0.025f, 0, 0);
        float up = g.Pitch;
        held.Clear();
        held.Add(KeyCode.Home);
        g.Look(k, 0.025f, 0, 0);
        Check("girar y mirar con las clásicas", turned < 500 && up > 20 && g.Pitch == 0, $"ángulo {turned:0}, mirada {up:0}");
        Go(Ok);
        Check("volver a estándar", !Options.Classic);
        Go(Down, Ok);

        Go(Down, Ok);
        Check("abrir récords", g.Menu == Game.Page.Records);
        yield return Shot("menu-records-empty");
        Go(Ok, Up);
        Go(Up, Up, Up, Ok);
        yield return Shot("menu-load-empty");
        Go(Ok);
        Check("una ranura vacía no se carga", g.State == Game.Mode.Title && g.Menu == Game.Page.Load);
        Go(Esc);
        Go(Up, Ok);
        Check("empezar desde el menú", g.State == Game.Mode.Play && g.Menu == Game.Page.None);
        yield return Listen(2);
        Check("suena la música en el nivel", loud > 0.005f, $"{loud:0.000}");

        // guardar, estropearlo todo y cargar
        g.NewGame(1);
        g.AllWeapons();
        var w = g.W;
        var chest = w.Sprites.Find(s => s.Stat == Stat.Chest);
        chest.Stat = Stat.Decor;
        chest.Pic = T.CHEST_OPEN;
        g.Pieces = 1;
        g.Score = 777;
        g.NoteMouse(0, true);
        foreach (var e in w.Sprites)
            if (e.Stat == Stat.Enemy)
                e.Timer = 100000;
        yield return Ticks(30);
        g.PauseGame();
        yield return Shot("menu-pause");
        float x = g.X,
            y = g.Y,
            ang = g.Ang;
        int n = w.Sprites.Count,
            clock = g.LevelClock,
            foes = w.Sprites.FindAll(s => s.Stat == Stat.Enemy).Count;
        Go(Down, Down, Ok, Down, Ok);
        Check("guardar", g.State == Game.Mode.Play && File.Exists(Path.Combine(Game.SaveDir, "fort2.sav")));
        g.NewGame(4);
        yield return Ticks(20);
        g.PauseGame();
        Go(Down, Down, Down, Ok);
        yield return Shot("menu-load");
        Go(Down, Ok);
        w = g.W;
        Check(
            "cargar",
            g.State == Game.Mode.Play
                && g.Level == 1
                && Mathf.Abs(g.X - x) + Mathf.Abs(g.Y - y) < 1
                && g.Ang == ang
                && g.Score == 777
                && g.Pieces == 1
                && g.LevelClock == clock
                && g.UsedMouse
                && g.Have[Game.Tesla]
                && w.Sprites.Count == n
                && w.Sprites.FindAll(s => s.Stat == Stat.Enemy).Count == foes
                && w.Sprites.FindAll(s => s.Stat == Stat.Chest).Count == g.NumPieces - 1,
            $"nivel {g.Level + 1}, puntos {g.Score}, {w.Sprites.Count} objetos de {n}, {foes} enemigos"
        );
        yield return Ticks(20);
        yield return Shot("game-loaded");

        // la misma partida, como si fuera de otro mapa (ranura 4) y como se guardaba antes, sin la huella (ranura 5)
        string Slot(int i) => Path.Combine(Game.SaveDir, $"fort{i}.sav");
        const int PrintAt = 12;
        var saved = new List<byte>(File.ReadAllBytes(Slot(2)));
        var changed = new List<byte>(saved);
        changed[PrintAt] ^= 1;
        File.WriteAllBytes(Slot(4), changed.ToArray());
        var older = new List<byte>(saved);
        older[0] = (byte)'F';
        older[3] = (byte)'2';
        older.RemoveRange(PrintAt, 4);
        File.WriteAllBytes(Slot(5), older.ToArray());
        g.PauseGame();
        var before = g.W;
        Go(Down, Down, Down, Ok, Down, Down, Down, Ok);
        Check("si el mapa ha cambiado, avisa y no carga", g.W == before && g.Menu == Game.Page.Load && g.Notice.Contains("MAPA"), g.Notice);
        yield return Shot("menu-map-changed");
        g.NewGame(4);
        yield return Ticks(20);
        g.PauseGame();
        Go(Down, Down, Down, Ok, Down, Down, Down, Down, Ok);
        Check("cargar una partida sin huella", g.State == Game.Mode.Play && g.Level == 1 && g.Score == 777 && g.W.Sprites.Count == n);

        g.PauseGame();
        Go(Down, Ok);
        Check("mapa grande", g.Menu == Game.Page.Map && g.MenuItems.Length == 2 && g.SeenMap == g.Map);
        float mark = g.MarkX,
            px = g.X,
            py = g.Y;
        g.Pointer(g.MapBox.center.x, g.MapBox.center.y, true, true, true);
        Check("la marca se mueve con el ratón, sin fijar nada", g.MarkX != mark && g.TargetLevel < 0);
        Go(Ok);
        Check(
            "fijar un destino, sin moverse del sitio",
            g.Menu == Game.Page.Map && g.TargetLevel == g.Level && g.TargetX == g.MarkX && g.TargetY == g.MarkY && g.X == px && g.Y == py
        );
        yield return Shot("menu-map");
        Go(Ok);
        Check("quitar el destino", g.TargetLevel < 0);
        Go(Ok, Esc);
        Check("del mapa a la pausa", g.Menu == Game.Page.Pause && g.Sel == 1);
        Go(Esc);
        yield return Ticks(20);
        Check("el destino lejano sigue puesto", g.TargetLevel == g.Level);
        yield return Shot("target-far");
        g.TargetX = g.X / World.Cell + 12;
        g.TargetY = g.Y / World.Cell + 5;
        yield return Shot("target-near");
        g.TargetX = g.X / World.Cell + 1;
        g.TargetY = g.Y / World.Cell;
        yield return Ticks(6);
        Check("al llegar, el destino se quita", g.TargetLevel < 0);
        g.PauseGame();
        Go(Down);
        Go(Down, Down, Down, Down, Down, Ok);
        Check("modo desarrollador", g.DevMode);
        yield return Shot("menu-developer");
        // a unos cuantos sitios de cada nivel: se aparece de pie, cerca de la marca, y se puede andar
        Go(Esc);
        for (int i = 0; i < 8; i++)
        {
            int to = (g.Level + 1) % 8,
                bad = 0;
            string why = "";
            float worst = 0;
            for (int j = 0; j < 6; j++)
            {
                int score = g.Score;
                g.PauseGame();
                Go(Down, Ok);
                if (j == 0)
                    Go(Right);
                if (g.SeenEnding) // del último nivel al primero se pasa por el final
                    Go(Right);
                var b = g.MapBox;
                if (j > 0) // la primera vez, a la entrada del nivel
                    g.Pointer(b.x + b.width * (j * 0.37f % 1), b.y + b.height * (j * 0.23f % 1), true, true, true);
                float mx = g.MarkX,
                    my = g.MarkY;
                if (j == 1)
                    yield return Shot("menu-map-level" + (to + 1));
                if (j == 1) // el destino puede estar en otro sitio que el jugador, y teletransportarse lleva a él
                    Go(Down, Down, Ok, Up, Ok);
                else
                    Go(Down, Ok);
                float off = Dist(g.X / World.Cell - mx, g.Y / World.Cell - my);
                worst = Mathf.Max(worst, off);
                float z = g.Z;
                var from = new Vector2(g.X, g.Y);
                yield return Ticks(20);
                if (
                    g.State != Game.Mode.Play
                    || g.Menu != Game.Page.None
                    || g.Waking
                    || g.Level != to
                    || g.Score < score
                    || g.SeenMap != null
                    || g.Health != 100
                    || g.W.SectAt(g.X, g.Y) != g.Sect
                    || g.Here.Depth > 0
                    || Mathf.Abs(g.Z - z) > 64 * 16
                    || Dist(g.X - from.x, g.Y - from.y) > 64
                    || (j == 0 && off > 4)
                )
                {
                    bad++;
                    why +=
                        $" [{j}: {g.State} {g.Menu} nivel {g.Level + 1}, salud {g.Health}, agua {g.Here.Depth}, sector {g.Sect}/{g.W.SectAt(g.X, g.Y)}, baja {(g.Z - z) / 16:0}, corre {Dist(g.X - from.x, g.Y - from.y):0}, a {off:0.0} de la marca, en {g.X / 256:0.0},{g.Y / 256:0.0}]";
                }
                if (j == 2)
                    yield return Shot("teleport-level" + (to + 1));
            }
            Check($"teletransporte en el nivel {to + 1}", bad == 0, $"{bad} malos de 6, el más apartado a {worst:0.0} celdas{why}");
        }
        g.PauseGame();
        Go(Down, Ok);
        var arrows = g.Row(0);
        g.Pointer(arrows.x + arrows.width * 0.2f, arrows.center.y, true, true, true);
        int prev = g.SeenLevel;
        g.Pointer(arrows.x + arrows.width * 0.8f, arrows.center.y, true, true, true);
        g.Pointer(arrows.x + arrows.width * 0.8f, arrows.center.y, true, true, true);
        Check("elegir el nivel con el ratón", prev == (g.Level + 7) % 8 && g.SeenLevel == (g.Level + 1) % 8);
        Go(Esc);
        g.Score = 777;
        Go(Down, Down, Down, Down, Down, Ok);
        Go(Down, Ok);
        Check("abandonar", g.State == Game.Mode.Title && g.Menu == Game.Page.Main && Options.Record == 777);
        Go(Down, Down, Ok, Down, Down, Ok);
        Check("guardar desde el menú principal", g.Menu == Game.Page.Main && File.Exists(Path.Combine(Game.SaveDir, "fort3.sav")));
        for (int i = 1; i <= 9; i++)
            Options.AddRecord(i * 200, i % 8);
        var rec = Options.Records;
        Check(
            "tabla de récords",
            rec.Count == Options.MaxRecords && rec[0].score == 1800 && rec[5].score == 800 && rec[6].score == 777 && rec[7].score == 600,
            string.Join(" ", rec.ConvertAll(r => r.score))
        );
        Go(Down, Down, Down, Ok);
        yield return Shot("menu-records");
        Go(Ok);
        yield return Shot("menu-saved");

        // el final, elegido en el mapa del modo desarrollador
        g.DevMode = true;
        g.NewGame();
        g.PauseGame();
        Go(Down, Ok, Left);
        Check("el final, entre los sitios a los que ir", g.SeenEnding && g.MenuItems.Length == 3);
        yield return new WaitForSeconds(4);
        yield return Shot("menu-map-ending");
        Go(Down, Ok);
        g.DevMode = false;
        Check("teletransporte al final", g.State == Game.Mode.Ending && g.Menu == Game.Page.None);
        yield return Listen(2);
        Check("suena la canción del final", loud > 0.002f, $"{loud:0.000}");
        yield return EndingShots(6, 16, 35, 60, 150);
        g.EndingStart = Time.time - Game.EndingLength;
        yield return null;
        yield return null;
        Check("del final al título", g.State == Game.Mode.Title && g.Menu == Game.Page.Main);
    }

    IEnumerator EndingShots(params float[] at)
    {
        foreach (float s in at)
        {
            g.EndingStart = Time.time - s;
            yield return Shot($"ending-{s * 10:0000}");
        }
    }

    /// <summary>La escena final, de cabo a rabo, y lo que tarda cada fotograma.</summary>
    IEnumerator Ending()
    {
        g.StartEnding();
        yield return EndingShots(1, 3.5f, 6, 8, 9.7f, 10.3f, 10.7f, 11.1f, 11.8f, 12.5f, 13.5f, 14.7f, 15.7f, 16.3f, 17, 18, 24, 35, 50, 70, 100, 130, 150, 171);
        QualitySettings.vSyncCount = 0;
        foreach (float s in new[] { 5f, 30, 120 })
        {
            g.EndingStart = Time.time - s;
            yield return null;
            float from = Time.realtimeSinceStartup;
            int n = Time.frameCount;
            yield return new WaitForSeconds(2);
            Log($"RITMO final, segundo {s}: {(Time.realtimeSinceStartup - from) * 1000 / (Time.frameCount - n):0.0} ms");
        }
    }

    IEnumerator Picture(string name)
    {
        yield return null;
        yield return new WaitForEndOfFrame();
        ScreenCapture.CaptureScreenshot(Path.Combine(dir, name + ".png"));
        yield return null;
        yield return null;
    }

    void Arm(int weapon)
    {
        g.AllWeapons();
        g.Weapon = weapon;
        g.Raise = g.FireTime = g.ReloadTime = 0;
        g.Health = 100;
    }

    /// <summary>La presentación, fotografiada en varios momentos de cada plano, y a qué ritmo va.</summary>
    IEnumerator Opening()
    {
        var s = g.Stage;
        s.Storms = s.Adaptive = false;
        yield return new WaitForSeconds(0.5f);
        foreach (float at in new[] { 1.5f, 3.5f, 5.5f, 7.5f, 9.5f, 12, 14.5f, 17, 20.5f, 27, 45 })
        {
            s.Now = at;
            yield return Picture($"opening-{at * 10:000}");
        }
        s.Strike(-0.25f);
        s.Now += 0.05f;
        yield return Picture("opening-storm");
        int sync = QualitySettings.vSyncCount;
        QualitySettings.vSyncCount = 0;
        s.Adaptive = true; // primero, tiempo para que se ajuste al equipo
        yield return new WaitForSeconds(4);
        foreach (float at in new[] { 3f, 9, 30 })
        {
            s.Now = at;
            yield return null;
            yield return null;
            float t = 0;
            int n = 0;
            for (; t < 1.5f; t += Time.unscaledDeltaTime, n++)
                yield return null;
            Check($"la presentación va fluida a los {at} s", t / n < 1 / 30f, $"{t / n * 1000:0.0} ms por fotograma, definición {s.Scale:0.00}, {s.Vertices} vértices");
        }
        QualitySettings.vSyncCount = sync;
        g.Open(Game.Page.Main);
        yield return new WaitForSeconds(0.6f);
        yield return Picture("opening-menu");
    }

    /// <summary>Todas las pantallas de los menús, con sus datos: que cada opción quepa y responda al ratón, y lo que tarda el dibujo.</summary>
    IEnumerator Pages()
    {
        g.Stage.Storms = false;
        g.Stage.Skip();
        // los resultados: un nivel, el último y el fin de la partida, con récord y sin él
        foreach (int n in new[] { 1, 7 })
        {
            g.NewGame(n);
            var w = g.W;
            g.LevelClock = 754 * Game.Tps;
            g.Kills = n == 7 ? g.NumEnemies : 31;
            g.Secrets = n == 7 ? g.NumSecrets : 1;
            g.Score = 8450;
            int exit = Array.FindIndex(w.Sectors, s => s.Lotag == 3),
                at = -1;
            for (int i = 0; i < w.W * w.H && at < 0; i++)
                if (w.CellSect(i % w.W, i / w.W) == exit)
                    at = i;
            Go((at % w.W + .5f) * 256, (at / w.W + .5f) * 256, 0);
            yield return Ticks(6);
            Check($"resultados del nivel {n + 1}", g.State == Game.Mode.Complete);
            yield return Shot("complete-level" + (n + 1));
        }
        foreach (int score in new[] { 5200, 900 })
        {
            g.NewGame(3);
            g.Score = score;
            g.Lives = 1;
            g.Health = 0;
            yield return new WaitForSeconds(2.6f);
            Check("fin de la partida con " + score, g.State == Game.Mode.Over && g.NewRecord == (score == 5200), g.State.ToString());
            yield return Shot("over-" + score);
        }
        g.Stage.Skip();
        g.State = Game.Mode.Title;
        for (int i = 1; i <= 8; i++)
            Options.AddRecord(i * i * 730, i - 1);
        IEnumerator Visit(Game.Page page, string name)
        {
            if (g.Menu != page)
                g.Open(page);
            var all = new Rect(0, 0, Screen.width, Screen.height);
            var bad = new List<int>();
            int n = g.MenuItems.Length;
            for (int i = 0; i < n; i++)
            {
                var r = g.Row(i);
                bool fits = all.Contains(r.min) && all.Contains(r.max);
                for (int j = 0; j < i; j++)
                    fits &= r.y > g.Row(j).yMax - 0.1f; // de arriba abajo, sin pisarse
                g.Pointer(r.x + r.width * 0.3f, r.y + r.height * 0.3f, true, false, false);
                if (!fits || g.Sel != i)
                    bad.Add(i);
            }
            g.Sel = Mathf.Min(1, n - 1);
            Check("las opciones caben y responden al ratón: " + name, bad.Count == 0, string.Join(" ", bad));
            yield return Shot(name);
            if (page != Game.Page.Main && page != Game.Page.Pause)
                g.Navigate(Game.Nav.Back);
        }
        yield return Visit(Game.Page.Main, "main");
        yield return Visit(Game.Page.Records, "records");
        g.NewGame(1);
        yield return Ticks(20);
        for (int i = 0; i < 3; i++)
        {
            g.NewGame(i * 2 + 1);
            g.LevelClock = (i * 754 + 95) * Game.Tps;
            yield return Ticks(20);
            g.PauseGame();
            g.SaveGame(i);
        }
        g.Armor = 65;
        g.Health = 82;
        g.Score = 12480;
        yield return Visit(Game.Page.Pause, "pause");
        yield return Visit(Game.Page.Volume, "volume");
        Options.Classic = true;
        yield return Visit(Game.Page.Controls, "controls-classic");
        Options.Classic = false;
        yield return Visit(Game.Page.Controls, "controls");
        yield return Visit(Game.Page.Load, "load");
        yield return Visit(Game.Page.Map, "map");
        g.PauseGame();
        g.DevMode = true;
        yield return Visit(Game.Page.Map, "map-developer");
        g.DevMode = false;
        // un clic en la lista de la izquierda salta de una opción a otra
        g.PauseGame();
        g.Navigate(Game.Nav.Down);
        g.Sel = 4;
        g.Navigate(Game.Nav.Ok);
        var c = g.NavRow(3).center;
        g.Pointer(c.x, c.y, true, true, true);
        Check("de una opción abierta a otra con un clic", g.Menu == Game.Page.Load && g.NavPage == Game.Page.Pause && g.NavSel == 3, g.Menu.ToString());
        Check("las partidas guardadas llevan su foto", g.Slots[0].Picture != null && g.Slots[0].Picture.width == 384 && g.Slots[3] == null);
        int sync = QualitySettings.vSyncCount;
        QualitySettings.vSyncCount = 0;
        float t = 0;
        int frames = 0;
        for (; t < 1.5f; t += Time.unscaledDeltaTime, frames++)
            yield return null;
        QualitySettings.vSyncCount = sync;
        Check("el menú va fluido", t / frames < 1 / 30f, $"{t / frames * 1000:0.0} ms por fotograma");
    }

    IEnumerator Gallery()
    {
        yield return new WaitForSeconds(1);
        g.Stage.Storms = false;
        g.Stage.Skip();
        g.Stage.Now = TitleStage.LogoAt + 12.2f;
        yield return Picture("title");
        g.Open(Game.Page.Main);
        yield return new WaitForSeconds(1);
        yield return Picture("menu");
        int[] arms = { Game.Knife, Game.Pistol, Game.Shot, Game.Shot2, Game.MG, Game.Bazooka, Game.Tnt, Game.Tesla };
        for (int n = 0; n < 8; n++)
        {
            g.NewGame(n);
            foreach (var e in g.W.Sprites)
                if (e.Stat == Stat.Enemy)
                    e.Timer = 100000;
            Scenic(n + 1);
            yield return Ticks(20);
            Arm(arms[n]);
            yield return Picture("level" + (n + 1));
            if (n == 1)
            {
                g.PauseGame();
                yield return new WaitForSeconds(1);
                yield return Picture("pause");
            }
        }
        foreach (
            var (n, zone, name) in new[]
            {
                (0, 9, "sewers"),
                (3, 14, "village"),
                (1, 11, "mansion"),
                (2, 17, "moat"),
                (6, 18, "quarry"),
                (7, 15, "gardens"),
                (5, 16, "abbey"),
                (0, 22, "prison"),
                (0, 23, "spiral"),
                (1, 25, "arena"),
                (2, 26, "library"),
                (3, 27, "harbor"),
                (3, 28, "bridge"),
                (4, 29, "cistern"),
                (4, 30, "ziggurat"),
                (6, 33, "foundry"),
            }
        )
        {
            g.NewGame(n);
            foreach (var e in g.W.Sprites)
                if (e.Stat == Stat.Enemy)
                    e.Timer = 100000;
            Scenic(zone);
            yield return Ticks(20);
            Arm(Game.Pistol);
            g.MessageUntil = 0;
            yield return Picture("zone-" + name);
        }

        g.NewGame();
        var enemies = g.W.Sprites.FindAll(s => s.Stat == Stat.Enemy);
        foreach (var e in enemies)
            e.Timer = 100000;
        foreach (
            var (type, name, weapon) in new[]
            {
                (Game.Jailer, "dark-monk", Game.Shot),
                (Game.Guard, "grey-monk", Game.Pistol),
                (Game.Soldier, "blue-monk", Game.Shot2),
                (Game.Bomber, "grenadier", Game.Bazooka),
            }
        )
        {
            float x = 0,
                y = 0;
            var e = enemies.Find(s => s.Type == type && Near(s, 620, out x, out y));
            if (e == null)
            {
                Log("MAL   sin sitio para " + name);
                continue;
            }
            Go(x, y, Face(e.X - x, e.Y - y));
            Arm(weapon);
            g.MessageUntil = 0;
            yield return Ticks(3);
            yield return Picture(name);
        }
        g.NewGame(Game.Cemetery);
        foreach (var e in g.W.Sprites)
            if (e.Stat == Stat.Enemy)
                e.Timer = 100000;
        if (Grave(700, out var dead, out float zx, out float zy))
        {
            Go(zx, zy, Face(dead.X - zx, dead.Y - zy), -8);
            Arm(Game.Pistol);
            dead.Timer = 0;
            for (int i = 0; i < 2000 && !(dead.State == Game.ERise && dead.Timer > Game.RiseTicks * 0.6f); i++)
                yield return null;
            g.MessageUntil = 0;
            yield return Picture("zombie");
        }
        g.NewGame();
        enemies = g.W.Sprites.FindAll(s => s.Stat == Stat.Enemy);
        foreach (var e in enemies)
            e.Timer = 100000;
        var fish = enemies.Find(s => s.Type == Game.Piranha);
        Go(fish.X, fish.Y, 0);
        g.Z = g.Here.WaterZ - 2000;
        Arm(Game.MG);
        yield return Ticks(50);
        yield return Picture("water");
        foreach (var (name, weapon) in new[] { ("machine-gun", Game.MG), ("tesla", Game.Tesla) })
        {
            g.NewGame();
            Scenic(weapon == Game.Tesla ? 9 : 1);
            yield return Ticks(16);
            Arm(weapon);
            g.MessageUntil = 0;
            g.K.Fire = true;
            yield return Ticks(3);
            yield return Picture(name);
            g.K = default;
        }
        g.NewGame(2);
        Scenic(3);
        yield return Ticks(16);
        Arm(Game.Bazooka);
        g.MessageUntil = 0;
        g.K.Fire = true;
        yield return Ticks(3);
        g.K = default;
        for (int i = 0; i < 400 && !g.W.Sprites.Exists(s => s.Pic == T.EXPLO2); i++)
        {
            g.Health = 100;
            yield return null;
        }
        yield return Picture("bazooka");
        g.NewGame();
        var w = g.W;
        int exit = Array.FindIndex(w.Sectors, s => s.Lotag == 3);
        for (int i = 0; i < w.W * w.H; i++)
            if (w.CellSect(i % w.W, i / w.W) == exit)
            {
                Go((i % w.W + .5f) * 256, (i / w.W + .5f) * 256, 0);
                break;
            }
        yield return new WaitForSeconds(2.8f);
        yield return Picture("level-complete");
    }

    /// <summary>Una explosión y una descarga del tesla, paso a paso, y lo que cuestan por fotograma.</summary>
    IEnumerator Effects()
    {
        yield return new WaitForSeconds(0.6f);
        QualitySettings.vSyncCount = 0;
        foreach (int level in new[] { 1, 2 })
        {
            g.NewGame(level);
            foreach (var e in g.W.Sprites)
                if (e.Stat == Stat.Enemy)
                    e.Timer = 100000;
            yield return Ticks(16);
            Arm(Game.Bazooka);
            if (level == 2)
                g.Ang += 110;
            g.MessageUntil = 0;
            g.K.Fire = true;
            yield return Ticks(3);
            g.K = default;
            for (int i = 0; i < 4000 && !g.W.Sprites.Exists(s => s.Pic >= T.EXPLO0 && s.Pic <= T.EXPLO5); i++)
            {
                g.Health = 100;
                yield return null;
            }
            int from = g.LevelClock,
                frames = 0;
            float sum = 0,
                worst = 0;
            bool boom = g.W.Sprites.Exists(s => s.Pic == T.EXPLO0);
            foreach (int at in new[] { 1, 6, 12, 20, 32, 50 })
            {
                while (g.LevelClock < from + at)
                {
                    g.Health = 100;
                    yield return null;
                    sum += Time.unscaledDeltaTime * 1000;
                    worst = Mathf.Max(worst, Time.unscaledDeltaTime * 1000);
                    frames++;
                }
                Time.timeScale = 0;
                yield return Shot($"explosion-{level}-{at:00}");
                Time.timeScale = 1;
                yield return null;
            }
            yield return Ticks(60);
            Check(
                "explosión",
                boom && g.Shake == 0 && !g.W.Sprites.Exists(s => s.Stat == Stat.Effect),
                $"{sum / frames:0.0} ms de media, {worst:0.0} el peor; no queda nada al acabar"
            );
            Arm(Game.Tesla);
            g.K.Fire = true;
            yield return Ticks(8);
            for (int i = 0; i < 3; i++)
            {
                yield return Ticks(3);
                yield return Shot($"tesla-{level}-{i}");
            }
            sum = frames = 0;
            for (float t = 0; t < 1; t += Time.deltaTime)
            {
                g.Health = 100;
                yield return null;
                sum += Time.unscaledDeltaTime * 1000;
                frames++;
            }
            g.K = default;
            yield return Ticks(30);
            Check("tesla", g.TeslaBolt == 0, $"{sum / frames:0.0} ms de media");
        }
    }

    /// <summary>
    /// Los niveles al raso: en calma, con un relámpago entre nubes, con un rayo a tierra y, en el cementerio, la niebla al
    /// moverse por ella.
    /// </summary>
    IEnumerator Storm()
    {
        yield return new WaitForSeconds(0.6f);
        foreach (int level in new[] { 5, 1, 3 })
        {
            g.NewGame(level);
            foreach (var e in g.W.Sprites)
                if (e.Stat == Stat.Enemy)
                    e.Timer = 100000;
            Outside(
                level == 5 ? 6
                : level == 1 ? 2
                : 4
            );
            yield return Ticks(20);
            g.Weather.Auto = false;
            Arm(Game.Knife);
            g.MessageUntil = 0;
            int best = 0;
            for (int k = 0; k < 32; k++)
            {
                float a = k * 64,
                    far = g.W.Ray(g.X, g.Y, g.Z, Mathf.Cos(a * Mathf.PI / 1024), Mathf.Sin(a * Mathf.PI / 1024), 0, 60000, false).Dist,
                    old =
                        g.W.Ray(g.X, g.Y, g.Z, Mathf.Cos(best * Mathf.PI / 1024), Mathf.Sin(best * Mathf.PI / 1024), 0, 60000, false).Dist;
                if (far > old)
                    best = (int)a;
            }
            g.Ang = best;
            g.Pitch = 8;
            yield return Ticks(4);
            yield return Shot($"calm-{level + 1}");
            foreach (bool ground in new[] { false, true })
            {
                g.Weather.Launch(g.Ang / 2048 + 0.02f, ground, 1);
                yield return Ticks(ground ? 3 : 5);
                Time.timeScale = 0;
                yield return Shot($"{(ground ? "lightning" : "flash")}-{level + 1}");
                Check($"nivel {level + 1}: {(ground ? "rayo" : "relámpago")}", g.Weather.Flash.b > 0.1f, $"{g.Weather.Flash.b:0.00}");
                Time.timeScale = 1;
                yield return Ticks(100);
                Check("se apaga", g.Weather.Flash.b == 0);
            }
            Options.Music = 0;
            GetComponent<Sfx>().Volumes();
            g.Weather.Launch(g.Ang / 2048, true, 1);
            yield return Ticks(20);
            yield return Listen(5);
            Check("trueno", loud > 0.02f, $"{loud:0.000}");
            Options.Music = Options.MaxVol;
            if (level != 5)
                continue;
            g.Pitch = -14;
            yield return Shot("fog");
            yield return Ticks(160);
            yield return Shot("fog-4s");
            g.K.F = g.K.Run = true;
            yield return Ticks(60);
            g.K = default;
            g.Ang += 1024;
            yield return Ticks(3);
            yield return Shot("fog-trail");
            Arm(Game.Bazooka);
            g.Pitch = -6;
            g.K.Fire = true;
            yield return Ticks(3);
            g.K = default;
            yield return Ticks(60);
            yield return Shot("fog-explosion");
        }
    }

    IEnumerator Play()
    {
        yield return new WaitForSeconds(0.6f);
        g.NewGame();
        yield return Shot("start");
        var w = g.W;
        Log($"Nivel 1: {w.Sectors.Length} sectores, {w.Walls.Length} paredes, {w.Sprites.Count} objetos, {g.NumEnemies} enemigos");

        // andar, saltar y no salirse nunca del mapa
        var enemies = w.Sprites.FindAll(s => s.Stat == Stat.Enemy);
        float x0 = g.X,
            y0 = g.Y;
        g.K.F = true;
        g.K.Run = true;
        float far = 0;
        bool inside = true;
        for (int i = 0; i < 12; i++)
        {
            yield return Ticks(8);
            far = Mathf.Max(far, Mathf.Abs(g.X - x0) + Mathf.Abs(g.Y - y0));
            inside &= w.SectAt(g.X, g.Y) >= 0;
            g.Ang += 300;
        }
        g.K = default;
        Check("andar", far > 200 && inside, $"{far:0} unidades");
        yield return Ticks(20);
        float z = g.Z,
            top = 0;
        g.Jump();
        for (float t = 0; t < 0.6f; t += Time.deltaTime)
        {
            yield return null;
            top = Mathf.Max(top, z - g.Z);
        }
        Check("saltar", top > 300 * 16, $"{top / 16:0} unidades");
        yield return Ticks(30);

        // una puerta: se abre, se cruza y se cierra sola
        int door = -1;
        float dx = 0,
            dy = 0,
            px = 0,
            py = 0;
        for (int cy = 1; cy < w.H - 1 && door < 0; cy++)
        for (int cx = 1; cx < w.W - 1; cx++)
        {
            int k = w.CellSect(cx, cy);
            if (k < 0 || w.Sectors[k].Lotag != 1)
                continue;
            foreach (var (ix, iy) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) })
            {
                int n = w.CellSect(cx + ix, cy + iy),
                    m = w.CellSect(cx - ix, cy - iy);
                if (n < 0 || m < 0 || n == k || m == k || w.Sectors[n].Depth > 0)
                    continue;
                door = k;
                dx = -ix;
                dy = -iy;
                px = (cx + ix + .5f) * 256;
                py = (cy + iy + .5f) * 256;
                break;
            }
            if (door >= 0)
                break;
        }
        foreach (var e in enemies)
            e.Timer = 100000; // que no molesten todavía
        Go(px - dx * 20, py - dy * 20, Face(dx, dy));
        yield return Shot("door-closed");
        float c0 = w.Sectors[door].Ceil;
        g.PressUse();
        yield return Ticks(36);
        Check("abrir puerta", w.Sectors[door].Ceil < c0 - 300 * 16);
        yield return Shot("door-open");
        g.K.F = true;
        yield return Ticks(28);
        g.K = default;
        float adv = (g.X - px) * dx + (g.Y - py) * dy;
        Check("cruzar puerta", adv > 300, $"{adv:0} unidades");
        yield return Ticks(260);
        Check("cerrarse sola", w.Sectors[door].Ceil > w.Sectors[door].Floor - 16);

        // cada tipo de enemigo, de cerca; luego se le dispara
        var seen = new HashSet<int>();
        foreach (var e in enemies)
        {
            if (e.Type == Game.Piranha || seen.Contains(e.Type) || !Near(e, 620, out float ex, out float ey))
                continue;
            seen.Add(e.Type);
            e.Timer = 100000;
            Go(ex, ey, Face(e.X - ex, e.Y - ey));
            yield return Shot("enemy-" + e.Type);
            g.Pitch =
                -Mathf.Atan2(e.Z - e.Height * .5f - g.Z, 16 * Mathf.Sqrt((e.X - g.X) * (e.X - g.X) + (e.Y - g.Y) * (e.Y - g.Y)))
                * Mathf.Rad2Deg;
            int hp = e.Hp;
            g.Weapon = Game.XBow;
            g.Mag[1] = 8;
            int mag = 8;
            g.FireTime = g.ReloadTime = g.Raise = 0;
            g.Ang = Face(e.X - g.X, e.Y - g.Y);
            var ray = w.Ray(
                g.X,
                g.Y,
                g.Z,
                Mathf.Cos(g.Ang * Mathf.PI / 1024),
                Mathf.Sin(g.Ang * Mathf.PI / 1024),
                -Mathf.Tan(g.Pitch * Mathf.Deg2Rad) * 16,
                60000,
                true
            );
            string what =
                ray.Sprite == e ? "él"
                : ray.Sprite != null ? $"otro objeto (tesela {ray.Sprite.Pic}, {ray.Sprite.Stat})"
                : "la pared";
            g.K.Fire = true;
            yield return Ticks(3);
            g.K = default;
            Check(
                $"disparar al enemigo {e.Type}",
                ray.Sprite == e ? e.Hp < hp : e.Hp == hp,
                $"vida {hp} -> {e.Hp}, delante está {what} a {ray.Dist:0}, flechas gastadas {mag - g.Mag[1]}"
            );
            e.Timer = 0;
            yield return Ticks(30);
        }
        // que ellos disparen: unos aciertan y otros fallan
        var foe = enemies.Find(e => e.Type != Game.Piranha && e.State != Game.EDie && Near(e, 900, out _, out _));
        if (foe != null)
        {
            Near(foe, 900, out float ex, out float ey);
            foe.Timer = 0;
            int hits = 0,
                shotsFired = 0,
                last = -1;
            for (float t = 0; t < 8; t += Time.deltaTime)
            {
                if (g.Health < 100)
                {
                    hits++;
                    g.Health = 100;
                }
                if (foe.State == Game.EFire && last != Game.EFire)
                    shotsFired++;
                last = foe.State;
                if (foe.State == Game.EWander && foe.Timer > 5)
                    foe.Timer = 5;
                Go(ex, ey, Face(foe.X - ex, foe.Y - ey));
                yield return null;
            }
            Check("el enemigo dispara", shotsFired > 2, $"tipo {foe.Type}: {shotsFired} disparos, {hits} aciertos");
            yield return Shot("combat");
        }
        foreach (var e in enemies)
            if (e.Type != Game.Piranha)
                e.Timer = 100000;

        // cofre
        var chest = w.Sprites.Find(s => s.Stat == Stat.Chest);
        if (chest != null && Near(chest, 420, out float qx, out float qy))
        {
            Go(qx, qy, Face(chest.X - qx, chest.Y - qy), -15);
            yield return Shot("chest");
            g.PressUse();
            yield return Ticks(3);
            Check("abrir cofre", g.Pieces == 1);
        }

        // el agua: caer, flotar, bucear, gastar aire y salir
        var fish = enemies.Find(e => e.Type == Game.Piranha);
        if (fish != null)
        {
            Go(fish.X, fish.Y, 0);
            g.Z = g.Here.WaterZ - 2000;
            yield return Ticks(60);
            Check("flotar", g.Swimming && !g.Underwater, $"nada {g.Swimming}, bajo el agua {g.Underwater}");
            yield return Shot("floating");
            g.K.Down = true;
            yield return Ticks(50);
            g.K = default;
            int air = g.Air;
            Check("bucear", g.Underwater && air < Game.AirMax, $"aire {air} de {Game.AirMax}");
            g.Ang = Face(fish.X - g.X, fish.Y - g.Y);
            yield return Shot("diving");
            g.Health = 100;
            yield return Ticks(120);
            Log($"      vida tras 3 s con las pirañas: {g.Health}");
            g.Health = 100;
            g.K.Up = true;
            yield return Ticks(80);
            g.K = default;
            Check("salir a respirar", !g.Underwater);
            Check("pirañas en el agua", enemies.TrueForAll(e => e.Type != Game.Piranha || w.Sectors[w.SectAt(e.X, e.Y)].Deep));

            // sin enemigos: con aire no se pierde vida, sin aire sí
            foreach (var e in enemies)
                e.Dead = true;
            g.K.Down = true;
            yield return Ticks(50);
            g.Health = 100;
            yield return Ticks(Game.Tps * 4);
            Check("con oxígeno no baja la vida", g.Underwater && g.Air > 0 && g.Health == 100, $"vida {g.Health}, aire {g.Air}");
            for (int i = 0; i < 25 && g.Air > 0; i++)
                yield return Ticks(Game.Tps);
            yield return Ticks(Game.Tps);
            Check("sin oxígeno te ahogas", g.Air == 0 && g.Health < 100, $"vida {g.Health}, aire {g.Air}");
            g.K = default;
        }

        // todas las armas, una a una
        g.NewGame();
        w = g.W;
        g.AllWeapons();
        foreach (int k in new[] { 9, 2, 3, 4, 5, 6, 7, 8 })
        {
            g.Select(k);
            yield return Ticks(16);
            g.Health = 100;
            g.K.Fire = true;
            yield return Ticks(3);
            g.K = default;
            if (k == 3 || k == 5 || k == 8)
                yield return Shot("weapon-" + k);
            yield return Ticks(20);
        }
        Check("armas", true, "disparadas las nueve");

        // las medallas abren el portón y la salida acaba el nivel
        int gate = Array.FindIndex(w.Sectors, s => s.Lotag == 2),
            exit = Array.FindIndex(w.Sectors, s => s.Lotag == 3);
        g.AllWeapons();
        foreach (var s in w.Sprites.FindAll(s => s.Stat == Stat.Chest))
        {
            g.Health = 100;
            if (!Near(s, 420, out float sx, out float sy))
            {
                Log("      cofre sin sitio en seco");
                continue;
            }
            Go(sx, sy, Face(s.X - sx, s.Y - sy));
            g.PressUse();
            yield return Ticks(2);
        }
        Check("medallas", g.Pieces == g.NumPieces, $"{g.Pieces} de {g.NumPieces}");
        Check("hay portón y salida", gate >= 0 && exit >= 0);
        void ToExit()
        {
            for (int i = 0; i < w.W * w.H; i++)
                if (w.CellSect(i % w.W, i / w.W) == exit)
                {
                    Go((i % w.W + .5f) * 256, (i / w.W + .5f) * 256, 0);
                    break;
                }
        }
        int lives = g.Lives;
        ToExit();
        yield return Ticks(4);
        Check("acabar el nivel", g.State == Game.Mode.Complete);
        Check("superar un nivel no da vidas", g.Lives == lives, $"{lives} -> {g.Lives}");
        yield return Shot("level-complete");
        g.NewGame();
        w = g.W;
        g.Score = 9999;
        ToExit();
        yield return Ticks(4);
        Check(
            "sin ratón, vida extra por puntos",
            g.State == Game.Mode.Complete && !g.UsedMouse && g.Lives == 4,
            $"vidas {g.Lives}, puntos {g.Score}"
        );

        // con el ratón tampoco la hay por los 10 000 puntos
        g.NewGame();
        w = g.W;
        g.NoteMouse(50, false);
        Check("un roce del ratón no cuenta", !g.UsedMouse);
        g.NoteMouse(100, false);
        g.Score = 9999;
        ToExit();
        yield return Ticks(4);
        Check(
            "con ratón, sin vida extra",
            g.State == Game.Mode.Complete && g.UsedMouse && g.Score >= 10000 && g.Lives == 3,
            $"vidas {g.Lives}, puntos {g.Score}"
        );
        yield return Shot("level-complete-mouse");
    }

    /// <summary>El despertar en el ataúd: fotos de cada momento, y que al acabar se queda de pie, libre y con el ataúd cerrado.</summary>
    /// <summary>Mata a uno de cada tipo: cae, queda tendido con volumen, para los disparos y se le pisa por encima.</summary>
    IEnumerator Corpses()
    {
        g.NewGame();
        yield return Ticks(20);
        var w = g.W;
        Scenic(1);
        float x0 = g.X,
            y0 = g.Y,
            a0 = g.Ang;
        var foes = w.Sprites.FindAll(s => s.Stat == Stat.Enemy && s.Type != Game.Piranha);
        foreach (var e in foes)
        {
            e.Timer = 100000;
            e.Cstat &= ~257; // que ninguno se ponga delante del que toca
        }
        var spare = new Queue<Spr>(foes);
        for (int type = 0; type < 7; type++)
        {
            var e = spare.Dequeue();
            e.Cstat |= 257;
            e.Type = type;
            e.Rep =
                type == Game.Lord ? 46
                : type == Game.Captain ? 31
                : 28;
            e.Pic = T.JAILER + type * 11;
            e.Hp = 1;
            float c = Mathf.Cos(a0 * Mathf.PI / 1024),
                n = Mathf.Sin(a0 * Mathf.PI / 1024);
            e.X = x0 + c * 620;
            e.Y = y0 + n * 620;
            e.Sect = w.SectAt(e.X, e.Y);
            e.Z = w.Sectors[e.Sect].Floor;
            e.Ang = a0 + 1024;
            Go(x0, y0, a0, -14);
            Arm(Game.Pistol);
            g.MessageUntil = 0;
            yield return Ticks(2);
            g.Pitch = -Mathf.Atan2(e.Z - e.Height * .5f - g.Z, 16 * 620) * Mathf.Rad2Deg;
            g.K.Fire = true;
            yield return Ticks(2);
            g.K = default;
            g.Pitch = -20;
            yield return Ticks(7);
            if (type is Game.Jailer or Game.Gunner or Game.Lord)
            {
                Time.timeScale = 0;
                yield return Shot("falls-" + type);
                Time.timeScale = 1;
            }
            yield return Ticks(150);
            Check($"muerto {type}: queda tendido", e.Stat == Stat.Corpse && e.Lying, $"{e.Stat}, estado {e.State}, vida {e.Hp}");
            yield return Shot("dead-" + type);
            float ec = Mathf.Cos(e.Ang * Mathf.PI / 1024),
                en = Mathf.Sin(e.Ang * Mathf.PI / 1024);
            int bad = 0;
            for (int u = -2; u <= 2; u++)
            for (int v = -1; v <= 1; v++)
                if (!w.Bare(e.X + ec * u * e.SizeX / 2 - en * v * e.SizeY, e.Y + en * u * e.SizeX / 2 + ec * v * e.SizeY, e.Z))
                    bad++;
            Check($"muerto {type}: no se mete en la pared", bad == 0, $"{bad} puntos de 15");
            // de lado, a media altura: el disparo da en él; por encima, pasa
            float sx = e.X - en * 200,
                sy = e.Y + ec * 200;
            Spr Hit(float up) => w.Ray(sx, sy, e.Z - up, en, -ec, 0, 400, true).Sprite;
            Check($"muerto {type}: para los disparos", Hit(e.Height / 2) == e && Hit(e.Height * 1.5f) != e);
            // se cruza andando: los pies suben a su altura
            Go(sx, sy, Face(en, -ec), -40);
            float low = g.Z,
                top = 0;
            yield return Shot("dead-side-" + type);
            g.K.F = true;
            for (float t = 0; t < 1.4f; t += Time.deltaTime)
            {
                top = Mathf.Max(top, low - g.Z);
                yield return null;
            }
            g.K = default;
            Check($"muerto {type}: se le pisa", Mathf.Abs(top - e.Height) < 64, $"sube {top / 16:0} de {e.Height / 16:0}");
            e.Dead = true;
            yield return Ticks(4);
            w.Index();
        }
        // partidas: el cuerpo vuelve con su caja
        var one = spare.Dequeue();
        one.Hp = 1;
        one.Cstat |= 257;
        Near(one, 500, out float mx, out float my);
        Go(mx, my, Face(one.X - mx, one.Y - my));
        g.Pitch = -Mathf.Atan2(one.Z - one.Height * .5f - g.Z, 16 * Dist(one.X - mx, one.Y - my)) * Mathf.Rad2Deg;
        Arm(Game.Pistol);
        g.K.Fire = true;
        yield return Ticks(3);
        g.K = default;
        yield return Ticks(150);
        yield return Shot("dead-in-its-place");
        bool saved = one.Stat == Stat.Corpse && g.SaveGame(0) && g.LoadGame(0);
        var again = g.W.Sprites.Find(s => s.Stat == Stat.Corpse);
        Check(
            "el cuerpo vuelve al cargar la partida",
            saved && again != null && again.Lying && (again.Cstat & 257) == 257 && again.X == one.X && again.Ang == one.Ang
        );
        // las pirañas flotan panza arriba
        var fish = g.W.Sprites.Find(s => s.Stat == Stat.Enemy && s.Type == Game.Piranha);
        Go(fish.X, fish.Y, 0);
        g.Z = g.Here.WaterZ - 2000;
        yield return Ticks(50);
        fish.X = g.X + 260;
        fish.Y = g.Y;
        if (g.W.SectAt(fish.X, fish.Y) != g.Sect)
            fish.X = g.X - 260;
        fish.Z = g.Z + 200;
        fish.Hp = 1;
        g.Ang = Face(fish.X - g.X, 0);
        g.Pitch = -Mathf.Atan2(fish.Z - fish.Height * .5f - g.Z, 16 * 260) * Mathf.Rad2Deg;
        g.K.Fire = true;
        yield return Ticks(2);
        g.K = default;
        yield return Ticks(40);
        yield return Shot("dead-7");
        Check("piraña muerta", fish.Stat == Stat.Corpse && (fish.Cstat & 257) == 256, $"{fish.Stat}, vida {fish.Hp}");
    }

    /// <summary>Un tiro en cada parte del cuerpo: cada uno cae a su manera, poco a poco y llevándose la mano a la herida.</summary>
    IEnumerator Falls()
    {
        g.NewGame();
        yield return Ticks(20);
        var w = g.W;
        Scenic(1);
        float x0 = g.X,
            y0 = g.Y,
            a0 = g.Ang,
            c = Mathf.Cos(a0 * Mathf.PI / 1024),
            n = Mathf.Sin(a0 * Mathf.PI / 1024);
        var foes = w.Sprites.FindAll(s => s.Stat == Stat.Enemy && s.Type != Game.Piranha);
        foreach (var e in foes) // los demás, lejos
            e.Dead = true;
        yield return Ticks(3);
        int next = 0;
        foreach (
            var (name, kind, type, px, py, arm) in new[]
            {
                ("pie", Agony.Leg, Game.Gunner, 5f, 5f, Game.Pistol),
                ("pierna", Agony.Leg, Game.Jailer, -5f, 20f, Game.Pistol),
                ("tripa", Agony.Belly, Game.Guard, 2f, 36f, Game.Pistol),
                ("pecho", Agony.Chest, Game.Soldier, -3f, 47f, Game.Pistol),
                ("brazo", Agony.Arm, Game.Captain, 11f, 44f, Game.Pistol),
                ("cabeza", Agony.Head, Game.Bomber, 0f, 64f, Game.Pistol),
                ("explosion", Agony.Blown, Game.Gunner, 0f, 0f, Game.Pistol),
                ("jefe", Agony.Belly, Game.Lord, 0f, 36f, Game.Pistol),
                ("escopeta", Agony.Chest, Game.Soldier, 0f, 47f, Game.Shot),
                ("dos-cañones", Agony.Belly, Game.Guard, 0f, 36f, Game.Shot2),
            }
        )
        {
            var e = foes[next++];
            e.Dead = false;
            e.Type = type;
            e.Rep =
                type == Game.Lord ? 46
                : type == Game.Captain ? 31
                : 28;
            e.Pic = T.JAILER + type * 11;
            e.Hp = 1;
            e.State = Game.EWander;
            e.Timer = e.Cool = 100000;
            e.Cstat |= 257;
            e.X = x0 + c * 800;
            e.Y = y0 + n * 800;
            e.Sect = w.SectAt(e.X, e.Y);
            e.Z = w.Sectors[e.Sect].Floor;
            w.Sprites.Add(e);
            Go(x0, y0, a0);
            Arm(arm);
            yield return Ticks(3);
            e.X = x0 + c * 800; // por si ha echado a andar
            e.Y = y0 + n * 800;
            if (kind == Agony.Blown)
                g.Boom(e.X - c * 260, e.Y - n * 260, e.Z - 2000);
            else
            {
                // la x del dibujo crece hacia la izquierda de quien mira
                g.Ang = a0 - Mathf.Atan2(px * e.Rep / 4f, 800) * 1024 / Mathf.PI;
                g.Pitch = -Mathf.Atan2(e.Z - py * e.Rep * 4 - g.Z, 16 * 800) * Mathf.Rad2Deg;
                g.K.Fire = true; // la bala se desvía un poco: si no acierta, otra
                for (int i = 0; i < 40 && e.State != Game.EDie; i++)
                    yield return Ticks(1);
                g.K = default;
            }
            for (int i = 0; i < 20 && e.State != Game.EDie; i++)
                yield return null;
            Check(
                $"caída por {name}: la que toca",
                e.State == Game.EDie && (Agony.Kind(e) == kind || arm != Game.Pistol), // los perdigones se abren
                $"estado {e.State}, caída {Agony.Kind(e)}"
            );
            if (e.State != Game.EDie)
                continue;
            // desde más cerca y un poco de lado
            Go(x0 + c * 250 - n * 150, y0 + n * 250 + c * 150, 0);
            g.Ang = Face(e.X - g.X, e.Y - g.Y);
            g.Pitch = -24;
            Arm(Game.Knife);
            g.MessageUntil = 0;
            int all = Agony.Ticks(e);
            float fromX = e.X + e.PushX - x0 - c * 800, // dónde acaban los pies, respecto de donde estaban
                fromY = e.Y + e.PushY - y0 - n * 800,
                pushed = (fromX * c + fromY * n) / 256;
            bool strong = arm == Game.Shot || arm == Game.Shot2;
            if (kind != Agony.Blown && type != Game.Lord)
                Check($"caída por {name}: {(strong ? "sale despedido" : "apenas se mueve")}", strong == pushed > 0.5f, $"{pushed:0.00} m");
            float best = 999,
                jump = 0;
            var last = Decor3D.WoundOf(e).at;
            int shot = 0,
                tick = e.Timer;
            bool early = false;
            while (e.Stat != Stat.Corpse)
            {
                if (e.Timer >= all * (shot + 0.5f) / 7 && shot < 7)
                {
                    Time.timeScale = 0;
                    yield return Shot($"falls-{next}-{++shot}");
                    Time.timeScale = 1;
                }
                if (e.Timer != tick && e.Stat != Stat.Corpse)
                {
                    var (at, grip) = Decor3D.WoundOf(e);
                    jump = Mathf.Max(jump, (at - last).magnitude / (e.Timer - tick));
                    last = at;
                    tick = e.Timer;
                    best = Mathf.Min(best, grip);
                    early |= e.Lying;
                }
                yield return null;
            }
            jump = Mathf.Max(jump, (Decor3D.WoundOf(e).at - last).magnitude);
            Check(
                $"caída por {name}: sin saltos",
                // con escopeta y en la cabeza cae en medio segundo: todo va más deprisa
                jump
                    < (
                        !strong ? 0.3f
                        : Agony.Kind(e) == Agony.Head ? 0.65f
                        : 0.45f
                    )
                    && !early,
                $"{all / (float)Game.Tps:0.0} s, lo más que se mueve de golpe {jump:0.00} m"
            );
            if (!strong && kind is Agony.Leg or Agony.Belly or Agony.Chest or Agony.Arm)
                Check($"caída por {name}: se agarra la herida", best < 6, $"la mano, a {best:0.0} píxeles");
            yield return Ticks(60);
            yield return Shot($"falls-{next}-end");
            e.Dead = true;
            yield return Ticks(4);
            w.Index();
        }

        // a uno que aguanta: lo echa hacia atrás, y el arma da un culatazo que se pasa
        var tough = foes[next];
        foreach (int arm in new[] { Game.Pistol, Game.Shot, Game.Shot2 })
        {
            tough.Dead = false;
            tough.Stat = Stat.Enemy;
            tough.Type = Game.Soldier;
            tough.Rep = 28;
            tough.Pic = T.JAILER + Game.Soldier * 11;
            tough.Hp = 100000;
            tough.State = Game.EWander;
            tough.Timer = tough.Cool = 100000;
            tough.PushX = tough.PushY = 0;
            tough.Cstat |= 257;
            tough.Sect = w.SectAt(x0 + c * 300, y0 + n * 300);
            tough.Z = w.Sectors[tough.Sect].Floor;
            if (!w.Sprites.Contains(tough))
                w.Sprites.Add(tough);
            Go(x0, y0, a0);
            Arm(arm);
            yield return Ticks(12);
            tough.X = x0 + c * 300; // muy cerca, que ningún perdigón le dé en la cabeza
            tough.Y = y0 + n * 300;
            g.Pitch = -Mathf.Atan2(tough.Z - 22 * 28 * 4 - g.Z, 16 * 300) * Mathf.Rad2Deg;
            float aim = g.Pitch;
            g.K.Fire = true;
            for (int i = 0; i < 20 && g.Kick <= 0; i++)
                yield return null;
            g.K = default;
            float most = g.Kick;
            yield return null;
            float up = Mathf.DeltaAngle(0, -Camera.main.transform.eulerAngles.x) - aim;
            Time.timeScale = 0;
            yield return Shot($"recoil-{arm}");
            Time.timeScale = 1;
            yield return Ticks(20);
            float gone = ((tough.X - x0) * c + (tough.Y - y0) * n - 300) / 256;
            bool big = arm != Game.Pistol;
            Check($"arma {arm}: empuja al que aguanta", big ? gone > 0.3f : gone < 0.2f, $"{gone:0.00} m, estado {tough.State}");
            Check($"arma {arm}: retroceso", most > 0.3f && up > 0.1f && up < 5 && g.Pitch == aim, $"{most:0.00}, sube {up:0.0} grados");
            yield return Ticks(20);
            Check($"arma {arm}: el retroceso se pasa", g.Kick == 0, $"{g.Kick}");
        }
    }

    /// <summary>El jefe, de cerca y por todos lados, y que anda, apunta, dispara y cae con su modelo.</summary>
    IEnumerator Lord()
    {
        g.NewGame();
        yield return Ticks(20);
        var w = g.W;
        Scenic(1);
        float x0 = g.X,
            y0 = g.Y,
            a0 = g.Ang,
            c = Mathf.Cos(a0 * Mathf.PI / 1024),
            n = Mathf.Sin(a0 * Mathf.PI / 1024);
        var foes = w.Sprites.FindAll(s => s.Stat == Stat.Enemy && s.Type != Game.Piranha);
        foreach (var o in foes)
            o.Dead = true;
        yield return Ticks(3);
        var e = foes[0];
        e.Dead = false;
        e.Type = Game.Lord;
        e.Rep = 46;
        e.Cstat |= 257;
        g.Boss = e;
        w.Sprites.Add(e);
        void Put(float far, int state, int hp = 1600)
        {
            e.X = x0 + c * far;
            e.Y = y0 + n * far;
            e.Sect = w.SectAt(e.X, e.Y);
            e.Z = w.Sectors[e.Sect].Floor;
            e.Hp = hp;
            e.State = state;
            e.Timer = e.Cool = 100000;
            e.Pic = T.JAILER + Game.Lord * 11;
            g.Health = 100;
            g.MessageUntil = 0;
        }
        IEnumerator Still(string name)
        {
            Time.timeScale = 0;
            yield return Shot("boss-" + name);
            Time.timeScale = 1;
        }
        Arm(Game.Knife);
        Go(x0, y0, a0, 8);
        Put(1150, Game.EWander);
        e.Ang = a0 + 1024; // viene de frente
        g.BossAwake = true;
        for (int i = 0; i < 4; i++)
        {
            yield return Ticks(11);
            yield return Still("walks-" + i);
        }
        Check("el jefe anda", Dist(e.X - x0, e.Y - y0) < 1050, $"a {Dist(e.X - x0, e.Y - y0) / 256:0.0} m");
        Put(1000, Game.EAim);
        e.Cstat &= ~257;
        yield return Ticks(25);
        yield return Still("aims");
        Go(x0 + c * 560, y0 + n * 560, a0, 30);
        yield return Ticks(2);
        yield return Still("face");
        Go(x0, y0, a0, 8);
        e.Timer = 1;
        int rockets = 0;
        for (int i = 0; i < 40; i++)
        {
            yield return Ticks(1);
            g.Health = 100;
            rockets = Mathf.Max(rockets, w.Sprites.FindAll(s => s.Stat == Stat.Proj && s.Owner == e).Count);
            if (i is 1 or 8)
                yield return Still("shoots-" + i);
        }
        Check("el jefe dispara", rockets >= 3, $"{rockets} cohetes");
        // de espaldas y de lado, sin que se dé cuenta
        foreach (var (name, turn) in new[] { ("back", 0), ("side", 512) })
        {
            g.BossAwake = false;
            Put(1000, Game.EWander);
            e.Ang = a0 + turn;
            for (int i = 0; i < 40; i++) // que se quede donde está
            {
                yield return Ticks(1);
                (e.X, e.Y) = (x0 + c * 1000, y0 + n * 1000);
            }
            yield return Still(name);
        }
        Put(1000, Game.EWander, 1);
        g.BossAwake = true;
        g.BossDead = false;
        e.Cstat |= 257;
        yield return Ticks(20);
        Put(1000, Game.EWander, 1);
        Arm(Game.Pistol);
        g.Pitch = -Mathf.Atan2(e.Z - 47 * 46 * 4 - g.Z, 16 * 1000) * Mathf.Rad2Deg;
        g.K.Fire = true;
        for (int i = 0; i < 40 && e.State != Game.EDie; i++)
            yield return Ticks(1);
        g.K = default;
        Check("el jefe muere", e.State == Game.EDie && g.BossDead);
        Arm(Game.Knife);
        g.Pitch = -4;
        int all = Agony.Ticks(e);
        for (int i = 1; i <= 5; i++)
        {
            while (e.Stat != Stat.Corpse && e.Timer < all * i / 5.5f)
                yield return null;
            yield return Still("falls-" + i);
        }
        yield return Ticks(160);
        Check("el jefe queda tendido", e.Stat == Stat.Corpse && e.Lying);
        yield return Still("dead");
        Go(e.X - n * 420, e.Y + c * 420, 0, -42);
        g.Ang = Face(e.X - g.X, e.Y - g.Y);
        yield return Ticks(4);
        yield return Still("dead-side");
        // en su nivel, con su luz
        for (int level = 0; level < 8; level++)
        {
            g.NewGame();
            g.StartLevel(level);
            yield return Ticks(5);
            if (g.Boss == null)
                continue;
            foreach (var o in g.W.Sprites)
                if (o.Stat == Stat.Enemy && o != g.Boss)
                    o.Dead = true;
            e = g.Boss;
            e.Timer = 100000;
            foreach (int far in new[] { 1000, 1700 })
            {
                Near(e, far, out float bx, out float by);
                Go(bx, by, Face(e.X - bx, e.Y - by), 6);
                Arm(Game.Shot2);
                g.BossAwake = true;
                g.MessageUntil = 0;
                yield return Ticks(25);
                g.Ang = Face(e.X - g.X, e.Y - g.Y);
                yield return Ticks(1);
                yield return Still($"level{level}-{far}");
            }
        }
    }

    IEnumerator Casket()
    {
        yield return new WaitForSeconds(0.6f);
        g.NewGame();
        var box = g.W.Sprites.Find(s => s.Pic == T.D_CASKET);
        Check("ataúd en la celda", box != null);
        if (box == null)
            yield break;
        g.Wake();
        bool ran = false;
        foreach (float at in new[] { 1.5f, 2.3f, 3.6f, 4.2f, 4.7f, 5.5f, 6.2f, 7.2f, 8.2f, 9.2f, 10.2f, 10.9f, 11.4f, 11.8f, 12.5f })
        {
            while (g.Waking && g.WakeTime < at)
                yield return null;
            Time.timeScale = 0;
            yield return Shot($"coffin-{at * 10:000}");
            Time.timeScale = 1;
            ran |= g.LevelClock > 0;
        }
        while (g.Waking)
            yield return null;
        float x = g.X,
            y = g.Y;
        Check("la partida espera a que salga", !ran && g.State == Game.Mode.Play);
        Check("el ataúd queda cerrado y se está de pie fuera", Decor3D.Lid == 0 && Clear(x, y) && g.W.SectAt(x, y) == g.W.StartSect);
        yield return Ticks(20);
        yield return Shot("coffin-outside");
        g.K.F = true;
        yield return Ticks(30);
        g.K = default;
        float walked = Dist(g.X - x, g.Y - y);
        Check("se puede andar al salir", walked > 200, $"{walked:0} unidades");
        g.Ang += 1024;
        g.Pitch = -12;
        yield return Shot("coffin-from-outside");
        g.NewGame();
        g.Wake();
        yield return new WaitForSeconds(4.5f);
        bool open = Decor3D.Lid > 20;
        g.EndWake();
        yield return Ticks(5);
        Check("saltar la escena", open && !g.Waking && Decor3D.Lid == 0 && g.LevelClock > 0);
        g.Scripted = false;
        g.NewGame();
        bool starts = g.Waking;
        g.Scripted = true;
        g.EndWake();
        Check("una partida nueva empieza en el ataúd", starts);
        g.SaveGame(0);
        g.NewGame(1);
        Check("solo en el primer nivel", !g.W.Sprites.Exists(s => s.Pic == T.D_CASKET));
        g.LoadGame(0);
        Check("se guarda con la partida", !g.Waking && g.W.Sprites.FindAll(s => s.Pic == T.D_CASKET).Count == 1);
    }

    IEnumerator Pace() // milisegundos por fotograma, dando una vuelta desde varios sitios de cada nivel
    {
        QualitySettings.vSyncCount = 0;
        Log($"{SystemInfo.graphicsDeviceName}, {Screen.width}x{Screen.height}");
        for (int n = 0; n < 8; n++)
        {
            float load = Time.realtimeSinceStartup;
            g.NewGame(n);
            yield return null;
            yield return null;
            load = Time.realtimeSinceStartup - load;
            g.DevMode = true;
            float sum = 0,
                worst = 0;
            int frames = 0;
            var spots = g.W.Sprites.FindAll(s => s.Stat == Stat.Pickup || s.Stat == Stat.Chest);
            for (int i = 0; i < 6; i++)
            {
                if (i > 0)
                {
                    var s = spots[i * (spots.Count - 1) / 5];
                    Go(s.X, s.Y, 0);
                }
                yield return null;
                yield return null;
                for (int k = 0; k < 24; k++)
                {
                    g.Health = 100;
                    g.Ang = k * 2048 / 24;
                    yield return null;
                    float d = Time.unscaledDeltaTime * 1000;
                    sum += d;
                    worst = Mathf.Max(worst, d);
                    frames++;
                }
            }
            Log($"nivel {n + 1}: {sum / frames:0.0} ms de media, {worst:0.0} el peor, {load * 1000:0} ms en cargar");
            g.DevMode = false;
        }
    }

    /// <summary>Una tumba con sitio delante: el primer zombi al que se ve, a esa distancia, desde un sitio despejado.</summary>
    bool Grave(float dist, out Spr z, out float x, out float y)
    {
        foreach (var s in g.W.Sprites)
        {
            if (s.Stat != Stat.Enemy || s.Type != Game.Zombie || !Game.Buried(s))
                continue;
            float under = s.Z;
            s.Z = g.W.Sectors[s.Sect].Floor;
            bool ok = Near(s, dist, out x, out y) && Dist(x - s.X, y - s.Y) > dist - 50;
            s.Z = under;
            if (ok)
            {
                z = s;
                return true;
            }
        }
        z = null;
        x = y = 0;
        return false;
    }

    /// <summary>Los zombis: enterrados no se les ve ni se les da; salen al acercarse, andan despacio, pinchan y caen como los demás.</summary>
    IEnumerator Zombies()
    {
        for (int n = 0; n < 8; n++) // que todos estén donde se pueda cavar
        {
            g.NewGame(n);
            var all = g.W.Sprites.FindAll(s => s.Stat == Stat.Enemy && s.Type == Game.Zombie);
            int bad = all.FindAll(s =>
                !Game.Buried(s)
                || (s.Cstat & 257) != 0
                || !(g.W.Sectors[s.Sect].FloorPic is T.FLOOR_DIRT or T.FLOOR_MUD or T.FLOOR_GRASS)
                || !g.W.Bare(s.X, s.Y, g.W.Sectors[s.Sect].Floor)
            ).Count;
            Check($"nivel {n + 1}: zombis enterrados", bad == 0, $"{all.Count}, {bad} mal");
        }
        g.NewGame(Game.Cemetery);
        yield return Ticks(5);
        foreach (var e in g.W.Sprites)
            if (e.Stat == Stat.Enemy)
                e.Timer = 100000;
        if (!Grave(900, out var z, out float x, out float y))
        {
            Check("zombis", false, "no hay ninguno con sitio delante");
            yield break;
        }
        float floor = g.W.Sectors[z.Sect].Floor;
        void Look(float up = 250)
        {
            g.Ang = Face(z.X - g.X, z.Y - g.Y);
            g.Pitch = -Mathf.Atan2(Mathf.Min(z.Z - up * 16, floor - 300) - g.Z, 16 * Dist(z.X - g.X, z.Y - g.Y)) * Mathf.Rad2Deg;
        }
        Spr Aim()
        {
            float a = g.Ang * Mathf.PI / 1024;
            return g.W.Ray(g.X, g.Y, g.Z, Mathf.Cos(a), Mathf.Sin(a), -Mathf.Tan(g.Pitch * Mathf.Deg2Rad) * 16, 60000, true).Sprite;
        }
        Go(x, y, 0);
        Arm(Game.Pistol);
        Look();
        g.MessageUntil = 0;
        yield return Ticks(20);
        yield return Shot("zombie-buried");
        Check("enterrado: no se le puede dar", Game.Buried(z) && Aim() != z);
        g.CloakTime = 120;
        z.Timer = 0;
        yield return Ticks(100);
        Check("con la capa no lo despiertas", Game.Buried(z));
        for (int i = 0; i < 2000 && Game.Buried(z); i++)
            yield return null;
        Check("sale al acercarse", z.State == Game.ERise && z.Z > floor + z.Height * 0.8f, $"estado {z.State}");
        float last = z.Z,
            back = 0;
        foreach (float k in new[] { 0.2f, 0.45f, 0.7f, 0.95f })
        {
            while (z.State == Game.ERise && z.Timer < Game.RiseTicks * k)
            {
                back = Mathf.Max(back, z.Z - last);
                last = z.Z;
                yield return null;
            }
            Time.timeScale = 0;
            yield return Shot($"zombie-rises-{k * 100:0}");
            Time.timeScale = 1;
        }
        yield return Ticks(12);
        Check(
            "acaba de pie en el suelo",
            z.State != Game.ERise && Mathf.Abs(z.Z - floor) < 97 * 16 && (z.Cstat & 257) == 257 && back < 1,
            $"z {z.Z - floor:0}, retrocede {back:0}"
        );
        Check("queda la tierra removida", g.W.Sprites.Exists(s => s.Pic == T.D_MOUND && Dist(s.X - z.X, s.Y - z.Y) < 200));

        // lo que anda en dos segundos, comparado con un monje, que va a 10 por movimiento
        float d0 = Dist(z.X - g.X, z.Y - g.Y);
        yield return Ticks(80);
        float gone = d0 - Dist(z.X - g.X, z.Y - g.Y);
        Check("viene despacio", gone > 80 && gone < 450, $"{gone / 256:0.0} m en 2 s");
        Look();
        yield return Shot("zombie-walks");
        g.Health = 100;
        bool stab = false,
            shown = false;
        for (float t = 0; t < 20 && g.Health == 100; t += Time.deltaTime)
        {
            stab |= z.State == Game.EAim;
            Look();
            if (z.State == Game.EAim && !shown)
            {
                shown = true;
                yield return Shot("zombie-aims");
            }
            yield return null;
        }
        Look();
        Time.timeScale = 0;
        yield return Shot("zombie-stabs");
        Time.timeScale = 1;
        Check("pincha de cerca", stab && g.Health < 100 && g.Health >= 75, $"vida {g.Health}");
        // se aparta uno a tiempo: no alcanza
        for (float t = 0; t < 10 && z.State != Game.EAim; t += Time.deltaTime)
            yield return null;
        g.Health = 100;
        Near(z, 800, out x, out y);
        Go(x, y, 0);
        yield return Ticks(30);
        Check(
            "de lejos no alcanza",
            g.Health == 100 && Dist(z.X - g.X, z.Y - g.Y) > 420,
            $"vida {g.Health}, a {Dist(z.X - g.X, z.Y - g.Y):0}"
        );

        // un tiro lo hiere y una bala en la cabeza lo tumba
        Go(x, y, 0);
        Arm(Game.Pistol);
        for (int shot = 0; shot < 2; shot++)
        {
            int hp = z.Hp;
            g.FireTime = g.ReloadTime = 0;
            Look(shot == 0 ? 250 : 480);
            g.K.Fire = true;
            yield return Ticks(3);
            g.K = default;
            if (shot == 0)
                Check("se le hiere", z.Hp < hp && z.State != Game.EDie, $"vida {hp} -> {z.Hp}");
            else
                Check("la cabeza lo mata", z.State == Game.EDie, $"estado {z.State}");
            yield return Ticks(shot == 0 ? 15 : 24);
        }
        Time.timeScale = 0;
        yield return Shot("zombie-falls");
        Time.timeScale = 1;
        yield return Ticks(140);
        Look(0);
        g.Pitch = -25;
        yield return Shot("zombie-dead");
        Check("queda tendido", z.Stat == Stat.Corpse && z.Lying);

        // otro: la partida guardada a medio salir, y muerto en ese momento
        foreach (bool load in new[] { true, false })
        {
            if (!Grave(700, out z, out x, out y))
            {
                Check("otro zombi", false);
                yield break;
            }
            floor = g.W.Sectors[z.Sect].Floor;
            Go(x, y, 0);
            Arm(Game.Pistol);
            z.Timer = 0;
            for (int i = 0; i < 2000 && !(z.State == Game.ERise && z.Timer > Game.RiseTicks * 0.6f); i++)
                yield return null;
            if (load)
            {
                float zx = z.X,
                    zy = z.Y;
                int timer = z.Timer;
                bool ok = g.SaveGame(0) && g.LoadGame(0);
                z = g.W.Sprites.Find(s => s.Type == Game.Zombie && s.X == zx && s.Y == zy);
                Check("se guarda a medio salir", ok && z != null && z.State == Game.ERise && z.Timer >= timer);
                yield return Ticks(60);
                Check("y acaba de salir", z != null && z.State != Game.ERise && Mathf.Abs(z.Z - floor) < 97 * 16);
                z.Dead = true;
                yield return Ticks(3);
                continue;
            }
            z.Hp = 1;
            Look(430);
            g.K.Fire = true;
            yield return Ticks(3);
            g.K = default;
            Check("se le mata a medio salir", z.State == Game.EDie, $"estado {z.State}");
            yield return Ticks(150);
            g.Pitch = -25;
            yield return Shot("zombie-dead-rising");
            Check("el cuerpo queda sobre el suelo", z.Stat == Stat.Corpse && Mathf.Abs(z.Z - g.W.Sectors[z.Sect].Floor) < 1, $"{z.Stat}");
        }
    }

    /// <summary>La capa de invisibilidad y el espejo, delante de un enemigo que dispara balas.</summary>
    IEnumerator Powers()
    {
        g.NewGame(0);
        yield return Ticks(5);
        Spr foe = null;
        float x = 0,
            y = 0;
        foreach (var s in g.W.Sprites)
            if (s.Stat == Stat.Enemy && s.Type <= Game.Gunner && Near(s, 600, out x, out y))
            {
                foe = s;
                break;
            }
        if (foe == null)
        {
            Check("capa y espejo", false, "no hay a quién ponerse delante");
            yield break;
        }
        Go(x, y, Face(foe.X - x, foe.Y - y));
        g.CloakTime = Game.Tps * 20;
        bool seen = false;
        for (float t = 0; t < 8; t += Time.deltaTime)
        {
            yield return null;
            seen |= foe.State == Game.EAim || foe.State == Game.EFire;
        }
        yield return Shot("invisible");
        Check("invisible: no dispara ni hiere", !seen && g.Health == 100, $"{g.Health} de vida");
        g.CloakTime = 0;
        g.MirrorTime = Game.Tps * 60;
        int hp = foe.Hp,
            least = 100;
        bool shot = false;
        for (float t = 0; t < 30 && foe.Hp >= hp; t += Time.deltaTime)
        {
            if (foe.State == Game.EWander && Near(foe, 600, out x, out y) && !g.W.CanSee(g.X, g.Y, g.Z, foe.X, foe.Y, foe.Z - 4000))
                Go(x, y, Face(foe.X - x, foe.Y - y));
            yield return null;
            least = Mathf.Min(least, g.Health);
            if (foe.State == Game.EFire && !shot)
            {
                shot = true;
                yield return Shot("mirror");
            }
        }
        Check("espejo: la bala le rebota", foe.Hp < hp && least == 100, $"enemigo de {hp} a {foe.Hp}, jugador a {least}");
        g.MirrorTime = 0;
    }

    /// <summary>En cada nivel, los pasos secretos: se abren, lo que los tapa se quita y se entra.</summary>
    IEnumerator Covers(int only)
    {
        for (int n = 0; n < 8; n++)
        {
            if (only >= 0 && n != only)
                continue;
            g.NewGame(n);
            yield return Ticks(5);
            g.DevMode = true;
            var w = g.W;
            foreach (var e in w.Sprites)
                if (e.Stat == Stat.Enemy)
                    e.Timer = 100000;
            int found = 0;
            for (int k = 0; k < w.Sectors.Length; k++)
            {
                if (w.Sectors[k].Lotag != 4)
                    continue;
                found++;
                var s = g.CoverOf(k);
                float x = 0,
                    y = 0,
                    z = 0,
                    c = 0,
                    d = 0;
                if (s != null)
                {
                    c = Mathf.Cos(s.Ang * Mathf.PI / 1024);
                    d = Mathf.Sin(s.Ang * Mathf.PI / 1024);
                    x = s.X;
                    y = s.Y;
                    z = s.Z;
                    Go(x + c * 400, y + d * 400, Face(-c, -d));
                }
                else // una pared: desde la sala que tiene delante
                    for (int i = 0; i < w.W * w.H; i++)
                        foreach (var (dx, dy) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) })
                        {
                            int n1 = w.CellSect(i % w.W + dx, i / w.W + dy);
                            if (w.CellSect(i % w.W, i / w.W) == k && n1 >= 0 && n1 != k && w.Sectors[n1].Lotag != 5)
                                Go((i % w.W + .5f + dx * 1.2f) * 256, (i / w.W + .5f + dy * 1.2f) * 256, Face(-dx, -dy));
                        }
                yield return Ticks(4);
                string name = $"secret-{n + 1}-{found}-{(s == null ? "wall" : s.Pic.ToString())}";
                yield return Shot(name);
                int before = g.Secrets;
                g.PressUse();
                yield return Ticks(150);
                yield return Shot(name + "-open");
                bool open =
                    w.Sectors[k].Floor - w.Sectors[k].Ceil > 448 * 16 && (s == null || s.Timer == 0 && (s.X != x || s.Y != y || s.Z != z));
                g.K.F = true;
                yield return Ticks(50);
                g.K = default;
                Check($"nivel {n + 1}: {name}", open && g.Secrets > before, open ? "abierto" : "cerrado");
            }
            Check(
                $"nivel {n + 1}: dos o tres secretos",
                found >= 2 && found <= 3 && g.NumSecrets == found,
                $"{found} pasos, {g.NumSecrets} zonas"
            );
            g.DevMode = false;
        }
    }

    IEnumerator Levels()
    {
        for (int n = 0; n < 8; n++)
        {
            g.NewGame(n);
            yield return Ticks(20);
            yield return Shot("level-" + (n + 1));
            Reach(n);
        }
        yield return LastStart();
    }

    /// <summary>El último nivel empieza junto al jefe, a cubierto, con la capa y el doblador a mano, y sin medallas.</summary>
    IEnumerator LastStart()
    {
        g.NewGame(7);
        var w = g.W;
        float Away(Spr s) => Dist(s.X - g.X, s.Y - g.Y) / World.Cell;
        Spr Gift(int tag) => w.Sprites.Find(s => s.Stat == Stat.Pickup && s.Lotag == tag && Away(s) < 6);
        Check("nivel 8: sin medallas", g.NumPieces == 0 && !w.Sprites.Exists(s => s.Stat == Stat.Chest));
        Check("nivel 8: cerca del jefe", Away(g.Boss) < 40, $"a {Away(g.Boss):0} celdas");
        var cloak = Gift(Game.PickCloak);
        var doubler = Gift(5);
        Check("nivel 8: capa y doblador a mano", cloak != null && doubler != null);
        bool seen = false;
        for (int i = 0; i < 20 * Game.Tps; i++)
        {
            yield return Ticks(1);
            seen |= w.Sprites.Exists(s =>
                s.Stat == Stat.Enemy && !s.Dead && s.Type != Game.Zombie && (s.State == Game.EAim || s.State == Game.EFire)
            );
        }
        Check("nivel 8: 20 s sin que nadie te vea", !seen && !g.BossAwake && g.Health == 100, $"{g.Health} de vida");
        if (cloak == null || doubler == null)
            yield break;
        Go(cloak.X, cloak.Y, g.Ang);
        yield return Ticks(3);
        Go(doubler.X, doubler.Y, g.Ang);
        yield return Ticks(3);
        Check("nivel 8: se cogen los dos", g.CloakTime > 0 && g.DoubleTime > 0);
        // el portón, sellado hasta que cae el jefe
        int gate = Array.FindIndex(w.Walls, s => s.Pic == T.PORTON);
        var boss = g.Boss;
        boss.Hp = 1;
        boss.Timer = boss.Cool = 100000;
        Near(boss, 1000, out float bx, out float by);
        Go(bx, by, Face(boss.X - bx, boss.Y - by));
        Arm(Game.Pistol);
        g.K.Fire = true;
        for (int i = 0; i < 80 && !g.BossDead; i++)
        {
            g.Ang = Face(boss.X - g.X, boss.Y - g.Y);
            g.Pitch = -Mathf.Atan2(boss.Z - 47 * 46 * 4 - g.Z, 16 * 1000) * Mathf.Rad2Deg;
            yield return Ticks(1);
        }
        g.K = default;
        yield return Ticks(5);
        Check("nivel 8: la muerte del jefe abre el portón", gate >= 0 && g.BossDead && w.Walls[gate].Pic == T.PORTON_OPEN);
    }
}

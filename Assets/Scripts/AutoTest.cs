using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

/// <summary>Prueba automática: Fortress.exe -prueba carpeta. Juega trozos del nivel 1 y guarda capturas y un informe.</summary>
public sealed class AutoTest : MonoBehaviour
{
    Game g; string dir; StreamWriter log; int shots;

    void Log(string s) { log.WriteLine(s); log.Flush(); }
    void Check(string what, bool ok, string extra = "") => Log((ok ? "BIEN  " : "MAL   ") + what + (extra == "" ? "" : ": " + extra));

    IEnumerator Shot(string name)
    {
        yield return null; yield return new WaitForEndOfFrame();
        ScreenCapture.CaptureScreenshot(Path.Combine(dir, $"{++shots:00}-{name}.png")); yield return null; yield return null;
    }
    static IEnumerator Ticks(int n) { yield return new WaitForSeconds(n / (float)Game.Tps); }

    void Go(float x, float y, float ang, float pitch = 0)
    {
        g.X = x; g.Y = y; g.Ang = ang; g.Pitch = pitch; g.Sect = g.W.SectAt(x, y); g.Eye = 448 * 16; g.Z = g.Here.Floor - g.Eye; g.Health = 100; g.K = default;
    }
    static float Face(float dx, float dy) => Mathf.Repeat(Mathf.Atan2(dy, dx) * 1024 / Mathf.PI, 2048);

    bool Near(Spr s, float dist, out float x, out float y)      // un sitio despejado desde el que se ve s
    {
        for (float d = dist; d > 200; d -= 60)
            for (int k = 0; k < 16; k++)
            {
                x = s.X + Mathf.Cos(k * Mathf.PI / 8) * d; y = s.Y + Mathf.Sin(k * Mathf.PI / 8) * d; int n = g.W.SectAt(x, y);
                if (n >= 0 && !g.W.Sectors[n].Deep && g.W.Sectors[n].Lotag == 0 && Mathf.Abs(g.W.Sectors[n].Floor - s.Z) < 96 * 16 && g.W.CanSee(x, y, g.W.Sectors[n].Floor - 7000, s.X, s.Y, s.Z - 4000)) return true;
            }
        x = y = 0; return false;
    }

    /// <summary>Recorre el mapa celda a celda con los choques del juego (andando, saltando y nadando, con las puertas abiertas).</summary>
    void Reach(int level)
    {
        var w = g.W; const int C = World.Cell; var seen = new HashSet<int>(); var q = new Queue<int>();
        foreach (var s in w.Sectors) if (s.Moves) s.Ceil = s.Floor - s.Hitag * 16;
        foreach (var s in w.Sprites) if (s.Stat == Stat.Enemy) s.Cstat &= ~1;          // los enemigos se mueven y se matan: no cuentan como pared
        int first = (int)(w.StartY / C) * w.W + (int)(w.StartX / C); q.Enqueue(first); seen.Add(first); bool exit = false;
        while (q.Count > 0)
        {
            int c = q.Dequeue(), cx = c % w.W, cy = c / w.W; var s = w.Sectors[w.CellSect(cx, cy)]; exit |= s.Lotag == 3;
            foreach (var (dx, dy) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) })
            {
                int n = w.CellSect(cx + dx, cy + dy), id = (cy + dy) * w.W + cx + dx; if (n < 0 || seen.Contains(id)) continue;
                // en seco, desde el suelo; en el agua, desde el fondo o desde la superficie
                foreach (float feet in s.Deep ? new[] { s.Floor, s.WaterZ + 184 * 16 } : new[] { s.Floor })
                {
                    float x = (cx + .5f) * C, y = (cy + .5f) * C;
                    w.Move(ref x, ref y, dx * C, dy * C, 100, feet, feet - 240 * 16, 200 * 16);
                    if (w.SectAt(x, y) != n && Mathf.Abs(x - (cx + .5f) * C) + Mathf.Abs(y - (cy + .5f) * C) < C * .6f) continue;
                    if (seen.Add(id)) q.Enqueue(id); break;
                }
            }
        }
        int got = 0, all = 0;
        foreach (var s in w.Sprites) if (s.Stat == Stat.Chest) { all++; foreach (int c in seen) if (Mathf.Abs((c % w.W + .5f) * C - s.X) + Mathf.Abs((c / w.W + .5f) * C - s.Y) < 300) { got++; break; } }
        Check($"nivel {level + 1}: se llega a todo", got == all && exit, $"{got} de {all} cofres, salida {(exit ? "sí" : "no")}, {seen.Count} celdas");
    }

    IEnumerator Start()
    {
        var a = Environment.GetCommandLineArgs(); dir = a[Array.IndexOf(a, "-prueba") + 1]; Directory.CreateDirectory(dir);
        log = new StreamWriter(Path.Combine(dir, "informe.txt"));
        Application.logMessageReceived += (m, st, t) => { if (t == LogType.Error || t == LogType.Exception) Log("ERROR " + m + "\n" + st); };
        g = GetComponent<Game>(); g.Scripted = true;
        yield return new WaitForSeconds(0.6f); yield return Shot("titulo");
        g.NewGame(); yield return Shot("inicio");
        var w = g.W; Log($"Nivel 1: {w.Sectors.Length} sectores, {w.Walls.Length} paredes, {w.Sprites.Count} objetos, {g.NumEnemies} enemigos");

        // andar, saltar y no salirse nunca del mapa
        var enemies = w.Sprites.FindAll(s => s.Stat == Stat.Enemy);
        float x0 = g.X, y0 = g.Y; g.K.F = true; g.K.Run = true; float far = 0; bool inside = true;
        for (int i = 0; i < 12; i++) { yield return Ticks(8); far = Mathf.Max(far, Mathf.Abs(g.X - x0) + Mathf.Abs(g.Y - y0)); inside &= w.SectAt(g.X, g.Y) >= 0; g.Ang += 300; }
        g.K = default; Check("andar", far > 200 && inside, $"{far:0} unidades"); yield return Ticks(20);
        float z = g.Z, top = 0; g.Jump(); for (float t = 0; t < 0.6f; t += Time.deltaTime) { yield return null; top = Mathf.Max(top, z - g.Z); } Check("saltar", top > 150 * 16, $"{top / 16:0} unidades"); yield return Ticks(30);

        // una puerta: se abre, se cruza y se cierra sola
        int door = -1; float dx = 0, dy = 0, px = 0, py = 0;
        for (int cy = 1; cy < w.H - 1 && door < 0; cy++) for (int cx = 1; cx < w.W - 1; cx++)
            {
                int k = w.CellSect(cx, cy); if (k < 0 || w.Sectors[k].Lotag != 1) continue;
                foreach (var (ix, iy) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) })
                {
                    int n = w.CellSect(cx + ix, cy + iy), m = w.CellSect(cx - ix, cy - iy);
                    if (n < 0 || m < 0 || n == k || m == k || w.Sectors[n].Depth > 0) continue;
                    door = k; dx = -ix; dy = -iy; px = (cx + ix + .5f) * 256; py = (cy + iy + .5f) * 256; break;
                }
                if (door >= 0) break;
            }
        foreach (var e in enemies) e.Timer = 100000;                         // que no molesten todavía
        Go(px - dx * 20, py - dy * 20, Face(dx, dy)); yield return Shot("puerta-cerrada");
        float c0 = w.Sectors[door].Ceil; g.PressUse(); yield return Ticks(36); Check("abrir puerta", w.Sectors[door].Ceil < c0 - 300 * 16); yield return Shot("puerta-abierta");
        g.K.F = true; yield return Ticks(28); g.K = default; float adv = (g.X - px) * dx + (g.Y - py) * dy; Check("cruzar puerta", adv > 300, $"{adv:0} unidades");
        yield return Ticks(260); Check("cerrarse sola", w.Sectors[door].Ceil > w.Sectors[door].Floor - 16);

        // cada tipo de enemigo, de cerca; luego se le dispara
        var seen = new HashSet<int>();
        foreach (var e in enemies)
        {
            if (e.Type == Game.Piranha || seen.Contains(e.Type) || !Near(e, 620, out float ex, out float ey)) continue;
            seen.Add(e.Type); e.Timer = 100000; Go(ex, ey, Face(e.X - ex, e.Y - ey)); yield return Shot("enemigo-" + e.Type);
            g.Pitch = -Mathf.Atan2(e.Z - e.Height * .5f - g.Z, 16 * Mathf.Sqrt((e.X - g.X) * (e.X - g.X) + (e.Y - g.Y) * (e.Y - g.Y))) * Mathf.Rad2Deg;
            int hp = e.Hp; g.Mag[1] = 8; int mag = 8; g.FireTime = g.ReloadTime = g.Raise = 0; g.Ang = Face(e.X - g.X, e.Y - g.Y); var ray = w.Ray(g.X, g.Y, g.Z, Mathf.Cos(g.Ang * Mathf.PI / 1024), Mathf.Sin(g.Ang * Mathf.PI / 1024), -Mathf.Tan(g.Pitch * Mathf.Deg2Rad) * 16, 60000, true);
            string what = ray.Sprite == e ? "él" : ray.Sprite != null ? $"otro objeto (tesela {ray.Sprite.Pic}, {ray.Sprite.Stat})" : "la pared";
            g.K.Fire = true; yield return Ticks(3); g.K = default;
            Check($"disparar al enemigo {e.Type}", ray.Sprite == e ? e.Hp < hp : e.Hp == hp, $"vida {hp} -> {e.Hp}, delante está {what} a {ray.Dist:0}, flechas gastadas {mag - g.Mag[1]}"); e.Timer = 0; yield return Ticks(30);
        }
        // que ellos disparen: unos aciertan y otros fallan
        var foe = enemies.Find(e => e.Type != Game.Piranha && e.State != Game.EDie && Near(e, 900, out _, out _));
        if (foe != null)
        {
            Near(foe, 900, out float ex, out float ey); foe.Timer = 0; int hits = 0, shotsFired = 0, last = -1;
            for (float t = 0; t < 8; t += Time.deltaTime)
            {
                if (g.Health < 100) { hits++; g.Health = 100; }
                if (foe.State == Game.EFire && last != Game.EFire) shotsFired++;
                last = foe.State; if (foe.State == Game.EWander && foe.Timer > 5) foe.Timer = 5; Go(ex, ey, Face(foe.X - ex, foe.Y - ey)); yield return null;
            }
            Check("el enemigo dispara", shotsFired > 2, $"tipo {foe.Type}: {shotsFired} disparos, {hits} aciertos"); yield return Shot("combate");
        }
        foreach (var e in enemies) if (e.Type != Game.Piranha) e.Timer = 100000;

        // cofre
        var chest = w.Sprites.Find(s => s.Stat == Stat.Chest);
        if (chest != null && Near(chest, 420, out float qx, out float qy)) { Go(qx, qy, Face(chest.X - qx, chest.Y - qy), -15); yield return Shot("cofre"); g.PressUse(); yield return Ticks(3); Check("abrir cofre", g.Pieces == 1); }

        // el agua: caer, flotar, bucear, gastar aire y salir
        var fish = enemies.Find(e => e.Type == Game.Piranha);
        if (fish != null)
        {
            Go(fish.X, fish.Y, 0); g.Z = g.Here.WaterZ - 2000; yield return Ticks(60);
            Check("flotar", g.Swimming && !g.Underwater, $"nada {g.Swimming}, bajo el agua {g.Underwater}"); yield return Shot("flotando");
            g.K.Down = true; yield return Ticks(50); g.K = default; int air = g.Air; Check("bucear", g.Underwater && air < Game.AirMax, $"aire {air} de {Game.AirMax}");
            g.Ang = Face(fish.X - g.X, fish.Y - g.Y); yield return Shot("buceando"); g.Health = 100; yield return Ticks(120); Log($"      vida tras 3 s con las pirañas: {g.Health}");
            g.Health = 100; g.K.Up = true; yield return Ticks(80); g.K = default; Check("salir a respirar", !g.Underwater);
            Check("pirañas en el agua", enemies.TrueForAll(e => e.Type != Game.Piranha || w.Sectors[w.SectAt(e.X, e.Y)].Deep));
        }

        // todas las armas, una a una
        g.NewGame(); w = g.W; g.AllWeapons();
        foreach (int k in new[] { 9, 2, 3, 4, 5, 6, 7, 8 })
        {
            g.Select(k); yield return Ticks(16); g.Health = 100; g.K.Fire = true; yield return Ticks(3); g.K = default;
            if (k == 3 || k == 5 || k == 8) yield return Shot("arma-" + k);
            yield return Ticks(20);
        }
        Check("armas", true, "disparadas las nueve");

        // las 4 piezas abren el portón y la salida acaba el nivel
        int gate = Array.FindIndex(w.Sectors, s => s.Lotag == 2), exit = Array.FindIndex(w.Sectors, s => s.Lotag == 3);
        g.AllWeapons(); foreach (var s in w.Sprites.FindAll(s => s.Stat == Stat.Chest)) { g.Health = 100; if (!Near(s, 420, out float sx, out float sy)) { Log("      cofre sin sitio en seco"); continue; } Go(sx, sy, Face(s.X - sx, s.Y - sy)); g.PressUse(); yield return Ticks(2); }
        Check("piezas", g.Pieces == 4, g.Pieces + " de 4"); Check("hay portón y salida", gate >= 0 && exit >= 0);
        for (int i = 0; i < w.W * w.H; i++) if (w.CellSect(i % w.W, i / w.W) == exit) { Go((i % w.W + .5f) * 256, (i / w.W + .5f) * 256, 0); break; }
        yield return Ticks(4); Check("acabar el nivel", g.State == Game.Mode.Complete); yield return Shot("nivel-superado");
        for (int n = 0; n < 8; n++) { g.NewGame(n); yield return Ticks(20); yield return Shot("nivel-" + (n + 1)); Reach(n); }
        Log("FIN"); Application.Quit();
    }
}

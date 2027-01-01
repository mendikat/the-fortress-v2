using System;
using System.Collections;
using System.Diagnostics;
using System.IO;
using Unity.Collections;
using UnityEngine;

/// <summary>Las tomas del vídeo promocional: Fortress.exe -prueba carpeta -solo promo -tomas a,b,c -ffmpeg ruta.
/// Cada toma sale a 60 fotogramas por segundo exactos, sin marcador, en un .mp4 y un .wav con los efectos (sin música).
/// No forma parte del juego: grabar.ps1 lo añade a una copia del proyecto.</summary>
public sealed partial class AutoTest
{
    public static bool PromoOn;
    public static bool PromoWeapon;
    public static float PromoTitle = -1; // segundos de la pantalla final; -1, no es ella
    public static Action<Transform> PromoCam;

    const int Fps = 60;
    string ffmpeg;
    Vector3 camAt;
    float camYaw,
        camPitch;

    static string Arg(string name)
    {
        var a = Environment.GetCommandLineArgs();
        int k = Array.IndexOf(a, name);
        return k >= 0 && k + 1 < a.Length ? a[k + 1] : "";
    }

    IEnumerator PromoTakes()
    {
        PromoOn = true;
        ffmpeg = Arg("-ffmpeg");
        Options.Music = 0;
        GetComponent<Sfx>().Volumes();
        QualitySettings.vSyncCount = 0;
        Time.captureFramerate = Fps;
        for (int i = 0; i < 20; i++)
            yield return null;
        foreach (string t in Arg("-tomas").Split(','))
        {
            PromoCam = null;
            PromoWeapon = false;
            PromoTitle = -1;
            g.K = default;
            UnityEngine.Random.InitState(7);
            switch (t)
            {
                case "tormenta":
                    Calm(5);
                    Outside(6);
                    yield return Ticks(20);
                    g.Weather.Auto = false;
                    g.Ang = Farthest();
                    yield return Dolly(t, 5, 0.9f, 0, 9, 7, 0, 0, s =>
                    {
                        if (s == 30 || s == 150)
                            g.Weather.Launch(g.Ang / 2048 + (s == 30 ? 0.03f : -0.04f), true, 1);
                        if (s == 95)
                            g.Weather.Launch(g.Ang / 2048, false, 1);
                    });
                    break;
                case "granadero":
                    yield return Monk(t, 0, Game.Bomber, 620, 3.5f, 0.9f);
                    break;
                case "carcelero":
                    yield return Monk(t, 0, Game.Jailer, 620, 3.5f, 0.8f);
                    break;
                case "jefe":
                    yield return Monk(t, 7, Game.Lord, 1100, 4, 1.4f);
                    break;
                case "carrera":
                    yield return Monk(t, 0, Game.Jailer, 620, 3, 7);
                    break;
                case "catacumbas":
                    yield return View(t, 4, 5, 4, 1.0f, 0.3f);
                    break;
                case "murallas":
                    yield return View(t, 3, 4, 3.5f, 0.9f, -0.3f);
                    break;
                case "foso":
                    yield return View(t, 2, 17, 3.5f, 0.6f, 0.5f);
                    break;
                case "palacio":
                    yield return View(t, 2, 21, 3.5f, 1, 0.3f);
                    break;
                case "torre":
                    yield return View(t, 2, 3, 3.5f, 0.9f, 0.3f);
                    break;
                case "alcantarillas":
                    yield return View(t, 0, 9, 4, 1.2f, 0);
                    break;
                case "jardines":
                    yield return View(t, 7, 15, 3.5f, 0.8f, 0.3f);
                    break;
                case "aldea":
                    yield return View(t, 3, 14, 3.5f, 0.8f, 0.3f);
                    break;
                case "celda": // despertar: del suelo a ponerse en pie, mirando alrededor
                    Calm(0);
                    yield return Ticks(20);
                    yield return Wake(t);
                    break;
                case "antorcha":
                    yield return Torch(t);
                    break;
                case "combate":
                    yield return Fight(t, 2, 3, Game.MG, 6);
                    break;
                case "cohete":
                    yield return Fight(t, 2, 21, Game.Bazooka, 6);
                    break;
                case "tesla":
                    yield return Fight(t, 0, 9, Game.Tesla, 5);
                    break;
                case "escopeta":
                    yield return Fight(t, 4, 5, Game.Shot2, 6);
                    break;
                case "titulo":
                    PromoTitle = 0;
                    yield return Record(t, 7, n => PromoTitle = n / (float)Fps);
                    break;
            }
        }
    }

    void Calm(int level)
    {
        g.NewGame(level);
        GetComponent<Sfx>().StopLevel();
        foreach (var e in g.W.Sprites)
            if (e.Stat == Stat.Enemy)
                e.Timer = 100000;
    }

    /// <summary>Los enemigos, clavados donde están y mirando a la cámara.</summary>
    Action Still()
    {
        var all = g.W.Sprites.FindAll(s => s.Stat == Stat.Enemy);
        var at = all.ConvertAll(s => (s.X, s.Y, s.Z, s.Pic));
        return () =>
        {
            for (int i = 0; i < all.Count; i++)
            {
                var s = all[i];
                s.X = s.OldX = at[i].X;
                s.Y = s.OldY = at[i].Y;
                s.Z = s.OldZ = at[i].Z;
                s.Pic = at[i].Pic;
                s.State = Game.EWander;
                s.Ang = Face(g.X - s.X, g.Y - s.Y);
            }
        };
    }

    float Farthest()
    {
        float best = 0,
            most = -1;
        for (int a = 0; a < 2048; a += 32)
        {
            float r = a * Mathf.PI / 1024,
                d = g.W.Ray(g.X, g.Y, g.Z, Mathf.Cos(r), Mathf.Sin(r), 0, 60000, false).Dist;
            if (d > most)
            {
                most = d;
                best = a;
            }
        }
        return best;
    }

    static float Ease(float t) => t * t * (3 - 2 * t);

    /// <summary>La cámara sale de los ojos del jugador y avanza dist metros, side de lado, mientras cabecea y gira en grados.</summary>
    IEnumerator Dolly(string name, float secs, float dist, float side, float pitch0, float pitch1, float yaw0, float yaw1, Action<int> each = null)
    {
        yield return null;
        camAt = World.Pos(g.X, g.Y, g.Z);
        camYaw = 90 + g.Ang * 360 / 2048;
        var still = Still();
        float n = 0,
            all = secs * Fps;
        PromoCam = c =>
        {
            float k = n / all;
            var flat = Quaternion.Euler(0, camYaw, 0);
            c.position = camAt + flat * new Vector3(side * (k - 0.5f), 0, dist * k);
            c.rotation = Quaternion.Euler(-Mathf.Lerp(pitch0, pitch1, k), camYaw + Mathf.Lerp(yaw0, yaw1, k), 0);
            if (name != "carrera")
                return;
            float w = n / Fps * 8.5f; // las zancadas
            c.position += new Vector3(0, Mathf.Abs(Mathf.Sin(w)) * 0.07f, 0) + flat * new Vector3(Mathf.Sin(w) * 0.05f, 0, 0);
            c.rotation *= Quaternion.Euler(Mathf.Sin(w * 2) * 0.5f, 0, Mathf.Sin(w) * 0.9f);
        };
        yield return Record(name, secs, i =>
        {
            n = i;
            g.Health = 100;
            still();
            each?.Invoke(i);
        });
    }

    IEnumerator View(string name, int level, int zone, float secs, float dist, float side)
    {
        Calm(level);
        Scenic(zone);
        yield return Ticks(20);
        yield return Dolly(name, secs, dist, side, 1, 0, -3, 3);
    }

    IEnumerator Monk(string name, int level, int type, float dist, float secs, float near)
    {
        Calm(level);
        float x = 0,
            y = 0;
        var e = g.W.Sprites.Find(s => s.Stat == Stat.Enemy && s.Type == type && Near(s, dist, out x, out y));
        if (e == null)
        {
            Log("MAL   sin sitio para " + name);
            yield break;
        }
        Go(x, y, Face(e.X - x, e.Y - y));
        float ex = e.X,
            ey = e.Y;
        yield return Ticks(20);
        if (name == "carrera")
        {
            e.X = e.Y = -9999;
            e.Dead = true;
        }
        else
        {
            e.X = ex;
            e.Y = ey;
            e.Z = g.W.Sectors[g.W.SectAt(ex, ey)].Floor;
        }
        yield return Dolly(name, secs, near, name == "carrera" ? 0 : 0.15f, 0, 0, 0, 0);
    }

    IEnumerator Wake(string name)
    {
        float ang = g.Ang;
        camAt = World.Pos(g.X, g.Y, g.Z);
        camYaw = 90 + ang * 360 / 2048;
        float n = 0;
        const float Secs = 5;
        PromoCam = c =>
        {
            float t = n / Fps,
                up = Ease(Mathf.Clamp01((t - 0.6f) / 2.4f));
            c.position = camAt + new Vector3(0, Mathf.Lerp(-1.35f, 0, up), 0) + Quaternion.Euler(0, camYaw, 0) * Vector3.forward * (0.25f * t / Secs);
            c.rotation = Quaternion.Euler(Mathf.Lerp(-24, 0, up), camYaw + Mathf.Sin(t * 1.1f) * 14, Mathf.Lerp(20, 0, up));
        };
        yield return Record(name, Secs, i => n = i);
    }

    IEnumerator Torch(string name)
    {
        Calm(0);
        Spr best = null;
        float bx = 0,
            by = 0;
        foreach (var s in g.W.Sprites)
            if (s.Pic >= T.TORCH && s.Pic <= T.TORCH3 && Near(s, 560, out bx, out by))
            {
                best = s;
                break;
            }
        if (best == null)
        {
            Log("MAL   sin antorcha");
            yield break;
        }
        Go(bx, by, Face(best.X - bx, best.Y - by));
        yield return Ticks(20);
        var to = World.Pos(best.X, best.Y, best.Z) + Vector3.up * (best.Height * World.Scale / 16 * 0.62f);
        var from = World.Pos(g.X, g.Y, g.Z);
        float n = 0;
        PromoCam = c =>
        {
            float k = n / (4 * Fps);
            var p = Vector3.Lerp(from, to, Mathf.Lerp(0.1f, 0.5f, Ease(k)));
            p.y = Mathf.Lerp(from.y, to.y, 0.6f + 0.3f * k);
            c.position = p;
            c.rotation = Quaternion.LookRotation(to - p);
        };
        yield return Record(name, 4, i => n = i);
    }

    /// <summary>Trae enemigos a la vista, delante del jugador y repartidos en abanico.</summary>
    System.Collections.Generic.List<Spr> Stage(int[] types, float near, float far)
    {
        var w = g.W;
        var cast = new System.Collections.Generic.List<Spr>();
        var pool = w.Sprites.FindAll(s => s.Stat == Stat.Enemy && s.Type != Game.Piranha && s.Type != Game.Lord);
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
                if (k < 0 || w.Sectors[k].Deep || w.Sectors[k].Moves || !Clear(x, y) || !w.CanSee(g.X, g.Y, g.Z, x, y, w.Sectors[k].Floor - 4000))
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
        g.NewGame(level);
        GetComponent<Sfx>().StopLevel();
        Scenic(zone);
        float x0 = g.X,
            y0 = g.Y,
            a0 = g.Ang;
        foreach (var e in g.W.Sprites)
            if (e.Stat == Stat.Enemy)
                e.Timer = 100000;
        yield return Ticks(20);
        Go(x0, y0, a0);
        bool rocket = weapon == Game.Bazooka;
        var cast = Stage(
            rocket ? new[] { Game.Soldier, Game.Guard, Game.Soldier } : new[] { Game.Soldier, Game.Guard, Game.Bomber, Game.Jailer, Game.Gunner },
            rocket ? 1300 : 800,
            rocket ? 1700 : 1700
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
        PromoWeapon = false;
    }

    float Turn(Spr s) => Mathf.Abs(Mathf.DeltaAngle(Face(s.X - g.X, s.Y - g.Y) * 360 / 2048, g.Ang * 360 / 2048));

    IEnumerator Record(string name, float secs, Action<int> each)
    {
        int w = Screen.width,
            h = Screen.height,
            frames = Mathf.RoundToInt(secs * Fps);
        var info = new ProcessStartInfo(
            ffmpeg,
            $"-v error -y -f rawvideo -pix_fmt rgb24 -s {w}x{h} -r {Fps} -i - -vf vflip -c:v libx264 -preset superfast -crf 10 -pix_fmt yuv444p \"{Path.Combine(dir, name + ".mp4")}\""
        )
        {
            UseShellExecute = false,
            RedirectStandardInput = true,
            CreateNoWindow = true,
        };
        using var p = Process.Start(info);
        using var wav = new BinaryWriter(File.Create(Path.Combine(dir, name + ".f32")));
        var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
        AudioRenderer.Start();
        for (int i = 0; i < frames; i++)
        {
            each(i);
            yield return new WaitForEndOfFrame();
            tex.ReadPixels(new Rect(0, 0, w, h), 0, 0, false);
            var raw = tex.GetRawTextureData();
            p.StandardInput.BaseStream.Write(raw, 0, w * h * 3);
            int n = AudioRenderer.GetSampleCountForCaptureFrame();
            int ch = AudioSettings.speakerMode == AudioSpeakerMode.Mono ? 1 : 2;
            using var b = new NativeArray<float>(Mathf.Max(n, 1) * ch, Allocator.Temp);
            AudioRenderer.Render(b);
            for (int k = 0; k < n * ch; k++)
                wav.Write(b[k]);
            yield return null;
        }
        AudioRenderer.Stop();
        p.StandardInput.Close();
        while (!p.HasExited)
            yield return null;
        Destroy(tex);
        Log($"TOMA  {name}: {frames} fotogramas, {w}x{h}, audio a {AudioSettings.outputSampleRate} Hz");
    }
}

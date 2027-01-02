using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>El tiempo que hace al raso: relámpagos entre las nubes, algún rayo lejano a tierra con su trueno,
/// y la niebla baja del cementerio, que deriva con el viento y se aparta al paso de la gente y con las explosiones.</summary>
public sealed class Weather
{
    struct Strike
    {
        public float Start,
            U,
            Up,
            Seed,
            Power,
            Far;
        public bool Ground;
    }

    const int Fine = 3; // casillas por metro de los huecos de la niebla
    readonly World w;
    readonly bool misty;
    readonly Texture2D mist,
        holes;
    readonly float[] gap;
    readonly byte[] bytes;
    readonly int gw,
        gh;
    readonly float low,
        high;
    readonly List<Strike> strikes = new List<Strike>();
    readonly List<(float at, float vol, bool near, float pan)> thunder = new List<(float, float, bool, float)>();
    readonly System.Random rng = new System.Random();
    readonly Vector4[] strikeV = new Vector4[3],
        boltV = new Vector4[3];
    float now = -1,
        next,
        lastX,
        lastZ;
    static Texture2D ridge,
        clouds;

    /// <summary>La luz que da ahora mismo el relámpago.</summary>
    public Color Flash { get; private set; }

    /// <summary>La prueba automática los pide cuando quiere.</summary>
    public bool Auto = true;

    static readonly Color FlashCol = new Color(0.72f, 0.84f, 1.2f);
    const float MistHigh = 1.05f;

    float R(float a, float b) => a + (b - a) * (float)rng.NextDouble();

    public Weather(World world, bool cemetery)
    {
        w = world;
        misty = cemetery;
        gw = w.W * Fine;
        gh = w.H * Fine;
        if (!misty)
            return;
        int n = w.W * w.H;
        var amount = new float[n];
        var floor = new float[n];
        low = 999;
        high = -999;
        for (int i = 0; i < n; i++)
        {
            int k = w.CellSect(i % w.W, i / w.W);
            amount[i] = k >= 0 && w.Sectors[k].Sky ? 1 : 0;
        }
        float Floor(int x, int y)
        {
            int k = x < 0 || y < 0 || x >= w.W || y >= w.H ? -1 : w.CellSect(x, y);
            if (k < 0)
                return 999;
            var s = w.Sectors[k];
            return -(s.Depth > 0 ? s.WaterZ : s.Floor) / 4096;
        }
        for (int i = 0; i < n; i++) // se posa en lo más bajo de alrededor: las tumbas asoman de ella
        {
            int x = i % w.W,
                y = i / w.W;
            float own = Floor(x, y),
                best = own;
            for (int b = -2; b <= 2; b++)
            for (int a = -2; a <= 2; a++)
            {
                float f = Floor(x + a, y + b);
                if (f < best && (own > 900 || own - f < 1.3f))
                    best = f;
            }
            floor[i] = best;
        }
        for (int pass = 0; pass < 3; pass++) // se cuela un poco por las puertas, y los muros toman la de su lado para no dejar un borde
        {
            var a2 = (float[])amount.Clone();
            var f2 = (float[])floor.Clone();
            for (int i = 0; i < n; i++)
            {
                int x = i % w.W,
                    y = i / w.W;
                float fs = 0,
                    most = 0;
                int c = 0;
                for (int b = -1; b <= 1; b++)
                for (int a = -1; a <= 1; a++)
                {
                    int X = x + a,
                        Y = y + b;
                    if (X < 0 || Y < 0 || X >= w.W || Y >= w.H)
                        continue;
                    int j = Y * w.W + X;
                    most = Mathf.Max(most, amount[j]);
                    if (floor[j] < 900)
                    {
                        fs += floor[j];
                        c++;
                    }
                }
                bool wall = w.CellSect(x, y) < 0;
                a2[i] = Mathf.Max(amount[i], most * (wall ? 0.9f : 0.45f));
                if (c > 0)
                    f2[i] = fs / c;
            }
            amount = a2;
            floor = f2;
        }
        var px = new Color[n];
        for (int i = 0; i < n; i++)
        {
            if (floor[i] > 900)
                floor[i] = 0;
            else if (amount[i] > 0.01f)
            {
                low = Mathf.Min(low, floor[i]);
                high = Mathf.Max(high, floor[i]);
            }
            px[i] = new Color(floor[i], amount[i], 0, 0);
        }
        mist = new Texture2D(w.W, w.H, TextureFormat.RGHalf, false, true)
        {
            filterMode = FilterMode.Bilinear,
            wrapMode = TextureWrapMode.Clamp,
        };
        mist.SetPixels(px);
        mist.Apply(false);
        holes = new Texture2D(gw, gh, TextureFormat.R8, false, true) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
        gap = new float[gw * gh];
        bytes = new byte[gw * gh];
    }

    public void Dispose()
    {
        if (mist != null)
            UnityEngine.Object.Destroy(mist);
        if (holes != null)
            UnityEngine.Object.Destroy(holes);
    }

    // ------------------------------------------------------------------ relámpagos
    /// <summary>u: hacia dónde, en vueltas.</summary>
    public void Launch(float u, bool ground, float power)
    {
        if (strikes.Count >= 3)
            return;
        float far = ground ? R(0.35f, 1) : R(0.3f, 1);
        strikes.Add(
            new Strike
            {
                Start = now,
                U = Mathf.Repeat(u, 1),
                Up = ground ? R(0.5f, 0.68f) : R(0.35f, 1.1f),
                Seed = R(1, 90),
                Power = power * (1.15f - 0.4f * far),
                Far = far,
                Ground = ground,
            }
        );
        thunder.Add((now + 0.6f + far * 3.6f, (ground ? 1 : 0.6f) * (1.1f - 0.6f * far), ground && far < 0.7f, u));
    }

    /// <summary>Unos pocos destellos que se apagan; dentro de una nube, más blandos.</summary>
    static float Glow(in Strike s, float t)
    {
        if (t < 0)
            return 0;
        float v = 0,
            at = 0;
        for (int i = 0; i < 3; i++)
        {
            float q = t - at;
            if (q > 0)
                v = Mathf.Max(
                    v,
                    (i == 0 ? 1 : 0.35f + 0.5f * Rnd(s.Seed + i))
                        * (s.Ground ? Mathf.Exp(-q * 6.5f) : Mathf.Clamp01(q * 14) * Mathf.Exp(-q * 4.2f))
                );
            at += 0.14f + 0.28f * Rnd(s.Seed * 1.7f + i);
        }
        return v;
    }

    static float Rnd(float x) => Mathf.Repeat(Mathf.Sin(x * 12.9898f) * 43758.547f, 1);

    void Storm(Game g, Vector3 look)
    {
        float here = Mathf.Repeat(Mathf.Atan2(-look.z, look.x) / 6.2831853f, 1);
        if (Auto && now > next) // de vez en cuando, y casi siempre por donde se está mirando
        {
            bool ground = R(0, 1) < 0.3f;
            Launch(R(0, 1) < 0.65f ? here + R(-0.09f, 0.09f) : R(0, 1), ground, R(0.6f, 1));
            next = now + (R(0, 1) < 0.2f ? R(1, 2.2f) : R(5, 14));
        }
        for (int i = thunder.Count - 1; i >= 0; i--)
            if (now >= thunder[i].at)
            {
                var t = thunder[i];
                thunder.RemoveAt(i);
                g.Thunder(t.vol, t.near, Mathf.Sin((t.pan - here) * 6.2831853f) * 0.6f);
            }
        strikes.RemoveAll(s => now - s.Start > 2.2f);
        float sum = 0;
        var dir = Vector3.zero;
        for (int i = 0; i < 3; i++)
        {
            strikeV[i] = boltV[i] = Vector4.zero;
            if (i >= strikes.Count)
                continue;
            var s = strikes[i];
            float t = now - s.Start,
                v = Glow(s, t) * s.Power;
            strikeV[i] = new Vector4(s.U, s.Up, s.Ground ? 0.3f : 0.34f + 0.22f * Rnd(s.Seed * 3), v);
            boltV[i] = new Vector4(s.Seed, s.Ground ? v : 0, 1 - t / 0.05f, 0.0021f - 0.0009f * s.Far);
            float a = s.U * 6.2831853f,
                give = v * (s.Ground ? 1 : 0.55f);
            sum += give;
            dir += new Vector3(Mathf.Cos(a), 0.85f, -Mathf.Sin(a)) * give;
        }
        sum = Mathf.Min(sum, 1.1f);
        Flash = FlashCol * sum;
        Shader.SetGlobalVector("_FFlashDir", sum > 0.004f ? dir.normalized : Vector3.up);
        Shader.SetGlobalVector("_FFlash", sum > 0.004f ? new Vector4(Flash.r, Flash.g, Flash.b, sum) : Vector4.zero);
        Shader.SetGlobalVectorArray("_FStrike", strikeV);
        Shader.SetGlobalVectorArray("_FBolt", boltV);
    }

    // ------------------------------------------------------------------ niebla
    void Push(float x, float z, float radius, float force)
    {
        float cx = x * Fine,
            cy = -z * Fine,
            r = radius * Fine;
        int x0 = Mathf.Max(0, (int)(cx - r)),
            x1 = Mathf.Min(gw - 1, (int)(cx + r) + 1),
            y0 = Mathf.Max(0, (int)(cy - r)),
            y1 = Mathf.Min(gh - 1, (int)(cy + r) + 1);
        for (int y = y0; y <= y1; y++)
        for (int i = x0; i <= x1; i++)
        {
            float dx = i + 0.5f - cx,
                dy = y + 0.5f - cy,
                d = 1 - (dx * dx + dy * dy) / (r * r);
            if (d <= 0)
                continue;
            int k = y * gw + i;
            gap[k] = Mathf.Max(gap[k], force * d);
        }
    }

    void Mist(Vector3 eye, float dt)
    {
        // solo lo que se alcanza a ver; más lejos se queda como estaba
        float keep = Mathf.Exp(-dt * 0.42f);
        const int Around = 50 * Fine;
        int ex = (int)(eye.x * Fine),
            ey = (int)(-eye.z * Fine),
            ax = Mathf.Clamp(ex - Around, 0, gw),
            bx = Mathf.Clamp(ex + Around, 0, gw),
            ay = Mathf.Clamp(ey - Around, 0, gh),
            by = Mathf.Clamp(ey + Around, 0, gh);
        for (int y = ay; y < by; y++)
        for (int i = y * gw + ax; i < y * gw + bx; i++)
            if (gap[i] != 0)
                gap[i] = gap[i] < 0.004f ? 0 : gap[i] * keep;
        if (dt > 0)
        {
            float speed = Mathf.Min(new Vector2(eye.x - lastX, eye.z - lastZ).magnitude / dt, 6);
            lastX = eye.x;
            lastZ = eye.z;
            Push(eye.x, eye.z, 0.9f + speed * 0.1f, 0.3f + speed * 0.09f);
            foreach (var s in w.Sprites)
            {
                if (s.Dead)
                    continue;
                float x = s.X / 256,
                    z = -s.Y / 256;
                if (s.Pic >= T.EXPLO0 && s.Pic <= T.EXPLO5 && s.Stat == Stat.Effect && s.Cool <= 0)
                    Push(x, z, 1.6f + (s.Pic - T.EXPLO0) * 0.7f, 1);
                else if (s.Pic == T.ROCKET)
                    Push(x, z, 0.8f, 0.8f);
                else if (s.Stat == Stat.Enemy && s.Seen && Mathf.Abs(s.X - s.OldX) + Mathf.Abs(s.Y - s.OldY) > 1)
                    Push(x, z, 0.85f, 0.6f);
            }
        }
        for (int y = ay; y < by; y++)
        for (int i = y * gw + ax; i < y * gw + bx; i++)
            bytes[i] = (byte)(Mathf.Min(gap[i], 1) * 255);
        holes.SetPixelData(bytes, 0);
        holes.Apply(false);
        Shader.SetGlobalTexture("_FMist", mist);
        Shader.SetGlobalTexture("_FHoles", holes);
    }

    /// <summary>Cada fotograma. El reloj es el del nivel: en pausa, todo se para.</summary>
    public void Update(Game g, Transform cam)
    {
        float t = g.SmoothClock / Game.Tps;
        if (now < 0 || t < now - 1)
        {
            now = t;
            next = t + R(2.5f, 5);
            strikes.Clear();
            thunder.Clear();
            lastX = cam.position.x;
            lastZ = cam.position.z;
        }
        float dt = Mathf.Clamp(t - now, 0, 0.1f);
        now = Mathf.Max(now, t);
        Storm(g, cam.forward);
        if (misty)
            Mist(cam.position, dt);
        Shader.SetGlobalTexture("_FRidge", Ridge);
        Shader.SetGlobalTexture("_FClouds", Clouds);
        Shader.SetGlobalVector("_FMistP", misty ? new Vector4(1, low - 0.1f, high + MistHigh * 1.5f, MistHigh) : Vector4.zero);
    }

    /// <summary>Un nivel sin cielo: nada de esto.</summary>
    public static void Off()
    {
        Shader.SetGlobalVector("_FFlash", Vector4.zero);
        Shader.SetGlobalVector("_FMistP", Vector4.zero);
        Shader.SetGlobalVectorArray("_FStrike", new Vector4[3]);
        Shader.SetGlobalVectorArray("_FBolt", new Vector4[3]);
        Shader.SetGlobalTexture("_FRidge", Ridge);
        Shader.SetGlobalTexture("_FClouds", Clouds);
    }

    // ------------------------------------------------------------------ texturas
    static double Rand(int x, int y, int seed)
    {
        unchecked
        {
            int h = x * 374761393 + y * 668265263 + seed * 1442695041;
            h = (h ^ (h >> 13)) * 1274126177;
            return ((h ^ (h >> 16)) & 0xffff) / 65535.0;
        }
    }

    static double Fbm(double u, double v, int cells, int octaves, int seed)
    {
        double sum = 0,
            amp = 1,
            tot = 0;
        for (int o = 0; o < octaves; o++, amp *= 0.5)
        {
            int p = cells << o,
                s = seed + o * 31;
            double x = u * p,
                y = v * p;
            int x0 = (int)Math.Floor(x),
                y0 = (int)Math.Floor(y);
            double fx = x - x0,
                fy = y - y0;
            fx = fx * fx * (3 - 2 * fx);
            fy = fy * fy * (3 - 2 * fy);
            double V(int ix, int iy) => Rand((ix % p + p) % p, (iy % p + p) % p, s);
            double a = V(x0, y0),
                b = V(x0 + 1, y0),
                c = V(x0, y0 + 1),
                d = V(x0 + 1, y0 + 1);
            sum += (a + (b - a) * fx + (c - a) * fy + (a - b - c + d) * fx * fy) * amp;
            tot += amp;
        }
        return sum / tot;
    }

    /// <summary>
    /// Hasta dónde suben las montañas y los abetos pintados en el cielo (las mismas cuentas que tools/hd-art/SkyHD.cs): las
    /// nubes y los rayos van detrás.
    /// </summary>
    static Texture2D Ridge
    {
        get
        {
            if (ridge != null)
                return ridge;
            const int N = 6144,
                Hor = 128;
            var px = new Color[N];
            for (int i = 0; i < N; i++)
            {
                double t = i / (double)N,
                    far = Hor - 8 - 150 * Math.Max(0, Fbm(t, 0.31, 5, 10, 901) - 0.4);
                far -= (Hor - 8 - far) * 0.55 * (1 - 2 * Math.Abs(Fbm(t, 0.13, 26, 6, 903) - 0.5) - 0.62);
                double near = Hor + 2 - 22 * Fbm(t, 0.77, 10, 5, 902),
                    best = 0;
                for (int s = 0; s < 3; s++)
                {
                    int cells = 420 + s * 190;
                    double q = t * cells,
                        f = q - Math.Floor(q) - 0.5;
                    int id = (int)q;
                    double hh = (2.5 + 7 * Rand(id, s, 941)) * (Rand(id, s, 942) > 0.35 ? 1 : 0);
                    best = Math.Max(best, hh * (1 - Math.Abs(f) * 2.3) + 0.5 * Math.Sin(f * 60));
                }
                px[i] = new Color(1 - (float)Math.Min(far, near - Math.Max(0, best)) / 256, 0, 0, 0);
            }
            ridge = new Texture2D(N, 1, TextureFormat.RHalf, false, true)
            {
                filterMode = FilterMode.Bilinear,
                wrapModeU = TextureWrapMode.Repeat,
                wrapModeV = TextureWrapMode.Clamp,
            };
            ridge.SetPixels(px);
            ridge.Apply(false, true);
            return ridge;
        }
    }

    /// <summary>Ruido de nubes que se repite: seis octavas a partir de ocho celdas.</summary>
    public static Texture2D Clouds
    {
        get
        {
            if (clouds != null)
                return clouds;
            const int N = 512;
            var p = new ushort[N * N];
            for (int y = 0; y < N; y++)
            for (int x = 0; x < N; x++)
                p[y * N + x] = (ushort)(Math.Clamp((Fbm(x / (double)N, y / (double)N, 8, 6, 77) - 0.5) * 1.5 + 0.5, 0, 1) * 65535);
            clouds = new Texture2D(N, N, TextureFormat.R16, true, true)
            {
                filterMode = FilterMode.Trilinear,
                wrapMode = TextureWrapMode.Repeat,
            };
            clouds.SetPixelData(p, 0);
            clouds.Apply(true, true);
            return clouds;
        }
    }

    // ------------------------------------------------------------------ truenos
    /// <summary>Un trueno hecho a mano: ruido grave que retumba a golpes y, si ha caído cerca, el chasquido del principio.</summary>
    public static AudioClip Peal(int seed, bool near)
    {
        const int Rate = 22050;
        int n = (int)(Rate * (near ? 6.5f : 7.5f));
        var d = new float[n];
        var r = new System.Random(seed);
        float a = 0,
            b = 0,
            c = 0,
            top = 0;
        var hits = new List<(float at, float amp, float fall)>();
        for (int i = 0; i < 9; i++)
            hits.Add(
                (
                    i == 0 ? (near ? 0 : 0.25f) : (float)(0.2 + 3.6 * r.NextDouble()),
                    (i == 0 ? 1 : 0.3f + 0.5f * (float)r.NextDouble()) * (1 - i * 0.05f),
                    0.8f + 1.5f * (float)r.NextDouble()
                )
            );
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)Rate,
                env = 0;
            foreach (var (at, amp, fall) in hits)
            {
                float q = t - at;
                if (q > 0)
                    env += amp * Mathf.Min(q * (near ? 30 : 5), 1) * Mathf.Exp(-q * fall);
            }
            float cut = (near ? 1500 * Mathf.Exp(-t * 2.2f) : 0) + 130 + 220 * Mathf.Exp(-t * 0.5f),
                k = 1 - Mathf.Exp(-6.2832f * cut / Rate),
                x = (float)(r.NextDouble() * 2 - 1);
            a += (x - a) * k;
            b += (a - b) * k;
            c += (b - c) * 0.004f;
            float crack = near && t < 0.5f ? x * 0.10f * Mathf.Exp(-t * 13) * (r.NextDouble() < 0.4 ? 1 : 0.3f) : 0;
            d[i] = ((b - c) * env + crack * 0.6f) * Mathf.Clamp01((n - i) / (Rate * 1.2f));
            top = Mathf.Max(top, Mathf.Abs(d[i]));
        }
        for (int i = 0; i < n; i++)
        {
            float v = d[i] / top * 1.7f;
            d[i] = v / (1 + Mathf.Abs(v)) * 1.4f;
        }
        var clip = AudioClip.Create("trueno" + seed, n, 1, Rate, false);
        clip.SetData(d, 0);
        return clip;
    }
}

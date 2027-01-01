using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Lo que los gráficos necesitan de cada nivel: el mapa en texturas para trazar luces y reflejos, las luces de cada celda, las
/// sombras de los objetos y las pavesas.
/// </summary>
public sealed class HdView
{
    struct Light
    {
        public Vector3 Pos;
        public float Radius;
        public Vector3 Col;
        public float Size,
            Phase;
        public bool Fire;
        public Spr From;
    }

    const int PerCell = 8;
    readonly World w;
    readonly Texture2D grid,
        edge,
        pics;
    readonly Color[] cells;
    readonly List<Light> lights = new List<Light>();
    readonly float[] seen;
    readonly float[] buf;
    ComputeBuffer lightBuf,
        cellBuf;
    readonly uint[] lists;
    static readonly Vector4[] dynPos = new Vector4[8],
        dynCol = new Vector4[8],
        airPos = new Vector4[8],
        airCol = new Vector4[8];
    readonly List<Light> dyn = new List<Light>();
    readonly Mesh sparks = new Mesh { indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
    readonly List<Vector3> sv = new List<Vector3>();
    readonly List<Vector2> su = new List<Vector2>();
    readonly List<Color> sc = new List<Color>();
    readonly List<int> st = new List<int>();
    readonly MaterialPropertyBlock mpb = new MaterialPropertyBlock();

    // open: 1 al raso, 0 bajo techo; cambia poco a poco al cruzar una puerta
    readonly bool outdoors;
    float open = -1;
    int[] movers; // las celdas de las puertas, lo único que cambia de altura

    /// <summary>Solo en los niveles con cielo.</summary>
    public readonly Weather Weather;
    static readonly Vector3 Moon = Quaternion.AngleAxis(-66.8f, Vector3.down) * (Quaternion.AngleAxis(38, Vector3.forward) * Vector3.right);
    public static readonly Color MoonColor = new Color(0.30f, 0.40f, 0.66f, 1);

    /// <summary>La luz que da en el arma del jugador.</summary>
    public Color Hand = Color.gray;
    float flash;

    static readonly Color FireCol = new Color(1, 0.56f, 0.25f),
        CandleCol = new Color(1, 0.65f, 0.34f);

    public HdView(World world, bool cemetery)
    {
        w = world;
        int n = w.W * w.H;
        grid = Map(TextureFormat.RGBAHalf);
        edge = Map(TextureFormat.RGBA32);
        pics = Map(TextureFormat.RGBA32);
        cells = new Color[n];
        var e = new Color32[n];
        var p = new Color32[n];
        for (int cy = 0; cy < w.H; cy++)
        for (int cx = 0; cx < w.W; cx++)
        {
            int k = w.CellSect(cx, cy);
            if (k < 0)
                continue;
            var s = w.Sectors[k];
            outdoors |= s.Sky;
            p[cy * w.W + cx] = new Color32(
                (byte)s.FloorPic,
                (byte)Mathf.Min(s.CeilPic, 255),
                (byte)Mathf.Max(s.FloorShade, 0),
                (byte)Mathf.Max(s.CeilShade, 0)
            );
        }
        // cada pared, a las celdas que toca: Build deja el sector a la derecha al recorrerla
        for (int k = 0; k < w.Sectors.Length; k++)
        for (int i = w.Sectors[k].Wall0; i < w.Sectors[k].Wall0 + w.Sectors[k].Walls; i++)
        {
            Wall a = w.Walls[i],
                b = w.Walls[a.Next];
            int C = World.Cell;
            bool vertical = a.X == b.X;
            byte v = (byte)(Mathf.Min(a.Pic, T.WALL_CAVE) | ((a.Cstat & 16) != 0 ? 128 : 0));
            int from = Mathf.Min(vertical ? a.Y : a.X, vertical ? b.Y : b.X) / C,
                to = Mathf.Max(vertical ? a.Y : a.X, vertical ? b.Y : b.X) / C,
                at = (vertical ? a.X : a.Y) / C;
            for (int q = from; q < to; q++)
            for (int side = 0; side < 2; side++)
            {
                int cx = vertical ? at - side : q,
                    cy = vertical ? q : at - side;
                if (w.CellSect(cx, cy) != k)
                    continue;
                int id = cy * w.W + cx;
                var c = e[id];
                if (vertical)
                {
                    if (side == 1)
                        c.r = v;
                    else
                        c.g = v;
                }
                else
                {
                    if (side == 1)
                        c.b = v;
                    else
                        c.a = v;
                }
                e[id] = c;
            }
        }
        edge.SetPixels32(e);
        edge.Apply(false);
        pics.SetPixels32(p);
        pics.Apply(false);
        Refresh();
        foreach (var s in w.Sprites)
            if (!s.Dead)
                Fixed(s);
        lists = new uint[n * (PerCell + 1)];
        buf = new float[Math.Max(lights.Count, 1) * 8];
        seen = new float[lights.Count];
        Assign();
        lightBuf = new ComputeBuffer(Math.Max(lights.Count, 1), 32);
        cellBuf = new ComputeBuffer(lists.Length, 4);
        cellBuf.SetData(lists);
        if (outdoors)
            Weather = new Weather(w, cemetery);
        Preload();
    }

    Texture2D Map(TextureFormat f) =>
        new Texture2D(w.W, w.H, f, false, true) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };

    public void Dispose()
    {
        Weather?.Dispose();
        lightBuf?.Release();
        cellBuf?.Release();
        lightBuf = cellBuf = null;
        foreach (var o in new UnityEngine.Object[] { grid, edge, pics, sparks })
            UnityEngine.Object.Destroy(o);
    }

    /// <summary>Las alturas; hay que repetirlo cuando se mueve una puerta.</summary>
    public void Refresh()
    {
        const float K = -World.Scale / 16;
        bool first = movers == null;
        var moves = first ? new List<int>() : null;
        for (int j = 0; j < (first ? cells.Length : movers.Length); j++)
        {
            int i = first ? j : movers[j],
                k = w.CellSect(i % w.W, i / w.W);
            if (k < 0)
            {
                cells[i] = new Color(999, -999, 0, -999);
                continue;
            }
            var s = w.Sectors[k];
            if (first && s.Moves)
                moves.Add(i);
            cells[i] = new Color(s.Floor * K, s.Ceil * K, s.Sky ? 1 : 0, s.Depth > 0 ? s.WaterZ * K : -999);
        }
        if (first)
            movers = moves.ToArray();
        grid.SetPixels(cells);
        grid.Apply(false);
    }

    void Preload() // para que no dé tirones al ver algo por primera vez
    {
        var need = new HashSet<int>();
        foreach (var s in w.Sectors)
        {
            need.Add(s.FloorPic);
            if (!s.Sky)
                need.Add(s.CeilPic);
        }
        foreach (var s in w.Sprites)
        {
            need.Add(s.Pic);
            if (s.Stat == Stat.Enemy || s.Stat == Stat.Corpse)
                Decor3D.Prepare(s.Type);
            if (s.Pic >= T.JAILER && s.Pic <= T.LORD_DIE3)
                for (int i = 0, b = T.JAILER + (s.Pic - T.JAILER) / 11 * 11; i < 11; i++)
                    need.Add(b + i);
            if (s.Pic >= T.PIRANHA && s.Pic <= T.PIRANHA_DIE3)
                for (int i = T.PIRANHA; i <= T.PIRANHA_DIE3; i++)
                    need.Add(i);
            if (s.Pic >= T.ZOMBIE && s.Pic <= T.ZOMBIE_PAIN)
                for (int i = T.ZOMBIE; i <= T.D_MOUND; i++)
                    need.Add(i);
            for (int i = 1; i <= BuildData.Tiles[s.Pic].Frames; i++)
                need.Add(s.Pic + i);
        }
        for (int i = T.PUFF0; i <= T.WV_KNIFE_F; i++)
            need.Add(i);
        for (int i = T.EXPLO0; i <= T.TNTFLY; i++)
            need.Add(i);
        foreach (int i in need)
            if (i >= 0 && i < BuildData.Tiles.Length)
            {
                if (i >= T.WV_XBOW && i <= T.WV_KNIFE_F)
                    Hd.Tex(i);
                else
                {
                    Hd.Mat(i, false);
                    Decor3D.Get(i);
                }
            }
        Decor3D.Get(T.CHEST_OPEN);
    }

    // ------------------------------------------------------------------ las luces fijas
    void Fixed(Spr s)
    {
        // altura (parte del dibujo), hacia fuera de la pared, color, fuerza y alcance
        var (up, off, col, power, radius) = s.Pic switch
        {
            >= T.TORCH and <= T.TORCH3 => (0.8f, 0.2f, FireCol, 5.2f, 9f),
            T.D_CANDLES => (0.95f, 0f, CandleCol, 2.3f, 6.5f),
            T.D_LAMP => (0.5f, 0f, CandleCol, 7.5f, 11f),
            >= T.D_OVEN and <= T.D_OVEN_C => (0.22f, 0.5f, FireCol, 4.4f, 7.5f),
            T.D_CAULDRON => (0.12f, 0.3f, FireCol, 1.8f, 5f),
            T.D_NICHE => (0.35f, 0.28f, CandleCol, 1.1f, 4f),
            T.D_TABLE => (0.95f, 0f, CandleCol, 1.2f, 4.5f),
            T.D_ALTAR => (0.95f, 0f, CandleCol, 2.6f, 6f),
            T.D_STOVE => (0.14f, 0f, FireCol, 3.4f, 7f),
            T.D_HEARTH => (0.2f, 0f, FireCol, 4.6f, 8f),
            T.D_FORGE => (0.42f, 0f, FireCol, 4.6f, 8f),
            T.D_BANQUET => (1f, 0f, CandleCol, 2.4f, 6.5f),
            T.D_DESK => (0.95f, 0f, CandleCol, 1.2f, 4.5f),
            T.D_MAPTABLE => (1.1f, 0f, CandleCol, 1.2f, 4.5f),
            T.D_ALCHEMY => (0.8f, 0f, new Color(0.3f, 0.95f, 0.5f), 0.9f, 4f),
            T.D_MUSH => (0.7f, 0f, new Color(0.12f, 0.8f, 0.55f), 0.42f, 2.6f),
            _ => (0f, 0f, Color.black, 0f, 0f),
        };
        if (power <= 0)
            return;
        float a = s.Ang * Mathf.PI / 1024,
            d = off * 256;
        var pos = World.Pos(s.X + Mathf.Cos(a) * d, s.Y + Mathf.Sin(a) * d, s.Z - s.Height * up);
        int k = w.SectAt(pos.x * 256, -pos.z * 256);
        if (k < 0)
            pos = World.Pos(s.X, s.Y, s.Z - s.Height * up);
        lights.Add(
            new Light
            {
                Pos = pos,
                Radius = radius,
                Col = new Vector3(col.r, col.g, col.b) * power,
                Size = s.Pic == T.D_LAMP ? 0.2f : 0.09f,
                Phase = lights.Count * 7.31f,
                Fire = s.Pic != T.D_MUSH && s.Pic != T.D_ALCHEMY,
                From = s,
            }
        );
    }

    bool Sees(Vector3 a, Vector3 b) => w.CanSee(a.x * 256, -a.z * 256, -a.y * 4096, b.x * 256, -b.z * 256, -b.y * 4096);

    void Assign() // a cada celda, las ocho luces que más le llegan, contando las puertas como abiertas
    {
        var shut = new List<(Sector s, float z)>();
        foreach (var s in w.Sectors)
            if (s.Moves)
            {
                shut.Add((s, s.Ceil));
                s.Ceil = Mathf.Min(s.Ceil, s.Floor - Mathf.Max(s.Hitag, 512) * 16);
            }
        var got = new List<(float power, uint id)>[w.W * w.H];
        for (int i = 0; i < lights.Count; i++)
        {
            var l = lights[i];
            int x0 = Mathf.FloorToInt(l.Pos.x - l.Radius),
                x1 = Mathf.CeilToInt(l.Pos.x + l.Radius),
                y0 = Mathf.FloorToInt(-l.Pos.z - l.Radius),
                y1 = Mathf.CeilToInt(-l.Pos.z + l.Radius);
            for (int cy = Mathf.Max(y0, 0); cy <= Mathf.Min(y1, w.H - 1); cy++)
            for (int cx = Mathf.Max(x0, 0); cx <= Mathf.Min(x1, w.W - 1); cx++)
            {
                int k = w.CellSect(cx, cy);
                if (k < 0)
                    continue;
                var s = w.Sectors[k];
                float f = -s.Floor / 4096,
                    c = -s.Ceil / 4096,
                    dx = Mathf.Max(Mathf.Max(cx - l.Pos.x, l.Pos.x - cx - 1), 0),
                    dz = Mathf.Max(Mathf.Max(cy + l.Pos.z, -l.Pos.z - cy - 1), 0),
                    d2 = dx * dx + dz * dz;
                if (d2 > l.Radius * l.Radius || c <= f)
                    continue;
                bool ok = false;
                for (int q = 0; q < 15 && !ok; q++)
                {
                    int m = q % 5;
                    float px =
                            cx
                            + (
                                m == 0 ? 0.5f
                                : m < 3 ? 0.04f
                                : 0.96f
                            ),
                        py =
                            cy
                            + (
                                m == 0 ? 0.5f
                                : m % 2 == 1 ? 0.04f
                                : 0.96f
                            ),
                        h = q < 5 ? Mathf.Clamp(l.Pos.y, f + 0.1f, c - 0.1f)
                        : q < 10 ? f + 0.06f
                        : c - 0.06f;
                    ok = Sees(l.Pos, new Vector3(px, h, -py));
                }
                if (ok)
                    (got[cy * w.W + cx] ??= new List<(float, uint)>()).Add(
                        ((l.Col.x + l.Col.y + l.Col.z) * Mathf.Pow(1 - d2 / (l.Radius * l.Radius), 2) / (d2 + 0.5f), (uint)i)
                    );
            }
        }
        foreach (var (s, z) in shut)
            s.Ceil = z;
        for (int i = 0; i < got.Length; i++)
        {
            if (got[i] == null)
                continue;
            got[i].Sort((a, b) => b.power.CompareTo(a.power));
            int n = Mathf.Min(got[i].Count, PerCell);
            lists[i * (PerCell + 1)] = (uint)n;
            for (int j = 0; j < n; j++)
                lists[i * (PerCell + 1) + 1 + j] = got[i][j].id;
        }
    }

    static float Flicker(float t, float phase) =>
        0.86f + 0.2f * Mathf.PerlinNoise(t * 7 + phase, phase) + 0.08f * Mathf.PerlinNoise(t * 19 + phase, 3.7f) - 0.02f;

    // ------------------------------------------------------------------ cada fotograma
    void Moving(Game g, Camera cam)
    {
        now = g.SmoothClock / Game.Tps;
        bursts.RemoveAll(b => now - b.Start > BurstLife);
        foreach (var s in w.Sprites)
            if (!s.Dead && s.Type == 0 && s.Pic == T.EXPLO0 && !bursts.Exists(b => b.From == s))
                bursts.Add(Begin(s));
        dyn.Clear();
        void Add(Vector3 p, Color c, float power, float r) =>
            dyn.Add(
                new Light
                {
                    Pos = p,
                    Col = new Vector3(c.r, c.g, c.b) * power,
                    Radius = r,
                }
            );
        foreach (var s in w.Sprites)
        {
            if (s.Dead || (s.Stat == Stat.Effect && (s.Type == 1 || s.Cool > 0)))
                continue;
            Vector3 At(float up) => World.Pos(s.X, s.Y, s.Z - s.Height * up);
            if (s.Stat == Stat.Enemy && s.Type == Game.Lord && s.State != Game.EDie) // lo que arde en el pecho del jefe
            {
                var p = At(0.68f);
                Add(
                    p + Vector3.ProjectOnPlane(cam.transform.position - p, Vector3.up).normalized * 0.95f,
                    new Color(1, 0.2f, 0.06f),
                    0.45f + 0.35f * Mathf.PerlinNoise(Time.time * 4, 2),
                    5
                );
            }
            if (s.Pic >= T.EXPLO0 && s.Pic <= T.EXPLO4)
                Add(At(0.5f), FireCol, new[] { 30f, 34f, 25f, 15f, 6f }[s.Pic - T.EXPLO0], 19);
            else if (s.Pic == T.ROCKET)
                Add(At(0.5f), FireCol, 5, 7);
            else if (s.Pic >= T.ZAP0 && s.Pic <= T.ZAP2)
                Add(At(0.5f), new Color(0.35f, 0.6f, 1), 2.4f - (s.Pic - T.ZAP0) * 0.6f, 5);
            else if (s.Pic == T.TNTFLY)
                Add(At(1.05f), FireCol, 1.2f + 0.8f * Mathf.PerlinNoise(Time.time * 20, 0), 3.5f);
            else if (
                s.Stat == Stat.Enemy
                && s.State == Game.EFire
                && s.Pic >= T.JAILER
                && s.Pic <= T.LORD_DIE3
                && (s.Pic - T.JAILER) % 11 == 5
                && s.Type != Game.Jailer
                && s.Type != Game.Bomber
            )
            {
                var p = At(0.6f);
                Add(p + (cam.transform.position - p).normalized * 0.45f, new Color(1, 0.72f, 0.36f), 5, 7);
            }
        }
        bool gun = g.Weapon >= Game.Pistol && g.Weapon <= Game.Bazooka && g.FireTime > g.FireRate - 3 && g.FireTime > 0 || g.ShotFlash;
        flash = gun ? 1 : flash * Mathf.Exp(-Time.deltaTime * 22);
        if (flash > 0.03f)
            Add(
                cam.transform.position + cam.transform.forward * 0.55f - cam.transform.up * 0.1f,
                new Color(1, 0.7f, 0.36f),
                5.5f * flash,
                11
            );
        if (g.Weapon == Game.Tesla && g.TeslaBolt > 0)
            Add(
                cam.transform.position + cam.transform.forward * 0.7f,
                new Color(0.35f, 0.6f, 1),
                2 + 2.2f * Mathf.PerlinNoise(Time.time * 30, 1),
                10
            );
        if (Zapping(g))
            Add(
                g.ZapAt + (cam.transform.position - g.ZapAt).normalized * 0.35f,
                new Color(0.35f, 0.6f, 1),
                2.5f + 3.5f * Mathf.PerlinNoise(Time.time * 26, 7),
                11
            );
        var eye = cam.transform.position;
        dyn.Sort(
            (a, b) => ((a.Pos - eye).sqrMagnitude / (a.Radius * a.Radius)).CompareTo((b.Pos - eye).sqrMagnitude / (b.Radius * b.Radius))
        );
        int n = Mathf.Min(dyn.Count, 6);
        for (int i = 0; i < n; i++)
        {
            var l = dyn[i];
            dynPos[i] = new Vector4(l.Pos.x, l.Pos.y, l.Pos.z, l.Radius);
            dynCol[i] = l.Col;
        }
        Shader.SetGlobalInt("_FDyn", n);
        Shader.SetGlobalVectorArray("_FDynPos", dynPos);
        Shader.SetGlobalVectorArray("_FDynCol", dynCol);
    }

    readonly List<(float d, int i)> near = new List<(float, int)>();

    public void Prepare(Game g, Camera cam, float time)
    {
        var eye = cam.transform.position;
        near.Clear();
        if (Weather != null)
            Weather.Update(g, cam.transform);
        else
            Weather.Off();
        for (int i = 0; i < lights.Count; i++)
        {
            // las lejanas no parpadean
            var l = lights[i];
            if (seen[i] == 0 && buf[i * 8 + 3] > 0 && (l.Pos - eye).sqrMagnitude > 50 * 50)
                continue;
            float f = l.Fire ? Flicker(time, l.Phase) : 1;
            float j = l.Fire ? 0.035f : 0;
            var p =
                l.Pos
                + new Vector3(
                    Mathf.PerlinNoise(time * 5, l.Phase) - 0.5f,
                    Mathf.PerlinNoise(time * 6, l.Phase + 9) - 0.5f,
                    Mathf.PerlinNoise(time * 5.5f, l.Phase + 5) - 0.5f
                ) * j;
            int o = i * 8;
            buf[o] = p.x;
            buf[o + 1] = p.y;
            buf[o + 2] = p.z;
            buf[o + 3] = l.Radius;
            buf[o + 4] = l.Col.x * f;
            buf[o + 5] = l.Col.y * f;
            buf[o + 6] = l.Col.z * f;
            buf[o + 7] = l.Size;
            float d = (l.Pos - eye).magnitude;
            bool vis = l.Fire && d < 26 && Sees(eye, l.Pos);
            seen[i] = Mathf.MoveTowards(seen[i], vis ? 1 : 0, Time.deltaTime * 6);
            if (seen[i] > 0)
                near.Add((d, i));
        }
        lightBuf.SetData(buf);
        Moving(g, cam);
        near.Sort((a, b) => a.d.CompareTo(b.d));
        int m = 0;
        for (int i = 0; i < Mathf.Min(dyn.Count, 2); i++, m++)
        {
            airPos[m] = dyn[i].Pos;
            airCol[m] = dyn[i].Col * (0.0014f * Mathf.Clamp01((dyn[i].Pos - eye).magnitude * 0.5f));
        }
        float last = near.Count > 8 - m ? near[8 - m].d : 27;
        // pegado a la luz no debe taparlo todo
        foreach (var (d, i) in near)
        {
            if (m >= 8)
                break;
            float fade = seen[i] * Mathf.Clamp01((last - d) * 0.5f) * Mathf.Clamp01((lights[i].Pos - eye).magnitude * 0.45f);
            airPos[m] = lights[i].Pos;
            airCol[m] = lights[i].Col * (0.0034f * fade * (l0(i) ? Flicker(time, lights[i].Phase) : 1));
            m++;
        }
        bool l0(int i) => lights[i].Fire;
        Shader.SetGlobalInt("_FAir", m);
        Shader.SetGlobalVectorArray("_FAirPos", airPos);
        Shader.SetGlobalVectorArray("_FAirCol", airCol);
        Shader.SetGlobalTexture("_FGrid", grid);
        Shader.SetGlobalTexture("_FEdge", edge);
        Shader.SetGlobalTexture("_FPics", pics);
        Shader.SetGlobalTexture("_FSurf", Hd.Surfaces);
        Shader.SetGlobalTexture("_FSky", Hd.Tex(T.SKY));
        Shader.SetGlobalVector("_FSize", new Vector4(w.W, w.H));
        Shader.SetGlobalBuffer("_FLights", lightBuf);
        Shader.SetGlobalBuffer("_FCells", cellBuf);
        Shader.SetGlobalFloat("_FClock", time);
        Shader.SetGlobalFloat("_FUnder", g.Underwater ? 1 : 0);
        Shader.SetGlobalVector("_FMoonDir", Moon);
        Shader.SetGlobalVector("_FMoonCol", outdoors ? (Vector4)MoonColor : Vector4.zero);
        int under = w.SectAt(eye.x * 256, -eye.z * 256);
        float sky = under >= 0 && w.Sectors[under].Sky ? 1 : 0;
        open = open < 0 ? sky : Mathf.MoveTowards(open, sky, Time.deltaTime * 0.9f);
        Shader.SetGlobalVector("_FAmbient", Vector4.Lerp(new Vector4(0.18f, 0.19f, 0.245f), new Vector4(0.13f, 0.155f, 0.225f), open));
        Shader.SetGlobalVector("_FFill", new Vector4(0.24f, 0.23f, 0.22f));
        Shader.SetGlobalVector(
            "_FFogCol",
            g.Underwater
                ? new Vector4(0.009f, 0.04f, 0.052f, 0.1f)
                : Vector4.Lerp(new Vector4(0.0045f, 0.0045f, 0.006f, 0.022f), new Vector4(0.0085f, 0.012f, 0.022f, 0.016f), open)
        );

        // la luz en la mano
        int sect = w.SectAt(eye.x * 256, -eye.z * 256);
        Vector3 h = Vector3.one * 0.13f;
        if (sect >= 0)
        {
            var s = w.Sectors[sect];
            if (s.Sky)
            {
                h += new Vector3(MoonColor.r, MoonColor.g, MoonColor.b) * 0.4f;
                if (Weather != null)
                    h += new Vector3(Weather.Flash.r, Weather.Flash.g, Weather.Flash.b) * 0.8f;
            }
            int id = Mathf.FloorToInt(-eye.z) * w.W + Mathf.FloorToInt(eye.x);
            for (int i = 0; i < lists[id * 9]; i++)
            {
                var l = lights[(int)lists[id * 9 + 1 + i]];
                float d2 = (l.Pos - eye).sqrMagnitude,
                    k = Mathf.Max(0, 1 - d2 * d2 / Mathf.Pow(l.Radius, 4));
                if (k > 0 && Sees(eye, l.Pos))
                    h += l.Col * (k * k / (d2 + 1.2f) * 0.8f);
            }
        }
        foreach (var l in dyn)
        {
            float d2 = (l.Pos - eye).sqrMagnitude,
                k = Mathf.Max(0, 1 - d2 / (l.Radius * l.Radius));
            h += l.Col * (k * 0.35f / (d2 + 1));
        }
        if (g.Underwater)
            h = Vector3.Scale(h, new Vector3(0.5f, 0.9f, 1));
        var goal = new Color(Mathf.Min(h.x, 2.2f), Mathf.Min(h.y, 2.2f), Mathf.Min(h.z, 2.2f));
        Hand = Color.Lerp(Hand, goal, 1 - Mathf.Exp(-Time.deltaTime * 9));
    }

    /// <summary>La sombra de un objeto, tendida en el suelo desde las dos luces que más le dan, y la mancha bajo los pies.</summary>
    public void Shadows(Camera cam, Mesh quad, Spr s, Vector3 pos, int pic, float sx, float sy)
    {
        if ((pos - cam.transform.position).sqrMagnitude > 22 * 22 || s.Sect < 0 || s.Sect >= w.Sectors.Length)
            return;
        int cx = Mathf.FloorToInt(pos.x),
            cy = Mathf.FloorToInt(-pos.z),
            k = w.CellSect(cx, cy);
        if (k < 0)
            return;
        float floor = -w.Sectors[k].Floor / 4096,
            up = pos.y - floor;
        if (up > 1.2f || up < -0.3f)
            return;
        float air = 1 - Mathf.Clamp01(up);
        var foot = new Vector3(pos.x, floor + 0.012f, pos.z);
        float wide = Mathf.Abs(sx);
        mpb.Clear();
        mpb.SetFloat("_Blob", 1);
        mpb.SetFloat("_Force", 0.62f * air);
        Graphics.DrawMesh(
            quad,
            Matrix4x4.TRS(foot - Vector3.forward * wide * 0.42f, Quaternion.Euler(90, 0, 0), new Vector3(wide * 1.15f, wide * 0.84f, 1)),
            Hd.Shadow,
            0,
            cam,
            0,
            mpb,
            false,
            false
        );
        float best = 0,
            second = 0,
            all = 0.35f;
        int a = -1,
            b = -1;
        int id = (cy * w.W + cx) * 9;
        for (int i = 0; i < lists[id]; i++)
        {
            int n = (int)lists[id + 1 + i];
            var l = lights[n];
            if (l.From == s)
                continue;
            float p = (l.Col.x + l.Col.y) / ((l.Pos - pos).sqrMagnitude + 0.5f);
            all += p;
            if (p > best)
            {
                second = best;
                b = a;
                best = p;
                a = n;
            }
            else if (p > second)
            {
                second = p;
                b = n;
            }
        }
        if (outdoors && w.Sectors[k].Sky)
        {
            all += 1;
            Cast(cam, quad, foot + Moon * 100, foot, pic, sx, sy, 0.75f / all * air);
        }
        if (a >= 0)
            Cast(cam, quad, lights[a].Pos, foot, pic, sx, sy, best / all * air);
        if (b >= 0)
            Cast(cam, quad, lights[b].Pos, foot, pic, sx, sy, second / all * air);
    }

    /// <summary>La mancha oscura bajo un cuerpo tendido: at, su centro; dir, a lo largo.</summary>
    public void Stain(Camera cam, Mesh quad, Vector3 at, Vector3 dir, float wide, float tall)
    {
        mpb.Clear();
        mpb.SetFloat("_Blob", 1);
        mpb.SetFloat("_Force", 0.7f);
        Graphics.DrawMesh(
            quad,
            Matrix4x4.TRS(
                at - dir * (tall / 2) + Vector3.up * 0.014f,
                Quaternion.LookRotation(Vector3.down, dir),
                new Vector3(wide, tall, 1)
            ),
            Hd.Shadow,
            0,
            cam,
            0,
            mpb,
            false,
            false
        );
    }

    void Cast(Camera cam, Mesh quad, Vector3 from, Vector3 foot, int pic, float sx, float sy, float force)
    {
        if (force < 0.06f)
            return;
        var d = foot - from;
        float high = -d.y;
        d.y = 0;
        float dist = d.magnitude;
        if (dist < 0.15f || high < 0.1f)
            return;
        d /= dist;
        float len = Mathf.Min(high > sy ? sy * dist / (high - sy) : 99, sy * 2.2f);
        mpb.Clear();
        mpb.SetFloat("_Blob", 0);
        mpb.SetFloat("_Force", Mathf.Min(force, 0.8f));
        mpb.SetTexture("_MainTex", Hd.Tex(pic));
        Graphics.DrawMesh(
            quad,
            Matrix4x4.TRS(foot, Quaternion.LookRotation(Vector3.down, d), new Vector3(sx, len, 1)),
            Hd.Shadow,
            0,
            cam,
            0,
            mpb,
            false,
            false
        );
    }

    void Spark(Vector3 p, Vector3 r, Vector3 u, float size, Color c) => Quad(p, r * size, u * size, c);

    void Quad(Vector3 p, Vector3 r, Vector3 u, Color c)
    {
        int n = sv.Count;
        sv.Add(p - r - u);
        sv.Add(p + r - u);
        sv.Add(p + r + u);
        sv.Add(p - r + u);
        su.Add(new Vector2(0, 0));
        su.Add(new Vector2(1, 0));
        su.Add(new Vector2(1, 1));
        su.Add(new Vector2(0, 1));
        for (int i = 0; i < 4; i++)
            sc.Add(c);
        st.Add(n);
        st.Add(n + 1);
        st.Add(n + 2);
        st.Add(n);
        st.Add(n + 2);
        st.Add(n + 3);
    }

    static float Rnd(float x) => Mathf.Repeat(Mathf.Sin(x * 12.9898f) * 43758.547f, 1);

    // ---------------------------------------------------------------- explosiones y descargas
    struct Blast
    {
        public Spr From;
        public Vector3 Pos;
        public float Start,
            Seed,
            Size,
            Floor;
    }

    const float BurstLife = 1.7f;
    readonly List<Blast> bursts = new List<Blast>();
    float now;

    static bool Zapping(Game g) => g.Weapon == Game.Tesla && g.TeslaBolt > 0 && g.ZapHit && g.Health > 0;

    Blast Begin(Spr s)
    {
        float floor = s.Sect >= 0 && s.Sect < w.Sectors.Length ? World.Pos(0, 0, w.Sectors[s.Sect].Floor).y : -999;
        var p = World.Pos(s.X, s.Y, s.Z - s.Height * Game.Fireball);
        p.y = Mathf.Max(p.y, floor + 0.3f);
        return new Blast
        {
            From = s,
            Pos = p,
            Start = now - s.Timer / (float)Game.Tps,
            Seed = Rnd(s.X * 0.37f + s.Y * 0.11f) * 100,
            Size = s.Rep / 100f,
            Floor = floor,
        };
    }

    /// <summary>Un trazo de luz de a a b, siempre de cara a la cámara.</summary>
    void Streak(Vector3 eye, Vector3 a, Vector3 b, float wide, Color c)
    {
        Vector3 d = b - a,
            mid = (a + b) / 2;
        float len = d.magnitude;
        if (len < 1e-4f)
            return;
        d /= len;
        var side = Vector3.Cross(d, eye - mid).normalized;
        if (side == Vector3.zero)
            return;
        Quad(mid, d * (len / 2 + wide), side * wide, c);
    }

    void Bursts(Vector3 eye, Vector3 r, Vector3 u)
    {
        foreach (var b in bursts)
        {
            float t = Mathf.Max(now - b.Start, 0);
            Vector3 Dir(float k, float low)
            {
                float a = Rnd(k + b.Seed) * 6.283f,
                    y = low + Rnd(k * 1.7f + b.Seed) * 1.7f;
                return new Vector3(Mathf.Cos(a), y, Mathf.Sin(a)).normalized;
            }
            Vector3 Fly(Vector3 dir, float v, float s) // frena en el aire, cae y rebota un poco en el suelo
            {
                var p = b.Pos + dir * (v * (1 - Mathf.Exp(-1.8f * s)) / 1.8f) + Vector3.down * (4.2f * s * s);
                float under = b.Floor + 0.02f - p.y;
                if (under > 0)
                    p.y = b.Floor + 0.02f + Mathf.Min(under * 0.3f, 0.35f) * Mathf.Exp(-under);
                return p;
            }
            var front = b.Pos + Vector3.ClampMagnitude(eye - b.Pos, 1.2f); // por delante de la pared, que no lo corte
            // el fogonazo
            if (t < 0.16f)
            {
                float f = 1 - t / 0.16f;
                Quad(front, r * (2.6f * b.Size), u * (2.6f * b.Size), new Color(7, 4.2f, 1.8f) * (f * f));
            }
            for (int k = 0; k < 130; k++) // chispas con estela
            {
                float life = 0.45f + 0.9f * Rnd(k * 3.3f + b.Seed);
                if (t > life)
                    continue;
                var dir = Dir(k, -0.5f);
                float v = (4 + 11 * Rnd(k * 2.3f)) * b.Size,
                    f = 1 - t / life;
                Streak(
                    eye,
                    Fly(dir, v, Mathf.Max(t - 0.035f, 0)),
                    Fly(dir, v, t),
                    0.016f + 0.012f * Rnd(k * 5.1f),
                    new Color(6, 2.3f - 1.2f * (1 - f), 0.5f * f) * f
                );
            }
            for (int k = 0; k < 14; k++) // cascotes encendidos, con una cola larga que se apaga
            {
                float life = 0.9f + 0.8f * Rnd(k * 7.7f + b.Seed);
                if (t > life)
                    continue;
                var dir = Dir(k + 500, 0.1f);
                float v = (5 + 5 * Rnd(k * 4.9f)) * b.Size,
                    f = 1 - t / life;
                for (int j = 0; j < 6; j++)
                {
                    float s1 = t - j * 0.03f,
                        s0 = s1 - 0.03f;
                    if (s0 < 0)
                        break;
                    float q = f * (1 - j / 6f);
                    Streak(eye, Fly(dir, v, s0), Fly(dir, v, s1), 0.05f * (1 - j / 8f), new Color(5, 1.7f, 0.3f) * (q * q));
                }
            }
            if (t < 0.45f) // la onda: un aro a ras de suelo y otro de cara
            {
                float f = 1 - t / 0.45f,
                    rad = (0.4f + 4.6f * (1 - f * f)) * b.Size;
                const int N = 48;
                var c = new Color(2.6f, 1.3f, 0.5f) * (f * f);
                var low = new Vector3(b.Pos.x, b.Floor + 0.06f, b.Pos.z);
                bool near = b.Pos.y - b.Floor < 2;
                for (int i = 0; i < N; i++)
                {
                    float a0 = (i - 0.5f) * 6.2832f / N,
                        a1 = (i + 1.5f) * 6.2832f / N;
                    Vector3 X(float a) => Vector3.right * Mathf.Cos(a) + Vector3.forward * Mathf.Sin(a);
                    Vector3 Y(float a) => r * Mathf.Cos(a) + u * Mathf.Sin(a);
                    if (near)
                    {
                        var g0 = low + X(a0) * rad;
                        Streak(eye, g0, low + X(a1) * rad, 0.1f, c * Mathf.Clamp01(((g0 - eye).magnitude - 1.8f) * 0.6f));
                    }
                    Streak(eye, front + Y(a0) * (rad * 0.6f), front + Y(a1) * (rad * 0.6f), 0.07f, c * 0.3f);
                }
            }
        }
    }

    /// <summary>Donde da el tesla: un resplandor, descargas que reptan alrededor y chispas azules.</summary>
    void Discharge(Game g, Vector3 eye, Vector3 r, Vector3 u, float time)
    {
        var at = g.ZapAt + Vector3.ClampMagnitude(eye - g.ZapAt, 0.3f);
        float beat = Mathf.Floor(time * 28);
        float glow = 0.7f + 0.5f * Rnd(beat);
        Quad(at, r * (0.85f * glow), u * (0.85f * glow), new Color(0.16f, 0.36f, 1.1f) * glow);
        Quad(at, r * 0.2f, u * 0.2f, new Color(2, 3, 5));
        for (int k = 0; k < 9; k++)
        {
            float s = beat * 1.37f + k * 9.1f,
                a = Rnd(s) * 6.283f,
                len = 0.5f + 1.1f * Rnd(s + 1);
            Vector3 dir = (r * Mathf.Cos(a) + u * Mathf.Sin(a) + (eye - at).normalized * (0.5f * Rnd(s + 2))).normalized,
                p = at;
            for (int j = 1; j <= 7; j++)
            {
                float f = 1 - (j - 1) / 7f;
                var q = at + dir * (len * j / 7) + (r * (Rnd(s + j * 3.1f) - 0.5f) + u * (Rnd(s + j * 5.3f) - 0.5f)) * (0.26f * len);
                Streak(eye, p, q, 0.07f * f, new Color(0.3f, 0.7f, 2.4f) * f);
                Streak(eye, p, q, 0.018f * f + 0.004f, new Color(4, 5, 7) * f);
                p = q;
            }
        }
        for (int k = 0; k < 36; k++)
        {
            float t = time * (2 + Rnd(k * 1.9f)) + k * 0.37f,
                n = Mathf.Floor(t);
            t -= n;
            float a = Rnd(n + k * 3.1f) * 6.283f,
                v = 0.6f + 2 * Rnd(n + k * 2.7f);
            var dir = r * Mathf.Cos(a) + u * (Mathf.Sin(a) + 0.35f) + (eye - at).normalized * 0.4f;
            Vector3 P(float x) => at + dir * (v * x * 0.55f) + Vector3.down * (1.1f * x * x);
            Streak(eye, P(Mathf.Max(t - 0.09f, 0)), P(t), 0.014f, new Color(1.4f, 2.6f, 6) * (1 - t));
        }
    }

    public void Sparks(Game g, Camera cam, float time)
    {
        sv.Clear();
        su.Clear();
        sc.Clear();
        st.Clear();
        Vector3 r = cam.transform.right,
            u = cam.transform.up;
        foreach (var (d, i) in near)
        {
            // pavesas de antorchas, hornos y lámparas
            var l = lights[i];
            if (d > 13 || l.Col.x < 4)
                continue;
            for (int k = 0; k < 5; k++)
            {
                float t = time * (0.35f + 0.1f * k) + k * 0.37f + l.Phase,
                    n = Mathf.Floor(t);
                t -= n;
                float a = Rnd(n + k * 3.1f + i);
                if (a < 0.35f)
                    continue;
                var p =
                    l.Pos
                    + new Vector3(
                        Mathf.Sin(t * 7 + a * 20) * 0.07f + (a - 0.6f) * 0.3f * t,
                        t * (0.45f + a * 0.6f),
                        Mathf.Cos(t * 6 + a * 31) * 0.07f
                    );
                Spark(p, r, u, 0.013f, new Color(3.2f, 1.1f, 0.22f) * ((1 - t) * seen[i]));
            }
        }
        var boss = g.Boss;
        if (boss != null && !boss.Dead && boss.Stat == Stat.Enemy && boss.State != Game.EDie)
        {
            var at = World.Pos(boss.X, boss.Y, boss.Z);
            float tall = boss.Height / 4096;
            if ((at - cam.transform.position).sqrMagnitude < 400)
                for (int k = 0; k < 26; k++) // las pavesas que suelta
                {
                    float t = time * (0.22f + 0.05f * (k % 5)) + k * 0.37f,
                        n = Mathf.Floor(t),
                        a = Rnd(n + k * 3.1f) * 6.283f,
                        o = tall * (0.16f + 0.2f * Rnd(n * 1.7f + k));
                    t -= n;
                    Spark(
                        at + new Vector3(Mathf.Cos(a + t) * o, tall * (0.25f + 0.95f * t), Mathf.Sin(a + t) * o),
                        r,
                        u,
                        0.017f,
                        new Color(3.4f, 0.75f, 0.14f) * (Mathf.Sin(t * Mathf.PI) * (0.6f + 0.4f * Mathf.Sin(time * 9 + k)))
                    );
                }
        }
        Bursts(cam.transform.position, r, u);
        if (Zapping(g))
            Discharge(g, cam.transform.position, r, u, time);
        if (sv.Count == 0)
            return;
        sparks.Clear();
        sparks.SetVertices(sv);
        sparks.SetUVs(0, su);
        sparks.SetColors(sc);
        sparks.SetTriangles(st, 0);
        Graphics.DrawMesh(sparks, Matrix4x4.identity, Hd.Glow, 0, cam, 0, null, false, false);
    }
}

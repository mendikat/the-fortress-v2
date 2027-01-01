using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>Dibuja el mapa: una malla fija y otra que se rehace cuando se mueve una puerta. Los objetos se dibujan uno a uno.</summary>
public sealed class LevelView
{
    sealed class Builder
    {
        public readonly Mesh Mesh = new Mesh { indexFormat = IndexFormat.UInt32 };
        public Material[] Mats = new Material[0];
        readonly List<Vector3> v = new List<Vector3>();
        readonly List<Vector2> uv = new List<Vector2>(), sh = new List<Vector2>();
        readonly Dictionary<Material, List<int>> tris = new Dictionary<Material, List<int>>();

        public void Clear() { v.Clear(); uv.Clear(); sh.Clear(); foreach (var l in tris.Values) l.Clear(); }

        public void Quad(Material m, int shade, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector2 ua, Vector2 ub, Vector2 uc, Vector2 ud)
        {
            if (!tris.TryGetValue(m, out var t)) tris[m] = t = new List<int>();
            int n = v.Count;
            v.Add(a); v.Add(b); v.Add(c); v.Add(d); uv.Add(ua); uv.Add(ub); uv.Add(uc); uv.Add(ud);
            for (int i = 0; i < 4; i++) sh.Add(new Vector2(shade, 0));
            t.Add(n); t.Add(n + 1); t.Add(n + 2); t.Add(n); t.Add(n + 2); t.Add(n + 3);
        }

        public void Finish()
        {
            Mesh.Clear(); Mesh.SetVertices(v); Mesh.SetUVs(0, uv); Mesh.SetUVs(1, sh);
            Mesh.subMeshCount = tris.Count; Mats = new Material[tris.Count];
            int k = 0;
            foreach (var p in tris) { Mesh.SetTriangles(p.Value, k, false); Mats[k++] = p.Key; }
            Mesh.RecalculateBounds();
        }
    }

    readonly World w;
    readonly Builder fixedPart = new Builder(), moving = new Builder();
    public bool Dirty;
    public HdView Hd;                      // null: los gráficos del juego de DOS
    readonly Dictionary<Material, int> pics = new Dictionary<Material, int>();     // de qué tesela es cada material
    static Mesh quad, dome;
    readonly bool open;                    // ¿se ve el cielo en este nivel?
    readonly MaterialPropertyBlock mpb = new MaterialPropertyBlock();
    static readonly int IdExtra = Shader.PropertyToID("_Extra"), IdBias = Shader.PropertyToID("_Bias");

    public LevelView(World world)
    {
        w = world; open = System.Array.Exists(w.Sectors, s => s.Sky);
        if (dome == null)
            dome = new Mesh
            {
                vertices = new[] { new Vector3(-.5f, -.5f, -.5f), new Vector3(.5f, -.5f, -.5f), new Vector3(.5f, -.5f, .5f), new Vector3(-.5f, -.5f, .5f), new Vector3(-.5f, .5f, -.5f), new Vector3(.5f, .5f, -.5f), new Vector3(.5f, .5f, .5f), new Vector3(-.5f, .5f, .5f) },
                triangles = new[] { 0, 1, 5, 0, 5, 4, 1, 2, 6, 1, 6, 5, 2, 3, 7, 2, 7, 6, 3, 0, 4, 3, 4, 7, 4, 5, 6, 4, 6, 7 }
            };
        Build(fixedPart, false); Build(moving, true);
        if (quad == null)
            quad = new Mesh
            {
                vertices = new[] { new Vector3(-0.5f, 0), new Vector3(0.5f, 0), new Vector3(0.5f, 1), new Vector3(-0.5f, 1) },
                uv = new[] { new Vector2(0, 1), new Vector2(1, 1), new Vector2(1, 0), new Vector2(0, 0) },
                uv2 = new Vector2[4], triangles = new[] { 0, 1, 2, 0, 2, 3 }
            };
    }

    public void Dispose() { Hd?.Dispose(); Object.Destroy(fixedPart.Mesh); Object.Destroy(moving.Mesh); }

    // texturas a 8 unidades por píxel
    void WallQuad(Builder b, int pic, int shade, Wall p, Wall q, float top, float bottom, float zero)
    {
        if (bottom <= top) return;
        var t = BuildData.Tiles[pic];
        float len = (Mathf.Abs(q.X - p.X) + Mathf.Abs(q.Y - p.Y)) / 8f / t.W, v0 = (top - zero) / 128 / t.H, v1 = (bottom - zero) / 128 / t.H;
        pics[BuildData.Mat(pic)] = pic; b.Quad(BuildData.Mat(pic), shade, World.Pos(p.X, p.Y, top), World.Pos(q.X, q.Y, top), World.Pos(q.X, q.Y, bottom), World.Pos(p.X, p.Y, bottom),
            new Vector2(0, v0), new Vector2(len, v0), new Vector2(len, v1), new Vector2(0, v1));
    }

    void Flat(Builder b, Material m, int pic, int shade, int cx0, int cx1, int cy, float z)
    {
        pics[m] = m == BuildData.Sky() ? -1 : pic; const int C = World.Cell; var t = BuildData.Tiles[pic];
        float x0 = cx0 * C, x1 = cx1 * C, y0 = cy * C, y1 = y0 + C, ku = 1f / 8 / t.W, kv = 1f / 8 / t.H;
        b.Quad(m, shade, World.Pos(x0, y0, z), World.Pos(x1, y0, z), World.Pos(x1, y1, z), World.Pos(x0, y1, z),
            new Vector2(x0 * ku, y0 * kv), new Vector2(x1 * ku, y0 * kv), new Vector2(x1 * ku, y1 * kv), new Vector2(x0 * ku, y1 * kv));
    }

    void Build(Builder b, bool dynamic)
    {
        b.Clear();
        for (int cy = 0; cy < w.H; cy++)
            for (int cx = 0; cx < w.W;)
            {
                int k = w.CellSect(cx, cy), x1 = cx + 1;
                while (x1 < w.W && w.CellSect(x1, cy) == k) x1++;
                if (k >= 0 && w.Sectors[k].Moves == dynamic)
                {
                    var s = w.Sectors[k];
                    Flat(b, BuildData.Mat(s.FloorPic), s.FloorPic, s.FloorShade, cx, x1, cy, s.Floor);
                    Flat(b, s.Sky ? BuildData.Sky() : BuildData.Mat(s.CeilPic), s.CeilPic, s.CeilShade, cx, x1, cy, s.Ceil);
                }
                cx = x1;
            }
        foreach (var s in w.Sectors)
            for (int i = s.Wall0; i < s.Wall0 + s.Walls; i++)
            {
                Wall p = w.Walls[i], q = w.Walls[p.Next];
                var n = p.NextSector < 0 ? null : w.Sectors[p.NextSector];
                if ((s.Moves || (n != null && n.Moves)) != dynamic) continue;
                if (n == null) { WallQuad(b, p.Pic, p.Shade, p, q, s.Ceil, s.Floor, s.Ceil); continue; }
                if (n.Ceil > s.Ceil && !(s.Sky && n.Sky)) WallQuad(b, p.Pic, p.Shade, p, q, s.Ceil, Mathf.Min(n.Ceil, s.Floor), n.Ceil);     // colgada del dintel: la puerta sube con él
                if (n.Floor < s.Floor) WallQuad(b, p.Pic, p.Shade, p, q, Mathf.Max(n.Floor, s.Ceil), s.Floor, n.Floor);
                if ((p.Cstat & 16) != 0 && p.X + p.Y <= q.X + q.Y)          // las rejas, una vez por hueco
                {
                    float top = Mathf.Max(s.Ceil, n.Ceil);
                    WallQuad(b, p.Over, p.Shade, p, q, top, Mathf.Min(s.Floor, n.Floor), top);
                }
            }
        b.Finish();
    }

    /// <summary>ahead: cuánto se ha avanzado hacia el movimiento siguiente (solo lo usan los gráficos mejorados).</summary>
    public void Draw(Game g, Camera cam, float yaw, long clock, float ahead)
    {
        if (open)        // entre zonas de cielo a distinta altura no hay pared: el cielo también va detrás de todo
            Graphics.DrawMesh(dome, Matrix4x4.TRS(cam.transform.position, Quaternion.identity, Vector3.one * 200), global::Hd.On ? global::Hd.Sky : BuildData.Sky(), 0, cam, 0, null, false, false);
        if (Dirty) { Dirty = false; Build(moving, true); Hd?.Refresh(); }
        if (global::Hd.On != (Hd != null)) { Hd?.Dispose(); Hd = global::Hd.On ? new HdView(w, g.Level == Game.Cemetery) : null; }
        if (Hd != null) { DrawHd(g, cam, yaw, clock, ahead); return; }
        foreach (var b in new[] { fixedPart, moving })
            for (int i = 0; i < b.Mats.Length; i++) Graphics.DrawMesh(b.Mesh, Matrix4x4.identity, b.Mats[i], 0, cam, i);
        var face = Quaternion.Euler(0, yaw, 0);
        foreach (var s in w.Sprites)
        {
            if (s.Dead || (s.Stat == Stat.Effect && s.Cool > 0)) continue;
            int pic = BuildData.Anim(s.Pic, clock); var t = BuildData.Tiles[pic];
            float k = s.Rep / 4f * World.Scale, sx = t.W * k * ((s.Cstat & 4) != 0 ? -1 : 1), sy = t.H * k;
            var pos = World.Pos(s.X, s.Y, s.Z); Quaternion rot;
            if ((s.Cstat & 48) == 32) { rot = Quaternion.Euler(90, 0, 0) ; pos -= rot * new Vector3(0, sy / 2, 0); }      // tendido
            else if ((s.Cstat & 48) == 16) rot = Quaternion.Euler(0, s.Ang * 360 / 2048 - 90, 0);                       // pegado a la pared
            else rot = face;
            if (s.Stat == Stat.Effect) Forward(cam, s, pic, x: s.X, y: s.Y, ref pos, ref sx, ref sy);
            mpb.SetFloat(IdExtra, s.Shade); mpb.SetFloat(IdBias, (s.Cstat & 48) != 0 ? -1 : 0);
            Graphics.DrawMesh(quad, Matrix4x4.TRS(pos, rot, new Vector3(sx, sy, 1)), BuildData.Mat(pic, (s.Cstat & 2) != 0), 0, cam, 0, mpb);
        }
    }

    /// <summary>Acerca un efecto a la cámara y lo encoge en la misma proporción: se ve igual, pero la pared y el techo no lo cortan.</summary>
    void Forward(Camera cam, Spr s, int pic, float x, float y, ref Vector3 pos, ref float sx, ref float sy)
    {
        bool explo = pic >= T.EXPLO0 && pic <= T.EXPLO5;
        if (explo && s.Sect >= 0 && s.Sect < w.Sectors.Length && !w.Sectors[s.Sect].Sky) pos.y = Mathf.Min(pos.y, World.Pos(x, y, w.Sectors[s.Sect].Ceil).y - sy * 0.75f);
        var eye = cam.transform.position; float k = Mathf.Max(0.5f, 1 - (explo ? 1.2f : s.Type == 1 ? 0.8f : 0.25f) / Mathf.Max(0.1f, (pos - eye).magnitude));
        pos = eye + (pos - eye) * k; sx *= k; sy *= k;
    }

    static readonly int IdPivot = Shader.PropertyToID("_Pivot"), IdPlane = Shader.PropertyToID("_Plane");

    void DrawHd(Game g, Camera cam, float yaw, long clock, float ahead)
    {
        Hd.Prepare(g, cam, Time.time);
        foreach (var b in new[] { fixedPart, moving })
            for (int i = 0; i < b.Mats.Length; i++) { int pic = pics[b.Mats[i]]; Graphics.DrawMesh(b.Mesh, Matrix4x4.identity, pic < 0 ? global::Hd.Sky : global::Hd.Mat(pic, false), 0, cam, i, null, false, false); }
        var face = Quaternion.Euler(0, yaw, 0);
        foreach (var s in w.Sprites)
        {
            if (s.Dead || (s.Stat == Stat.Effect && s.Cool > 0)) continue;
            int pic = BuildData.Anim(s.Pic, clock); var t = BuildData.Tiles[pic]; bool flat = (s.Cstat & 48) == 32, wall = (s.Cstat & 48) == 16, water = pic >= T.WATER && pic <= T.WATERS3;
            float z = s.Rep / 4f * World.Scale, sx = t.W * z * ((s.Cstat & 4) != 0 ? -1 : 1), sy = t.H * z, x = s.X, y = s.Y, h = s.Z;
            if (s.Seen && Mathf.Abs(s.X - s.OldX) + Mathf.Abs(s.Y - s.OldY) < 400) { x = Mathf.Lerp(s.OldX, x, ahead); y = Mathf.Lerp(s.OldY, y, ahead); h = Mathf.Lerp(s.OldZ, h, ahead); }      // entre dos movimientos, sin tirones
            var pos = World.Pos(x, y, h); Quaternion rot;
            if (flat) { rot = Quaternion.Euler(90, 0, 0); pos -= rot * new Vector3(0, sy / 2, 0); if (!water) pos.y += 0.006f; }
            else if (wall) rot = Quaternion.Euler(0, s.Ang * 360 / 2048 - 90, 0);
            else rot = face;
            if (!flat && !wall && s.Stat == Stat.Effect)
                Forward(cam, s, pic, x, y, ref pos, ref sx, ref sy);
            mpb.SetFloat(IdExtra, s.Shade); mpb.SetFloat(IdPlane, flat || wall ? 1 : 0); mpb.SetVector(IdPivot, flat || wall ? new Vector3(pos.x, -999, pos.z) : pos);
            if (flat || water || !Decor3D.Draw(s, pic, cam, pos, z, face, quad)) Graphics.DrawMesh(quad, Matrix4x4.TRS(pos, rot, new Vector3(sx, sy, 1)), global::Hd.Mat(pic, (s.Cstat & 2) != 0), 0, cam, 0, mpb, false, false);
            if (!flat && !wall && s.Stat != Stat.Effect && pic != T.ROCKET && !(pic >= T.TORCH && pic <= T.TORCH3)) Hd.Shadows(cam, quad, s, pos, pic, sx, sy);
        }
        Hd.Sparks(g, cam, Time.time);
    }
}

using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>Dibuja el mapa: una malla fija y otra que se rehace cuando se mueve una puerta. Los objetos se dibujan uno a uno.</summary>
public sealed class LevelView
{
    sealed class Builder
    {
        public readonly Mesh Mesh = new Mesh { indexFormat = IndexFormat.UInt32 };
        public int[] Pics = new int[0]; // la tesela de cada trozo de la malla; Sky, el cielo
        readonly List<Vector3> v = new List<Vector3>();
        readonly List<Vector2> uv = new List<Vector2>(),
            sh = new List<Vector2>();
        readonly Dictionary<int, List<int>> tris = new Dictionary<int, List<int>>();

        public void Clear()
        {
            v.Clear();
            uv.Clear();
            sh.Clear();
            foreach (var l in tris.Values)
                l.Clear();
        }

        public void Quad(int pic, int shade, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector2 ua, Vector2 ub, Vector2 uc, Vector2 ud)
        {
            if (!tris.TryGetValue(pic, out var t))
                tris[pic] = t = new List<int>();
            int n = v.Count;
            v.Add(a);
            v.Add(b);
            v.Add(c);
            v.Add(d);
            uv.Add(ua);
            uv.Add(ub);
            uv.Add(uc);
            uv.Add(ud);
            for (int i = 0; i < 4; i++)
                sh.Add(new Vector2(shade, 0));
            t.Add(n);
            t.Add(n + 1);
            t.Add(n + 2);
            t.Add(n);
            t.Add(n + 2);
            t.Add(n + 3);
        }

        public void Finish()
        {
            Mesh.Clear();
            Mesh.SetVertices(v);
            Mesh.SetUVs(0, uv);
            Mesh.SetUVs(1, sh);
            Mesh.subMeshCount = tris.Count;
            Pics = new int[tris.Count];
            int k = 0;
            foreach (var p in tris)
            {
                Mesh.SetTriangles(p.Value, k, false);
                Pics[k++] = p.Key;
            }
            Mesh.RecalculateBounds();
        }
    }

    readonly World w;

    // lo fijo, a trozos: solo se dibujan los que se pueden ver
    readonly Builder[] fixedParts;
    readonly Builder moving = new Builder();
    readonly Sight sight;
    static readonly Plane[] planes = new Plane[6];
    public bool Dirty;
    public HdView Hd; // se hace al dibujar por primera vez, con los enemigos ya puestos
    const int Sky = -1;
    static Mesh quad,
        dome;
    readonly bool open; // ¿se ve el cielo en este nivel?
    readonly MaterialPropertyBlock mpb = new MaterialPropertyBlock();
    static readonly int IdExtra = Shader.PropertyToID("_Extra"),
        IdPivot = Shader.PropertyToID("_Pivot"),
        IdPlane = Shader.PropertyToID("_Plane");

    public LevelView(World world)
    {
        w = world;
        open = System.Array.Exists(w.Sectors, s => s.Sky);
        if (dome == null)
            dome = new Mesh
            {
                vertices = new[]
                {
                    new Vector3(-.5f, -.5f, -.5f),
                    new Vector3(.5f, -.5f, -.5f),
                    new Vector3(.5f, -.5f, .5f),
                    new Vector3(-.5f, -.5f, .5f),
                    new Vector3(-.5f, .5f, -.5f),
                    new Vector3(.5f, .5f, -.5f),
                    new Vector3(.5f, .5f, .5f),
                    new Vector3(-.5f, .5f, .5f),
                },
                triangles = new[] { 0, 1, 5, 0, 5, 4, 1, 2, 6, 1, 6, 5, 2, 3, 7, 2, 7, 6, 3, 0, 4, 3, 4, 7, 4, 5, 6, 4, 6, 7 },
            };
        sight = new Sight(w);
        fixedParts = new Builder[sight.Wide * sight.High];
        Build(false);
        Build(true);
        if (quad == null)
            quad = new Mesh
            {
                vertices = new[] { new Vector3(-0.5f, 0), new Vector3(0.5f, 0), new Vector3(0.5f, 1), new Vector3(-0.5f, 1) },
                uv = new[] { new Vector2(0, 1), new Vector2(1, 1), new Vector2(1, 0), new Vector2(0, 0) },
                uv2 = new Vector2[4],
                triangles = new[] { 0, 1, 2, 0, 2, 3 },
            };
    }

    public void Dispose()
    {
        Hd?.Dispose();
        foreach (var b in fixedParts)
            if (b != null)
                Object.Destroy(b.Mesh);
        Object.Destroy(moving.Mesh);
    }

    // texturas a 8 unidades por píxel
    void WallQuad(bool dynamic, int pic, int shade, Wall p, Wall q, float top, float bottom, float zero)
    {
        if (bottom <= top)
            return;
        if (dynamic)
        {
            WallPart(moving, pic, shade, p.X, p.Y, q.X, q.Y, 0, top, bottom, zero);
            return;
        }
        const int B = Sight.Block * World.Cell;
        int len = Mathf.Abs(q.X - p.X) + Mathf.Abs(q.Y - p.Y),
            dx = System.Math.Sign(q.X - p.X),
            dy = System.Math.Sign(q.Y - p.Y);
        for (int a = 0; a < len; ) // se corta donde cambia de trozo; el sector queda a la derecha
        {
            int at = dx != 0 ? p.X + dx * a : p.Y + dy * a,
                way = dx + dy,
                rest = way > 0 ? B - at % B
                : at % B == 0 ? B
                : at % B,
                b = Mathf.Min(len, a + rest);
            float mx = p.X + dx * (a + b) * 0.5f - dy * 8,
                my = p.Y + dy * (a + b) * 0.5f + dx * 8;
            WallPart(
                Part((int)mx / World.Cell, (int)my / World.Cell),
                pic,
                shade,
                p.X + dx * a,
                p.Y + dy * a,
                p.X + dx * b,
                p.Y + dy * b,
                a,
                top,
                bottom,
                zero
            );
            a = b;
        }
    }

    Builder Part(int cx, int cy)
    {
        int i = cy / Sight.Block * sight.Wide + cx / Sight.Block;
        return fixedParts[i] ??= new Builder();
    }

    void WallPart(Builder b, int pic, int shade, int px, int py, int qx, int qy, int from, float top, float bottom, float zero)
    {
        var t = BuildData.Tiles[pic];
        float u0 = from / 8f / t.W,
            len = u0 + (Mathf.Abs(qx - px) + Mathf.Abs(qy - py)) / 8f / t.W,
            v0 = (top - zero) / 128 / t.H,
            v1 = (bottom - zero) / 128 / t.H;
        b.Quad(
            pic,
            shade,
            World.Pos(px, py, top),
            World.Pos(qx, qy, top),
            World.Pos(qx, qy, bottom),
            World.Pos(px, py, bottom),
            new Vector2(u0, v0),
            new Vector2(len, v0),
            new Vector2(len, v1),
            new Vector2(u0, v1)
        );
    }

    void Flat(Builder b, int pic, bool sky, int shade, int cx0, int cx1, int cy, float z)
    {
        const int C = World.Cell;
        var t = BuildData.Tiles[pic];
        float x0 = cx0 * C,
            x1 = cx1 * C,
            y0 = cy * C,
            y1 = y0 + C,
            ku = 1f / 8 / t.W,
            kv = 1f / 8 / t.H;
        b.Quad(
            sky ? Sky : pic,
            shade,
            World.Pos(x0, y0, z),
            World.Pos(x1, y0, z),
            World.Pos(x1, y1, z),
            World.Pos(x0, y1, z),
            new Vector2(x0 * ku, y0 * kv),
            new Vector2(x1 * ku, y0 * kv),
            new Vector2(x1 * ku, y1 * kv),
            new Vector2(x0 * ku, y1 * kv)
        );
    }

    void Build(bool dynamic)
    {
        if (dynamic)
            moving.Clear();
        for (int cy = 0; cy < w.H; cy++)
        for (int cx = 0; cx < w.W; )
        {
            int k = w.CellSect(cx, cy),
                x1 = cx + 1;
            while (x1 < w.W && (dynamic || x1 % Sight.Block != 0) && w.CellSect(x1, cy) == k)
                x1++;
            if (k >= 0 && w.Sectors[k].Moves == dynamic)
            {
                var s = w.Sectors[k];
                var o = dynamic ? moving : Part(cx, cy);
                Flat(o, s.FloorPic, false, s.FloorShade, cx, x1, cy, s.Floor);
                Flat(o, s.CeilPic, s.Sky, s.CeilShade, cx, x1, cy, s.Ceil);
            }
            cx = x1;
        }
        foreach (var s in w.Sectors)
            for (int i = s.Wall0; i < s.Wall0 + s.Walls; i++)
            {
                Wall p = w.Walls[i],
                    q = w.Walls[p.Next];
                var n = p.NextSector < 0 ? null : w.Sectors[p.NextSector];
                if ((s.Moves || (n != null && n.Moves)) != dynamic)
                    continue;
                if (n == null)
                {
                    WallQuad(dynamic, p.Pic, p.Shade, p, q, s.Ceil, s.Floor, s.Ceil);
                    continue;
                }
                if (n.Ceil > s.Ceil && !(s.Sky && n.Sky))
                    // colgada del dintel: la puerta sube con él
                    WallQuad(dynamic, p.Pic, p.Shade, p, q, s.Ceil, Mathf.Min(n.Ceil, s.Floor), n.Ceil);
                if (n.Floor < s.Floor)
                    WallQuad(dynamic, p.Pic, p.Shade, p, q, Mathf.Max(n.Floor, s.Ceil), s.Floor, n.Floor);
                if ((p.Cstat & 16) != 0 && p.X + p.Y <= q.X + q.Y) // las rejas, una vez por hueco
                {
                    float top = Mathf.Max(s.Ceil, n.Ceil);
                    WallQuad(dynamic, p.Over, p.Shade, p, q, top, Mathf.Min(s.Floor, n.Floor), top);
                }
            }
        if (dynamic)
            moving.Finish();
        else
            foreach (var p in fixedParts)
                p?.Finish();
    }

    /// <summary>Los trozos que puede haber a la vista.</summary>
    IEnumerable<Builder> Seen(Camera cam)
    {
        GeometryUtility.CalculateFrustumPlanes(cam, planes);
        for (int i = 0; i < fixedParts.Length; i++)
            if (fixedParts[i] != null && sight.Chunk(i) && GeometryUtility.TestPlanesAABB(planes, fixedParts[i].Mesh.bounds))
                yield return fixedParts[i];
        yield return moving;
    }

    bool Hidden(Spr s, Vector3 eye)
    {
        float dx = s.X * World.Scale - eye.x,
            dz = -s.Y * World.Scale - eye.z;
        var (fx, fz) = look;
        return !sight.Around((int)s.X / World.Cell, (int)s.Y / World.Cell) || dx * fx + dz * fz < -4;
    }

    (float x, float z) look;

    /// <summary>ahead: cuánto se ha avanzado hacia el movimiento siguiente.</summary>
    public void Draw(Game g, Camera cam, float yaw, long clock, float ahead)
    {
        if (open) // entre zonas de cielo a distinta altura no hay pared: el cielo también va detrás de todo
            Graphics.DrawMesh(
                dome,
                Matrix4x4.TRS(cam.transform.position, Quaternion.identity, Vector3.one * 200),
                global::Hd.Sky,
                0,
                cam,
                0,
                null,
                false,
                false
            );
        // mirando muy arriba o muy abajo, se dibuja todo lo de alrededor
        sight.Update(cam.transform.position, Dirty);
        var fwd = cam.transform.forward;
        float level = Mathf.Sqrt(fwd.x * fwd.x + fwd.z * fwd.z);
        look = level < 0.5f ? (0, 0) : (fwd.x / level, fwd.z / level);
        if (Dirty)
        {
            Dirty = false;
            Build(true);
            Hd?.Refresh();
        }
        Hd ??= new HdView(w, g.Level == Game.Cemetery);
        Hd.Prepare(g, cam, Time.time);
        foreach (var b in Seen(cam))
            for (int i = 0; i < b.Pics.Length; i++)
            {
                int pic = b.Pics[i];
                Graphics.DrawMesh(
                    b.Mesh,
                    Matrix4x4.identity,
                    pic == Sky ? global::Hd.Sky : global::Hd.Mat(pic, false),
                    0,
                    cam,
                    i,
                    null,
                    false,
                    false
                );
            }
        var face = Quaternion.Euler(0, yaw, 0);
        foreach (var s in w.Sprites)
        {
            if (s.Dead || (s.Stat == Stat.Effect && s.Cool > 0) || Game.Buried(s) || Hidden(s, cam.transform.position))
                continue;
            int pic = BuildData.Anim(s.Pic, clock);
            var t = BuildData.Tiles[pic];
            bool flat = (s.Cstat & 48) == 32,
                wall = (s.Cstat & 48) == 16,
                water = pic >= T.WATER && pic <= T.WATERS3;
            float z = s.Rep / 4f * World.Scale,
                sx = t.W * z * ((s.Cstat & 4) != 0 ? -1 : 1),
                sy = t.H * z,
                x = s.X,
                y = s.Y,
                h = s.Z;
            // entre dos movimientos, sin tirones
            if (s.Seen && Mathf.Abs(s.X - s.OldX) + Mathf.Abs(s.Y - s.OldY) < 400)
            {
                x = Mathf.Lerp(s.OldX, x, ahead);
                y = Mathf.Lerp(s.OldY, y, ahead);
                h = Mathf.Lerp(s.OldZ, h, ahead);
            }
            var pos = World.Pos(x, y, h);
            if (Decor3D.IsBody(s))
            {
                Decor3D.DrawBody(s, cam, pos, z, ahead, Hd, quad, w.Sectors[s.Sect].Depth > 0);
                continue;
            }
            Quaternion rot;
            if (flat)
            {
                rot = Quaternion.Euler(90, 0, 0);
                pos -= rot * new Vector3(0, sy / 2, 0);
                if (!water)
                    pos.y += 0.006f;
            }
            else if (wall)
                rot = Quaternion.Euler(0, s.Ang * 360 / 2048 - 90, 0);
            else
                rot = face;
            if (s.Stat == Stat.Enemy && s.State == Game.ERise) // forcejea para salir
                rot *= Quaternion.Euler(0, 0, 5 * Mathf.Sin((s.Timer + ahead) * 0.23f));
            if (!flat && !wall && s.Stat == Stat.Effect)
                Forward(cam, s, pic, x, y, ref pos, ref sx, ref sy);
            mpb.SetFloat(IdExtra, s.Shade);
            mpb.SetFloat(IdPlane, flat || wall ? 1 : 0);
            mpb.SetVector(IdPivot, flat || wall ? new Vector3(pos.x, -999, pos.z) : pos);
            if (flat || water || !(Decor3D.DrawLord(g, s, cam, pos, z) || Decor3D.Draw(s, pic, cam, pos, z, face, quad)))
                Graphics.DrawMesh(
                    quad,
                    Matrix4x4.TRS(pos, rot, new Vector3(sx, sy, 1)),
                    global::Hd.Mat(pic, (s.Cstat & 2) != 0),
                    0,
                    cam,
                    0,
                    mpb,
                    false,
                    false
                );
            if (!flat && !wall && s.Stat != Stat.Effect && pic != T.ROCKET && !(pic >= T.TORCH && pic <= T.TORCH3))
                Hd.Shadows(cam, quad, s, pos, pic, sx, sy);
        }
        Hd.Sparks(g, cam, Time.time);
    }

    /// <summary>
    /// Acerca un efecto a la cámara y lo encoge en la misma proporción: se ve igual, pero la pared y el techo no lo cortan.
    /// </summary>
    void Forward(Camera cam, Spr s, int pic, float x, float y, ref Vector3 pos, ref float sx, ref float sy)
    {
        bool explo = pic >= T.EXPLO0 && pic <= T.EXPLO5;
        if (explo && s.Sect >= 0 && s.Sect < w.Sectors.Length && !w.Sectors[s.Sect].Sky)
            pos.y = Mathf.Min(pos.y, World.Pos(x, y, w.Sectors[s.Sect].Ceil).y - sy * 0.75f);
        var eye = cam.transform.position;
        float k = Mathf.Max(
            0.5f,
            1
                - (
                    explo ? 1.2f
                    : s.Type == 1 ? 0.8f
                    : 0.25f
                ) / Mathf.Max(0.1f, (pos - eye).magnitude)
        );
        pos = eye + (pos - eye) * k;
        sx *= k;
        sy *= k;
    }
}

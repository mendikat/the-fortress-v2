namespace Forge;

/// <summary>
/// Portada en 3D: el castillo sobre un otero, prados verdes, un camino, árboles y montañas al fondo.
/// Trazado de rayos por campos de distancia (SDF), renderizado al doble y reducido a 320x200.
/// </summary>
public static class Title3D
{
    readonly record struct V(double X, double Y, double Z)
    {
        public static V operator +(V a, V b) => new(a.X + b.X, a.Y + b.Y, a.Z + b.Z);

        public static V operator -(V a, V b) => new(a.X - b.X, a.Y - b.Y, a.Z - b.Z);

        public static V operator *(V a, double k) => new(a.X * k, a.Y * k, a.Z * k);

        public double Len => Math.Sqrt(X * X + Y * Y + Z * Z);
        public V Norm => this * (1 / Len);

        public double Dot(V b) => X * b.X + Y * b.Y + Z * b.Z;

        public V Cross(V b) => new(Y * b.Z - Z * b.Y, Z * b.X - X * b.Z, X * b.Y - Y * b.X);
    }

    const int M_GRASS = 0,
        M_STONE = 1,
        M_ROOF = 2,
        M_TREE = 3,
        M_DOOR = 4,
        M_KEEP = 5;
    static readonly V Castle = new(0, 0, 90);

    // ------------------------------------------------------------------ terreno
    static double Fbm(double x, double z, int oct, int seed)
    {
        double s = 0,
            a = 0.5,
            f = 1;
        for (int i = 0; i < oct; i++)
        {
            s += a * Smooth(x * f, z * f, seed + i);
            a *= 0.5;
            f *= 2.03;
        }
        return s;
    }

    static double Smooth(double x, double z, int seed)
    {
        int ix = (int)Math.Floor(x),
            iz = (int)Math.Floor(z);
        double fx = x - ix,
            fz = z - iz;
        fx = fx * fx * (3 - 2 * fx);
        fz = fz * fz * (3 - 2 * fz);
        double H(int a, int b) => Noise.Rand(a, b, seed) * 2 - 1;
        double a0 = H(ix, iz) + (H(ix + 1, iz) - H(ix, iz)) * fx;
        double a1 = H(ix, iz + 1) + (H(ix + 1, iz + 1) - H(ix, iz + 1)) * fx;
        return a0 + (a1 - a0) * fz;
    }

    static double SmoothStep(double a, double b, double x)
    {
        double t = Math.Clamp((x - a) / (b - a), 0, 1);
        return t * t * (3 - 2 * t);
    }

    static double PathX(double z) => Math.Sin(z * 0.045) * 6 + (z - 90) * -0.05;

    static double Ground(double x, double z)
    {
        double hills = Fbm(x * 0.012, z * 0.012, 4, 300) * 14 + Fbm(x * 0.05, z * 0.05, 2, 310) * 1.5;
        double dc = Math.Sqrt((x - Castle.X) * (x - Castle.X) + (z - Castle.Z) * (z - Castle.Z));
        double mound = 7 * (1 - SmoothStep(26, 60, dc)); // el otero del castillo
        double h = hills * SmoothStep(30, 90, dc) + mound;
        if (dc < 30)
            h = 7 + hills * 0.0; // explanada
        // el camino hunde un poco la hierba
        double dp = Math.Abs(x - PathX(z));
        if (z < Castle.Z - 20)
            h -= 0.25 * (1 - SmoothStep(1.5, 3, dp));
        // montañas al fondo
        double mz = SmoothStep(430, 640, z);
        if (mz > 0)
        {
            double ridge = 1 - Math.Abs(Fbm(x * 0.006, z * 0.006, 5, 400));
            ridge = ridge * ridge;
            h += mz * (ridge * 230 + Fbm(x * 0.002, 0, 2, 420) * 90 + 20);
        }
        return h;
    }

    // ------------------------------------------------------------------ el castillo
    static double Box(V p, V b)
    {
        var q = new V(Math.Abs(p.X) - b.X, Math.Abs(p.Y) - b.Y, Math.Abs(p.Z) - b.Z);
        var o = new V(Math.Max(q.X, 0), Math.Max(q.Y, 0), Math.Max(q.Z, 0));
        return o.Len + Math.Min(Math.Max(q.X, Math.Max(q.Y, q.Z)), 0);
    }

    static double Cyl(V p, double r, double y0, double y1)
    {
        double d = Math.Sqrt(p.X * p.X + p.Z * p.Z) - r,
            h = Math.Max(y0 - p.Y, p.Y - y1);
        return Math.Min(Math.Max(d, h), 0) + new V(Math.Max(d, 0), Math.Max(h, 0), 0).Len;
    }

    static double Cone(V p, double r, double y0, double y1) // de radio r en y0 a punta en y1
    {
        double t = Math.Clamp((p.Y - y0) / (y1 - y0), 0, 1);
        double rr = r * (1 - t);
        double d = Math.Sqrt(p.X * p.X + p.Z * p.Z) - rr;
        double k = (y1 - y0) / Math.Sqrt((y1 - y0) * (y1 - y0) + r * r);
        return Math.Max(d * k, Math.Max(y0 - p.Y, p.Y - y1));
    }

    static double Mod(double x, double m) => x - m * Math.Floor(x / m);

    // muro con almenas a lo largo de x (alongX) o de z
    static double Wall(V p, V c, V half, bool alongX)
    {
        var q = p - c;
        double d = Box(q, half);
        double top = half.Y;
        double u = alongX ? q.X : q.Z;
        double slot = Box(new V(Mod(u, 2.4) - 1.2, q.Y - top, 0), new V(0.55, 1.0, 99));
        return Math.Max(d, -slot);
    }

    static (double d, int m) Scene(V p)
    {
        var c = p - Castle;
        double baseY = 7;
        var q = new V(c.X, c.Y - baseY, c.Z);
        double d = 1e9;
        int m = M_GRASS;
        void U(double dd, int mm)
        {
            if (dd < d)
            {
                d = dd;
                m = mm;
            }
        }

        if (Math.Abs(c.X) < 40 && Math.Abs(c.Z) < 40 && c.Y < 50)
        {
            // muralla
            U(Wall(q, new V(0, 6, -20), new V(20, 6, 1.2), true), M_STONE);
            U(Wall(q, new V(0, 6, 20), new V(20, 6, 1.2), true), M_STONE);
            U(Wall(q, new V(-20, 6, 0), new V(1.2, 6, 20), false), M_STONE);
            U(Wall(q, new V(20, 6, 0), new V(1.2, 6, 20), false), M_STONE);
            // torres de esquina con tejado cónico
            foreach (var (tx, tz) in new[] { (-20.0, -20.0), (20.0, -20.0), (-20.0, 20.0), (20.0, 20.0) })
            {
                var t = q - new V(tx, 0, tz);
                U(Cyl(t, 3.8, -2, 17), M_STONE);
                U(Cyl(t, 4.3, 15.5, 17.2), M_STONE);
                U(Cone(t, 4.8, 17.2, 26), M_ROOF);
            }
            // torre del homenaje
            var k = q - new V(0, 0, 4);
            double keep = Box(k - new V(0, 13, 0), new V(7.5, 13, 7.5));
            double slotA = Box(new V(Mod(k.X, 2.4) - 1.2, k.Y - 26, k.Z), new V(0.55, 1.0, 99));
            double slotB = Box(new V(k.X, k.Y - 26, Mod(k.Z, 2.4) - 1.2), new V(99, 1.0, 0.55));
            keep = Math.Max(keep, -Box(k - new V(0, 26.5, 0), new V(6.3, 1.5, 6.3)));
            keep = Math.Max(keep, -Math.Min(slotA, slotB));
            U(keep, M_KEEP);
            var tt = k - new V(5.5, 0, -5.5); // torreón de la esquina
            U(Cyl(tt, 2.2, 24, 31), M_STONE);
            U(Cone(tt, 2.8, 31, 37), M_ROOF);
            // puerta fortificada
            var g = q - new V(0, 0, -21);
            double gate = Wall(q, new V(0, 8, -21), new V(5, 8, 2.6), true);
            double arch = Math.Min(
                Box(g - new V(0, 1.5, -1.5), new V(1.9, 3.1, 3)),
                Math.Max(Math.Sqrt(g.X * g.X + (g.Y - 4.6) * (g.Y - 4.6)) - 1.9, Math.Abs(g.Z + 1.5) - 3)
            );
            U(Math.Max(gate, -arch), M_STONE);
            U(Box(g - new V(0, 2.5, -1.0), new V(1.9, 3.5, 0.1)), M_DOOR);
        }
        // árboles: copas esféricas repartidas en celdas
        if (p.Z < 400 && p.Y < 40)
        {
            double cell = 14;
            int ix = (int)Math.Floor(p.X / cell),
                iz = (int)Math.Floor(p.Z / cell);
            for (int dz = -1; dz <= 1; dz++)
            for (int dx = -1; dx <= 1; dx++)
            {
                int cx = ix + dx,
                    cz = iz + dz;
                if (Noise.Rand(cx, cz, 77) < 0.62)
                    continue;
                double tx = (cx + 0.2 + Noise.Rand(cx, cz, 78) * 0.6) * cell,
                    tz = (cz + 0.2 + Noise.Rand(cx, cz, 79) * 0.6) * cell;
                if (Math.Abs(tx - PathX(tz)) < 5)
                    continue;
                double dcx = tx - Castle.X,
                    dcz = tz - Castle.Z;
                if (dcx * dcx + dcz * dcz < 45 * 45)
                    continue;
                if (tz < 50)
                    continue;
                double r = 2.2 + Noise.Rand(cx, cz, 80) * 1.8;
                double gy = Ground(tx, tz);
                var tp = p - new V(tx, gy + r * 1.3 + 1, tz);
                U(new V(tp.X, tp.Y * 0.8, tp.Z).Len - r, M_TREE);
                U(Cyl(p - new V(tx, 0, tz), 0.35, gy - 1, gy + r), M_TREE + 10); // tronco
            }
        }
        return (d, m);
    }

    // ------------------------------------------------------------------ trazado
    static (double t, int m) March(V ro, V rd, double tmax)
    {
        double t = 0.5;
        for (int i = 0; i < 400 && t < tmax; i++)
        {
            var p = ro + rd * t;
            double hg = p.Y - Ground(p.X, p.Z);
            var (ds, ms) = Scene(p);
            double step = Math.Min(hg * 0.45, ds);
            if (hg < 0.02 * Math.Max(1, t * 0.01))
                return (t, M_GRASS);
            if (ds < 0.01)
                return (t, ms);
            t += Math.Max(step, 0.01 + t * 0.0015);
        }
        return (-1, -1);
    }

    static double Shadow(V p, V l)
    {
        double res = 1,
            t = 0.3;
        for (int i = 0; i < 64 && t < 120; i++)
        {
            var q = p + l * t;
            double h = Math.Min(Scene(q).d, (q.Y - Ground(q.X, q.Z)) * 0.5);
            if (h < 0.005)
                return 0;
            res = Math.Min(res, 8 * h / t);
            t += Math.Clamp(h, 0.1, 6);
        }
        return Math.Clamp(res, 0, 1);
    }

    static V Normal(V p, int m)
    {
        double e = 0.02;
        if (m == M_GRASS)
        {
            double ee = 0.15;
            double hx = Ground(p.X + ee, p.Z) - Ground(p.X - ee, p.Z),
                hz = Ground(p.X, p.Z + ee) - Ground(p.X, p.Z - ee);
            return new V(-hx, 2 * ee, -hz).Norm;
        }
        double F(V q) => Scene(q).d;
        return new V(
            F(p + new V(e, 0, 0)) - F(p - new V(e, 0, 0)),
            F(p + new V(0, e, 0)) - F(p - new V(0, e, 0)),
            F(p + new V(0, 0, e)) - F(p - new V(0, 0, e))
        ).Norm;
    }

    // ---- noche: luna llena con una nube que la tapa en parte
    static V Moon = new V(0.3, 0.4, 0.86).Norm,
        MoonRt = new V(1, 0, 0),
        MoonUp = new V(0, 1, 0),
        Light = new V(0.6, 0.5, -0.3).Norm;
    const double MoonR = 0.085;

    static double CloudAt(V rd)
    {
        if (rd.Y < 0.01)
            return 0;
        double u = rd.X / (rd.Y + 0.25) * 4,
            v = rd.Z / (rd.Y + 0.25) * 4;
        double c = SmoothStep(0.18, 0.55, Fbm(u * 0.9, v * 0.9, 6, 510) + 0.05) * 0.8; // nubes sueltas
        // el jirón que cruza la luna, alargado y deshilachado
        double a = rd.Dot(MoonRt) / MoonR,
            b = rd.Dot(MoonUp) / MoonR;
        if (rd.Dot(Moon) > 0.9)
        {
            double edge = Fbm(a * 0.9 + 3, b * 1.6, 5, 520) * 0.9;
            double band = 1 - SmoothStep(0.25, 0.95, Math.Abs(b + 0.35 + 0.25 * Math.Sin(a * 0.7)) - edge * 0.6);
            band *= SmoothStep(-7, -3, a) * (1 - SmoothStep(1.2, 4.5, a));
            c = Math.Max(c, band * 0.97);
        }
        return Math.Clamp(c, 0, 1);
    }

    static V Sky(V rd)
    {
        double y = Math.Max(rd.Y, 0);
        var top = new V(4, 5, 10);
        var hor = new V(34, 36, 46);
        var c = hor + (top - hor) * Math.Pow(y, 0.5);
        double md = rd.Dot(Moon);
        // estrellas
        double sx = Math.Atan2(rd.X, rd.Z) * 900,
            sy = Math.Asin(Math.Clamp(rd.Y, -1, 1)) * 900;
        int ix = (int)Math.Floor(sx),
            iy = (int)Math.Floor(sy);
        double st = Noise.Rand(ix, iy, 530);
        if (st > 0.993 && rd.Y > 0.05)
            c = c + new V(140, 145, 160) * ((st - 0.993) / 0.007);
        // la luna: disco con mares y cráteres, y su halo
        double ang = Math.Acos(Math.Clamp(md, -1, 1));
        if (ang < MoonR)
        {
            double a = rd.Dot(MoonRt) / MoonR,
                b = rd.Dot(MoonUp) / MoonR;
            double mare = Fbm(a * 1.6 + 7, b * 1.6 + 2, 5, 540);
            double crater = Math.Pow(Math.Abs(Fbm(a * 4, b * 4, 3, 550)), 0.5);
            double limb = Math.Sqrt(Math.Max(0, 1 - (ang / MoonR) * (ang / MoonR)));
            var mc = new V(236, 234, 222) * (0.78 + 0.22 * limb) * (1 - 0.28 * SmoothStep(0.0, 0.35, mare)) * (0.92 + 0.08 * crater);
            double rim = SmoothStep(MoonR, MoonR * 0.93, ang);
            c = c + (mc - c) * rim;
        }
        c = c + new V(60, 62, 70) * Math.Pow(Math.Max(md, 0), 700) + new V(26, 27, 32) * Math.Pow(Math.Max(md, 0), 30);
        // nubes delante: oscuras, con el borde plateado junto a la luna
        double cl = CloudAt(rd);
        if (cl > 0)
        {
            double glow = Math.Pow(Math.Max(md, 0), 220);
            var cc =
                new V(20, 21, 27)
                + new V(150, 156, 175) * (glow * (1 - cl) * 1.6 + glow * 0.18)
                + new V(30, 31, 38) * Math.Pow(Math.Max(md, 0), 12) * 0.6;
            c = c + (cc - c) * cl;
        }
        return c;
    }

    static V Shade(V ro, V rd)
    {
        var (t, m) = March(ro, rd, 1600);
        if (t < 0)
            return Sky(rd);
        var p = ro + rd * t;
        var n = Normal(p, m);
        V alb;
        switch (m)
        {
            case M_GRASS:
            {
                double dp = Math.Abs(p.X - PathX(p.Z));
                double gv = Fbm(p.X * 0.08, p.Z * 0.08, 3, 600);
                alb = new V(52, 70, 40) + new V(16, 14, 4) * gv + new V(14, 10, 2) * Fbm(p.X * 0.01, p.Z * 0.01, 2, 610);
                if (p.Z < Castle.Z - 20 && dp < 1.8)
                    alb = new V(96, 88, 76) + new V(14, 14, 14) * gv;
                if (p.Y > 60) // roca y nieve de las montañas
                {
                    var rock = new V(110, 112, 120) + new V(25, 25, 25) * gv;
                    alb = alb + (rock - alb) * SmoothStep(40, 90, p.Y + gv * 20);
                    double snow = SmoothStep(130, 165, p.Y + gv * 30) * SmoothStep(0.45, 0.75, n.Y);
                    alb = alb + (new V(245, 248, 255) - alb) * snow;
                }
                break;
            }
            case M_ROOF:
                alb = new V(62, 62, 72) * (0.85 + 0.15 * Math.Sin(p.Y * 6));
                break;
            case M_TREE:
                alb = new V(26, 40, 28) * (0.8 + 0.4 * Fbm(p.X * 0.6, p.Y * 0.6 + p.Z * 0.6, 2, 700));
                break;
            case M_TREE + 10:
                alb = new V(80, 55, 35);
                break;
            case M_DOOR:
                return new V(150, 80, 30) * (0.6 + 0.4 * Fbm(p.X * 3, p.Y * 3, 2, 560)); // luz del patio por la puerta
            default:
            {
                // sillares: juntas por hiladas, en tresbolillo
                double row = Math.Floor(p.Y / 0.9);
                double u = (Math.Abs(n.X) > Math.Abs(n.Z) ? p.Z : p.X) + row * 0.75;
                double mortar = (Mod(p.Y, 0.9) < 0.08 || Mod(u, 1.6) < 0.08) ? 0.7 : 1;
                double vary = 0.9 + 0.2 * Noise.Rand((int)Math.Floor(u / 1.6), (int)row, 800);
                alb = new V(150, 146, 140) * (mortar * vary * (0.8 + 0.25 * Fbm(p.X * 0.5 + p.Z * 0.5, p.Y * 0.5, 3, 570)));
                // saeteras encendidas en las torres de las esquinas
                if (m == M_STONE)
                {
                    var cq = p - Castle;
                    foreach (var (tx, tz) in new[] { (-20.0, -20.0), (20.0, -20.0), (-20.0, 20.0), (20.0, 20.0) })
                    {
                        double dx = cq.X - tx,
                            dz = cq.Z - tz,
                            rr = Math.Sqrt(dx * dx + dz * dz);
                        if (rr > 4.1)
                            continue;
                        double an = Math.Atan2(dx, dz) * 4 / Math.PI,
                            hy = cq.Y - 7;
                        int cell = (int)Math.Floor(an + 0.5),
                            floor = (int)Math.Floor(hy / 5);
                        if (
                            Math.Abs(an - cell) < 0.09
                            && Mod(hy, 5) is > 1.6 and < 3.2
                            && hy > 3
                            && hy < 15
                            && Noise.Rand(cell + (int)tx, floor + (int)tz, 590) < 0.45
                        )
                            return new V(255, 160, 70);
                    }
                }
                // ventanas oscuras en la torre del homenaje
                if (m == M_KEEP)
                {
                    var k = p - Castle - new V(0, 7, 4);
                    double a = Math.Abs(n.X) > Math.Abs(n.Z) ? k.Z : k.X;
                    if ((Mod(k.Y, 7) is > 3 and < 5.2) && Math.Abs(Mod(a + 1.75, 3.5) - 1.75) < 0.45 && k.Y > 6 && k.Y < 24)
                        return Noise.Rand((int)Math.Floor((a + 1.75) / 3.5), (int)Math.Floor(k.Y / 7), 580) < 0.6
                            ? new V(255, 170, 80)
                            : new V(12, 10, 14); // ventanas encendidas
                }
                break;
            }
        }
        double dif = Math.Max(n.Dot(Light), 0);
        double sh = dif > 0 ? Shadow(p + n * 0.05, Light) : 0;
        double amb = 0.07 + 0.05 * n.Y;
        var lit = new V(0.5, 0.56, 0.74) * (dif * sh) + new V(0.05, 0.06, 0.09) * Math.Max(-n.Dot(rd), 0);
        var col = new V(alb.X * (amb * 0.8 + lit.X), alb.Y * (amb * 0.9 + lit.Y), alb.Z * (amb * 1.3 + lit.Z));
        // bruma nocturna: con la distancia y a ras de suelo
        double fog = 1 - Math.Exp(-t * 0.0028);
        fog = Math.Max(fog, 0.55 * Math.Exp(-Math.Max(p.Y - 1, 0) / 5) * SmoothStep(20, 140, t));
        var haze = new V(30, 32, 42);
        return col + (haze - col) * fog;
    }

    public static Img Render(int w = 320, int h = 200, int ss = 2)
    {
        int W = w * ss,
            H = h * ss;
        var buf = new V[W * H];
        var ro = new V(-14, 13, 6);
        var ta = new V(0, 30, 90);
        var fw = (ta - ro).Norm;
        var rt = new V(0, 1, 0).Cross(fw).Norm;
        var up = fw.Cross(rt);
        Moon = (fw + rt * 0.5 + up * 0.36).Norm;
        MoonRt = new V(0, 1, 0).Cross(Moon).Norm;
        MoonUp = Moon.Cross(MoonRt);
        Light = new V(Moon.X * 1.2 + 0.2, Moon.Y, -0.35).Norm;
        double fov = 1.05;
        Parallel.For(0, H, y =>
        {
            for (int x = 0; x < W; x++)
            {
                double u = (x + 0.5 - W / 2.0) / (H / 2.0) * 0.5 * fov,
                    v = -(y + 0.5 - H / 2.0) / (H / 2.0) * 0.5 * fov;
                var rd = (fw + rt * u + up * v).Norm;
                buf[y * W + x] = Shade(ro, rd);
            }
        });
        var img = new Img(w, h);
        for (int y = 0; y < h; y++)
        for (int x = 0; x < w; x++)
        {
            V s = new(0, 0, 0);
            for (int j = 0; j < ss; j++)
            for (int i = 0; i < ss; i++)
                s = s + buf[(y * ss + j) * W + x * ss + i];
            s = s * (1.0 / (ss * ss));
            img.Set(x, y, Math.Clamp(s.X, 0, 255), Math.Clamp(s.Y, 0, 255), Math.Clamp(s.Z, 0, 255));
        }
        return img;
    }
}

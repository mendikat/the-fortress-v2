namespace Forge;

/// <summary>Armas, munición y objetos: las teselas que van en orden (el juego las indexa por arma).</summary>
public static class Arsenal
{
    public static readonly string[] Weapons = { "XBOW", "PISTOL", "SHOT", "SHOT2", "MG", "BAZ", "TNT", "TESLA", "KNIFE" };

    public static void Build(Art art, string outDir)
    {
        // vistas en primera persona: reposo y disparo de cada arma, recortadas juntas
        var cams = new V3[]
        {
            new(0, -0.07, 0.3),
            new(-0.06, -0.055, 0.12),
            new(-0.09, -0.045, 0.12),
            new(-0.09, -0.045, 0.12),
            new(-0.09, -0.045, 0.12),
            new(-0.06, 0.02, 0.1),
            new(-0.02, -0.07, 0.08),
            new(-0.09, -0.045, 0.12),
            new(0, -0.05, 0.08),
        };
        var pitches = new double[] { 3, 8, 8, 8, 8, 7, 4, 8, 4 };
        var zooms = new double[] { 1, 1, 1, 1, 1, 1, 1, 1, 1 };
        var yaws = new double[] { 0, 22, 22, 22, 22, 18, 0, 22, 0 };
        var views = new (Sdf idle, Sdf fire)[]
        {
            (Weapons3D.Crossbow(true), Weapons3D.Crossbow(false)),
            (Weapons3D.Pistol(false), Weapons3D.Pistol(true)),
            (Weapons3D.ShotgunView(false, false), Weapons3D.ShotgunView(false, true)),
            (Weapons3D.ShotgunView(true, false), Weapons3D.ShotgunView(true, true)),
            (Weapons3D.MachineGunView(false), Weapons3D.MachineGunView(true)),
            (Weapons3D.BazookaView(false), Weapons3D.BazookaView(true)),
            (Weapons3D.TntView(false), Weapons3D.TntView(true)),
            (Weapons3D.TeslaView(false), Weapons3D.TeslaView(true)),
            (Weapons3D.KnifeView(false), Weapons3D.KnifeView(true)),
        };
        int rows = (views.Length + 1) / 2;
        var preview = new byte[640 * 168 * rows];
        for (int w = 0; w < views.Length; w++)
        {
            var a = Weapons3D.RenderView(views[w].idle, cams[w], pitches[w], zooms[w], yaws[w]);
            var b = Weapons3D.RenderView(views[w].fire, cams[w], pitches[w], zooms[w], yaws[w]);
            var (imgs, x0, y0) = Weapons3D.Crop(a, b);
            art.Add("WV_" + Weapons[w], imgs[0], dither: 3);
            art.Add("WV_" + Weapons[w] + "_F", imgs[1], dither: 3);
            art.Define($"WVX{w + 1}", x0);
            art.Define($"WVY{w + 1}", y0);
            if (Weapons[w] == "TESLA") // dónde queda en pantalla la punta de los electrodos (de ahí sale la descarga)
            {
                var (mx, my) = Weapons3D.Project(new V3(0.075, -0.124, 0.97), cams[w], pitches[w], zooms[w], yaws[w]);
                art.Define("TESLAMX", (int)Math.Round(mx));
                art.Define("TESLAMY", (int)Math.Round(my));
            }
            // hoja de revisión: el arma sobre un fondo gris con la mira
            var bg = new Img(320, 168);
            bg.Fill(70, 70, 76);
            for (int k = -4; k <= 4; k++)
            {
                bg.Set(160 + k, 84, 255, 255, 255);
                bg.Set(160, 84 + k, 255, 255, 255);
            }
            bg.Draw(imgs[0], x0, y0);
            var q = bg.Quantize(3);
            int px = (w % 2) * 320,
                py = (w / 2) * 168;
            for (int y = 0; y < 168; y++)
                Array.Copy(q, y * 320, preview, (py + y) * 640 + px, 320);
        }
        Png.Save(Path.Combine(outDir, "armas.png"), 640, 168 * rows, preview);

        // las armas en el suelo
        art.Add("PK_XBOW", Weapons3D.RenderObject(Weapons3D.Pickup(1), new V3(0, -0.2, 0.65), 0.42, 60, 25), dither: 3);
        art.Add("PK_PISTOL", Weapons3D.RenderObject(Weapons3D.Pickup(2), new V3(0.085, -0.17, 0.36), 0.14, 70, 25), dither: 3);
        art.Add("PK_SHOT", Weapons3D.RenderObject(Weapons3D.Pickup(3), new V3(0, -0.06, 0.55), 0.56, 70, 25), dither: 3);
        art.Add("PK_SHOT2", Weapons3D.RenderObject(Weapons3D.Pickup(4), new V3(0, -0.06, 0.55), 0.56, 70, 25), dither: 3);
        art.Add("PK_MG", Weapons3D.RenderObject(Weapons3D.Pickup(5), new V3(0, -0.05, 0.5), 0.5, 70, 25), dither: 3);
        art.Add("PK_BAZ", Weapons3D.RenderObject(Weapons3D.Pickup(6), new V3(0, 0, 0.58), 0.6, 70, 25), dither: 3);
        art.Add("PK_TNT", Weapons3D.RenderObject(Weapons3D.Pickup(7), new V3(0, 0, 0.5), 0.14, 30, 15), dither: 3);
        art.Add("PK_TESLA", Weapons3D.RenderObject(Weapons3D.Pickup(8), new V3(0, -0.01, 0.55), 0.56, 70, 25), dither: 3);
        // munición: virotes, balas, cartuchos, cohetes, dinamita
        art.Add("AMMO_BOLTS", Weapons3D.RenderObject(Weapons3D.AmmoBox(0), new V3(0, 0.01, 0.2), 0.24, 70, 30), dither: 3);
        art.Add("AMMO_BULLETS", Weapons3D.RenderObject(Weapons3D.AmmoBox(1), new V3(0, 0.07, 0), 0.14, 30, 25), dither: 3);
        art.Add("AMMO_SHELLS", Weapons3D.RenderObject(Weapons3D.AmmoBox(2), new V3(0, 0.07, 0), 0.14, 30, 25), dither: 3);
        art.Add("AMMO_ROCKETS", Weapons3D.RenderObject(Weapons3D.AmmoBox(3), new V3(0, 0.04, 0), 0.26, 70, 25), dither: 3);
        art.Add("AMMO_TNT", Weapons3D.RenderObject(Weapons3D.AmmoBox(4), new V3(0, 0.1, 0), 0.17, 30, 25), dither: 3);
        art.Add("AMMO_CELLS", Weapons3D.RenderObject(Weapons3D.AmmoBox(5), new V3(0, 0.09, 0), 0.11, 30, 20), dither: 3);
        // objetos
        art.Add("MEDKIT", Weapons3D.RenderObject(Weapons3D.Medkit(), new V3(0, 0.07, 0), 0.15, 25, 20), dither: 3);
        art.Add("SHIELD", Weapons3D.RenderObject(Weapons3D.Shield(), new V3(0, 0.25, 0), 0.24, 15, 5), dither: 3);
        art.Add("DOUBLER", Doubler(), dither: 2);
        art.Add("CROSSHAIR", Crosshair(), dither: 0);
        for (int f = 0; f < 6; f++)
            art.Add("EXPLO" + f, Explosion(f), dither: 2);
        for (int f = 0; f < 4; f++)
            art.Add("ZAP" + f, Zap(f), dither: 0);
        art.Add("ROCKET", Flame(), dither: 2);
        art.Add("TNTFLY", Weapons3D.RenderObject(Weapons3D.Pickup(7), new V3(0, 0, 0.5), 0.14, 30, 15, 60), dither: 3);
    }

    static Img Crosshair()
    {
        var img = new Img(11, 11, false);
        void P(int x, int y, double v)
        {
            img.Set(x, y, v, v, v);
        }
        for (int k = 2; k <= 4; k++)
            foreach (var (dx, dy) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) })
            {
                int x = 5 + dx * k,
                    y = 5 + dy * k;
                P(x + dy, y + dx, 20);
                P(x - dy, y - dx, 20);
            }
        for (int k = 2; k <= 4; k++)
        {
            P(5 + k, 5, 250);
            P(5 - k, 5, 250);
            P(5, 5 + k, 250);
            P(5, 5 - k, 250);
        }
        P(5, 5, 250);
        return img;
    }

    /// <summary>El doblador: una esfera dorada que brilla con un "x2" grabado.</summary>
    static Img Doubler()
    {
        var img = new Img(28, 32, false);
        img.Ellipse(14, 14, 13, 13, (dx, dy) => (120, 40, 160), 0.5);
        img.Ellipse(14, 14, 10, 10, (dx, dy) =>
        {
            double l = 0.6 + 0.5 * Math.Clamp(1 - (dx * 0.6 + dy * 0.8 + 0.6) * 0.6, 0, 1.3);
            return (230 * l, 180 * l, 60 * l);
        });
        img.Ellipse(10, 10, 3, 2, (a, b) => (255, 250, 220), 0.8);
        // x2
        img.Line(8, 12, 12, 18, 90, 30, 10, 1.5);
        img.Line(12, 12, 8, 18, 90, 30, 10, 1.5);
        img.Line(15, 12, 19, 12, 90, 30, 10, 1.5);
        img.Line(19, 12, 19, 15, 90, 30, 10, 1.5);
        img.Line(19, 15, 15, 18, 90, 30, 10, 1.5);
        img.Line(15, 18, 20, 18, 90, 30, 10, 1.5);
        img.Rect(10, 27, 18, 31, 70, 60, 50); // peana
        return img;
    }

    static Img Explosion(int f)
    {
        var img = new Img(64, 64, false);
        double r = 8 + f * 5;
        for (int k = 0; k < 14; k++)
        {
            double a = k * 2.39 + f * 0.3,
                d = r * (0.3 + 0.5 * Noise.Rand(k, f, 5));
            double rr = r * (0.35 + 0.3 * Noise.Rand(k, f, 6));
            double heat = 1 - f / 6.0;
            (double, double, double) c =
                f < 2 ? (255, 240, 160)
                : f < 4 ? (255, 150, 40)
                : (110, 90, 80);
            img.Ellipse(
                32 + Math.Cos(a) * d,
                34 + Math.Sin(a) * d * 0.8,
                rr,
                rr,
                (dx, dy) => (c.Item1 * (0.7 + 0.3 * heat), c.Item2 * (0.6 + 0.4 * heat), c.Item3),
                f < 4 ? 1 : 0.8
            );
        }
        if (f < 4)
            img.Ellipse(32, 34, r * 0.45, r * 0.4, (a, b) => (255, 250, 210));
        return img;
    }

    /// <summary>Chispazo del tesla: rayos quebrados azules que salen del punto del impacto y se apagan.</summary>
    static Img Zap(int f)
    {
        var img = new Img(40, 40, false);
        var rng = new Random(77 + f);
        double fade = 1 - f * 0.22;
        img.Ellipse(20, 20, 6 - f, 6 - f, (dx, dy) => (110 * fade, 150 * fade, 236 * fade), 0.7);
        for (int k = 0; k < 6 - f; k++)
        {
            double a = rng.NextDouble() * Math.PI * 2,
                x = 20,
                y = 20,
                r = 0;
            while (r < 16 - f * 2)
            {
                double nx = x + Math.Cos(a) * 3 + rng.NextDouble() * 3 - 1.5,
                    ny = y + Math.Sin(a) * 3 + rng.NextDouble() * 3 - 1.5;
                img.Line(x, y, nx, ny, 110 * fade, 150 * fade, 236 * fade, 2);
                img.Line(x, y, nx, ny, 236 * fade, 236 * fade, 236 * fade, 1);
                x = nx;
                y = ny;
                r += 3;
                a += rng.NextDouble() - 0.5;
            }
        }
        if (f < 2)
            img.Ellipse(20, 20, 3, 3, (dx, dy) => (236, 236, 236));
        return img;
    }

    static Img Flame()
    {
        var img = new Img(16, 16, false);
        img.Ellipse(8, 8, 7, 7, (dx, dy) => (255, 140, 30), 0.8);
        img.Ellipse(8, 8, 4, 4, (dx, dy) => (255, 245, 190));
        return img;
    }
}

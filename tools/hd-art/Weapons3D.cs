namespace Forge;

/// <summary>Vector 3D para los modelos (metros; x derecha, y arriba, z adelante).</summary>
public readonly record struct V3(double X, double Y, double Z)
{
    public static V3 operator +(V3 a, V3 b) => new(a.X + b.X, a.Y + b.Y, a.Z + b.Z);

    public static V3 operator -(V3 a, V3 b) => new(a.X - b.X, a.Y - b.Y, a.Z - b.Z);

    public static V3 operator *(V3 a, double k) => new(a.X * k, a.Y * k, a.Z * k);

    public double Len => Math.Sqrt(X * X + Y * Y + Z * Z);
    public V3 Norm => this * (1 / Len);

    public double Dot(V3 b) => X * b.X + Y * b.Y + Z * b.Z;

    public V3 Cross(V3 b) => new(Y * b.Z - Z * b.Y, Z * b.X - X * b.Z, X * b.Y - Y * b.X);
}

/// <summary>Escena por campos de distancia: se van añadiendo piezas con su material.</summary>
public sealed class Sdf
{
    public const int Wood = 0,
        DarkWood = 1,
        Steel = 2,
        DarkSteel = 3,
        Brass = 4,
        Glove = 5,
        Sleeve = 6,
        Olive = 7,
        Red = 8,
        String = 9,
        Flash = 10,
        Fletch = 11,
        White = 12,
        Black = 13,
        Paper = 14,
        Gold = 15,
        Blue = 16,
        Copper = 17,
        Spark = 18;

    readonly List<(Func<V3, double> f, int m)> parts = new();
    public bool Hands = true;

    public void Add(Func<V3, double> f, int m) => parts.Add((f, m));

    public void Box(V3 c, V3 half, int m) => Add(p => BoxD(p - c, half), m);

    public void RBox(V3 c, V3 half, double r, int m) => Add(p => BoxD(p - c, half - new V3(r, r, r)) - r, m);

    public void Capsule(V3 a, V3 b, double r, int m) => Add(p => CapD(p, a, b) - r, m);

    public void Ellipsoid(V3 c, V3 r, int m) =>
        Add(
            p =>
            {
                var q = p - c;
                double k0 = new V3(q.X / r.X, q.Y / r.Y, q.Z / r.Z).Len;
                double k1 = new V3(q.X / (r.X * r.X), q.Y / (r.Y * r.Y), q.Z / (r.Z * r.Z)).Len;
                return k1 < 1e-9 ? -Math.Min(r.X, Math.Min(r.Y, r.Z)) : k0 * (k0 - 1) / k1;
            },
            m
        );

    /// <summary>Un aro de canto (el guardamonte), en el plano del cañón.</summary>
    public void Ring(V3 c, double r, double thick, int m) =>
        Add(
            p =>
            {
                var q = p - c;
                double d = Math.Sqrt(q.Y * q.Y + q.Z * q.Z) - r;
                return Math.Sqrt(d * d + q.X * q.X) - thick;
            },
            m
        );

    public void Sphere(V3 c, double r, int m) => Add(p => (p - c).Len - r, m);

    /// <summary>Cilindro hueco (tubo) a lo largo de z.</summary>
    public void Tube(V3 c, double r, double thick, double z0, double z1, int m) =>
        Add(
            p =>
            {
                var q = p - c;
                double d = Math.Abs(Math.Sqrt(q.X * q.X + q.Y * q.Y) - r) - thick;
                double h = Math.Max(z0 - q.Z, q.Z - z1);
                return Math.Max(d, h);
            },
            m
        );

    /// <summary>Mano enguantada que agarra algo en c (palma hacia dentro) y la manga que sale de la vista.</summary>
    public void Hand(V3 c, V3 elbow, double size = 1)
    {
        if (!Hands)
            return;
        Ellipsoid(c, new V3(0.034, 0.042, 0.05) * size, Glove);
        for (int i = 0; i < 4; i++) // nudillos
            Capsule(
                c + new V3(-0.03 * size, 0.02 * size - i * 0.014 * size, 0.01),
                c + new V3(0.02 * size, 0.02 * size - i * 0.014 * size, 0.03 * size),
                0.011 * size,
                Glove
            );
        Capsule(c - new V3(0, 0.01, 0.03), elbow, 0.04 * size, Sleeve);
    }

    public static double BoxD(V3 q, V3 b)
    {
        var d = new V3(Math.Abs(q.X) - b.X, Math.Abs(q.Y) - b.Y, Math.Abs(q.Z) - b.Z);
        return new V3(Math.Max(d.X, 0), Math.Max(d.Y, 0), Math.Max(d.Z, 0)).Len + Math.Min(Math.Max(d.X, Math.Max(d.Y, d.Z)), 0);
    }

    public static double CapD(V3 p, V3 a, V3 b)
    {
        var pa = p - a;
        var ba = b - a;
        double h = Math.Clamp(pa.Dot(ba) / ba.Dot(ba), 0, 1);
        return (pa - ba * h).Len;
    }

    public (double d, int m) Eval(V3 p)
    {
        double d = 1e9;
        int m = -1;
        foreach (var (f, mm) in parts)
        {
            double dd = f(p);
            if (dd < d)
            {
                d = dd;
                m = mm;
            }
        }
        return (d, m);
    }
}

/// <summary>Las armas: vistas en primera persona (paralelas al suelo, hacia la mira) y como objetos en el suelo.</summary>
public static class Weapons3D
{
    public const int ViewW = 320,
        ViewH = 168; // la vista 3D del juego

    // ------------------------------------------------------------------ modelos (en el espacio de la cámara)
    public static Sdf Crossbow(bool loaded, bool hands = true)
    {
        var s = new Sdf { Hands = hands };
        double y = -0.2;
        s.RBox(new V3(0, y, 0.62), new V3(0.026, 0.024, 0.34), 0.008, Sdf.Wood); // tablero
        s.RBox(new V3(0, y - 0.035, 0.30), new V3(0.032, 0.05, 0.11), 0.012, Sdf.DarkWood); // culata
        s.Box(new V3(0, y + 0.026, 0.72), new V3(0.007, 0.003, 0.22), Sdf.DarkSteel); // canal de hierro
        // palas del arco, curvadas hacia atrás en las puntas
        V3 Prod(double t) => new(0.30 * t, y + 0.005, 0.93 - 0.07 * t * t);
        for (int i = 0; i < 10; i++)
        {
            double a = -1 + i * 0.2,
                b = a + 0.2;
            s.Capsule(Prod(a), Prod(b), 0.013 - Math.Abs(a) * 0.004, Sdf.Steel);
        }
        s.RBox(new V3(0, y, 0.93), new V3(0.03, 0.03, 0.03), 0.01, Sdf.DarkSteel); // abrazadera
        s.Capsule(new V3(0, y - 0.02, 0.97), new V3(0, y - 0.07, 1.0), 0.008, Sdf.DarkSteel); // estribo
        // cuerda: tensada hasta la nuez o suelta adelante
        var nut = loaded ? new V3(0, y + 0.03, 0.56) : new V3(0, y + 0.03, 0.9);
        s.Capsule(Prod(-1), nut, 0.0035, Sdf.String);
        s.Capsule(Prod(1), nut, 0.0035, Sdf.String);
        s.RBox(new V3(0, y + 0.03, 0.55), new V3(0.016, 0.01, 0.015), 0.004, Sdf.DarkSteel); // nuez
        if (loaded)
        {
            s.Capsule(new V3(0, y + 0.04, 0.56), new V3(0, y + 0.04, 1.02), 0.006, Sdf.Wood); // virote
            s.Capsule(new V3(0, y + 0.04, 1.02), new V3(0, y + 0.04, 1.06), 0.009, Sdf.Steel);
            s.Box(new V3(0, y + 0.05, 0.6), new V3(0.002, 0.012, 0.03), Sdf.Fletch);
        }
        s.Box(new V3(0, y - 0.04, 0.46), new V3(0.004, 0.02, 0.006), Sdf.DarkSteel); // gatillo
        s.Hand(new V3(0.035, y - 0.05, 0.36), new V3(0.24, -0.55, 0.05));
        s.Hand(new V3(-0.035, y - 0.03, 0.74), new V3(-0.3, -0.5, 0.25), 0.95);
        return s;
    }

    public static Sdf Pistol(bool fire, bool hands = true)
    {
        var s = new Sdf { Hands = hands };
        double x = 0.085,
            y = -0.13;
        s.RBox(new V3(x, y, 0.36), new V3(0.013, 0.016, 0.09), 0.004, Sdf.DarkSteel); // corredera
        s.RBox(new V3(x, y - 0.024, 0.35), new V3(0.012, 0.01, 0.075), 0.003, Sdf.Steel); // armazón
        s.Capsule(new V3(x, y - 0.03, 0.31), new V3(x, y - 0.1, 0.285), 0.015, Sdf.DarkWood); // empuñadura
        s.Box(new V3(x, y + 0.019, 0.44), new V3(0.002, 0.004, 0.004), Sdf.Steel); // punto de mira
        s.Box(new V3(x, y + 0.019, 0.285), new V3(0.008, 0.004, 0.003), Sdf.Steel);
        s.Sphere(new V3(x, y, 0.452), 0.006, Sdf.Black); // boca
        for (int i = 0; i < 6; i++)
            s.Box(new V3(x, y - 0.001, 0.283 + i * 0.0065), new V3(0.0137, 0.0125, 0.0013), Sdf.Black); // estrías de la corredera
        s.RBox(new V3(x - 0.003, y + 0.0152, 0.365), new V3(0.0085, 0.0018, 0.022), 0.001, Sdf.Black); // ventana, con la recámara dentro
        s.Capsule(new V3(x - 0.003, y + 0.0135, 0.35), new V3(x - 0.003, y + 0.0135, 0.38), 0.005, Sdf.Brass);
        s.Box(new V3(x, y - 0.0125, 0.375), new V3(0.0138, 0.0012, 0.07), Sdf.Steel); // el filo entre corredera y armazón
        s.Ring(new V3(x, y - 0.045, 0.335), 0.017, 0.003, Sdf.DarkSteel); // guardamonte
        for (int i = 0; i < 4; i++)
            s.Capsule(
                new V3(x - 0.012, y - 0.05 - i * 0.013, 0.312 - i * 0.004),
                new V3(x + 0.012, y - 0.05 - i * 0.013, 0.312 - i * 0.004),
                0.0055,
                Sdf.DarkWood
            );
        if (fire)
            s.Ellipsoid(new V3(x, y, 0.5), new V3(0.04, 0.04, 0.05), Sdf.Flash);
        s.Hand(new V3(x + 0.004, y - 0.06, 0.29), new V3(0.22, -0.5, 0.0));
        return s;
    }

    static void Shotgun(Sdf s, bool dbl, double x, double y)
    {
        if (dbl)
        {
            s.Capsule(new V3(x - 0.012, y, 0.3), new V3(x - 0.012, y, 1.0), 0.011, Sdf.DarkSteel);
            s.Capsule(new V3(x + 0.012, y, 0.3), new V3(x + 0.012, y, 1.0), 0.011, Sdf.DarkSteel);
            s.Box(new V3(x, y + 0.011, 0.65), new V3(0.004, 0.003, 0.35), Sdf.Steel); // banda
            s.Sphere(new V3(x - 0.012, y, 1.011), 0.007, Sdf.Black);
            s.Sphere(new V3(x + 0.012, y, 1.011), 0.007, Sdf.Black);
        }
        else
        {
            s.Capsule(new V3(x, y, 0.3), new V3(x, y, 1.05), 0.012, Sdf.DarkSteel);
            s.Sphere(new V3(x, y, 1.062), 0.007, Sdf.Black);
        }
        s.Sphere(new V3(x, y + 0.014, dbl ? 0.99 : 1.04), 0.004, Sdf.Brass); // punto de mira
        s.RBox(new V3(x, y - 0.022, 0.56), new V3(dbl ? 0.026 : 0.018, 0.013, 0.13), 0.006, Sdf.Wood); // guardamanos
        s.RBox(new V3(x, y - 0.01, 0.33), new V3(dbl ? 0.03 : 0.022, 0.024, 0.07), 0.006, Sdf.DarkSteel); // báscula
        double hw = dbl ? 0.03 : 0.022;
        foreach (int k in new[] { -1, 1 }) // platinas de latón grabadas, tornillos y martillos
        {
            s.RBox(new V3(x + k * hw, y - 0.01, 0.335), new V3(0.0018, 0.015, 0.046), 0.0015, Sdf.Brass);
            s.Sphere(new V3(x + k * (hw + 0.001), y - 0.004, 0.31), 0.0035, Sdf.Steel);
            s.Sphere(new V3(x + k * (hw + 0.001), y - 0.014, 0.362), 0.0035, Sdf.Steel);
            if (dbl || k > 0)
            {
                double hx = dbl ? x + k * 0.013 : x;
                s.Capsule(new V3(hx, y + 0.012, 0.292), new V3(hx, y + 0.027, 0.281), 0.0042, Sdf.Steel);
                s.Capsule(new V3(hx - 0.004, y + 0.027, 0.281), new V3(hx + 0.004, y + 0.027, 0.281), 0.0035, Sdf.Steel);
            }
        }
        for (int i = 0; i < 7; i++)
            s.Box(new V3(x, y + 0.0143, 0.312 + i * 0.012), new V3(hw * 0.55, 0.0011, 0.0022), Sdf.Black); // estriado de arriba
        s.Ring(new V3(x, y - 0.045, 0.32), 0.02, 0.003, Sdf.DarkSteel);
        s.Tube(new V3(x, y - 0.002, 0), dbl ? 0.027 : 0.0165, 0.0025, 0.69, 0.705, Sdf.Steel); // abrazadera
        s.Capsule(new V3(x, y - 0.03, 0.27), new V3(x + 0.02, y - 0.13, 0.05), 0.03, Sdf.Wood); // culata
    }

    public static Sdf ShotgunView(bool dbl, bool fire)
    {
        var s = new Sdf();
        double x = 0.07,
            y = -0.13;
        Shotgun(s, dbl, x, y);
        if (fire)
            s.Ellipsoid(new V3(x, y, dbl ? 1.07 : 1.12), new V3(dbl ? 0.09 : 0.07, 0.07, 0.09), Sdf.Flash);
        s.Hand(new V3(x - 0.01, y - 0.045, 0.6), new V3(-0.25, -0.5, 0.3));
        s.Hand(new V3(x + 0.01, y - 0.06, 0.27), new V3(0.25, -0.5, 0.0));
        return s;
    }

    static void MachineGun(Sdf s, double x, double y)
    {
        s.RBox(new V3(x, y, 0.38), new V3(0.022, 0.026, 0.12), 0.006, Sdf.DarkSteel); // cajón de mecanismos
        s.Tube(new V3(x, y + 0.004, 0), 0.019, 0.004, 0.5, 0.86, Sdf.Steel); // camisa con agujeros
        for (int i = 0; i < 6; i++)
            s.Box(new V3(x, y + 0.004, 0.54 + i * 0.055), new V3(0.024, 0.024, 0.006), Sdf.DarkSteel);
        s.Capsule(new V3(x, y + 0.004, 0.5), new V3(x, y + 0.004, 0.92), 0.008, Sdf.DarkSteel); // cañón
        s.Sphere(new V3(x, y + 0.004, 0.925), 0.005, Sdf.Black);
        s.RBox(new V3(x, y - 0.07, 0.42), new V3(0.011, 0.045, 0.022), 0.004, Sdf.DarkSteel); // cargador
        s.Capsule(new V3(x, y - 0.03, 0.58), new V3(x, y - 0.09, 0.57), 0.013, Sdf.DarkWood); // empuñadura delantera
        s.Capsule(new V3(x, y - 0.02, 0.27), new V3(x + 0.015, y - 0.1, 0.06), 0.028, Sdf.Wood); // culata
        s.Box(new V3(x, y + 0.03, 0.3), new V3(0.006, 0.006, 0.01), Sdf.Steel);
        for (int i = 0; i < 5; i++)
            s.RBox(new V3(x, y + 0.0258, 0.36 + i * 0.026), new V3(0.012, 0.0014, 0.007), 0.001, Sdf.Black); // ranuras de arriba
        // remaches
        foreach (int k in new[] { -1, 1 })
            for (int i = 0; i < 4; i++)
                s.Sphere(new V3(x + k * 0.0215, y + 0.014, 0.29 + i * 0.06), 0.0035, Sdf.Steel);
        foreach (int k in new[] { -1, 1 })
            s.RBox(new V3(x + k * 0.0222, y - 0.006, 0.4), new V3(0.0014, 0.007, 0.04), 0.001, Sdf.Black);
        // palanca de montar
        s.Capsule(new V3(x - 0.02, y + 0.004, 0.43), new V3(x - 0.042, y + 0.004, 0.43), 0.004, Sdf.Steel);
        s.Sphere(new V3(x - 0.043, y + 0.004, 0.43), 0.0065, Sdf.Brass);
        s.Ring(new V3(x, y - 0.045, 0.315), 0.018, 0.003, Sdf.DarkSteel);
    }

    public static Sdf MachineGunView(bool fire)
    {
        var s = new Sdf();
        double x = 0.075,
            y = -0.135;
        MachineGun(s, x, y);
        if (fire)
            s.Ellipsoid(new V3(x, y, 0.98), new V3(0.06, 0.06, 0.07), Sdf.Flash);
        s.Hand(new V3(x, y - 0.075, 0.565), new V3(-0.22, -0.5, 0.35));
        s.Hand(new V3(x + 0.008, y - 0.05, 0.27), new V3(0.25, -0.5, 0.0));
        return s;
    }

    /// <summary>La de tambor de los soldados.</summary>
    public static void DrumGun(Sdf s)
    {
        MachineGun(s, 0, 0);
        s.Add(p => Math.Max(Math.Sqrt(p.X * p.X + (p.Y + 0.085) * (p.Y + 0.085)) - 0.075, Math.Abs(p.Z - 0.42) - 0.03), Sdf.DarkSteel);
        s.Tube(new V3(0, -0.085, 0), 0.066, 0.005, 0.445, 0.455, Sdf.Steel);
        s.Sphere(new V3(0, -0.085, 0.45), 0.018, Sdf.Brass);
        for (int i = 0; i < 6; i++)
        {
            double a = i * Math.PI / 3;
            s.Sphere(new V3(Math.Cos(a) * 0.043, -0.085 + Math.Sin(a) * 0.043, 0.45), 0.009, Sdf.Black);
        }
    }

    /// <summary>El cañón de dos bocas del Señor de la Fortaleza.</summary>
    public static void TwinCannon(Sdf s)
    {
        s.RBox(new V3(0, 0, 0.36), new V3(0.115, 0.06, 0.12), 0.016, Sdf.DarkSteel);
        s.RBox(new V3(0, 0.06, 0.36), new V3(0.085, 0.008, 0.1), 0.004, Sdf.Black);
        s.RBox(new V3(0, 0.066, 0.36), new V3(0.074, 0.01, 0.088), 0.008, Sdf.DarkSteel);
        for (int i = 0; i < 5; i++)
            s.Capsule(new V3(-0.05, 0.077, 0.3 + i * 0.03), new V3(0.05, 0.077, 0.3 + i * 0.03), 0.005, Sdf.Gold);
        s.Sphere(new V3(0, 0.0, 0.482), 0.02, Sdf.Red);
        s.Tube(new V3(0, 0, 0), 0.025, 0.004, 0.46, 0.488, Sdf.Gold);
        foreach (int k in new[] { -1, 1 })
        {
            double x = k * 0.062;
            s.Tube(new V3(x, 0, 0), 0.04, 0.009, 0.4, 0.74, Sdf.DarkSteel);
            s.Tube(new V3(x, 0, 0), 0.047, 0.009, 0.7, 0.75, Sdf.Steel);
            s.Tube(new V3(x, 0, 0), 0.046, 0.006, 0.53, 0.555, Sdf.Gold);
            s.Add(p => Math.Max(Math.Sqrt((p.X - x) * (p.X - x) + p.Y * p.Y) - 0.036, Math.Max(0.4 - p.Z, p.Z - 0.66)), Sdf.Black);
            for (int i = 0; i < 3; i++)
                s.Sphere(new V3(k * 0.113, 0.03, 0.28 + i * 0.07), 0.008, Sdf.Gold);
        }
    }

    public static void Stick(Sdf s, V3 c)
    {
        s.Capsule(c + new V3(0, -0.055, 0), c + new V3(0, 0.055, 0), 0.02, Sdf.Red);
        s.Capsule(c + new V3(0, 0.07, 0), c + new V3(0.012, 0.105, 0), 0.004, Sdf.White);
        s.Add(
            p =>
            {
                var q = p - c;
                return Math.Max(Math.Sqrt(q.X * q.X + q.Z * q.Z) - 0.0215, Math.Abs(q.Y) - 0.012);
            },
            Sdf.Black
        );
    }

    /// <summary>El tridente del zombi, a lo largo de z: el asta, el cubo de hierro y tres púas con sus barbas.</summary>
    public static void Trident(Sdf s)
    {
        s.Capsule(new V3(0, 0, -0.77), new V3(0.006, 0.004, -0.2), 0.017, Sdf.DarkWood);
        s.Capsule(new V3(0.006, 0.004, -0.2), new V3(0, 0, 0.42), 0.017, Sdf.DarkWood);
        s.Capsule(new V3(0, 0, 0.36), new V3(0, 0, 0.48), 0.024, Sdf.DarkSteel);
        for (int k = -1; k <= 1; k++)
        {
            double x = k * 0.1,
                tip = k == 0 ? 0.78 : 0.73;
            if (k != 0)
                s.Capsule(new V3(0, 0, 0.47), new V3(x, 0, 0.53), 0.016, Sdf.DarkSteel);
            s.Capsule(new V3(x, 0, k == 0 ? 0.47 : 0.53), new V3(x, 0, tip - 0.06), 0.013, Sdf.Steel);
            s.Capsule(new V3(x, 0, tip - 0.06), new V3(x, 0, tip), 0.006, Sdf.Steel);
            foreach (int e in new[] { -1, 1 })
                s.Capsule(new V3(x, 0, tip - 0.04), new V3(x + e * 0.027, 0, tip - 0.085), 0.006, Sdf.Steel);
        }
    }

    public static void Bazooka(Sdf s, double x, double y, bool loaded, double z0 = 0.05)
    {
        s.Tube(new V3(x, y, 0), 0.055, 0.008, z0, 1.1, Sdf.Olive);
        s.Tube(new V3(x, y, 0), 0.06, 0.008, 1.03, 1.1, Sdf.DarkSteel); // boca
        if (z0 > 0)
            s.Tube(new V3(x, y, 0), 0.06, 0.008, z0, z0 + 0.05, Sdf.DarkSteel);
        // fondo oscuro del tubo
        s.Add(p => Math.Max(Math.Sqrt((p.X - x) * (p.X - x) + (p.Y - y) * (p.Y - y)) - 0.05, Math.Max(0.6 - p.Z, p.Z - 1.0)), Sdf.Black);
        if (loaded)
            s.Ellipsoid(new V3(x, y, 1.04), new V3(0.035, 0.035, 0.05), Sdf.Red); // la cabeza del cohete asoma
        s.Box(new V3(x - 0.06, y + 0.04, 0.5), new V3(0.006, 0.02, 0.012), Sdf.DarkSteel); // alza
        s.Capsule(new V3(x, y - 0.06, 0.45), new V3(x, y - 0.13, 0.43), 0.014, Sdf.DarkWood); // empuñadura
        for (int i = 0; i < 2; i++)
        {
            double z = 0.3 + i * 0.35;
            if (z < z0)
                continue;
            s.Tube(new V3(x, y, 0), 0.058, 0.009, z, z + 0.03, Sdf.DarkSteel);
            // remaches
            for (int k = 0; k < 10; k++)
            {
                double a = k * Math.PI / 5;
                s.Sphere(new V3(x + Math.Cos(a) * 0.067, y + Math.Sin(a) * 0.067, z + 0.015), 0.0045, Sdf.Steel);
            }
        }
        // franjas de aviso
        s.Tube(new V3(x, y, 0), 0.0585, 0.0055, 0.93, 0.95, Sdf.Gold);
        s.Tube(new V3(x, y, 0), 0.0585, 0.0055, 0.965, 0.975, Sdf.Gold);
        s.RBox(new V3(x, y + 0.066, 0.52), new V3(0.006, 0.006, 0.1), 0.002, Sdf.DarkSteel); // carril con el alza
        for (int i = 0; i < 6; i++)
            s.Box(new V3(x, y + 0.073, 0.44 + i * 0.03), new V3(0.007, 0.002, 0.007), Sdf.DarkSteel);
    }

    public static Sdf BazookaView(bool fire)
    {
        var s = new Sdf();
        double x = 0.16,
            y = -0.1;
        Bazooka(s, x, y, !fire, -0.6);
        if (fire)
            s.Ellipsoid(new V3(x, y, 1.15), new V3(0.1, 0.1, 0.1), Sdf.Flash);
        s.Hand(new V3(x, y - 0.13, 0.43), new V3(0.3, -0.5, 0.1));
        return s;
    }

    public static void Dynamite(Sdf s, V3 c, bool fuseLit)
    {
        for (int i = 0; i < 3; i++)
        {
            double dx = (i - 1) * 0.026;
            s.Capsule(c + new V3(dx, -0.07, 0), c + new V3(dx, 0.07, 0), 0.014, Sdf.Red);
            // los rebordes del cartucho
            foreach (int e in new[] { -1, 1 })
                s.Add(
                    p =>
                    {
                        var q = p - c;
                        return Math.Max(Math.Sqrt((q.X - dx) * (q.X - dx) + q.Z * q.Z) - 0.0152, Math.Abs(q.Y - e * 0.068) - 0.003);
                    },
                    Sdf.Paper
                );
        }
        s.Capsule(c + new V3(0, 0, -0.014), c + new V3(0, 0, -0.014), 0.0, Sdf.Red);
        s.Box(c + new V3(0, 0.035, 0), new V3(0.045, 0.006, 0.017), Sdf.Black); // cinta
        s.Box(c + new V3(0, -0.035, 0), new V3(0.045, 0.006, 0.017), Sdf.Black);
        s.Capsule(c + new V3(0, 0.07, 0), c + new V3(0.02, 0.11, 0.0), 0.003, Sdf.White); // mecha
        if (fuseLit)
            s.Sphere(c + new V3(0.02, 0.112, 0), 0.011, Sdf.Flash);
    }

    public static Sdf TntView(bool lit)
    {
        var s = new Sdf();
        Dynamite(s, new V3(0.11, -0.17, 0.36), lit);
        s.Hand(new V3(0.11, -0.2, 0.33), new V3(0.26, -0.5, 0.05), 1.1);
        return s;
    }

    /// <summary>Cuchillo de monte: hoja de acero con punta, guarda de latón, mango de madera; o apunta adelante desde la mano.</summary>
    static void Knife(Sdf s, V3 o, V3 dir, V3 elbow)
    {
        var ez = dir.Norm;
        var ex = new V3(0, 1, 0).Cross(ez).Norm;
        var ey = ez.Cross(ex);
        V3 L(V3 p)
        {
            var q = p - o;
            return new V3(q.Dot(ex), q.Dot(ey), q.Dot(ez));
        }
        const double len = 0.24,
            wid = 0.02,
            th = 0.0032;
        s.Add(
            p =>
            {
                var q = L(p);
                double taper = Math.Clamp((len - q.Z) / 0.09, 0, 1);
                double top = wid * Math.Pow(taper, 0.7),
                    bot = -wid * (0.55 + 0.45 * taper); // filo curvado hacia la punta
                double dy = Math.Max(q.Y - top, bot - q.Y);
                return Math.Max(Math.Max(Math.Abs(q.X) - th * (0.4 + 0.6 * taper), dy), Math.Max(-q.Z, q.Z - len)) * 0.7;
            },
            Sdf.Steel
        );
        // vaceo
        s.Add(
            p =>
            {
                var q = L(p);
                return Math.Max(
                        Math.Abs(q.Y - 0.012) - 0.0025,
                        Math.Max(Math.Abs(q.X) - th * 0.5 - 0.0008, Math.Max(-q.Z - 0.0, q.Z - len * 0.8))
                    ) * 0.7;
            },
            Sdf.DarkSteel
        );
        s.Add(p => Sdf.BoxD(L(p) - new V3(0, 0, -0.004), new V3(0.009, 0.034, 0.005)), Sdf.Brass); // guarda
        s.Add(p => Sdf.CapD(L(p), new V3(0, 0, -0.012), new V3(0, -0.004, -0.12)) - 0.014, Sdf.DarkWood); // mango
        s.Add(p => (L(p) - new V3(0, -0.004, -0.128)).Len - 0.016, Sdf.Brass); // pomo
        s.Hand(o - ez * 0.06 + ey * -0.004, elbow, 0.95);
    }

    public static Sdf KnifeView(bool stab)
    {
        var s = new Sdf();
        if (!stab)
            Knife(s, new V3(0.13, -0.17, 0.36), new V3(-0.35, 0.55, 1), new V3(0.3, -0.5, 0.0));
        else
            Knife(s, new V3(0.06, -0.12, 0.5), new V3(-0.12, 0.12, 1), new V3(0.26, -0.45, 0.12));
        return s;
    }

    /// <summary>El tesla: cañón de bobinas de cobre con dos electrodos y una pila al costado.</summary>
    static void Tesla(Sdf s, double x, double y, bool fire)
    {
        s.RBox(new V3(x, y - 0.016, 0.31), new V3(0.024, 0.03, 0.08), 0.008, Sdf.DarkSteel); // cuerpo
        s.Capsule(new V3(x, y + 0.006, 0.36), new V3(x, y + 0.006, 0.86), 0.013, Sdf.Steel); // núcleo
        for (int i = 0; i < 6; i++) // bobinas
            s.Tube(new V3(x, y + 0.006, 0), 0.04 - i * 0.003, 0.011, 0.42 + i * 0.066, 0.42 + i * 0.066 + 0.042, Sdf.Copper);
        foreach (int k in new[] { -1, 1 }) // electrodos
        {
            s.Capsule(new V3(x + k * 0.022, y + 0.006, 0.84), new V3(x + k * 0.016, y + 0.006, 0.95), 0.005, Sdf.Brass);
            s.Sphere(new V3(x + k * 0.016, y + 0.006, 0.955), 0.008, Sdf.Brass);
        }
        if (fire)
            s.Ellipsoid(new V3(x, y + 0.006, 0.98), new V3(0.06, 0.06, 0.07), Sdf.Spark);
        else
            s.Sphere(new V3(x, y + 0.006, 0.955), 0.006, Sdf.Spark);
        s.Capsule(new V3(x - 0.045, y - 0.01, 0.25), new V3(x - 0.045, y - 0.01, 0.36), 0.02, Sdf.Blue); // pila
        s.Sphere(new V3(x - 0.045, y - 0.01, 0.385), 0.008, Sdf.Gold);
        s.Box(new V3(x - 0.045, y - 0.01, 0.3), new V3(0.021, 0.021, 0.008), Sdf.Gold);
        s.Capsule(new V3(x, y - 0.045, 0.3), new V3(x + 0.005, y - 0.12, 0.28), 0.015, Sdf.DarkWood); // empuñadura
        s.Capsule(new V3(x, y - 0.03, 0.24), new V3(x + 0.015, y - 0.1, 0.06), 0.026, Sdf.DarkSteel); // culata
    }

    public static Sdf TeslaView(bool fire)
    {
        var s = new Sdf();
        double x = 0.075,
            y = -0.13;
        Tesla(s, x, y, fire);
        s.Hand(new V3(x, y - 0.06, 0.62), new V3(-0.22, -0.5, 0.35));
        s.Hand(new V3(x + 0.006, y - 0.08, 0.29), new V3(0.25, -0.5, 0.0));
        return s;
    }

    // ------------------------------------------------------------------ objetos para recoger (sin manos)
    public static Sdf Pickup(int weapon)
    {
        var s = new Sdf { Hands = false };
        switch (weapon)
        {
            case 1:
                return Crossbow(true, false);
            case 2:
                return Pistol(false, false);
            case 3:
                Shotgun(s, false, 0, 0);
                break;
            case 4:
                Shotgun(s, true, 0, 0);
                break;
            case 5:
                MachineGun(s, 0, 0);
                break;
            case 6:
                Bazooka(s, 0, 0, true);
                break;
            case 7:
                Dynamite(s, new V3(0, 0, 0.5), false);
                break;
            case 8:
                Tesla(s, 0, 0, false);
                break;
        }
        return s;
    }

    public static Sdf AmmoBox(int kind)
    {
        var s = new Sdf { Hands = false };
        switch (kind)
        {
            case 0: // haz de virotes
                for (int i = 0; i < 5; i++)
                {
                    double dx = (i - 2) * 0.012;
                    s.Capsule(new V3(dx, 0.01, 0.0), new V3(dx, 0.01, 0.4), 0.005, Sdf.Wood);
                    s.Capsule(new V3(dx, 0.01, 0.4), new V3(dx, 0.01, 0.43), 0.008, Sdf.Steel);
                    s.Box(new V3(dx, 0.02, 0.03), new V3(0.002, 0.01, 0.025), Sdf.Fletch);
                }
                s.Box(new V3(0, 0.01, 0.2), new V3(0.04, 0.012, 0.01), Sdf.DarkWood);
                break;
            case 1: // caja de balas
                s.RBox(new V3(0, 0.05, 0), new V3(0.08, 0.05, 0.06), 0.005, Sdf.Olive);
                s.Box(new V3(0, 0.05, -0.061), new V3(0.05, 0.02, 0.002), Sdf.Paper);
                for (int i = 0; i < 4; i++)
                    s.Capsule(new V3(-0.045 + i * 0.03, 0.1, 0), new V3(-0.045 + i * 0.03, 0.13, 0), 0.008, Sdf.Brass);
                break;
            case 2: // caja de cartuchos
                s.RBox(new V3(0, 0.04, 0), new V3(0.09, 0.04, 0.06), 0.005, Sdf.Red);
                for (int i = 0; i < 5; i++)
                {
                    s.Capsule(new V3(-0.06 + i * 0.03, 0.08, -0.02), new V3(-0.06 + i * 0.03, 0.12, -0.02), 0.011, Sdf.Red);
                    s.Capsule(new V3(-0.06 + i * 0.03, 0.08, -0.02), new V3(-0.06 + i * 0.03, 0.09, -0.02), 0.012, Sdf.Brass);
                }
                break;
            case 3: // cohete
                s.Capsule(new V3(0, 0.04, -0.15), new V3(0, 0.04, 0.15), 0.035, Sdf.Olive);
                s.Ellipsoid(new V3(0, 0.04, 0.18), new V3(0.035, 0.035, 0.06), Sdf.Red);
                for (int i = 0; i < 4; i++)
                {
                    double a = i * Math.PI / 2;
                    s.Box(
                        new V3(Math.Cos(a) * 0.04, 0.04 + Math.Sin(a) * 0.04, -0.15),
                        new V3(Math.Abs(Math.Cos(a)) * 0.02 + 0.003, Math.Abs(Math.Sin(a)) * 0.02 + 0.003, 0.03),
                        Sdf.DarkSteel
                    );
                }
                break;
            case 5: // pila para el tesla
                s.Capsule(new V3(0, 0.035, 0), new V3(0, 0.12, 0), 0.034, Sdf.Blue);
                s.Box(new V3(0, 0.08, 0), new V3(0.036, 0.012, 0.036), Sdf.Gold);
                s.Capsule(new V3(0, 0.12, 0), new V3(0, 0.165, 0), 0.01, Sdf.Gold);
                break;
            case 4: // cartuchos de dinamita
                s.RBox(new V3(0, 0.05, 0), new V3(0.1, 0.05, 0.07), 0.004, Sdf.Wood);
                Dynamite(s, new V3(0, 0.12, 0), false);
                break;
        }
        return s;
    }

    public static Sdf Medkit()
    {
        var s = new Sdf { Hands = false };
        s.RBox(new V3(0, 0.06, 0), new V3(0.11, 0.06, 0.05), 0.01, Sdf.White);
        s.Box(new V3(0, 0.06, -0.052), new V3(0.05, 0.015, 0.003), Sdf.Red);
        s.Box(new V3(0, 0.06, -0.052), new V3(0.015, 0.045, 0.003), Sdf.Red);
        s.Capsule(new V3(-0.04, 0.125, 0), new V3(0.04, 0.125, 0), 0.01, Sdf.DarkSteel);
        return s;
    }

    public static Sdf Shield()
    {
        var s = new Sdf { Hands = false };
        // escudo heráldico de frente: rectángulo que acaba en punta
        s.Add(
            p =>
            {
                var q = p - new V3(0, 0.25, 0);
                double body = Sdf.BoxD(q - new V3(0, 0.05, 0), new V3(0.16, 0.12, 0.015));
                double tip = Math.Max(Math.Abs(q.Z) - 0.015, Math.Max(-q.Y - 0.2, Math.Abs(q.X) * 1.3 + (-q.Y) * 0.8 - 0.21));
                return Math.Min(body, Math.Max(tip, q.Y - 0.0));
            },
            Sdf.Blue
        );
        s.Box(new V3(0, 0.28, -0.017), new V3(0.018, 0.14, 0.004), Sdf.Gold);
        s.Box(new V3(0, 0.32, -0.017), new V3(0.12, 0.018, 0.004), Sdf.Gold);
        return s;
    }

    // ------------------------------------------------------------------ render
    static V3 Albedo(int m, V3 p) =>
        m switch
        {
            Sdf.Wood => new V3(140, 88, 44) * (0.85 + 0.15 * Math.Sin(p.Z * 260 + Math.Sin(p.X * 90) * 2)),
            Sdf.DarkWood => new V3(92, 56, 30) * (0.9 + 0.1 * Math.Sin(p.Z * 300)),
            Sdf.Steel => new V3(160, 166, 176),
            Sdf.DarkSteel => new V3(70, 74, 82),
            Sdf.Brass => new V3(210, 170, 80),
            Sdf.Glove => new V3(112, 72, 42),
            Sdf.Sleeve => new V3(70, 62, 56),
            Sdf.Olive => new V3(88, 100, 58),
            Sdf.Red => new V3(190, 40, 30),
            Sdf.String => new V3(230, 222, 196),
            Sdf.Fletch => new V3(200, 40, 30),
            Sdf.White => new V3(232, 230, 222),
            Sdf.Black => new V3(14, 12, 12),
            Sdf.Paper => new V3(220, 200, 150),
            Sdf.Gold => new V3(230, 190, 70),
            Sdf.Blue => new V3(50, 80, 170),
            Sdf.Copper => new V3(196, 108, 58) * (0.8 + 0.2 * Math.Sin(p.Z * 900)),
            _ => new V3(255, 0, 255),
        };

    static double Solid(Sdf s, V3 p)
    {
        var (d, m) = s.Eval(p);
        return m is Sdf.Flash or Sdf.Spark ? 1 : d;
    }

    /// <summary>Lo que tapan las piezas de alrededor: oscurece ranuras y juntas.</summary>
    static double Occlusion(Sdf s, V3 p, V3 n)
    {
        double o = 0,
            w = 1;
        foreach (double h in new[] { 0.004, 0.011, 0.026, 0.055 })
        {
            o += Math.Max(0, h - Solid(s, p + n * h)) / h * w * 0.42;
            w *= 0.72;
        }
        return Math.Clamp(1 - o, 0.18, 1);
    }

    static double Shadow(Sdf s, V3 p, V3 l)
    {
        double k = 1;
        for (double t = 0.006; t < 0.45; )
        {
            double d = Solid(s, p + l * t);
            if (d < 0.0006)
                return 0;
            k = Math.Min(k, 11 * d / t);
            t += Math.Clamp(d, 0.005, 0.06);
        }
        return k * k * (3 - 2 * k);
    }

    static bool Metal(int m) => m is Sdf.Steel or Sdf.DarkSteel or Sdf.Brass or Sdf.Gold or Sdf.Copper;

    static V3 NormalAt(Sdf s, V3 p)
    {
        double e = 0.0008;
        double F(V3 q) => s.Eval(q).d;
        return new V3(
            F(p + new V3(e, 0, 0)) - F(p - new V3(e, 0, 0)),
            F(p + new V3(0, e, 0)) - F(p - new V3(0, e, 0)),
            F(p + new V3(0, 0, e)) - F(p - new V3(0, 0, e))
        ).Norm;
    }

    static (bool hit, V3 col) Trace(Sdf s, V3 ro, V3 rd, double tmin, double tmax, V3 light)
    {
        double t = tmin;
        for (int i = 0; i < 160 && t < tmax; i++)
        {
            var p = ro + rd * t;
            var (d, m) = s.Eval(p);
            if (d < 0.0004)
            {
                if (m == Sdf.Flash)
                {
                    double core = Math.Clamp(1 - Math.Abs(rd.Dot(NormalAt(s, p))), 0, 1);
                    return (true, new V3(255, 240, 170) * (1 - core * 0.3) + new V3(0, -60, -120) * core);
                }
                if (m == Sdf.Spark)
                {
                    double core = Math.Clamp(1 - Math.Abs(rd.Dot(NormalAt(s, p))), 0, 1);
                    return (true, new V3(225, 240, 255) * (1 - core * 0.4) + new V3(-120, -70, 0) * core);
                }
                var n = NormalAt(s, p);
                var alb = Albedo(m, p);
                // luz principal con sombra, relleno frío por el otro lado, contraluz cálido en los cantos y ranuras oscuras
                double occ = Occlusion(s, p, n),
                    dif = Math.Max(n.Dot(light), 0);
                if (dif > 0)
                    dif *= Shadow(s, p + n * 0.0012, light);
                double rim = Math.Pow(1 - Math.Clamp(-n.Dot(rd), 0, 1), 3),
                    fill = Math.Max(0, -n.X * light.X - n.Z * light.Z + n.Y * 0.2),
                    wear = 0.88 + 0.24 * Noise.Fbm(p.X * 3.1 + p.Y * 2.3 + 5, p.Z * 3.1 + p.Y + 5, 24, 3, 900 + m);
                var tone =
                    new V3(1.02, 0.98, 0.92) * (1.12 * dif)
                    + new V3(0.36, 0.38, 0.43) * ((0.72 + 0.3 * n.Y) * occ)
                    + new V3(0.13, 0.17, 0.26) * (fill * occ);
                var col = new V3(alb.X * tone.X, alb.Y * tone.Y, alb.Z * tone.Z) * wear;
                var h = (light - rd).Norm;
                double nh = Math.Max(n.Dot(h), 0),
                    lit = dif > 0 ? 1 : 0.15;
                if (Metal(m))
                {
                    // refleja un techo claro y un suelo oscuro
                    var r = rd - n * (2 * rd.Dot(n));
                    double sky = Math.Clamp(0.5 + 1.6 * r.Y, 0, 1);
                    col =
                        col * (0.72 + 0.5 * sky * occ)
                        + new V3(255, 248, 232) * ((Math.Pow(nh, 70) * 0.75 + Math.Pow(nh, 14) * 0.16) * lit)
                        + new V3(255, 214, 160) * (rim * 0.3 * occ);
                }
                else if (m != Sdf.Black)
                    col =
                        col
                        + new V3(255, 240, 215)
                            * ((m is Sdf.Red or Sdf.Blue or Sdf.Olive ? Math.Pow(nh, 36) * 0.38 : Math.Pow(nh, 16) * 0.1) * lit)
                        + alb * (rim * 0.4 * occ);
                return (true, col);
            }
            t += d * 0.9;
        }
        return (false, default);
    }

    /// <summary>Dónde cae en la imagen de RenderView un punto de la escena (lo inverso del rayo de RenderView).</summary>
    public static (double x, double y) Project(V3 p, V3 cam, double pitchDeg, double zoom, double yawDeg)
    {
        var d = p - cam;
        double yc = Math.Cos(yawDeg * Math.PI / 180),
            ys = Math.Sin(yawDeg * Math.PI / 180);
        double rx = d.X * yc - d.Z * ys,
            rz = d.X * ys + d.Z * yc,
            ry = d.Y;
        double pc = Math.Cos(pitchDeg * Math.PI / 180),
            ps = Math.Sin(pitchDeg * Math.PI / 180);
        double k = ry * ps + rz * pc,
            v = (ry * pc - rz * ps) / k,
            u = rx / k;
        return (u * zoom * (ViewW / 2.0) + ViewW / 2.0 - 0.5, ViewH / 2.0 - v * zoom * (ViewW / 2.0) / 1.2 - 0.5);
    }

    /// <summary>Vista en primera persona: la misma proyección que el motor (90° en horizontal).</summary>
    public static Img RenderView(Sdf s, V3 cam, double pitchDeg = 0, double zoom = 1, double yawDeg = 0, int ss = 12)
    {
        int W = ViewW * ss,
            H = ViewH * ss;
        var light = new V3(-0.35, 0.8, -0.45).Norm;
        var cols = new V3[W * H];
        var hit = new bool[W * H];
        Parallel.For(0, H, y =>
        {
            for (int x = 0; x < W; x++)
            {
                double u = (x + 0.5 - W / 2.0) / (W / 2.0),
                    v = -(y + 0.5 - H / 2.0) / (W / 2.0) * 1.2; // píxeles de 320x200: 1,2 de alto
                double pc = Math.Cos(pitchDeg * Math.PI / 180),
                    ps = Math.Sin(pitchDeg * Math.PI / 180);
                u /= zoom;
                v /= zoom;
                var rd = new V3(u, v * pc + ps, -v * ps + pc).Norm;
                double yc = Math.Cos(yawDeg * Math.PI / 180),
                    ys = Math.Sin(yawDeg * Math.PI / 180);
                // la cámara gira a la derecha: el arma cruza hacia la izquierda; la cámara mira algo hacia arriba: el arma queda
                // baja y apunta abajo
                rd = new V3(rd.X * yc + rd.Z * ys, rd.Y, -rd.X * ys + rd.Z * yc);
                var (h, c) = Trace(s, cam, rd, 0.02, 4.0, light);
                hit[y * W + x] = h;
                cols[y * W + x] = c;
            }
        });
        var o = Down(cols, hit, ViewW, ViewH, ss);
        o.Hi = Down(cols, hit, ViewW * 4, ViewH * 4, ss / 4, true);
        return o;
    }

    /// <summary>Objeto en el suelo: proyección ortográfica desde un lado y algo de arriba; pxPerM píxeles por metro.</summary>
    public static Img RenderObject(
        Sdf s,
        V3 center,
        double radius,
        double yawDeg,
        double pitchDeg,
        double pxPerM = 90,
        int ss = 12,
        double rollDeg = 0
    )
    {
        int size = (int)Math.Ceiling(radius * 2 * pxPerM);
        int W = size * ss,
            H = size * ss;
        double yaw = yawDeg * Math.PI / 180,
            pitch = pitchDeg * Math.PI / 180;
        var fw = new V3(Math.Sin(yaw) * Math.Cos(pitch), -Math.Sin(pitch), Math.Cos(yaw) * Math.Cos(pitch)).Norm;
        var rt = new V3(0, 1, 0).Cross(fw).Norm;
        var up = fw.Cross(rt);
        (rt, up) = Roll(rt, up, rollDeg);
        var light = (rt * -0.5 + up * 0.8 - fw * 0.5).Norm;
        var cols = new V3[W * H];
        var hit = new bool[W * H];
        Parallel.For(0, H, y =>
        {
            for (int x = 0; x < W; x++)
            {
                double u = (x + 0.5 - W / 2.0) / (W / 2.0) * radius,
                    v = -(y + 0.5 - H / 2.0) / (H / 2.0) * radius;
                var ro = center + rt * u + up * v - fw * (radius * 3);
                var (h, c) = Trace(s, ro, fw, 0, radius * 6, light);
                hit[y * W + x] = h;
                cols[y * W + x] = c;
            }
        });
        var o = Down(cols, hit, size, size, ss);
        o.Hi = Down(cols, hit, size * 4, size * 4, ss / 4, true);
        return o;
    }

    static (V3 rt, V3 up) Roll(V3 rt, V3 up, double deg)
    {
        double c = Math.Cos(deg * Math.PI / 180),
            s = Math.Sin(deg * Math.PI / 180);
        return (rt * c + up * s, up * c - rt * s);
    }

    /// <summary>Dónde cae en RenderObject un punto, en metros desde el centro (derecha, arriba).</summary>
    public static (double u, double v) OnScreen(V3 p, double yawDeg, double pitchDeg, double rollDeg)
    {
        double yaw = yawDeg * Math.PI / 180,
            pitch = pitchDeg * Math.PI / 180;
        var fw = new V3(Math.Sin(yaw) * Math.Cos(pitch), -Math.Sin(pitch), Math.Cos(yaw) * Math.Cos(pitch)).Norm;
        var rt = new V3(0, 1, 0).Cross(fw).Norm;
        var up = fw.Cross(rt);
        (rt, up) = Roll(rt, up, rollDeg);
        return (p.Dot(rt), p.Dot(up));
    }

    static Img Down(V3[] cols, bool[] hit, int w, int h, int ss, bool soft = false)
    {
        var img = new Img(w, h, false);
        int W = w * ss;
        for (int y = 0; y < h; y++)
        for (int x = 0; x < w; x++)
        {
            V3 sum = default;
            int n = 0;
            for (int j = 0; j < ss; j++)
            for (int i = 0; i < ss; i++)
            {
                int k = (y * ss + j) * W + x * ss + i;
                if (hit[k])
                {
                    sum = sum + cols[k];
                    n++;
                }
            }
            if (soft ? n == 0 : n * 2 < ss * ss)
                continue;
            sum = sum * (1.0 / n);
            img.Set(x, y, Math.Clamp(sum.X, 0, 255), Math.Clamp(sum.Y, 0, 255), Math.Clamp(sum.Z, 0, 255));
            if (soft)
                img.A[y * w + x] = n / (float)(ss * ss);
        }
        return img;
    }

    /// <summary>Recorta varias imágenes del mismo tamaño al rectángulo que ocupan entre todas.</summary>
    public static (Img[] imgs, int x0, int y0) Crop(params Img[] src)
    {
        int x0 = int.MaxValue,
            y0 = int.MaxValue,
            x1 = -1,
            y1 = -1;
        foreach (var im in src)
            for (int y = 0; y < im.H; y++)
            for (int x = 0; x < im.W; x++)
                if (im.A[y * im.W + x] > 0.5)
                {
                    x0 = Math.Min(x0, x);
                    y0 = Math.Min(y0, y);
                    x1 = Math.Max(x1, x);
                    y1 = Math.Max(y1, y);
                }
        if (x1 < 0)
            return (src, 0, 0);
        var res = new Img[src.Length];
        for (int k = 0; k < src.Length; k++)
        {
            var o = new Img(x1 - x0 + 1, y1 - y0 + 1, false);
            for (int y = y0; y <= y1; y++)
            for (int x = x0; x <= x1; x++)
            {
                int i = y * src[k].W + x;
                if (src[k].A[i] > 0.5)
                    o.Set(x - x0, y - y0, src[k].R[i], src[k].G[i], src[k].B[i]);
            }
            if (src[k].Hi is { } hi)
            {
                o.Hi = new Img(o.W * 4, o.H * 4, false);
                for (int y = 0; y < o.Hi.H; y++)
                for (int x = 0; x < o.Hi.W; x++)
                {
                    int i = (y + y0 * 4) * hi.W + x + x0 * 4,
                        j = y * o.Hi.W + x;
                    o.Hi.R[j] = hi.R[i];
                    o.Hi.G[j] = hi.G[i];
                    o.Hi.B[j] = hi.B[i];
                    o.Hi.A[j] = hi.A[i];
                }
            }
            res[k] = o;
        }
        return (res, x0, y0);
    }
}

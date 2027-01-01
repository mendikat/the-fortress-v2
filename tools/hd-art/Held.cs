using System.Collections.Concurrent;

namespace Forge;

/// <summary>
/// Las armas que llevan los enemigos: los mismos modelos 3D que las del jugador, vistos de frente y en escorzo, con su luz y su
/// sombra.
/// </summary>
public static class Held
{
    public const int Crossbow = 0,
        Pistol = 1,
        Shotgun = 2,
        Drum = 3,
        Dynamite = 4,
        Bazooka = 5,
        Cannon = 6,
        Stick = 7,
        Trident = 8;

    static readonly ConcurrentDictionary<(int, bool, double, double, double, double), Lazy<Img>> memo = new();
    const double Radius = 0.8;

    // por dónde se agarra (queda en el punto que se pide) y dónde está la boca
    static (V3 grip, V3 muzzle) Points(int w) =>
        w switch
        {
            Crossbow => (new(0, -0.2, 0.68), new(0, -0.16, 1.06)),
            Pistol => (new(0.085, -0.15, 0.35), new(0.085, -0.13, 0.455)),
            Shotgun => (new(0, -0.02, 0.5), new(0, 0, 1.01)),
            Drum => (new(0, -0.03, 0.44), new(0, 0.004, 0.93)),
            Bazooka => (new(0, 0, 1.0), new(0, 0, 1.1)),
            Cannon => (new(0, 0, 0.42), new(0, 0, 0.74)),
            Trident => (new(0, 0, 0), new(0, 0, 0.76)),
            _ => (new(0, 0, 0.5), new(0.03, 0.13, 0.5)),
        };

    static Sdf Model(int w, bool loaded)
    {
        var s = new Sdf { Hands = false };
        switch (w)
        {
            case Crossbow:
                return Weapons3D.Crossbow(loaded, false);
            case Pistol:
                return Weapons3D.Pistol(false, false);
            case Shotgun:
                return Weapons3D.Pickup(4);
            case Drum:
                Weapons3D.DrumGun(s);
                break;
            case Dynamite:
                Weapons3D.Dynamite(s, new V3(0, 0, 0.5), loaded);
                break;
            case Bazooka:
                Weapons3D.Bazooka(s, 0, 0, loaded, 0.45);
                break;
            case Cannon:
                Weapons3D.TwinCannon(s);
                break;
            case Stick:
                Weapons3D.Stick(s, new V3(0, 0, 0.5));
                break;
            case Trident:
                Weapons3D.Trident(s);
                break;
        }
        return s;
    }

    /// <summary>
    /// Pone el arma con el agarre en (x, y); yaw 0 apunta de frente a quien mira. px: puntos por metro. Devuelve dónde cae la
    /// boca.
    /// </summary>
    public static (double x, double y) Put(
        Img g,
        int w,
        bool loaded,
        double x,
        double y,
        double px,
        double yaw,
        double pitch,
        double roll = 0
    )
    {
        var (grip, muzzle) = Points(w);
        var img = memo.GetOrAdd((w, loaded, px, yaw, pitch, roll), _ => new Lazy<Img>(() =>
            Weapons3D.RenderObject(Model(w, loaded), grip, Radius, 180 + yaw, pitch, px, 12, roll)
        )).Value;
        g.Draw(img, (int)Math.Round(x - img.W / 2.0), (int)Math.Round(y - img.H / 2.0));
        var (u, v) = Weapons3D.OnScreen(muzzle - grip, 180 + yaw, pitch, roll);
        return (x + u * px, y - v * px);
    }

    /// <summary>El arma suelta que se le cae a un enemigo de ese tipo (en el orden de Sprites.EnemyNames), de lado.</summary>
    public static Img Loose(int type)
    {
        var (w, px) = type switch
        {
            0 => (Crossbow, 58),
            1 => (Pistol, 86),
            2 => (Shotgun, 54),
            3 => (Drum, 54),
            4 => (Dynamite, 70),
            5 => (Bazooka, 46),
            Sprites.Zombie => (Trident, 40),
            _ => (Cannon, 66),
        };
        var g = new Img(64, 40, false);
        // la ballesta, desde arriba, para que se le vea el arco
        Put(g, w, type != 5, 32, 20, px, type == 4 ? 20 : 90, type is 0 or Sprites.Zombie ? 62 : 14);
        return g;
    }

    /// <summary>La sombra del arma sobre el cuerpo: la despega de la ropa.</summary>
    public static void Shadow(Img g, double x, double y, double rx, double ry)
    {
        for (int Y = (int)(y - ry); Y <= y + ry; Y++)
        for (int X = (int)(x - rx); X <= x + rx; X++)
        {
            double dx = (X - x) / rx,
                dy = (Y - y) / ry,
                d = dx * dx + dy * dy;
            if (d < 1 && (uint)X < g.W && (uint)Y < g.H && g.A[Y * g.W + X] > 0.5f)
                g.Shade(X, Y, 1 - 0.5 * (1 - d));
        }
    }

    /// <summary>Fogonazo: núcleo casi blanco, llama y puntas en estrella.</summary>
    public static void Flash(Img g, double x, double y, double r)
    {
        g.Ellipse(x, y, r, r * 0.85, (a, b) => (246, 140 + 60 * (1 - a * a - b * b), 40));
        g.Ellipse(x, y, r * 0.6, r * 0.5, (a, b) => (255, 244, 190));
        for (int k = 0; k < 6; k++)
        {
            double a = k * Math.PI / 3 + 0.4,
                q = r * (k % 2 == 0 ? 1.5 : 1.2);
            g.Line(x + Math.Cos(a) * r * 0.6, y + Math.Sin(a) * r * 0.6, x + Math.Cos(a) * q, y + Math.Sin(a) * q, 255, 190, 80, 1);
        }
    }
}

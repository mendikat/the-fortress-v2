namespace Forge;

public static class Sprites
{
    static (double, double, double) Mul((double r, double g, double b) a, double k) => (a.r * k, a.g * k, a.b * k);

    static (double, double, double) Mix((double r, double g, double b) a, (double r, double g, double b) b, double t) =>
        (a.r + (b.r - a.r) * t, a.g + (b.g - a.g) * t, a.b + (b.b - a.b) * t);

    /// <summary>Luz de arriba a la izquierda sobre una elipse (dx, dy en -1..1).</summary>
    static Func<double, double, (double, double, double)> Lit((double, double, double) c, double amb = 0.55) =>
        (dx, dy) => Mul(c, amb + (1 - amb) * Math.Clamp(1 - (dx * 0.6 + dy * 0.8 + 0.6) * 0.6, 0, 1.3));

    public static Img Torch(int frame)
    {
        var img = new Img(16, 44, false);
        // soporte de hierro y mango de madera
        img.Rect(5, 30, 10, 31, 70, 72, 76);
        img.Rect(4, 32, 11, 33, 50, 52, 56);
        for (int y = 18; y < 44; y++)
        for (int x = 6; x <= 9; x++)
            img.Set(x, y, 96 - (x - 6) * 14, 60 - (x - 6) * 9, 30);
        img.Rect(5, 16, 10, 19, 60, 40, 24);
        // llama: tres lóbulos que bailan según el fotograma
        double sway = Math.Sin(frame * 1.7) * 1.3;
        for (int y = 0; y < 18; y++)
        for (int x = 0; x < 16; x++)
        {
            double t = y / 17.0; // 0 punta, 1 base
            double w = 1.5 + 5.2 * Math.Sin(Math.PI * Math.Pow(t, 0.8)) * (0.9 + 0.15 * Math.Sin(frame * 2.3 + y * 0.7));
            double cx = 7.5 + sway * (1 - t) + Math.Sin(frame + y * 0.5) * 0.6 * (1 - t);
            double d = Math.Abs(x + 0.5 - cx) / w;
            if (d > 1)
                continue;
            double heat = (1 - d) * (0.4 + 0.6 * t);
            (double, double, double) c =
                heat > 0.55 ? (255, 245, 170)
                : heat > 0.3 ? (255, 180, 50)
                : (220, 80, 10);
            img.Set(x, y, c.Item1, c.Item2, c.Item3);
        }
        return img;
    }

    public static Img Chest(bool open)
    {
        var img = new Img(48, open ? 46 : 36, false);
        int top = open ? 10 : 0;
        (double, double, double) wood = (128, 80, 40),
            iron = (90, 92, 98);
        // caja
        for (int y = top + 12; y < top + 36; y++)
        for (int x = 2; x < 46; x++)
        {
            double plank = (y - top - 12) % 8 == 0 ? 0.5 : 1;
            double n = Noise.Fbm(x / 48.0, y / 48.0, 6, 3, 5);
            img.Set(
                x,
                y,
                wood.Item1 * plank * (0.75 + 0.4 * n),
                wood.Item2 * plank * (0.75 + 0.4 * n),
                wood.Item3 * plank * (0.75 + 0.4 * n)
            );
        }
        if (!open)
        {
            // tapa curva
            img.Ellipse(24, 13, 22, 11, (dx, dy) => dy < 0.1 ? Mul(wood, 0.95 - dy * 0.3) : Mul(wood, 0.7));
            img.Rect(2, 12, 45, 13, 60, 36, 18);
        }
        else
        {
            // tapa abierta hacia atrás, interior oscuro y destello dorado
            img.Rect(4, 2, 43, 12, 96, 58, 28);
            img.Rect(4, 2, 43, 3, 140, 90, 46);
            img.Rect(4, top + 12, 43, top + 17, 30, 18, 10);
            img.Ellipse(24, top + 15, 10, 3, (dx, dy) => (255, 210, 90));
        }
        // herrajes
        foreach (int bx in new[] { 6, 40 })
            for (int y = (open ? top + 12 : 3); y < top + 36; y++)
            for (int x = bx; x < bx + 3; x++)
                img.Set(x, y, iron.Item1 * (x == bx ? 1.3 : 0.9), iron.Item2 * (x == bx ? 1.3 : 0.9), iron.Item3 * (x == bx ? 1.3 : 0.9));
        if (!open)
        {
            img.Rect(21, 14, 27, 21, 180, 150, 60);
            img.Rect(23, 16, 25, 19, 40, 30, 10);
        }
        return img;
    }

    /// <summary>Una de las cuatro piezas del sello: un cuarto de medallón dorado.</summary>
    public static Img Piece(int size = 24, bool off = false)
    {
        var img = new Img(size, size, false);
        double c = size / 2.0,
            r = size / 2.0 - 1;
        for (int y = 0; y < size; y++)
        for (int x = 0; x < size; x++)
        {
            double dx = x + 0.5 - c,
                dy = y + 0.5 - c,
                d = Math.Sqrt(dx * dx + dy * dy);
            if (d > r)
                continue;
            bool quarter = dx > -1 && dy < 1; // la pieza: cuadrante de arriba a la derecha (con un poco de la cruz)
            if (off)
            {
                if (d > r - 1.5)
                    img.Set(x, y, 90, 80, 60);
                else
                    img.Set(x, y, 26, 22, 18);
                continue;
            }
            double lit = 0.75 + 0.5 * Math.Clamp((-dx - dy) / r, -1, 1) * 0.5;
            (double, double, double) gold = d > r - 1.5 ? (150, 100, 20) : (230, 180, 60);
            if (!quarter)
                gold = Mul(gold, 0.45);
            if (Math.Abs(d - r * 0.55) < 0.8)
                gold = Mul(gold, 0.6);
            img.Set(x, y, gold.Item1 * lit, gold.Item2 * lit, gold.Item3 * lit);
        }
        return img;
    }

    public static Img Potion()
    {
        var img = new Img(20, 30, false);
        img.Ellipse(10, 20, 8.5, 8.5, (dx, dy) => dy < -0.3 ? (120, 40, 40) : Mul((210, 30, 30), 0.6 + 0.5 * (1 - dx - dy) * 0.5));
        img.Ellipse(7, 16, 2, 3, (dx, dy) => (255, 200, 200), 0.7);
        img.Rect(8, 5, 12, 12, 170, 170, 190);
        img.Rect(7, 2, 13, 5, 120, 80, 40);
        return img;
    }

    public static Img Bolts()
    {
        var img = new Img(34, 18, false);
        for (int k = 0; k < 4; k++)
        {
            int y = 4 + k * 3;
            img.Line(2, y + 1, 28, y - 1, 140, 100, 56, 1.5);
            img.Line(28, y - 1, 32, y - 2, 190, 196, 204, 1.5);
            img.Rect(2, y - 1, 6, y + 2, 200, 40, 30);
        }
        img.Rect(14, 2, 17, 16, 80, 50, 26);
        return img;
    }

    public static Img Bones()
    {
        var img = new Img(40, 20, false);
        img.Ellipse(10, 11, 7, 6, Lit((210, 200, 170)));
        img.Rect(6, 10, 7, 12, 30, 24, 20);
        img.Rect(11, 10, 12, 12, 30, 24, 20);
        img.Rect(8, 14, 10, 15, 40, 30, 24);
        img.Line(18, 16, 37, 10, 200, 190, 160, 2.5);
        img.Line(20, 9, 36, 18, 190, 180, 150, 2.5);
        img.Ellipse(37, 10, 2, 2, (a, b) => (220, 210, 180));
        img.Ellipse(18, 16, 2, 2, (a, b) => (220, 210, 180));
        return img;
    }

    public static Img Barrel()
    {
        var img = new Img(36, 48, false);
        for (int y = 0; y < 48; y++)
        for (int x = 0; x < 36; x++)
        {
            double t = (y - 24) / 24.0;
            double half = 15 + 3 * (1 - t * t);
            double dx = (x + 0.5 - 18) / half;
            if (Math.Abs(dx) > 1)
                continue;
            double lit = 0.55 + 0.6 * (1 - Math.Abs(dx + 0.3));
            (double, double, double) c = (124, 78, 40);
            if ((int)((dx + 1) * 6) % 2 == 0)
                c = Mul(c, 0.9);
            if (Math.Abs(y - 9) < 2 || Math.Abs(y - 38) < 2)
                c = (90, 92, 98);
            img.Set(x, y, c.Item1 * lit, c.Item2 * lit, c.Item3 * lit);
        }
        return img;
    }

    public static Img Banner()
    {
        var img = new Img(48, 96, false);
        for (int y = 0; y < 96; y++)
        for (int x = 0; x < 48; x++)
        {
            double fold = 0.8 + 0.25 * Math.Sin(x * 0.45);
            int tail = y > 80 ? (int)Math.Abs(x - 24) - (96 - y) * 2 : -1; // punta en V
            if (y > 80 && Math.Abs(x - 24) < (y - 80) * 1.5)
                continue;
            (double, double, double) c = (150, 22, 20);
            if (x < 3 || x > 44)
                c = (200, 160, 50);
            img.Set(x, y, c.Item1 * fold, c.Item2 * fold, c.Item3 * fold);
        }
        img.Rect(0, 0, 47, 3, 110, 70, 30);
        // emblema: torre dorada
        img.Rect(18, 30, 29, 58, 220, 180, 60);
        img.Rect(16, 24, 31, 30, 220, 180, 60);
        for (int k = 0; k < 4; k++)
            img.Rect(16 + k * 4, 20, 17 + k * 4, 23, 220, 180, 60);
        img.Rect(22, 46, 25, 58, 120, 20, 16);
        return img;
    }

    public static Img Puff(int frame)
    {
        var img = new Img(16, 16, false);
        double r = 2 + frame * 2.2;
        for (int k = 0; k < 6; k++)
        {
            double a = k * 1.05 + frame,
                d = frame * 1.6;
            img.Ellipse(
                8 + Math.Cos(a) * d,
                8 + Math.Sin(a) * d,
                r * 0.55,
                r * 0.55,
                (dx, dy) => Mul((180, 170, 150), 1 - frame * 0.18),
                0.85
            );
        }
        return img;
    }

    public static Img Blood(int frame)
    {
        var img = new Img(16, 16, false);
        for (int k = 0; k < 7; k++)
        {
            double a = k * 0.9,
                d = 1 + frame * 2.3;
            img.Ellipse(8 + Math.Cos(a) * d, 8 + Math.Sin(a) * d + frame, 2.2 - frame * 0.4, 2.2 - frame * 0.4, (dx, dy) => (170, 10, 10));
        }
        return img;
    }

    /// <summary>La ballesta vista desde detrás (primera persona). fired: sin virote, cuerda adelante.</summary>
    public static Img CrossbowView(bool fired)
    {
        var img = new Img(176, 96, false);
        (double, double, double) wood = (124, 76, 38),
            iron = (150, 156, 166),
            skin = (222, 170, 130);
        // arco (palas): curva de lado a lado, algo más arriba que el centro
        double bowY(double x) => 26 + Math.Pow((x - 88) / 88.0, 2) * (fired ? 22 : 14);
        for (int x = 4; x < 172; x++)
        {
            double y = bowY(x);
            for (int t = -3; t <= 3; t++)
            {
                double k =
                    t < -1 ? 1.3
                    : t > 1 ? 0.6
                    : 1.0;
                img.Set(x, (int)(y + t), iron.Item1 * k, iron.Item2 * k, iron.Item3 * k);
            }
        }
        // cuerda: de punta a punta, tensada hacia la nuez o suelta
        double sy = fired ? 30 : 60;
        img.Line(6, bowY(6), 88, sy, 230, 220, 190, 1.5);
        img.Line(170, bowY(170), 88, sy, 230, 220, 190, 1.5);
        // tablero (cureña): trapecio que se ensancha hacia el jugador
        img.Poly(new (double, double)[] { (80, 20), (96, 20), (122, 96), (54, 96) }, (x, y) =>
        {
            double lit = 0.7 + 0.5 * Math.Clamp((88 - x) / 30.0, -0.6, 0.6);
            double g = 0.85 + 0.15 * Math.Sin(x * 0.9 + y * 0.15);
            return Mul(wood, lit * g * (0.8 + y / 300.0));
        });
        img.Poly(new (double, double)[] { (85, 20), (91, 20), (95, 96), (81, 96) }, (x, y) => Mul(wood, 0.55)); // canal del virote
        // virote cargado
        if (!fired)
        {
            img.Line(88, 8, 88, 62, 150, 106, 60, 3);
            img.Poly(new (double, double)[] { (88, 0), (92, 10), (84, 10) }, (x, y) => iron);
            img.Rect(86, 52, 90, 62, 200, 40, 30);
        }
        // nuez y estribo
        img.Rect(83, 58, 93, 66, 110, 112, 118);
        img.Ellipse(88, 18, 9, 5, (dx, dy) => Mul(iron, 0.9 - dy * 0.2));
        // manos
        img.Ellipse(50, 88, 16, 12, Lit(skin, 0.6));
        img.Ellipse(128, 86, 16, 12, Lit(skin, 0.6));
        img.Rect(40, 92, 60, 96, 110, 70, 40);
        img.Rect(118, 90, 140, 96, 110, 70, 40);
        return img;
    }

    // ------------------------------------------------------------------ los enemigos

    /// <summary>
    /// Los tipos de enemigo, en el orden de sus teselas (cada uno tiene 11: 4 pasos, apuntar, disparar, dolor y 4 de muerte).
    /// </summary>
    public static readonly string[] EnemyNames = { "JAILER", "GUARD", "SOLDIER", "GUNNER", "BOMBER", "CAPTAIN", "LORD" };

    /// <summary>El zombi no estaba en el juego de DOS: sus dibujos van en BODIES.HD, detrás de los cuerpos.</summary>
    public const int Zombie = 7;

    public static Img Jailer(int walk, int pose) => Enemy(0, walk, pose);

    /// <summary>
    /// Un enemigo de frente. type: 0 monje tenebroso (ballesta), 1 monje gris (pistola), 2 monje azul (escopeta),
    /// 3 soldado de la armada con cara de calavera (ametralladora), 4 granadero (dinamita), 5 comandante de camuflaje (bazoka).
    /// walk: 0-3 (paso); pose: 0 andar, 1 apuntar, 2 disparar, 3 dolor, 4 muerto.
    /// Para los cuerpos articulados, que llevan sus propios brazos: 5, muerto, sin brazos ni arma; 6, lo mismo de espaldas.
    /// </summary>
    public static Img Enemy(int type, int walk, int pose)
    {
        if (type <= 2 || type == 4)
            return Monk(walk, pose, type);
        if (type == 5)
            return Commander.Draw(walk, pose);
        if (type == 3)
            return Water.Marine(walk, pose);
        if (type == 6)
            return Lord(walk, pose);
        if (type == Zombie)
            return Forge.Zombie.Draw(walk, pose);
        var img = new Img(48, 80, false);
        (double, double, double) head,
            body,
            cloth,
            boot = (40, 28, 20),
            skin = (210, 150, 110),
            iron = (120, 124, 130),
            trim;
        switch (type)
        {
            // guardia: tabardo azul
            case 1:
                head = (130, 134, 140);
                body = (52, 64, 116);
                cloth = (58, 58, 64);
                trim = (200, 200, 210);
                break;
            // soldado: tabardo rojo
            case 2:
                head = (150, 152, 158);
                body = (132, 34, 28);
                cloth = (70, 60, 50);
                trim = (210, 180, 80);
                break;
            // artillero: verde
            case 3:
                head = (84, 60, 38);
                body = (64, 76, 44);
                cloth = (52, 50, 40);
                trim = (220, 190, 90);
                break;
            // granadero: pañuelo rojo
            case 4:
                head = (160, 30, 26);
                body = (74, 50, 32);
                cloth = (44, 38, 34);
                trim = (190, 40, 30);
                break;
            // capitán: capa morada
            default:
                head = (170, 172, 180);
                body = (104, 34, 86);
                cloth = (40, 30, 40);
                trim = (230, 196, 80);
                break;
        }
        if (pose == 3)
        {
            head = Mul(head, 1.25);
            body = Mix(body, (190, 60, 50), 0.5);
        }
        int bob = walk % 2 == 1 ? 1 : 0;
        // piernas
        int lStep = walk == 1 ? -3
            : walk == 3 ? 2
            : 0,
            rStep = walk == 1 ? 2
            : walk == 3 ? -3
            : 0;
        img.Rect(15, 52 + bob, 22, 74 + lStep, cloth.Item1, cloth.Item2, cloth.Item3);
        img.Rect(26, 52 + bob, 33, 74 + rStep, cloth.Item1 * 0.8, cloth.Item2 * 0.8, cloth.Item3 * 0.8);
        img.Rect(13, 72 + lStep, 23, 78 + lStep, boot.Item1, boot.Item2, boot.Item3);
        img.Rect(25, 72 + rStep, 35, 78 + rStep, boot.Item1 * 0.8, boot.Item2 * 0.8, boot.Item3 * 0.8);
        // la capa del capitán, por detrás
        if (type == 5)
            img.Poly(new (double, double)[] { (11, 24 + bob), (37, 24 + bob), (42, 66 + bob), (6, 66 + bob) }, (x, y) => Mul(body, 0.6));
        // cuerpo: un trapecio sombreado
        img.Poly(new (double, double)[] { (13, 24 + bob), (35, 24 + bob), (38, 56 + bob), (10, 56 + bob) }, (x, y) =>
        {
            double lit = 0.7 + 0.45 * Math.Clamp((24 - x) / 14.0, -1, 1) * 0.6;
            double stitch = (x - 24) % 7 == 0 ? 0.85 : 1;
            if ((type == 1 || type == 2) && (x < 17 || x > 31))
                return Mul(iron, lit * 0.8 * ((x + y) % 3 == 0 ? 0.8 : 1)); // cota de malla a los lados del tabardo
            return Mul(body, lit * stitch);
        });
        if (type == 1 || type == 2 || type == 5)
            img.Rect(23, 26 + bob, 25, 45 + bob, trim.Item1, trim.Item2, trim.Item3); // franja del tabardo
        if (type == 3) // canana cruzada
            for (int k = 0; k < 9; k++)
                img.Rect(14 + k * 2, 27 + k * 3 + bob, 15 + k * 2, 28 + k * 3 + bob, trim.Item1, trim.Item2, trim.Item3);
        img.Rect(10, 46 + bob, 38, 49 + bob, 50, 32, 20); // cinto
        img.Rect(22, 46 + bob, 26, 49 + bob, trim.Item1, trim.Item2, trim.Item3); // hebilla
        // cartuchos de dinamita
        if (type == 4)
            for (int k = 0; k < 4; k++)
                img.Rect(12 + k * 4, 50 + bob, 14 + k * 4, 56 + bob, 180, 30, 24);
        // cabeza
        {
            img.Rect(21, 22 + bob, 27, 26 + bob, skin.Item1 * 0.7, skin.Item2 * 0.7, skin.Item3 * 0.7); // cuello
            img.Ellipse(24, 16 + bob, 7, 8, Lit(skin, 0.6));
            switch (type)
            {
                case 1: // capacete de ala ancha
                    img.Ellipse(24, 10 + bob, 8, 5, Lit(head, 0.7));
                    img.Rect(12, 11 + bob, 36, 13 + bob, head.Item1 * 0.8, head.Item2 * 0.8, head.Item3 * 0.8);
                    break;
                case 2: // morrión con cresta
                    img.Ellipse(24, 10 + bob, 8, 6, Lit(head, 0.7));
                    img.Rect(23, 2 + bob, 25, 9 + bob, head.Item1, head.Item2, head.Item3);
                    img.Poly(new (double, double)[] { (13, 12 + bob), (35, 12 + bob), (38, 10 + bob), (10, 10 + bob) }, (x, y) =>
                        Mul(head, 0.75)
                    );
                    break;
                case 3: // gorro de cuero
                    img.Ellipse(24, 10 + bob, 8, 5, Lit(head, 0.6));
                    img.Rect(16, 11 + bob, 32, 12 + bob, head.Item1 * 0.7, head.Item2 * 0.7, head.Item3 * 0.7);
                    break;
                case 4: // pañuelo anudado
                    img.Ellipse(24, 10 + bob, 8, 4, Lit(head, 0.6));
                    img.Line(31, 10 + bob, 36, 16 + bob, head.Item1 * 0.8, head.Item2 * 0.8, head.Item3 * 0.8, 2);
                    break;
                default: // yelmo con penacho
                    img.Ellipse(24, 11 + bob, 8, 7, Lit(head, 0.7));
                    img.Rect(18, 14 + bob, 30, 15 + bob, 30, 30, 34);
                    img.Ellipse(24, 3 + bob, 4, 4, (a, b) => (200, 30, 30));
                    img.Ellipse(26, 0 + bob, 3, 3, (a, b) => (220, 40, 36));
                    break;
            }
        }
        // ojos
        img.Rect(20, 15 + bob, 22, 16 + bob, 30, 10, 10);
        img.Rect(26, 15 + bob, 28, 16 + bob, 30, 10, 10);
        img.Rect(21, 21 + bob, 27, 22 + bob, 90, 50, 40); // boca/barba
        if (pose == 3)
        {
            img.Rect(19, 14 + bob, 23, 16 + bob, 255, 220, 220);
            img.Rect(25, 14 + bob, 29, 16 + bob, 255, 220, 220);
        }

        // brazos y arma: a la cintura al andar; a la altura del pecho al apuntar
        bool aim = pose == 1 || pose == 2;
        int by = aim ? 30 : 40;
        var arm = Mul(Mix(body, cloth, 0.3), 0.8);
        if (type == 4 && aim)
        {
            // el granadero levanta la dinamita (con la mecha encendida) y la lanza
            int hy = pose == 1 ? 6 : 20,
                hx = pose == 1 ? 38 : 30;
            img.Line(13, 27 + bob, 16, 40 + bob, arm.Item1, arm.Item2, arm.Item3, 4);
            img.Line(35, 27 + bob, hx, hy + bob, arm.Item1 * 0.9, arm.Item2 * 0.9, arm.Item3 * 0.9, 4);
            if (pose == 1)
            {
                img.Rect(hx - 1, hy - 9 + bob, hx + 2, hy + bob, 190, 30, 24);
                img.Ellipse(hx, hy - 11 + bob, 2, 2, (a, b) => (255, 230, 120));
            }
            img.Ellipse(hx, hy + 1 + bob, 3, 2.5, Lit(skin));
            img.Ellipse(16, 41 + bob, 3, 2.5, Lit(skin));
            return img;
        }
        if (type == 5)
        {
            // bazoka al hombro derecho: se ve la boca del tubo
            img.Line(13, 27 + bob, 18, 36 + bob, arm.Item1, arm.Item2, arm.Item3, 4);
            img.Line(35, 27 + bob, 33, 34 + bob, arm.Item1 * 0.9, arm.Item2 * 0.9, arm.Item3 * 0.9, 4);
            img.Ellipse(34, 22 + bob, 7, 7, (a, b) => (70, 82, 56));
            img.Ellipse(34, 22 + bob, 4.5, 4.5, (a, b) => (16, 16, 16));
            if (pose == 2)
                img.Ellipse(34, 22 + bob, 7, 6, (a, b) => (255, 220, 140), 0.9);
            img.Ellipse(18, 37 + bob, 3, 2.5, Lit(skin));
            img.Ellipse(32, 35 + bob, 3, 2.5, Lit(skin));
            return img;
        }
        img.Line(13, 27 + bob, 16, by + bob, arm.Item1, arm.Item2, arm.Item3, 4);
        img.Line(35, 27 + bob, 32, by + bob, arm.Item1 * 0.9, arm.Item2 * 0.9, arm.Item3 * 0.9, 4);
        switch (type)
        {
            case 1: // pistola
                img.Rect(21, by - 4 + bob, 27, by + 2 + bob, 40, 40, 44);
                img.Rect(22, by + 2 + bob, 25, by + 7 + bob, 90, 56, 30);
                if (aim)
                    img.Ellipse(24, by - 2 + bob, 1.5, 1.5, (a, b) => (8, 8, 8));
                break;
            case 2: // escopeta: de frente, los dos cañones
                if (aim)
                {
                    img.Rect(19, by - 4 + bob, 29, by + 3 + bob, 60, 60, 66);
                    img.Ellipse(22, by - 1 + bob, 2, 2, (a, b) => (6, 6, 6));
                    img.Ellipse(26, by - 1 + bob, 2, 2, (a, b) => (6, 6, 6));
                    img.Line(24, by + 3 + bob, 30, by + 14 + bob, 110, 70, 36, 3);
                }
                else
                {
                    img.Line(10, by + 8 + bob, 40, by - 12 + bob, 70, 70, 76, 2);
                    img.Line(10, by + 8 + bob, 20, by + 2 + bob, 110, 70, 36, 4);
                }
                break;
            case 3: // ametralladora con tambor
                img.Rect(15, by - 5 + bob, 33, by + 3 + bob, 44, 46, 50);
                img.Ellipse(24, by + 6 + bob, 6, 4, (a, b) => (60, 62, 66));
                if (aim)
                    img.Ellipse(24, by - 1 + bob, 2.5, 2.5, (a, b) => (6, 6, 6));
                break;
            case 4: // granadero andando: la dinamita en la mano
                img.Rect(31, by - 7 + bob, 34, by + 1 + bob, 190, 30, 24);
                break;
        }
        if (pose == 2) // fogonazo
        {
            double r =
                type == 3 ? 8
                : type == 2 ? 7
                : 5;
            img.Ellipse(24, by - 1 + bob, r, r * 0.8, (a, b) => (255, 240, 180), 0.9);
        }
        img.Ellipse(16, by + 1 + bob, 3, 2.5, Lit(skin));
        img.Ellipse(32, by + 1 + bob, 3, 2.5, Lit(skin));
        return img;
    }

    /// <summary>
    /// El monje tenebroso: hábito negro hasta el suelo, la cara tapada (dentro de la capucha solo hay negrura y dos ascuas)
    /// y los grilletes rotos de los que se ha soltado, con los eslabones colgando. Lleva una ballesta.
    /// type: 0 pardo, con ballesta; 1 gris, con pistola; 2 azul oscuro, con escopeta;
    /// 4 el granadero: hábito granate chamuscado, una calavera ennegrecida en la capucha y dinamita cruzada al pecho. pose 4:
    /// muerto (se apagan las ascuas).
    /// </summary>
    static Img Monk(int walk, int pose, int type = 0)
    {
        var img = new Img(48, 80, false);
        (double, double, double) robe = (92, 76, 70),
            hood = (80, 64, 60),
            rope = (196, 172, 122),
            bone = (206, 194, 166),
            iron = (136, 142, 150),
            wood = (112, 70, 36);
        // el de la pistola, de gris
        if (type == 1)
        {
            robe = (128, 130, 136);
            hood = (112, 114, 120);
        }
        // el de la escopeta, de azul oscuro
        if (type == 2)
        {
            robe = (34, 48, 108);
            hood = (28, 40, 92);
        }
        // el granadero, de granate casi negro
        if (type == 4)
        {
            robe = (88, 26, 26);
            hood = (64, 18, 20);
            rope = (122, 92, 60);
        }
        if (pose == 3)
        {
            robe = Mix(robe, (150, 24, 20), 0.3);
            hood = Mix(hood, (150, 24, 20), 0.25);
        }
        int bob = walk % 2 == 1 ? 1 : 0,
            sway = walk == 1 ? -2
            : walk == 3 ? 2
            : 0; // el bajo del hábito va de lado a lado
        bool aim = pose == 1 || pose == 2;
        // la punta del pie que asoma
        if (sway != 0)
            img.Ellipse(24 - sway * 3, 77, 4, 2.5, (a, b) => Mul(bone, 0.55));
        // hábito: se abre hacia el suelo, con pliegues hondos y el bajo deshilachado
        img.Poly(
            new (double, double)[] { (14, 24 + bob), (34, 24 + bob), (36, 46 + bob), (41 + sway, 78), (7 + sway, 78), (12, 46 + bob) },
            (x, y) =>
            {
                double t = Math.Clamp((y - 24) / 54.0, 0, 1),
                    cx = 24 + sway * t,
                    u = (x - cx) / (10 + 7 * t);
                double fold = y > 46 ? Math.Sin((x - cx) / (1 + 0.35 * t) * 1.15) : 0.4 * Math.Sin((x - 24) * 0.8 + (y - 24) * 0.12);
                return Mul(robe, (0.86 - 0.42 * u) * (1 + 0.32 * fold) * (1 - 0.3 * t));
            }
        );
        for (int x = 0; x < 48; x++) // jirones del bajo
        {
            int cut = (int)(Noise.Rand(x / 2, 3, 41) * 5);
            for (int y = 79 - cut; y < 80; y++)
                img.Erase(x, y);
            // el bajo, quemado
            if (type == 4 && x is > 6 and < 42)
                for (int y = 58; y < 79 - cut; y++)
                    img.Shade(x, y, 1 - 0.75 * Math.Clamp((y - 60 - 7 * Noise.Rand(x / 3, 5, 44)) / 14, 0, 1));
            if (type == 4 && pose < 4 && img.A[Math.Max(77 - cut, 0) * 48 + x] > 0.5 && Noise.Rand(x, 9, 45) > 0.55)
                img.Set(x, 78 - cut, 255, 110 + 60 * Noise.Rand(x, 2, 46), 30); // y con brasas
        }
        // cuerda a la cintura, con los cabos colgando y un nudo
        img.Rect(12, 46 + bob, 36, 47 + bob, rope.Item1, rope.Item2, rope.Item3);
        for (int x = 12; x <= 36; x += 3)
            img.Set(x, 47 + bob, 120, 100, 66);
        if (pose != 6)
        {
            img.Line(27, 48 + bob, 28 + sway * 0.5, 63 + bob, rope.Item1 * 0.85, rope.Item2 * 0.85, rope.Item3 * 0.85, 1);
            img.Line(29, 48 + bob, 31 + sway * 0.5, 59 + bob, rope.Item1 * 0.7, rope.Item2 * 0.7, rope.Item3 * 0.7, 1);
            img.Ellipse(28, 47 + bob, 2.5, 2.5, Lit(rope, 0.7));
        }
        // esclavina sobre los hombros y capucha acabada en pico
        img.Poly(
            new (double, double)[]
            {
                (17, 19 + bob),
                (31, 19 + bob),
                (38, 32 + bob),
                (30, 35 + bob),
                (24, 38 + bob),
                (18, 35 + bob),
                (10, 32 + bob),
            },
            (x, y) => Mul(hood, 1.0 - 0.03 * (x - 24) - 0.012 * (y - 19))
        );
        img.Poly(
            new (double, double)[]
            {
                (22, 0 + bob),
                (26, 0 + bob),
                (33, 9 + bob),
                (35, 20 + bob),
                (31, 28 + bob),
                (17, 28 + bob),
                (13, 20 + bob),
                (15, 9 + bob),
            },
            (x, y) => Mul(hood, 1.22 - 0.045 * (x - 20) - 0.012 * y)
        );
        if (pose == 6)
        {
            img.Line(24, 2, 24, 27, hood.Item1 * 0.6, hood.Item2 * 0.6, hood.Item3 * 0.6, 1); // la costura de la capucha
            return img;
        }
        // la cara tapada: un hueco negro con el borde de la capucha marcado
        img.Ellipse(24, 17.5 + bob, 7.6, 9.6, (a, b) => Mul(hood, a < 0 ? 1.55 : 0.6));
        img.Ellipse(24, 18 + bob, 6.4, 8.6, (a, b) => (5, 4, 6));
        (double, double, double) ember =
            pose >= 4 ? (5, 4, 6)
            : pose == 3 ? (255, 210, 150)
            : aim ? (255, 86, 40)
            : (190, 40, 24);
        img.Rect(21, 17 + bob, 21, 17 + bob, ember.Item1, ember.Item2, ember.Item3);
        img.Rect(26, 17 + bob, 26, 17 + bob, ember.Item1, ember.Item2, ember.Item3);
        if (aim)
        {
            img.Set(22, 17 + bob, 150, 30, 16);
            img.Set(25, 17 + bob, 150, 30, 16);
        }
        if (type == 4)
            Skull(img, bob, pose);

        // mangas anchas que caen, ballesta y manos de hueso
        int by = aim ? 32 : 42;
        if (type == 4)
            Bandolier(img, bob);
        if (pose == 5)
            return img;
        bool raised = type == 4 && pose == 1; // el granadero levanta el brazo para lanzar
        if (raised)
            img.Poly(new (double, double)[] { (32, 27 + bob), (37, 34 + bob), (44, 27 + bob), (43, 15 + bob), (36, 15 + bob) }, (x, y) =>
                Mul(robe, 0.95 - 0.02 * (x - 32))
            );
        foreach (int sx in new[] { -1, 1 })
        {
            if (raised && sx > 0)
                continue;
            double k = sx < 0 ? 0.95 : 0.68,
                hx = 24 + sx * 9;
            img.Poly(
                new (double, double)[]
                {
                    (24 + sx * 9, 26 + bob),
                    (24 + sx * 14, 28 + bob),
                    (24 + sx * 15, by + 7 + bob),
                    (24 + sx * 9, by + 3 + bob),
                    (24 + sx * 7, by - 2 + bob),
                },
                (x, y) => Mul(robe, k)
            );
            img.Ellipse(24 + sx * 11.5, by + 3 + bob, 3.5, 2.5, (a, b) => (16, 12, 12)); // la boca de la manga
        }
        // las armas son modelos 3D: en escorzo al andar y casi de frente al apuntar
        Held.Shadow(img, 24, by + 3 + bob, 13, 9);
        if (type == 0)
            Held.Put(img, Held.Crossbow, pose != 2, 24, by + (aim ? 2 : 0) + bob, 66, aim ? 9 : 16, aim ? 13 : 30);
        else if (type == 1)
        {
            var m = Held.Put(img, Held.Pistol, false, 24, by + bob, 125, aim ? 22 : 52, aim ? 14 : 24);
            if (pose == 2)
                Held.Flash(img, m.x, m.y, 6);
        }
        else if (type == 2)
        {
            var m = Held.Put(img, Held.Shotgun, false, 24, by + 1 + bob, aim ? 74 : 60, aim ? 19 : -43, aim ? 14 : 17);
            if (pose == 2)
                Held.Flash(img, m.x, m.y, 9);
        }
        else if (raised)
        {
            var m = Held.Put(img, Held.Dynamite, true, 39.5, 10 + bob, 54, 25, 8, 6);
            img.Ellipse(m.x, m.y, 3.4, 3.4, (a, b) => (255, 170, 50), 0.4);
        }
        else if (pose is 0 or 3)
            Held.Put(img, Held.Dynamite, true, 32, by - 1 + bob, 82, 28, 12, 10);
        foreach (int sx in new[] { -1, 1 })
        {
            if (raised && sx > 0)
            {
                img.Ellipse(39.5, 14 + bob, 3.2, 2.6, Lit(bone));
                for (int k = 0; k < 3; k++)
                    img.Line(
                        37,
                        12 + k * 2 + bob,
                        42,
                        12 + k * 2 + bob,
                        bone.Item1 * (1 - k * 0.14),
                        bone.Item2 * (1 - k * 0.14),
                        bone.Item3 * (1 - k * 0.14),
                        1
                    );
                continue;
            }
            int hx = 24 + sx * 7,
                y0 = by + 2 + bob;
            for (int k = 0; k < 3; k++)
                img.Line(
                    hx,
                    y0 + k * 2 - 1,
                    24 + sx * 3,
                    y0 + k * 2 - 1,
                    bone.Item1 * (1 - k * 0.12),
                    bone.Item2 * (1 - k * 0.12),
                    bone.Item3 * (1 - k * 0.12),
                    1
                ); // dedos
            // el grillete en la muñeca y la cadena rota
            int wx = 24 + sx * 10;
            img.Rect(wx - 1, y0 - 2, wx + 1, y0 + 4, iron.Item1, iron.Item2, iron.Item3);
            img.Rect(wx + 1, y0 - 2, wx + 1, y0 + 4, iron.Item1 * 0.5, iron.Item2 * 0.5, iron.Item3 * 0.5);
            int links = sx < 0 ? 5 : 3; // se partió por un lado: un cabo es más largo
            for (int k = 0; k < links; k++)
            {
                int ly = y0 + 5 + k * 3,
                    lx = wx + (int)Math.Round(sway * 0.35 * k);
                double v = k % 2 == 0 ? 1.15 : 0.75;
                if (k % 2 == 0)
                {
                    img.Rect(lx - 1, ly, lx + 1, ly + 2, iron.Item1 * v, iron.Item2 * v, iron.Item3 * v);
                    img.Set(lx, ly + 1, 14, 12, 14);
                }
                else
                    img.Rect(lx, ly, lx, ly + 2, iron.Item1 * v, iron.Item2 * v, iron.Item3 * v);
            }
        }
        return img;
    }

    /// <summary>La cara del granadero: una calavera tiznada que asoma de la negrura, con brasas en las cuencas.</summary>
    static void Skull(Img img, int bob, int pose)
    {
        (double, double, double) bone = pose == 3 ? (214, 150, 120) : (158, 136, 108);
        img.Ellipse(24, 18 + bob, 5.4, 6.2, (a, b) => Mul(bone, Math.Clamp(0.62 + 0.5 * b - 0.35 * a, 0.12, 1.1)));
        img.Poly(new (double, double)[] { (20.5, 21 + bob), (27.5, 21 + bob), (26.5, 27 + bob), (21.5, 27 + bob) }, (x, y) =>
            Mul(bone, 0.95 - 0.06 * (x - 21))
        );
        foreach (int sx in new[] { -1, 1 })
        {
            double ex = 24 + sx * 2.5;
            img.Ellipse(ex, 17.5 + bob, 1.9, 2.1, (a, b) => (8, 4, 5));
            if (pose >= 4)
                continue;
            img.Ellipse(ex, 17.7 + bob, 2.6, 2.6, (a, b) => (255, 90, 20), 0.28);
            img.Ellipse(ex, 17.8 + bob, 1.1, 1.1, (a, b) => (255, 150 - 60 * (a * a + b * b), 40));
        }
        img.Poly(new (double, double)[] { (24, 19.5 + bob), (25.2, 22 + bob), (22.8, 22 + bob) }, (x, y) => (18, 10, 10));
        img.Line(20.5, 24 + bob, 26.5, 24 + bob, 20, 10, 10, 1);
        for (int x = 21; x <= 27; x += 2)
            img.Line(x, 23 + bob, x, 25 + bob, 40, 24, 20, 0.6);
        img.Line(26, 12.5 + bob, 24, 15.5 + bob, 34, 20, 18, 0.6); // una grieta en la frente
    }

    /// <summary>La correa con cartuchos de dinamita, de hombro a cadera, y otros cuatro al cinto.</summary>
    static void Bandolier(Img img, int bob)
    {
        img.Line(15, 29 + bob, 33, 45 + bob, 40, 24, 16, 4);
        for (int k = 0; k < 5; k++)
            Held.Put(img, Held.Stick, false, 16.5 + k * 3.7, 31 + k * 3.2 + bob, 62, 0, 0, -38);
        for (int k = 0; k < 4; k++)
            Held.Put(img, Held.Stick, false, 15 + k * 3.6 + (k > 1 ? 7 : 0), 51 + bob, 58, 0, 0, k * 4 - 6);
    }

    /// <summary>
    /// El jefe: el Señor de la Fortaleza. Armadura negra de placas, yelmo con cuernos y ojos rojos que brillan,
    /// capa granate y un cañón de dos bocas que sujeta con las dos manos. (El juego lo dibuja más grande.)
    /// </summary>
    static Img Lord(int walk, int pose)
    {
        var img = new Img(48, 80, false);
        (double, double, double) plate = (46, 46, 56),
            edge = (120, 120, 136),
            cape = (96, 14, 20),
            gold = (200, 150, 50),
            eye = (255, 60, 30);
        if (pose == 3)
        {
            plate = Mix(plate, (200, 40, 30), 0.45);
            edge = Mix(edge, (255, 120, 100), 0.4);
        }
        if (pose >= 5)
            eye = (62, 12, 10); // apagados
        int bob = walk % 2 == 1 ? 1 : 0;
        int lStep = walk == 1 ? -3
            : walk == 3 ? 2
            : 0,
            rStep = walk == 1 ? 2
            : walk == 3 ? -3
            : 0;
        // capa por detrás, que llega casi al suelo
        img.Poly(new (double, double)[] { (9, 20 + bob), (39, 20 + bob), (46, 76 + bob), (2, 76 + bob) }, (x, y) =>
            Mul(cape, 0.55 + 0.25 * Math.Sin(x * 0.9))
        );
        // piernas acorazadas
        img.Rect(13, 50 + bob, 22, 74 + lStep, plate.Item1 * 1.1, plate.Item2 * 1.1, plate.Item3 * 1.1);
        img.Rect(26, 50 + bob, 35, 74 + rStep, plate.Item1 * 0.85, plate.Item2 * 0.85, plate.Item3 * 0.85);
        img.Rect(13, 60 + bob + (lStep < 0 ? lStep : 0), 22, 62 + bob, edge.Item1, edge.Item2, edge.Item3); // rodilleras
        img.Rect(26, 60 + bob + (rStep < 0 ? rStep : 0), 35, 62 + bob, edge.Item1 * 0.8, edge.Item2 * 0.8, edge.Item3 * 0.8);
        img.Rect(11, 72 + lStep, 23, 79 + lStep, 24, 24, 28);
        img.Rect(25, 72 + rStep, 37, 79 + rStep, 20, 20, 24);
        // peto ancho con hombreras de pinchos
        img.Poly(new (double, double)[] { (10, 20 + bob), (38, 20 + bob), (36, 52 + bob), (12, 52 + bob) }, (x, y) =>
        {
            double lit = 0.75 + 0.4 * Math.Clamp((24 - x) / 12.0, -1, 1) * 0.6;
            return Mul(plate, lit * (y % 8 == 0 ? 0.75 : 1));
        });
        img.Line(24, 22 + bob, 24, 50 + bob, edge.Item1, edge.Item2, edge.Item3, 1.5);
        img.Ellipse(24, 34 + bob, 5, 5, (a, b) => Mul(gold, 0.9 - 0.2 * b)); // medallón
        img.Ellipse(24, 34 + bob, 2, 2, (a, b) => eye);
        foreach (int sx in new[] { -1, 1 })
        {
            img.Ellipse(24 + sx * 14, 22 + bob, 7, 5, (a, b) => Mul(plate, 1.2 - 0.3 * b));
            img.Poly(new (double, double)[] { (24 + sx * 12, 18 + bob), (24 + sx * 16, 18 + bob), (24 + sx * 18, 9 + bob) }, (x, y) =>
                edge
            ); // pincho
        }
        img.Rect(11, 49 + bob, 37, 52 + bob, 30, 22, 16);
        img.Rect(21, 49 + bob, 27, 52 + bob, gold.Item1, gold.Item2, gold.Item3);
        if (pose == 6) // por detrás, la capa lo tapa todo menos el yelmo
            img.Poly(new (double, double)[] { (11, 20), (37, 20), (46, 76), (2, 76) }, (x, y) =>
                Mul(cape, 0.75 + 0.3 * Math.Sin((x - 24) * (1.2 - y * 0.008)))
            );
        // yelmo cerrado con cuernos curvos
        img.Ellipse(24, 12 + bob, 9, 10, (a, b) => Mul(plate, 1.1 - 0.35 * b));
        foreach (int sx in new[] { -1, 1 })
        {
            double px = 24 + sx * 8,
                py = 8 + bob;
            for (int k = 0; k < 6; k++)
            {
                double nx = px + sx * 2.2,
                    ny = py - 2 + k * 0.2 - (k > 3 ? -1.5 : 0);
                img.Line(px, py, nx, ny, 200 - k * 12, 190 - k * 14, 160 - k * 16, 3 - k * 0.35);
                px = nx;
                py = ny;
            }
        }
        if (pose == 6)
            return img;
        img.Rect(17, 12 + bob, 31, 13 + bob, 8, 6, 6); // visera
        img.Rect(19, 12 + bob, 22, 13 + bob, eye.Item1, eye.Item2, eye.Item3);
        img.Rect(26, 12 + bob, 29, 13 + bob, eye.Item1, eye.Item2, eye.Item3);
        // el brillo de los ojos
        if (pose < 5)
        {
            img.Ellipse(20.5, 12.5 + bob, 3, 2, (a, b) => eye, 0.35);
            img.Ellipse(27.5, 12.5 + bob, 3, 2, (a, b) => eye, 0.35);
        }
        for (int k = -2; k <= 2; k++)
            img.Rect(24 + k * 2.5 - 0.5, 15 + bob, 24 + k * 2.5 + 0.5, 19 + bob, 10, 8, 8); // respiraderos
        if (pose == 5)
            return img;
        // (el arma, en 3D) el cañón de dos bocas: a la cadera al andar, al pecho al apuntar
        bool aim = pose == 1 || pose == 2;
        int by = aim ? 30 : 40;
        img.Line(11, 24 + bob, 15, by + 2 + bob, plate.Item1 * 1.2, plate.Item2 * 1.2, plate.Item3 * 1.2, 5);
        img.Line(37, 24 + bob, 33, by + 2 + bob, plate.Item1, plate.Item2, plate.Item3, 5);
        Held.Shadow(img, 24, by + 4 + bob, 14, 9);
        var mz = Held.Put(img, Held.Cannon, false, 24, by + bob, 98, aim ? 16 : 42, aim ? 14 : 20);
        if (pose == 2)
        {
            Held.Flash(img, mz.x - 5, mz.y, 8);
            Held.Flash(img, mz.x + 5, mz.y, 8);
        }
        // guanteletes
        img.Ellipse(15, by + 3 + bob, 3.5, 3, (a, b) => (30, 30, 36));
        img.Ellipse(33, by + 3 + bob, 3.5, 3, (a, b) => (30, 30, 36));
        return img;
    }

    /// <summary>Gira una imagen alrededor de su pie (para la caída) y la recoloca en un lienzo nuevo.</summary>
    public static Img Rotate(Img src, double degrees, int w, int h, double pivotX, double pivotY, int outX, int outY)
    {
        var dst = new Img(w, h, false);
        double a = degrees * Math.PI / 180,
            ca = Math.Cos(a),
            sa = Math.Sin(a);
        for (int y = 0; y < h; y++)
        for (int x = 0; x < w; x++)
        {
            double dx = x + 0.5 - outX,
                dy = y + 0.5 - outY;
            double sx = dx * ca + dy * sa + pivotX,
                sy = -dx * sa + dy * ca + pivotY;
            int ix = (int)Math.Floor(sx),
                iy = (int)Math.Floor(sy);
            if ((uint)ix >= src.W || (uint)iy >= src.H)
                continue;
            int i = iy * src.W + ix;
            if (src.A[i] > 0.5)
                dst.Set(x, y, src.R[i], src.G[i], src.B[i]);
        }
        dst.Remap(src, (x, y) =>
        {
            double dx = x - outX,
                dy = y - outY;
            return (dx * ca + dy * sa + pivotX, -dx * sa + dy * ca + pivotY);
        });
        return dst;
    }

    /// <summary>Muerte: 0 retrocede, 1 de rodillas, 2 cayendo, 3 en el suelo (con sangre).</summary>
    public static Img JailerDeath(int frame) => EnemyDeath(0, frame);

    public static Img EnemyDeath(int type, int frame)
    {
        var body = Enemy(type, 0, (type <= 2 || type == 4) && frame > 0 ? 4 : 3);
        if (type == 4 && frame == 2)
            return Rotate(body, 55, 80, 56, 24, 78, 21, 52);
        if (type == 4 && frame == 3) // mismo tamaño que tenía: el juego cuenta con él
        {
            var m = new Img(88, 28, false);
            m.Ellipse(50, 25, 34, 3, (a, b) => (110, 6, 6), 0.9);
            m.Draw(Rotate(body, 90, 88, 28, 24, 78, 5, 13), 0, 0);
            return m;
        }
        if (type <= 2 && frame == 2)
            return Rotate(body, 55, 96, 60, 24, 78, 26, 57); // el hábito y la capucha abultan más
        if (type <= 2 && frame == 3)
        {
            var m = new Img(88, 36, false);
            m.Ellipse(50, 32, 34, 3.5, (a, b) => (110, 6, 6), 0.9);
            m.Draw(Rotate(body, 90, 88, 36, 24, 78, 5, 21), 0, 0);
            return m;
        }
        switch (frame)
        {
            case 0:
                return Rotate(body, -8, 56, 80, 24, 78, 28, 79);
            case 1:
            {
                // de rodillas: se recorta la parte de las piernas
                var k = new Img(48, 64, false);
                for (int y = 0; y < 56; y++)
                for (int x = 0; x < 48; x++)
                {
                    int i = y * 48 + x;
                    if (body.A[i] > 0.5)
                        k.Set(x, y + 8, body.R[i] * 0.9, body.G[i] * 0.9, body.B[i] * 0.9);
                }
                k.Remap(body, (x, y) => (x, y - 8), 0.9);
                return k;
            }
            case 2:
                return Rotate(body, 55, 80, 56, 24, 78, 20, 55);
            default:
            {
                var c = Rotate(body, 90, 88, 28, 24, 78, 6, 27);
                var o = new Img(88, 28, false);
                o.Ellipse(50, 25, 34, 3.5, (a, b) => (110, 6, 6), 0.9);
                o.Draw(c, 0, 0);
                return o;
            }
        }
    }
}

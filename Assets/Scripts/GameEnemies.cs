using System;
using UnityEngine;

public sealed partial class Game
{
    public const int Jailer = 0,
        Guard = 1,
        Soldier = 2,
        Gunner = 3,
        Bomber = 4,
        Captain = 5,
        Lord = 6,
        Piranha = 7,
        Zombie = 8;
    public const int EWander = 0,
        EAim = 1,
        EFire = 2,
        EPain = 3,
        EDie = 4,
        EBuried = 5, // los zombis: bajo tierra, esperando, y saliendo de ella
        ERise = 6;
    const int FAim = 4,
        FFire = 5,
        FPain = 6,
        FDie = 7;
    static readonly int[] hp =  { 60, 50, 80, 90, 60, 160, 1600, 24, 110 },
        aim =  { 16, 10, 20, 12, 24, 30, 14, 0, 22 },
        eScore =  { 100, 100, 150, 200, 150, 400, 5000, 75, 125 },
        dropPic =  { T.AMMO_BOLTS, T.AMMO_BULLETS, T.AMMO_SHELLS, T.AMMO_BULLETS, T.AMMO_TNT, T.AMMO_ROCKETS, T.AMMO_ROCKETS, 0, 0 },
        dropLot =  { 20, 21, 22, 21, 24, 23, 23, 0, 0 };
    static readonly string[] eSound = { "JXBOW", "PISTOL", "SHOTGUN", "MG", "THROW", "ROCKET", "MG", "BITE", "KNIFE" };
    public Spr Boss;
    public bool BossAwake,
        BossDead;
    public const int LordStride = 56; // lo que dura su zancada, dos pasos
    public static int BossHp => hp[Lord];

    static int EPic(Spr s, int f) =>
        s.Type == Zombie
            ? T.ZOMBIE + Math.Min(f, FPain) // muerto no usa dibujo: es un cuerpo
            : (s.Type == Piranha ? T.PIRANHA : T.JAILER + s.Type * 11) + f;

    float ToMe(Spr s) => AngleTo(X - s.X, Y - s.Y);

    void InitEnemies()
    {
        Boss = null;
        BossAwake = BossDead = false;
        foreach (var s in W.Sprites)
        {
            if (s.Stat != Stat.Enemy)
                continue;
            NumEnemies++;
            s.Type = s.Lotag >= 0 && s.Lotag <= Zombie ? s.Lotag : 0;
            if (s.Type == Lord)
                Boss = s;
            s.Hp = hp[s.Type];
            s.State = EWander;
            s.Timer = 40 + R(64);
            s.Cool = R(64);
            if (s.Type == Zombie)
                Bury(s);
        }
    }

    /// <summary>Dónde le han dado, en píxeles de su dibujo desde los pies; o desde dónde lo ha alcanzado una explosión.</summary>
    struct Wound
    {
        public bool Shot,
            Blast;
        public float X,
            Y,
            Push; // lo que empuja ese impacto
        public int Weapon;
    }

    Wound WoundAt(Spr s, World.Hit h)
    {
        float a = ToMe(s),
            dx = h.X - s.X,
            dy = h.Y - s.Y;
        return new Wound
        {
            Shot = true,
            Weapon = Weapon,
            Push = push[Weapon] / Math.Max(pellets[Weapon], 1),
            X = (dy * Cos(a) - dx * Sin(a)) * 4 / s.Rep,
            Y = (s.Z - h.Z) / (4f * s.Rep),
        };
    }

    void KillEnemy(Spr s, Wound w = default)
    {
        s.State = EDie;
        s.Timer = 0;
        s.Pic = EPic(s, FDie);
        s.Cstat &= ~257;
        sfx.At(s.Type == Piranha ? "KNIFEHIT" : "JDEATH", s.X, s.Y, s.Z, s.Type == Zombie ? Hoarse : 1);
        Kills++;
        AddScore(eScore[s.Type]);
        if (s.Type == Lord)
        {
            for (int i = 0; i < 4; i++)
                Blast(s.X + R(256) - 128, s.Y + R(256) - 128, s.Z - R(512) * 16, 76);
            sfx.At("EXPLODE", s.X, s.Y, s.Z);
            BossDead = true;
            if (Pieces >= NumPieces)
                UnlockExit();
            else
                Say("¡EL SEÑOR DE LA FORTALEZA HA CAÍDO!");
        }
        Topple(s, w);
        if (s.Type == Piranha || s.Type == Zombie || (s.Type == Jailer && R(2) == 0))
            return;
        // lo que suelta, a un lado: que no quede dentro del cuerpo
        float Room(float a) => W.Ray(s.X, s.Y, s.Z - 1024, Cos(a), Sin(a), 0, 400, false).Dist;
        float side = s.Ang + 512;
        if (Room(side + 1024) > Room(side))
            side += 1024;
        float off = Mathf.Clamp(Room(side) - 60, 0, 130 + R(40)),
            px = s.X + Cos(side) * off,
            py = s.Y + Sin(side) * off;
        int k = W.SectAt(px, py);
        var d = Spawn(px, py, k < 0 ? s.Z : W.Sectors[k].Floor, dropPic[s.Type], Stat.Pickup, 15);
        if (d != null)
            d.Lotag = dropLot[s.Type];
    }

    public const int PoolTicks = 90; // lo que tarda en crecer el charco

    /// <summary>
    /// Cómo cae, según dónde le han dado, y hacia dónde: si no cabe donde toca, hacia donde haya sitio para el cuerpo entero. Ang
    /// queda hacia la cabeza, Burst hacia donde miraba y VX y VY son el camino del centro del cuerpo hasta su sitio.
    /// </summary>
    void Topple(Spr s, Wound w)
    {
        float back = ToMe(s) + 1024;
        s.Burst = (int)ToMe(s);
        s.VX = s.VY = 0;
        if (s.Type == Piranha)
            return;
        if (!w.Shot) // sin herida que mirar, al pecho
            (w.X, w.Y) = (w.Blast ? w.X : R(9) - 4, w.Blast ? w.Y : 44);
        int kind;
        if (w.Blast) // X e Y, de dónde viene
        {
            float away = AngleTo(s.X - w.X, s.Y - w.Y);
            kind = Mathf.Abs(AngDiff(away - back)) <= 512 ? Agony.Blown : Agony.Tumble;
            back = away;
            (w.X, w.Y) = (R(13) - 6, 40);
        }
        else
            kind =
                w.Y >= 56 ? Agony.Head
                : w.Y < 30 ? Agony.Leg
                : Mathf.Abs(w.X) > 8.5f ? Agony.Arm
                : w.Y >= 41 ? Agony.Chest
                : Agony.Belly;
        Agony.Set(s, kind, w.Weapon, w.X, w.Y);
        // además de caer, sale despedido: entero de cerca y menos cuanto más lejos
        float far = w.Shot ? push[w.Weapon] * Mathf.Clamp(1.2f - Dist(s.X - X, s.Y - Y) / 4000, 0.3f, 1) * Heft(s) : 0,
            outX = Cos(back) * far,
            outY = Sin(back) * far;
        s.PushX = s.PushY = 0;
        if (kind == Agony.Belly)
            back += 1024;
        back += R(160) - 80; // que no caigan todos igual
        float half = Spr.BodyLong * s.Rep / 4f,
            wide = Spr.BodyWide * s.Rep / 4f,
            floor = W.Sectors[s.Sect].Floor;
        int least = int.MaxValue;
        for (int i = 0; i < 16 && least > 0; i++)
        for (int j = 0; j < 5 && least > 0; j++)
        for (int p = 2; p >= 0 && least > 0; p--)
        {
            if (far <= 0 && p > 0)
                continue;
            float a = back + (i + 1) / 2 * (i % 2 == 0 ? -128 : 128),
                // los pies, quietos (de rodillas y de bruces, las rodillas); o resbalan hacia delante
                go = half * (1 - j * 0.5f) - (kind == Agony.Belly && j == 0 ? 4f * s.Rep : 0);
            float x0 = s.X + outX * p / 2,
                y0 = s.Y + outY * p / 2;
            if (p > 0 && !W.CanSee(s.X, s.Y, floor - 2048, x0, y0, floor - 2048))
                continue;
            int bad = 0;
            for (int u = -2; u <= 2; u++)
            for (int v = -1; v <= 1; v++)
            {
                float along = go + u * (half + 16) / 2,
                    across = v * (wide + 16);
                if (!W.Bare(x0 + Cos(a) * along - Sin(a) * across, y0 + Sin(a) * along + Cos(a) * across, floor))
                    bad++;
            }
            if (bad >= least)
                continue;
            least = bad;
            s.Ang = Mathf.Repeat(a, 2048);
            s.VX = Cos(a) * go;
            s.VY = Sin(a) * go;
            s.PushX = x0 - s.X;
            s.PushY = y0 - s.Y;
        }
    }

    // el jefe pesa lo suyo, y una piraña no tiene donde apoyarse
    static float Heft(Spr s) => s.Type == Lord ? 0.25f : 1;

    const float PushMax = 340;

    /// <summary>Un impacto lo echa hacia atrás; los de una misma perdigonada se suman.</summary>
    void Knock(Spr s, Wound w)
    {
        float a = w.Blast ? AngleTo(s.X - w.X, s.Y - w.Y) : ToMe(s) + 1024;
        s.PushX += Cos(a) * w.Push * Heft(s);
        s.PushY += Sin(a) * w.Push * Heft(s);
        float all = Dist(s.PushX, s.PushY);
        if (all > PushMax)
        {
            s.PushX *= PushMax / all;
            s.PushY *= PushMax / all;
        }
    }

    /// <summary>Un movimiento del empujón: fuerte al principio, y se va frenando.</summary>
    void Pushed(Spr s)
    {
        float k = Dist(s.PushX, s.PushY) < 4 ? 1 : 0.2f,
            dx = s.PushX * k,
            dy = s.PushY * k;
        s.PushX -= dx;
        s.PushY -= dy;
        if (s.State == EDie)
            W.Move(ref s.X, ref s.Y, dx, dy, 40, Feet(s), Feet(s) - 416 * 16, StepZ, s);
        else
            MoveEnemy(s, dx, dy);
    }

    // un zombi que cae a medio salir aún tiene los pies bajo el suelo
    float Feet(Spr s) => Mathf.Min(s.Z, W.Sectors[s.Sect].Floor);

    const int FishTicks = 18;

    /// <summary>Un movimiento de la caída; al acabar, el cuerpo se queda ahí, con su caja.</summary>
    void Fall(Spr s)
    {
        if (s.Type == Piranha)
        {
            var k = W.Sectors[s.Sect];
            s.Z = Mathf.Max(s.Z - 224, Mathf.Max(k.WaterZ, k.Ceil) + s.Height * 0.6f); // asoma la panza
        }
        else
        {
            float all = Agony.Ticks(s),
                go = Agony.Moved(s, (s.Timer + 1) / all) - Agony.Moved(s, s.Timer / all);
            if (go > 0)
                W.Move(ref s.X, ref s.Y, s.VX * go, s.VY * go, 40, Feet(s), Feet(s) - 416 * 16, StepZ, s);
            int n = W.SectAt(s.X, s.Y);
            if (n >= 0)
                s.Sect = n;
            s.Z = Mathf.MoveTowards(s.Z, W.Sectors[s.Sect].Floor, 400);
        }
        s.Timer++;
        if (s.Type != Piranha)
        {
            int all = Agony.Ticks(s),
                hit = (int)(all * Agony.Thud(s));
            if (s.Timer == hit)
                sfx.At("LAND", s.X, s.Y, s.Z);
            if (s.Timer % 14 == 6 && s.Timer < hit) // sangra mientras cae
            {
                var at = Decor3D.WoundOf(s).at;
                Spawn(at.x * 256, -at.z * 256, -at.y * 4096, T.BLOOD0, Stat.Effect, 9);
            }
            if (s.Timer < all)
                return;
            s.Z = W.Sectors[s.Sect].Floor;
        }
        else if (s.Timer < FishTicks)
            return;
        s.Timer = 0;
        s.Pic = EPic(s, FDie + 3);
        s.Stat = Stat.Corpse;
        s.Lay();
        W.Index();
    }

    void HurtEnemy(Spr s, int dmg, Wound w = default)
    {
        if (s.State == EDie)
            return;
        if ((s.Hp -= dmg) <= 0)
        {
            KillEnemy(s, w);
            return;
        }
        if (s.State == ERise) // medio enterrado, ni se mueve ni deja de salir
            return;
        if (s.Type != Piranha && w.Push > 0)
            Knock(s, w);
        if (s.Type == Lord)
        {
            if (s.State == EWander)
            {
                s.State = EAim;
                s.Timer = aim[Lord];
                s.Pic = EPic(s, FAim);
            }
            if (R(16) == 0)
                sfx.At("JPAIN", s.X, s.Y, s.Z);
            return;
        }
        if (s.Type == Piranha)
        {
            s.Burst = 20;
            s.Ang = R(2048);
            return;
        }
        s.State = EPain;
        s.Timer = 8;
        s.Pic = EPic(s, FPain);
        s.Ang = ToMe(s);
        if (R(4) == 0)
            sfx.At("JPAIN", s.X, s.Y, s.Z, s.Type == Zombie ? Hoarse : 1);
    }

    void MoveEnemy(Spr s, float dx, float dy)
    {
        float ox = s.X,
            oy = s.Y,
            feet = s.Z,
            head = s.Z - 416 * 16;
        if (W.Move(ref s.X, ref s.Y, dx, dy, 100, feet, head, StepZ, s))
            s.Cool = 0;
        float r = 100 + Half; // no se mete encima del jugador
        if (Mathf.Abs(s.X - X) < r && Mathf.Abs(s.Y - Y) < r && Dist(s.X - X, s.Y - Y) < Dist(ox - X, oy - Y) && Z + Eye > head && Z < feet)
        {
            s.X = ox;
            s.Y = oy;
            s.Cool = 0;
        }
        int k = W.SectAt(s.X, s.Y);
        // no saben nadar
        if (k < 0 || (W.Sectors[k].Deep && !W.Sectors[s.Sect].Deep))
        {
            s.X = ox;
            s.Y = oy;
            s.Cool = 0;
            k = s.Sect;
        }
        s.Sect = k;
        W.Range(s.X, s.Y, 100, feet, head, StepZ, out _, out float fz, out _, s);
        s.Z = fz;
    }

    // todos los que disparan pueden fallar, también de cerca
    bool Roll(float d, float b, float div, float lo) => R(256) < Mathf.Max(b - d / div, lo);

    // tres de cada cinco proyectiles salen bien dirigidos; los otros, claramente a un lado
    float WildAim(int side) => R(5) < 3 ? R(32) - 16 : (side + R(110)) * (R(2) == 0 ? 1 : -1);

    void EnemyRocket(Spr s, float a, float ahead, float up, float speed, int rep, float d)
    {
        float sz = s.Z - up * 16;
        var j = Spawn(s.X + Cos(a) * ahead, s.Y + Sin(a) * ahead, sz, T.ROCKET, Stat.Proj, rep);
        if (j == null)
            return;
        j.VX = Cos(a) * speed;
        j.VY = Sin(a) * speed;
        j.VZ = Mathf.Clamp((Z + 160 * 16 - sz) * speed / Mathf.Max(d, 1), -2000, 2000);
        j.Ang = a;
        j.Owner = s;
    }

    const int Bounce = 4; // la bala devuelta hace más daño al enemigo que la que le llega al jugador

    /// <summary>Una bala que acierta: con el espejo, vuelve a quien la disparó.</summary>
    void Bullet(Spr s, int dmg)
    {
        if (MirrorTime <= 0 || Health <= 0)
        {
            HurtPlayer(dmg);
            return;
        }
        Glint(s);
        HurtEnemy(s, dmg * Bounce);
    }

    /// <summary>El destello donde rebota algo que venía de s.</summary>
    void Glint(Spr s)
    {
        float a = ToMe(s) + 1024;
        Spawn(X + Cos(a) * 150, Y + Sin(a) * 150, Z + 1024, T.ZAP0, Stat.Effect, 20);
        sfx.Play("BOLTHIT");
    }

    void Attack(Spr s, float d)
    {
        sfx.At(eSound[s.Type], s.X, s.Y, s.Z);
        switch (s.Type)
        {
            case Jailer:
                if (Roll(d, 160, 28, 16))
                    Bullet(s, 5 + R(6));
                break;
            case Guard:
                if (Roll(d, 160, 28, 14))
                    Bullet(s, 4 + R(4));
                break;
            case Soldier:
                if (Roll(d, 170, 28, 12))
                    for (int k = 0; k < 6; k++)
                        if (Roll(d, 180, 22, 36))
                            Bullet(s, 3 + R(3));
                break;
            case Gunner:
                if (Roll(d, 105, 33, 9))
                    Bullet(s, 3 + R(3));
                break;
            case Captain:
                EnemyRocket(s, ToMe(s) + WildAim(90), 190, 400, 40, 24, d);
                break;
            case Lord:
                if (s.Burst == 8 || s.Burst == 3)
                {
                    float off = WildAim(150);
                    sfx.At("ROCKET", s.X, s.Y, s.Z);
                    for (int k = -1; k <= 1; k++)
                        EnemyRocket(s, ToMe(s) + k * 70 + off, 260, 560, 44, 30, d);
                }
                else if (Roll(d, 145, 33, 18))
                    Bullet(s, 4 + R(4));
                break;
            case Bomber:
                // vuela unos 35 movimientos
                float w = WildAim(90),
                    a = ToMe(s) + w,
                    sz = s.Z - 400 * 16;
                const float t = 35;
                float v = Mathf.Clamp(d / t + (Mathf.Abs(w) > 20 ? 32 : 0), 8, 90);
                var j = Spawn(s.X + Cos(a) * 170, s.Y + Sin(a) * 170, sz, T.TNTFLY, Stat.Proj, 20);
                if (j == null)
                    break;
                j.VX = Cos(a) * v;
                j.VY = Sin(a) * v;
                j.VZ = Mathf.Clamp((Z + Eye - sz - 20 * t * (t + 1)) / t, -1400, 0);
                j.Timer = 50;
                j.Owner = s;
                break;
        }
    }

    void PiranhaTick(Spr s)
    {
        var k = W.Sectors[s.Sect];
        float speed = 7,
            tz;
        float lo = Mathf.Max(k.WaterZ, k.Ceil) + 90 * 16,
            hi = k.Floor - 24 * 16,
            d = Dist(X - s.X, Y - s.Y);
        bool prey =
            Health > 0
            && CloakTime <= 0
            && d < 3600
            && Here.Depth > 0
            && Z + Eye > Here.WaterZ + 640
            && W.CanSee(s.X, s.Y, s.Z - 640, X, Y, Mathf.Max(Z, Here.WaterZ + 256));
        if (s.Timer > 0)
            s.Timer--;
        if (s.Burst > 0)
        {
            s.Burst--;
            speed = 16;
            tz = s.Z;
        }
        else if (prey)
        {
            speed = d < 210 ? 4 : 22;
            s.Ang += Mathf.Clamp(AngDiff(ToMe(s) - s.Ang), -130, 130);
            tz = Z + 110 * 16;
            if (d < 230 && Mathf.Abs(s.Z - 480 - (Z + 1280)) < 260 * 16 && s.Timer <= 0)
            {
                sfx.At("BITE", s.X, s.Y, s.Z);
                Spawn((X + s.X) / 2, (Y + s.Y) / 2, s.Z, T.BLOOD0, Stat.Effect, 20);
                HurtPlayer(3 + R(4));
                s.Timer = 64;
                s.Burst = 26;
                s.Ang += 700 + R(512);
            }
        }
        else
        {
            tz = s.Z + Sin(Clock * 2 + s.Hp * 300) * 32;
            if (--s.Cool <= 0)
            {
                s.Ang = R(2048);
                s.Cool = 40 + R(64);
            }
        }
        s.Z = Mathf.Max(Mathf.Min(s.Z + Mathf.Clamp(tz - s.Z, -140, 140), hi), lo);
        float ox = s.X,
            oy = s.Y;
        if (W.Move(ref s.X, ref s.Y, Cos(s.Ang) * speed, Sin(s.Ang) * speed, 64, s.Z, s.Z - 448, 0, s) && !prey)
            s.Cool = 0;
        int n = W.SectAt(s.X, s.Y);
        // del agua no sale
        if (n < 0 || !W.Sectors[n].Deep)
        {
            s.X = ox;
            s.Y = oy;
            s.Ang = R(2048);
        }
        else
            s.Sect = n;
        s.Pic = EPic(
            s,
            s.Timer > 52 ? FFire
                : prey && d < 700 && (Clock & 32) != 0 ? FAim
                : (int)(Clock >> 4) & 3
        );
        // de perfil, hacia donde nada
        if (Mathf.Repeat(s.Ang - AngleTo(s.X - X, s.Y - Y), 2048) < 1024)
            s.Cstat &= ~4;
        else
            s.Cstat |= 4;
    }

    /// <summary>A más de esta distancia no pueden ver al jugador ni se les ve andar: no se mueven.</summary>
    const float Asleep = 11000;

    void EnemiesTick()
    {
        foreach (var s in W.Sprites)
        {
            if (s.Stat == Stat.Corpse && s.Timer < PoolTicks)
                s.Timer++;
            if (s.Stat != Stat.Enemy)
                continue;
            if (s.PushX != 0 || s.PushY != 0)
                Pushed(s);
            if (s.State == EDie)
            {
                Fall(s);
                continue;
            }
            float d = Dist(X - s.X, Y - s.Y);
            if (d > Asleep)
                continue;
            if (s.Type == Piranha)
            {
                PiranhaTick(s);
                continue;
            }
            if (s.Type == Zombie)
            {
                ZombieTick(s, d);
                continue;
            }
            bool sees =
                Health > 0
                && CloakTime <= 0
                && d < (Underwater ? 700 : 9000)
                && W.CanSee(s.X, s.Y, s.Z - BuildData.Tiles[T.JAILER].H * s.Rep * 4 + 1024, X, Y, Z);
            switch (s.State)
            {
                case EPain:
                    if (--s.Timer <= 0)
                    {
                        s.State = EAim;
                        s.Timer = aim[s.Type] * 3 / 4;
                        s.Pic = EPic(s, FAim);
                    }
                    break;
                case EAim:
                    s.Ang = ToMe(s);
                    if (!sees)
                    {
                        s.State = EWander;
                        s.Cool = 20;
                        break;
                    }
                    if (--s.Timer > 0)
                        break;
                    s.State = EFire;
                    s.Timer = 6;
                    s.Pic = EPic(s, FFire);
                    s.Burst =
                        s.Type == Gunner ? 5
                        : s.Type == Lord ? 8
                        : 0;
                    if (s.Type == Lord && !BossAwake)
                    {
                        BossAwake = true;
                        Shake = Mathf.Max(Shake, 0.5f);
                        sfx.At("JALERT", s.X, s.Y, s.Z);
                    }
                    Attack(s, d);
                    break;
                case EFire:
                    if (s.Burst > 0 && (s.Timer & 1) == 0 && sees)
                    {
                        s.Ang = ToMe(s);
                        s.Pic = EPic(s, (s.Burst & 1) != 0 ? FFire : FAim);
                        if (s.Timer <= 2)
                        {
                            s.Burst--;
                            s.Timer = 6;
                            Attack(s, d);
                            if (s.State != EFire)
                                break; // le ha rebotado su propia bala
                        }
                    }
                    if (--s.Timer <= 0)
                    {
                        s.State = EWander;
                        s.Pic = EPic(s, 0);
                        s.Cool = 30 + R(32);
                        s.Timer = 50 + R(64);
                    }
                    break;
                default:
                    if (s.Timer > 0)
                        s.Timer--;
                    if (sees && s.Timer <= 0)
                    {
                        s.State = EAim;
                        s.Timer = aim[s.Type];
                        s.Pic = EPic(s, FAim);
                        s.Ang = ToMe(s);
                        if (R(4) == 0)
                            sfx.At("JALERT", s.X, s.Y, s.Z);
                        break;
                    }
                    if (--s.Cool <= 0)
                    {
                        s.Ang = sees && R(2) == 0 ? ToMe(s) + R(512) - 256 : R(2048);
                        s.Cool = 40 + R(64);
                    }
                    MoveEnemy(s, Cos(s.Ang) * 10, Sin(s.Ang) * 10);
                    s.Pic = EPic(s, (int)(Clock >> 3) & 3);
                    if (s.Type == Lord && LevelClock % (LordStride / 2) == LordStride / 4 && d < 3000) // cada pisada retumba
                    {
                        sfx.At("LAND", s.X, s.Y, s.Z);
                        Shake = Mathf.Max(Shake, 0.16f * (1 - d / 3000));
                    }
                    break;
            }
        }
    }
}

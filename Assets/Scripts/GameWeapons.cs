using System;
using UnityEngine;

public sealed partial class Game
{
    public const int XBow = 1,
        Pistol = 2,
        Shot = 3,
        Shot2 = 4,
        MG = 5,
        Bazooka = 6,
        Tnt = 7,
        Tesla = 8,
        Knife = 9;
    static readonly string[] weapName =
    {
        "",
        "BALLESTA",
        "PISTOLA",
        "ESCOPETA",
        "ESCOPETA DE DOS CAÑONES",
        "AMETRALLADORA",
        "BAZOKA",
        "DINAMITA",
        "TESLA",
        "CUCHILLO",
    };
    static readonly string[] ammoName = { "FLECHAS", "BALAS", "CARTUCHOS", "COHETES", "CARTUCHOS DE DINAMITA", "DE CARGA" };
    static readonly int[] wAmmo =  { 0, 0, 1, 2, 2, 1, 3, 4, 5, -1 },
        magSize =  { 0, 8, 12, 1, 2, 30, 1, 0, 0, 0 },
        rate =  { 0, 18, 9, 28, 36, 4, 45, 40, 1, 14 },
        reload =  { 0, 60, 40, 30, 45, 70, 60, 0, 0, 0 },
        damage =  { 0, 34, 20, 9, 9, 14, 0, 0, 4, 0 },
        pellets =  { 0, 1, 1, 7, 14, 1, 0, 0, 1, 1 },
        spread =  { 0, 0, 6, 50, 80, 20, 0, 0, 4, 0 },
        push =  { 0, 30, 20, 220, 340, 16, 0, 0, 0, 25 }, // lo que echa hacia atrás al que le da de lleno (256 es un metro)
        weapGive =  { 0, 8, 24, 6, 8, 60, 2, 3, 100, 0 },
        ammoMax =  { 99, 200, 50, 20, 10, 200 },
        ammoGive =  { 12, 30, 8, 3, 3, 50 },
        slotWeap =  { 0, Knife, XBow, Pistol, Shot, Shot2, MG, Bazooka, Tnt, Tesla },
        weapSlot =  { 0, 2, 3, 4, 5, 6, 7, 8, 9, 1 };

    static readonly float[] kick = { 0, 0.3f, 0.5f, 0.85f, 1, 0.3f, 0.9f, 0, 0, 0 };

    public readonly bool[] Have = new bool[10];
    public readonly int[] Mag = new int[10],
        Ammo = new int[6];
    public int Weapon = XBow,
        FireTime,
        ReloadTime,
        Raise,
        TeslaBolt;
    bool teslaShot;

    /// <summary>Dónde da el rayo del tesla (si da en algo), para dibujar allí sus descargas.</summary>
    public Vector3 ZapAt;
    public bool ZapHit;

    /// <summary>Lo que tiembla la cámara, de 0 a 1.</summary>
    public float Shake;

    /// <summary>El retroceso del arma, de 0 a 1: la echa hacia atrás y levanta la vista, pero no cambia la puntería.</summary>
    public float Kick;
    const float KickFade = 0.84f;

    public float SmoothKick => State == Mode.Play ? Kick * Mathf.Pow(KickFade, Mathf.Clamp01(acc)) : Kick;

    /// <summary>El fogonazo de las escopetas, que al disparar ya están recargando.</summary>
    public bool ShotFlash => (Weapon == Shot || Weapon == Shot2) && Raise <= 0 && Kick > 0.45f;
    public int WeaponSlot => weapSlot[Weapon];
    public int FireRate => rate[Weapon];
    public int ReloadLeft => Math.Max(Math.Min(ReloadTime, reload[Weapon] - ReloadTime), 0);
    public string AmmoText =>
        Weapon == Knife ? "--"
        : magSize[Weapon] > 0 ? $"{Mag[Weapon]}/{Ammo[wAmmo[Weapon]]}"
        : Ammo[wAmmo[Weapon]].ToString();

    void ResetWeapons()
    {
        Array.Clear(Have, 0, 10);
        Array.Clear(Mag, 0, 10);
        Array.Clear(Ammo, 0, 6);
        Have[Knife] = Have[XBow] = true;
        Mag[XBow] = 8;
        Ammo[0] = 24;
        Weapon = XBow;
    }

    public void AllWeapons()
    {
        for (int i = 1; i < 10; i++)
        {
            Have[i] = true;
            Mag[i] = magSize[i];
        }
        ammoMax.CopyTo(Ammo, 0);
    }

    public void Select(int w)
    {
        if (!Have[w] || w == Weapon)
            return;
        Weapon = w;
        ReloadTime = FireTime = 0;
        Raise = 12;
        sfx.Play("WEAPON");
        Say(weapName[w]);
    }

    void GiveWeapon(int w)
    {
        int a = wAmmo[w],
            n = weapGive[w];
        if (Have[w])
        {
            Ammo[a] = Math.Min(Ammo[a] + n, ammoMax[a]);
            Say($"+{n} {ammoName[a]}");
            return;
        }
        Have[w] = true;
        if (magSize[w] > 0)
        {
            Mag[w] = Math.Min(magSize[w], n);
            n -= Mag[w];
        }
        Ammo[a] = Math.Min(Ammo[a] + n, ammoMax[a]);
        Select(w);
        Say($"¡{weapName[w]}!");
    }

    void StartReload()
    {
        if (magSize[Weapon] == 0 || ReloadTime > 0 || Mag[Weapon] >= magSize[Weapon] || Ammo[wAmmo[Weapon]] <= 0)
            return;
        ReloadTime = reload[Weapon];
        sfx.Play("RELOAD");
    }

    void ReloadTick()
    {
        if (ReloadTime <= 0 || --ReloadTime > 0)
            return;
        int a = wAmmo[Weapon],
            n = Math.Min(magSize[Weapon] - Mag[Weapon], Ammo[a]);
        Mag[Weapon] += n;
        Ammo[a] -= n;
    }

    void Fire()
    {
        if (FireTime > 0 || ReloadTime > 0 || Raise > 0)
            return;
        if (Weapon == Knife)
        {
            Stab();
            return;
        }
        int a = wAmmo[Weapon];
        bool mag = magSize[Weapon] > 0;
        if ((mag ? Mag[Weapon] : Ammo[a]) <= 0)
        {
            if (mag && Ammo[a] > 0)
                StartReload();
            else
            {
                sfx.Play("EMPTY");
                Say("¡SIN MUNICIÓN!");
                FireTime = 12;
            }
            return;
        }
        if (mag)
            Mag[Weapon]--;
        else
            Ammo[a]--;
        FireTime = rate[Weapon];
        Kick = Mathf.Max(Kick, kick[Weapon]);
        if (DoubleTime > 0 && FireTime > 1)
            FireTime = Math.Max(FireTime / 2, 2);
        int dmg = damage[Weapon] * (DoubleTime > 0 ? 2 : 1);
        switch (Weapon)
        {
            case XBow:
                sfx.Play("XBOW");
                break;
            case Pistol:
                sfx.Play("PISTOL");
                break;
            case Shot:
                sfx.Play("SHOTGUN");
                break;
            case Shot2:
                sfx.Play("SHOTGUN", 0.83f);
                break;
            case MG:
                sfx.Play("MG", 0.97f + R(60) / 1000f, 0.86f);
                break;
            case Bazooka:
                sfx.Play("ROCKET");
                Launch(T.ROCKET, 80, 0, 0);
                break;
            case Tnt:
                sfx.Play("THROW");
                sfx.Play("FUSE");
                Launch(T.TNTFLY, 40, -700, Tps * 2);
                break;
            case Tesla:
                sfx.Tesla(true);
                teslaShot = true;
                TeslaBolt = 2;
                break;
        }
        int s = spread[Weapon];
        for (int k = 0; k < pellets[Weapon]; k++)
            if (s == 0)
                Shoot(0, 0, dmg + R(8));
            else
                Shoot(R(s + 1) - s / 2, (R(4096) - 2048) * s / 16384f, dmg);
        if ((Weapon == Shot || Weapon == Shot2 || Weapon == Bazooka) && Mag[Weapon] == 0)
        {
            ReloadTime = reload[Weapon] + FireTime;
            FireTime = 0;
            sfx.Play("RELOAD");
        }
    }

    float Slope => -Mathf.Tan(Pitch * Mathf.Deg2Rad) * 16;

    void Shoot(float da, float dz, int dmg)
    {
        float dx = Cos(Ang + da),
            dy = Sin(Ang + da);
        var h = W.Ray(X, Y, Z, dx, dy, Slope + dz, 60000, true);
        bool zap = Weapon == Tesla;
        var e = h.Sprite;
        if (zap)
        {
            ZapHit = h.Any;
            ZapAt = World.Pos(h.X - dx * 24, h.Y - dy * 24, h.Z);
            Shake = Mathf.Max(Shake, 0.16f);
        }
        if (!h.Any)
            return;
        if (e != null && e.Stat == Stat.Enemy)
        {
            if (!zap || (LevelClock & 3) == 0)
                Spawn(h.X, h.Y, h.Z + (zap ? 128 : 0), zap ? T.ZAP0 : T.BLOOD0, Stat.Effect, zap ? 38 : 24);
            if (zap && (LevelClock & 7) == 0)
                sfx.At("ZAP", h.X, h.Y, h.Z);
            bool head = h.Z < e.Z - e.Height * 0.7f; // el tercio de arriba del dibujo
            if (e.Type == Lord)
            {
                HurtEnemy(e, head ? dmg * 3 : dmg, WoundAt(e, h));
                return;
            }
            if (e.Type != Piranha && head && e.State != EDie)
            {
                KillEnemy(e, WoundAt(e, h));
                sfx.Play("HEADSHOT");
                Say("¡HEADSHOT!");
                AddScore(50);
                return;
            }
            HurtEnemy(e, dmg, WoundAt(e, h));
            return;
        }
        bool flesh = e != null && e.Stat == Stat.Corpse;
        if (!zap || (LevelClock & 3) == 0)
            Spawn(
                h.X - dx * 32,
                h.Y - dy * 32,
                h.Z + (zap ? 256 : 128),
                zap ? T.ZAP0
                    : flesh ? T.BLOOD0
                    : T.PUFF0,
                Stat.Effect,
                zap ? 28 : 20
            );
        if (Weapon == XBow)
            sfx.At("BOLTHIT", h.X, h.Y, h.Z);
        if (zap && (LevelClock & 7) == 0)
            sfx.At("ZAP", h.X, h.Y, h.Z);
    }

    void Stab()
    {
        FireTime = rate[Knife];
        if (DoubleTime > 0)
            FireTime /= 2;
        sfx.Play("KNIFE");
        float dx = Cos(Ang),
            dy = Sin(Ang);
        var h = W.Ray(X, Y, Z, dx, dy, Slope, 340, true);
        if (!h.Any)
            return;
        var e = h.Sprite;
        if (e != null && e.Stat == Stat.Enemy)
        {
            if (e.State == EDie)
                return;
            Spawn(h.X, h.Y, h.Z, T.BLOOD0, Stat.Effect, 28);
            sfx.At("KNIFEHIT", h.X, h.Y, h.Z);
            int d =
                e.Type == Lord ? 45
                : e.Type == Piranha ? 30
                : hp[e.Type] * (40 + R(16)) / 100 + 1;
            HurtEnemy(e, DoubleTime > 0 ? d * 2 : d, WoundAt(e, h));
            return;
        }
        if (e != null && e.Stat == Stat.Corpse)
        {
            Spawn(h.X, h.Y, h.Z, T.BLOOD0, Stat.Effect, 20);
            sfx.At("KNIFEHIT", h.X, h.Y, h.Z);
        }
        if (e != null)
            return;
        Spawn(h.X - dx * 32, h.Y - dy * 32, h.Z + 128, T.PUFF0, Stat.Effect, 14);
        sfx.At("KNIFEWALL", h.X, h.Y, h.Z);
    }

    void Launch(int pic, float speed, float vz, int fuse)
    {
        var s = Spawn(X, Y, Z + 48 * 16, pic, Stat.Proj, pic == T.ROCKET ? 24 : 20);
        if (s == null)
            return;
        s.VX = Cos(Ang) * speed;
        s.VY = Sin(Ang) * speed;
        s.VZ = Slope * speed + vz;
        s.Ang = Ang;
        s.Timer = fuse;
    }

    /// <summary>Con el espejo, el proyectil vuelve hacia quien lo lanzó y pasa a ser del jugador.</summary>
    void SendBack(Spr s, float speed)
    {
        var to = s.Owner;
        Glint(to);
        float dx = to.X - s.X,
            dy = to.Y - s.Y,
            d = Mathf.Max(Dist(dx, dy), 1);
        s.VX = dx / d * speed;
        s.VY = dy / d * speed;
        s.VZ = (to.Z - 300 * 16 - s.Z) * speed / d;
        s.Ang = AngleTo(dx, dy);
        s.Owner = null;
    }

    void Projectiles()
    {
        Flush();
        foreach (var s in W.Sprites)
        {
            if (s.Stat != Stat.Proj || s.Dead)
                continue;
            bool hit = W.Move(ref s.X, ref s.Y, s.VX, s.VY, 24, s.Z + 64, s.Z - 64, 0, s);
            s.Sect = Mathf.Max(W.SectAt(s.X, s.Y), 0);
            s.Z += s.VZ;
            var k = W.Sectors[s.Sect];
            float cz = k.Ceil,
                fz = k.Floor;
            if (s.Pic == T.ROCKET)
            {
                if (!hit && s.Owner != null)
                {
                    hit = Health > 0 && Dist(X - s.X, Y - s.Y) < 180 && s.Z > Z - 1024 && s.Z < Z + Eye + 256;
                    if (hit && MirrorTime > 0)
                    {
                        SendBack(s, Dist(s.VX, s.VY));
                        hit = false;
                    }
                }
                else if (!hit)
                    hit = W.Sprites.Exists(e =>
                        e.Stat == Stat.Enemy && e.State != EDie && Dist(e.X - s.X, e.Y - s.Y) < 160 && s.Z > e.Z - 560 * 16 && s.Z < e.Z
                    );
                if (!hit && s.Z > cz && s.Z < fz)
                    continue;
                s.Z = Mathf.Max(Mathf.Min(s.Z, fz - 512), cz + 512);
                s.Dead = true;
                Explode(
                    s,
                    s.Owner != null ? 800 : 1100,
                    s.Owner != null ? (s.Owner.Type == Lord ? 60 : 100)
                        : DoubleTime > 0 ? 260
                        : 130,
                    s.Owner != null
                );
                continue;
            }
            if (MirrorTime > 0 && s.Owner != null && Health > 0 && Dist(X - s.X, Y - s.Y) < 200 && s.Z > Z - 1024 && s.Z < Z + Eye - 64)
            {
                SendBack(s, Mathf.Clamp(Dist(s.Owner.X - s.X, s.Owner.Y - s.Y) / 30, 20, 90));
                s.VZ = -500;
                s.Timer = Math.Max(s.Timer, 32);
            }
            s.VZ += 40;
            if (hit)
            {
                s.VX /= -2;
                s.VY /= -2;
            }
            if (s.Z >= fz)
            {
                s.Z = fz;
                s.VZ = 0;
                s.VX *= 0.75f;
                s.VY *= 0.75f;
            }
            if (s.Z <= cz)
            {
                s.Z = cz + 1;
                s.VZ = 0;
            }
            if (--s.Timer <= 0)
            {
                s.Dead = true;
                Explode(
                    s,
                    s.Owner != null ? 800 : 1400,
                    s.Owner != null ? 110
                        : DoubleTime > 0 ? 300
                        : 150,
                    true
                );
            }
        }
        Flush();
    }

    /// <summary>
    /// El dibujo de una explosión: la bola grande, otras menores que estallan alrededor un instante después, el humo que queda y
    /// la sacudida. El daño va aparte.
    /// </summary>
    public const float Fireball = 0.35f; // a qué altura del dibujo está el centro del fuego

    void Blast(float x, float y, float z, int rep)
    {
        int k = W.SectAt(x, y);
        float floor = k < 0 ? z : W.Sectors[k].Floor;
        // la bola, centrada donde estalla y sin hundirse
        float Foot(float at, int size)
        {
            float tall = BuildData.Tiles[T.EXPLO0].H * size * 4f;
            return Mathf.Min(at + tall * Fireball, floor + tall * 0.1f);
        }
        Spawn(x, y, Foot(z, rep), T.EXPLO0, Stat.Effect, rep);
        void Around(int pic, float far, float high, int size, int wait, int slow)
        {
            float a = R(2048),
                d = far * (40 + R(61)) / 100,
                px = x + Cos(a) * d,
                py = y + Sin(a) * d,
                pz = z - R((int)high) * 16;
            // al otro lado de una pared, no
            if (!W.CanSee(x, y, z - 2048, px, py, z - 2048))
            {
                px = x;
                py = y;
            }
            var s = Spawn(px, py, pic == T.EXPLO0 ? Foot(pz, size) : pz, pic, Stat.Effect, size);
            if (s != null)
            {
                s.Type = 1;
                s.Cool = wait;
                s.Burst = slow;
            }
        }
        for (int i = 0; i < 5; i++)
            Around(T.EXPLO0, rep * 3.2f, rep * 2, rep * (38 + R(25)) / 100, 2 + i * 2 + R(2), 4);
        for (int i = 0; i < 7; i++)
            Around(T.PUFF0, rep * 2.6f, rep * 3, rep * (60 + R(40)) / 100, 10 + i * 2 + R(4), 9 + R(5));
        Shake = Mathf.Max(Shake, Mathf.Clamp01(1.15f - Dist(X - x, Y - y) / 2600));
    }

    /// <summary>Una explosión de las del jugador en un punto; para las pruebas.</summary>
    public void Boom(float x, float y, float z) =>
        Explode(
            new Spr
            {
                X = x,
                Y = y,
                Z = z,
            },
            700,
            130,
            false
        );

    void Explode(Spr p, float radius, float dmg, bool hurtMe)
    {
        Blast(p.X, p.Y, p.Z, 100);
        sfx.At("EXPLODE", p.X, p.Y, p.Z);
        foreach (var e in W.Sprites)
        {
            if (e.Stat != Stat.Enemy || e.State == EDie || Buried(e))
                continue;
            float r = Dist(e.X - p.X, e.Y - p.Y);
            if (r >= radius || !W.CanSee(p.X, p.Y, p.Z - 256, e.X, e.Y, e.Z - (e.Type == Piranha ? 16 : 256) * 16))
                continue;
            var w = new Wound
            {
                Blast = true,
                Push = 260 * (1 - r / radius),
                X = p.X,
                Y = p.Y,
            };
            if (hurtMe)
                HurtEnemy(e, (int)(dmg * (radius - r) / radius) + 10, w);
            else if (e.Type == Lord)
                HurtEnemy(e, 260, w);
            else
                KillEnemy(e, w);
        }
        float d = Dist(X - p.X, Y - p.Y);
        if (hurtMe && d < radius && W.CanSee(p.X, p.Y, p.Z - 256, X, Y, Z))
            HurtPlayer((int)(dmg * (radius - d) / radius / 2));
    }
}

using UnityEngine;

/// <summary>
/// Los zombis: esperan enterrados, sin que se les vea, y salen del suelo cuando el jugador se acerca. Andan despacio hacia él y,
/// al llegar a su lado, echan atrás el tridente y pinchan.
/// </summary>
public sealed partial class Game
{
    public const int RiseTicks = 84;
    const float Stir = 1750, // a esta distancia lo oyen pasar
        StirMin = 260, // pero no salen debajo de él
        Lunge = 330, // desde aquí echan atrás el tridente
        Prong = 410, // y hasta aquí alcanza
        Shamble = 4.5f, // los demás andan a 10
        Hoarse = 0.68f; // las voces de los monjes, más graves

    /// <summary>¿Está bajo tierra? Ni se ve, ni estorba, ni se le puede dar.</summary>
    public static bool Buried(Spr s) => s.Stat == Stat.Enemy && s.State == EBuried;

    void Bury(Spr s)
    {
        s.State = EBuried;
        s.Cstat &= ~257;
        s.Z = W.Sectors[s.Sect].Floor + s.Height;
        s.VX = s.VY = 0;
    }

    void ZombieTick(Spr s, float d)
    {
        float floor = W.Sectors[s.Sect].Floor;
        if (s.Timer > 0 && s.State != ERise)
            s.Timer--;
        if (s.State == EBuried)
        {
            // los de un mismo grupo no salen todos a la vez
            if (
                s.Timer <= 0
                && d < Stir
                && d > StirMin
                && Health > 0
                && CloakTime <= 0
                && R(20) == 0
                && W.CanSee(s.X, s.Y, floor - 1024, X, Y, Z)
            )
                Unearth(s, floor);
            return;
        }
        if (s.State == ERise)
        {
            Climb(s, floor);
            return;
        }
        bool sees = Health > 0 && CloakTime <= 0 && d < (Underwater ? 700 : 9000) && W.CanSee(s.X, s.Y, s.Z - s.Height + 1024, X, Y, Z);
        if (sees) // recuerda dónde lo ha visto, para ir hasta allí si lo pierde
        {
            s.VX = X;
            s.VY = Y;
        }
        switch (s.State)
        {
            case EPain:
                if (s.Timer <= 0)
                    s.State = EWander;
                break;
            case EAim:
                s.Ang = ToMe(s);
                if (!sees)
                    s.State = EWander;
                else if (s.Timer <= 0)
                {
                    s.State = EFire;
                    s.Timer = 14;
                    s.Pic = EPic(s, FFire);
                    Thrust(s, d);
                }
                break;
            case EFire:
                if (s.Timer <= 0)
                {
                    s.State = EWander;
                    s.Timer = 16 + R(20);
                }
                break;
            default:
                if (sees && s.Timer <= 0 && d < Lunge)
                {
                    s.State = EAim;
                    s.Timer = aim[Zombie];
                    s.Pic = EPic(s, FAim);
                    s.Ang = ToMe(s);
                    if (R(3) == 0)
                        sfx.At("JALERT", s.X, s.Y, s.Z, Hoarse);
                    break;
                }
                Shuffle(s, sees);
                break;
        }
    }

    /// <summary>Un paso hacia el jugador, hacia donde lo vio por última vez o, si no sabe nada de él, sin rumbo.</summary>
    void Shuffle(Spr s, bool sees)
    {
        bool lead = s.VX != 0 || s.VY != 0;
        if (lead && !sees && Dist(s.VX - s.X, s.VY - s.Y) < 200)
        {
            s.VX = s.VY = 0;
            lead = false;
        }
        if (--s.Cool <= 0)
        {
            s.Ang = lead ? AngleTo(s.VX - s.X, s.VY - s.Y) + R(200) - 100 : R(2048);
            s.Cool = lead ? 16 + R(16) : 50 + R(64);
        }
        // arrastra un pie: avanza a tirones
        float go = Shamble * (1 + 0.6f * Sin(Clock * 64 + s.Hp * 100));
        MoveEnemy(s, Cos(s.Ang) * go, Sin(s.Ang) * go);
        if (s.Cool <= 0) // ha chocado: lo rodea
        {
            s.Ang += R(2) == 0 ? 400 + R(300) : -400 - R(300);
            s.Cool = 30 + R(30);
        }
        s.Pic = EPic(s, (int)(Clock >> 4) & 3);
        if (R(500) == 0)
            sfx.At("JPAIN", s.X, s.Y, s.Z, Hoarse * 0.85f);
    }

    /// <summary>El pinchazo. Ni la capa ni el espejo lo paran: no es una bala.</summary>
    void Thrust(Spr s, float d)
    {
        sfx.At(eSound[Zombie], s.X, s.Y, s.Z, 0.75f);
        if (d > Prong || Mathf.Abs(Z + Eye - s.Z) > 400 * 16)
            return;
        sfx.At("KNIFEHIT", X, Y, Z);
        HurtPlayer(12 + R(9));
    }

    void Unearth(Spr s, float floor)
    {
        s.State = ERise;
        s.Timer = 0;
        s.Cstat |= 256; // ya se le puede dar en lo que asome, pero aún no estorba
        s.Z = s.OldZ = floor + s.Height;
        s.Ang = ToMe(s);
        s.Pic = EPic(s, FAim);
        Spawn(s.X, s.Y, floor, T.D_MOUND, Stat.Decor, s.Rep);
        sfx.At("LAND", s.X, s.Y, floor, 0.6f);
        sfx.At("JALERT", s.X, s.Y, floor, Hoarse);
    }

    void Climb(Spr s, float floor)
    {
        s.Timer++;
        float k = s.Timer / (float)RiseTicks;
        s.Z = floor + s.Height * (1 - k - 0.045f * Sin(k * 3 * 2048)); // en tres tirones
        s.Ang = ToMe(s);
        if (s.Timer % 7 == 1 && k < 0.85f) // salta la tierra
        {
            float a = R(2048);
            Spawn(s.X + Cos(a) * 90, s.Y + Sin(a) * 90, floor - R(40) * 16, T.PUFF0, Stat.Effect, 22);
        }
        if (s.Timer % 28 == 14)
            sfx.At("KNIFEWALL", s.X, s.Y, floor, 0.5f);
        if (k < 1)
            return;
        s.Z = floor;
        s.State = EWander;
        s.Timer = s.Cool = 0;
        s.Cstat |= 257;
        W.Index();
    }
}

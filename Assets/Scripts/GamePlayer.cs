using System;
using UnityEngine;

public sealed partial class Game
{
    public const float Half = 72; // media anchura del cuerpo; un pasillo mide 256
    const float EyeHeight = 448 * 16,
        StepZ = 96 * 16,
        CrouchEye = 232 * 16,
        SwimBody = 232 * 16,
        FloatEye = 48 * 16,
        JumpVel = 864; // sube 338 unidades; tools/maps comprueba que así no se pueda saltar nada que no se deba
    public const int AirMax = Tps * 20;

    public float X,
        Y,
        Z,
        Ang,
        Pitch; // Pitch en grados, hacia arriba
    float oldX,
        oldY,
        oldZ,
        hvel,
        fvel,
        svel,
        stepDist,
        hiz,
        loz;
    public float Eye = EyeHeight;
    public int Sect,
        Health,
        Armor,
        PainFlash,
        DoubleTime,
        CloakTime,
        MirrorTime,
        Air = AirMax;
    int deadTime,
        wetTick;
    public bool Swimming,
        Underwater;
    bool leaping,
        jumpReq,
        runLock,
        wetMsg;
    Spr standOn;
    public Sector Here => W.Sectors[Sect];
    public bool Moving => fvel != 0 || svel != 0;

    // lo que se pulsa: del teclado y el ratón o, en las pruebas, puesto a mano
    public struct Keys
    {
        public bool F,
            B,
            L,
            R,
            Run,
            Up,
            Down,
            Fire;
    }

    public Keys K;
    public bool Scripted;

    public void Jump() => jumpReq = true;

    public void PressUse()
    {
        if (Health > 0)
            Use();
        Flush();
    }

    // quien juega un nivel con el ratón no gana en él vidas extra; un roce de la mesa (menos de unos 20 grados en total) no cuenta
    public bool UsedMouse;
    float mouseMoved;

    public void NoteMouse(float moved, bool pressed)
    {
        mouseMoved += moved;
        if (pressed || mouseMoved > 120)
            UsedMouse = true;
    }

    void FrameInput()
    {
        if (Scripted)
            return;
        float m = Options.MouseScale;
        float mx = Input.GetAxisRaw("Mouse X") * 11 * m,
            my = Input.GetAxisRaw("Mouse Y") * 2 * m;
        Look(Input.GetKey, Time.deltaTime, mx, my);
        if (!Input.GetMouseButton(0))
            waitFire = false; // el clic del menú no dispara
        K = ReadKeys(Input.GetKey, Input.GetMouseButton(0) && !waitFire);
        if (Input.GetKeyDown(JumpKey))
            jumpReq = true;
        if (Input.GetKeyDown(KeyCode.CapsLock))
        {
            runLock = !runLock;
            Say(runLock ? "CORRER: SIEMPRE" : "CORRER: CON MAYÚSCULAS");
        }
        if (Health <= 0)
            return;
        NoteMouse(
            Mathf.Abs(mx) + Mathf.Abs(my) * 2048 / 360,
            (Input.GetMouseButton(0) && !waitFire) || Input.GetMouseButtonDown(1) || Input.mouseScrollDelta.y != 0
        );
        if (UseKey(Input.GetKeyDown) || Input.GetMouseButtonDown(1))
            PressUse();
        if (Input.GetKeyDown(KeyCode.R))
            StartReload();
        for (int i = 0; i < 9; i++)
            if (Input.GetKeyDown(KeyCode.Alpha1 + i))
                Select(slotWeap[i + 1]);
        float wheel = Input.mouseScrollDelta.y;
        if (wheel != 0)
            for (int i = 1, s = weapSlot[Weapon]; i < 9; i++)
            {
                s = (s - 1 + (wheel > 0 ? 8 : 1)) % 9 + 1;
                if (Have[slotWeap[s]])
                {
                    Select(slotWeap[s]);
                    break;
                }
            }
    }

    // ------------------------------------------------------------------ las teclas: las de ahora o las del juego de DOS
    // clásicas: flechas (o W y S) para andar y girar, coma y punto de lado, Ctrl dispara, A salta, Z se agacha, Espacio abre, Re
    // Pág y Av Pág (u O y L) miran
    public static KeyCode JumpKey => Options.Classic ? KeyCode.A : KeyCode.Space;

    public static bool UseKey(Func<KeyCode, bool> k) =>
        k(KeyCode.E) || (Options.Classic && (k(KeyCode.Space) || k(KeyCode.Return) || k(KeyCode.KeypadEnter)));

    public static Keys ReadKeys(Func<KeyCode, bool> k, bool mouseFire)
    {
        bool c = Options.Classic,
            ctrl = k(KeyCode.LeftControl) || k(KeyCode.RightControl);
        return new Keys
        {
            F = k(KeyCode.W) || k(KeyCode.UpArrow) || (c && k(KeyCode.Keypad8)),
            B = k(KeyCode.S) || k(KeyCode.DownArrow) || (c && k(KeyCode.Keypad2)),
            L = k(c ? KeyCode.Comma : KeyCode.A),
            R = k(c ? KeyCode.Period : KeyCode.D),
            Run = k(KeyCode.LeftShift) || k(KeyCode.RightShift),
            Up = k(JumpKey),
            Down = c ? k(KeyCode.Z) : ctrl || k(KeyCode.C),
            Fire = mouseFire || (c && ctrl),
        };
    }

    float turnVel;

    public void Look(Func<KeyCode, bool> k, float dt, float mouseX, float mouseY)
    {
        bool c = Options.Classic;
        int turn =
            (k(KeyCode.RightArrow) || (c && k(KeyCode.Keypad6)) ? 1 : 0) - (k(KeyCode.LeftArrow) || (c && k(KeyCode.Keypad4)) ? 1 : 0);
        // las clásicas cogen velocidad, como en el original
        turnVel = c ? Mathf.MoveTowards(turnVel, turn * 680, (turn != 0 ? 3600 : 10800) * dt) : turn * 900;
        Ang = Mathf.Repeat(Ang + mouseX + turnVel * dt, 2048);
        if (Health <= 0)
            return;
        if (c)
        {
            mouseY +=
                ((k(KeyCode.PageUp) ? 57 : 0) - (k(KeyCode.PageDown) ? 57 : 0) + (k(KeyCode.O) ? 14 : 0) - (k(KeyCode.L) ? 14 : 0)) * dt;
            if (k(KeyCode.Home))
            {
                Pitch = 0;
                mouseY = 0;
            }
        }
        Pitch = Mathf.Clamp(Pitch + mouseY, -70, 70);
    }

    void PlacePlayer()
    {
        X = oldX = W.StartX;
        Y = oldY = W.StartY;
        Eye = EyeHeight;
        Z = oldZ = W.StartZ - EyeHeight;
        Ang = W.StartAng;
        Sect = W.StartSect;
        Pitch = 0;
        hvel = fvel = svel = 0;
        deadTime = 0;
        FireTime = ReloadTime = 0;
        Raise = 12;
        PainFlash = 0;
        stepDist = 0;
        Air = AirMax;
        Swimming = Underwater = leaping = jumpReq = false;
        hiz = W.Sectors[Sect].Ceil;
        loz = W.Sectors[Sect].Floor;
    }

    void Respawn()
    {
        PlacePlayer();
        Health = 100;
        Say("VUELVES A EMPEZAR");
    }

    void PlayerTick()
    {
        oldX = X;
        oldY = Y;
        oldZ = Z;
        teslaShot = false;
        if (Health > 0)
        {
            if (K.F)
                fvel = Mathf.Min(fvel + 24, 127);
            if (K.B)
                fvel = Mathf.Max(fvel - 24, -128);
            if (K.L)
                svel = Mathf.Min(svel + 24, 127);
            if (K.R)
                svel = Mathf.Max(svel - 24, -128);
            fvel = Mathf.MoveTowards(fvel, 0, 6);
            svel = Mathf.MoveTowards(svel, 0, 6);
            if (K.Fire)
                Fire();
        }
        else
            fvel = svel = 0;
        if (!teslaShot)
        {
            sfx.Tesla(false);
            if (TeslaBolt > 0)
                TeslaBolt--;
        }
        MovePlayer();
        Sect = Mathf.Max(W.SectAt(X, Y), 0);
        Breathe();
        Flush();
    }

    // avanza lo que digan fvel y svel; la z de los pies y la de los ojos mandan en los choques
    void Walk(float mul)
    {
        float k = mul / 8,
            dx = (fvel * Cos(Ang) + svel * Sin(Ang)) * k,
            dy = (fvel * Sin(Ang) - svel * Cos(Ang)) * k;
        W.Move(ref X, ref Y, dx, dy, Half, Z + Eye, Z - 128, StepZ);
        Sect = Mathf.Max(W.SectAt(X, Y), 0);
        W.Range(X, Y, Half, Z + Eye, Z - 128, StepZ, out hiz, out loz, out standOn);
    }

    void MovePlayer()
    {
        if (Swim())
            return;
        if (K.Down && Health > 0)
            Eye = Mathf.Max(Eye - 640, CrouchEye);
        else if (Here.Deep && Health > 0)
            Eye = Mathf.Max(Eye - 640, SwimBody);
        else if (Eye < EyeHeight && loz - hiz > EyeHeight + 1024)
            Eye = Mathf.Min(Eye + 640, EyeHeight);
        float mul = runLock ^ K.Run ? 4 : 2;
        if (Eye < EyeHeight)
            mul = 1;
        float ox = X,
            oy = Y;
        Walk(mul);
        float goal = loz - Eye;
        if (Health <= 0)
            goal = loz - 64 * 16;
        if (goal < hiz + 48 * 16)
            goal = hiz + 48 * 16;
        if (jumpReq)
        {
            jumpReq = false;
            if (Health > 0 && hvel == 0 && Z >= goal - 128)
            {
                hvel = -JumpVel;
                Z -= 16;
                sfx.Play("JUMP");
            }
        }
        if (Z < goal)
        {
            hvel += 64;
            Z += hvel;
            if (Z > goal)
            {
                if (hvel > 400 && Health > 0)
                    sfx.Play("LAND");
                Z = goal;
                hvel = 0;
            }
        }
        else
        {
            Z -= Mathf.Ceil((Z - goal) / 2);
            if (Z < goal)
                Z = goal;
            hvel = 0;
        }
        if (Z < hiz + 256)
        {
            Z = hiz + 256;
            if (hvel < 0)
                hvel = 0;
        }
        if (Health > 0 && hvel == 0 && Moving)
        {
            stepDist += Mathf.Abs(X - ox) + Mathf.Abs(Y - oy);
            if (stepDist > 300 + mul * 60)
            {
                stepDist = 0;
                Footstep(mul);
            }
        }
        else if (hvel != 0)
            stepDist = 250;
    }

    int lastStep = -1;

    void Footstep(float mul)
    {
        string kind =
            standOn != null ? (standOn.Stat == Stat.Corpse ? "MSTEP" : "WSTEP")
            : Here.Depth > 0 ? "SWIM"
            : Here.FloorPic switch
            {
                T.FLOOR_DIRT => "GSTEP",
                T.FLOOR_PLANKS => "WSTEP",
                T.FLOOR_GRASS => "HSTEP",
                T.FLOOR_MUD => "MSTEP",
                _ => "STEP",
            };
        int n;
        do n = R(4);
        while (n == lastStep);
        lastStep = n;
        sfx.Play(
            kind + (kind == "SWIM" ? n % 2 + 1 : n + 1),
            0.96f + R(80) / 1000f,
            (
                mul >= 4 ? 210
                : mul >= 2 ? 150
                : 80
            ) / 255f
        );
    }

    /// <summary>
    /// Nadar: la tecla de saltar sube, la de agacharse baja y, avanzando, se va hacia donde se mira; quieto, se sube flotando.
    /// </summary>
    bool Swim()
    {
        if (leaping && hvel >= 0)
            leaping = false;
        float wz = Here.WaterZ;
        if (!Here.Deep || leaping || Health <= 0 || Z + SwimBody < wz + 120 * 16)
        {
            Swimming = false;
            return false;
        }
        if (!Swimming)
        {
            Swimming = true;
            if (hvel > 300)
            {
                sfx.Play("SPLASH");
                for (int i = 0; i < 4; i++)
                    Spawn(X + R(128) - 64, Y + R(128) - 64, wz - 128, T.PUFF0, Stat.Effect, 24);
            }
            if (!wetMsg)
            {
                wetMsg = true;
                Say(Options.Classic ? "AGUA: A PARA SUBIR, Z PARA BUCEAR" : "AGUA: ESPACIO PARA SUBIR, CTRL PARA BUCEAR");
            }
        }
        Eye = Mathf.Max(Eye - 640, SwimBody);
        float top = wz - FloatEye;
        if (jumpReq)
        {
            jumpReq = false;
            if (Z <= top + 24 * 16)
            {
                leaping = true;
                hvel = -JumpVel;
                Z += hvel;
                Eye = SwimBody;
                Swimming = false;
                sfx.Play("SPLASH");
                return false;
            }
        }
        float ox = X,
            oy = Y;
        Walk(runLock ^ K.Run ? 3 : 2);
        float want = -100;
        if (fvel != 0 && (Z > top + 256 || Pitch < -8))
            want -= Mathf.Tan(Pitch * Mathf.Deg2Rad) * 190 * fvel / 32;
        if (K.Up)
            want = -270;
        if (K.Down)
            want = 270;
        want = Mathf.Clamp(want, -400, 400);
        hvel += (want - hvel) / 6;
        Z += hvel;
        if (!Here.Deep)
            top = float.MinValue;
        if (Z < top)
        {
            Z = top;
            hvel = 0;
        }
        else if (hvel < 0 && Z < top + 20 * 16 && !K.Up)
            hvel /= 2;
        if (Z > loz - Eye)
        {
            Z = Mathf.Max(loz - Eye, Z - 48 * 16);
            hvel = 0;
        }
        if (Z < hiz + 256)
        {
            Z = hiz + 256;
            if (hvel < 0)
                hvel = 0;
        }
        if (Moving)
        {
            stepDist += Mathf.Abs(X - ox) + Mathf.Abs(Y - oy);
            if (stepDist > 700)
            {
                stepDist = 0;
                sfx.Play(R(2) == 0 ? "SWIM1" : "SWIM2", 0.95f + R(100) / 1000f, Underwater ? 0.35f : 0.67f);
            }
        }
        return true;
    }

    // bajo el agua se gasta el aire y, con él, la vida; sin aire, muy deprisa
    void Breathe()
    {
        bool was = Underwater;
        Underwater = Health > 0 && Z > Here.WaterZ;
        if (!Underwater)
        {
            if (was && Health > 0)
                sfx.Play(Air < AirMax / 3 ? "GASP" : "SPLASH");
            Air = Math.Min(Air + 12, AirMax);
            return;
        }
        wetTick++;
        if (!was)
        {
            wetTick = 1;
            sfx.Play("SPLASH");
        }
        if (wetTick % 60 == 20)
            sfx.Play("BUBBLES");
        if (wetTick % 9 == 0)
            Spawn(X + Cos(Ang) * 128 + R(64) - 32, Y + Sin(Ang) * 128 + R(64) - 32, Z + R(128) * 16, T.BUBBLE, Stat.Effect, 8 + R(8));
        if (DevMode)
        {
            Air = AirMax;
            return;
        }
        if (Air > 0)
        {
            Air--;
            if (wetTick % Tps == 0)
                Drown(1);
            if (Air == AirMax / 4)
                Say("¡TE QUEDA POCO OXÍGENO!");
            if (Air == 0)
                Say("¡SIN OXÍGENO! ¡SUBE!");
        }
        else if (wetTick % 10 == 0)
        {
            Drown(4);
            PainFlash = 3;
            if (wetTick % 40 == 0)
                sfx.Play("PHURT");
        }
    }

    void Drown(int dmg)
    {
        if (Health <= 0 || DevMode)
            return;
        Health -= dmg;
        if (Health <= 0)
            Die("TE HAS AHOGADO");
    }

    void Die(string why)
    {
        Health = 0;
        deadTime = 1;
        sfx.Play("PDEATH");
        Say(why);
    }

    void HurtPlayer(int dmg)
    {
        if (Health <= 0)
            return;
        // invencible: solo el destello rojo
        if (DevMode)
        {
            PainFlash = 2;
            return;
        }
        if (Armor > 0)
        {
            int a = Math.Min(Armor, dmg * 2 / 3);
            Armor -= a;
            dmg -= a;
        }
        Health -= dmg;
        PainFlash = 5;
        if (Health <= 0)
            Die("HAS CAÍDO");
        else
            sfx.Play("PHURT");
    }
}

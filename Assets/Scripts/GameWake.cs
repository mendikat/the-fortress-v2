using UnityEngine;

/// <summary>
/// El principio del nivel 1: se despierta dentro de un ataúd, lo abre con los brazos, sale y lo cierra. Mientras dura, la partida no
/// corre. El ataúd no está en el mapa: se pone al empezar, contra la pared del fondo de la celda.
/// </summary>
public sealed partial class Game
{
    public const float WakeLength = 13.2f;
    const float Px = 8; // unidades del mapa en cada píxel de los modelos
    const float StandZ = 33; // dónde se queda de pie, desde el centro del ataúd

    /// <summary>Por dónde va la escena, en segundos; negativo si no la hay.</summary>
    public float WakeTime = -1;
    public bool Waking => WakeTime >= 0;

    /// <summary>Lo negra que está la vista al empezar.</summary>
    public float WakeFade => Waking ? 1 - Mathf.SmoothStep(0, 1, (WakeTime - 0.3f) / 1.3f) : 0;
    Spr casket;
    float standX;

    static readonly (float t, string name, float pitch, float vol)[] wakeSounds =
    {
        (0.7f, "GASP", 0.8f, 0.7f),
        (1.7f, "WSTEP2", 0.8f, 0.8f),
        (2.62f, "LAND", 0.7f, 0.9f),
        (3.2f, "CHEST", 0.85f, 1),
        (5.2f, "LAND", 0.6f, 1),
        (5.6f, "WSTEP1", 0.9f, 0.5f),
        (8.2f, "WSTEP3", 0.9f, 0.7f),
        (8.8f, "STEP1", 1, 0.6f),
        (9.3f, "STEP3", 1, 0.6f),
        (10.3f, "CHEST", 0.95f, 0.8f),
        (11.7f, "LAND", 0.55f, 1),
        (11.72f, "KNIFEWALL", 0.5f, 0.6f),
        (12.5f, "STEP2", 1, 0.5f),
        (12.9f, "STEP4", 1, 0.5f),
    };

    /// <summary>Pone el ataúd a la espalda del jugador, a lo ancho de la celda, si cabe.</summary>
    void PlaceCasket()
    {
        int turn = Mathf.RoundToInt(W.StartAng / 512) & 3;
        float fx = turn == 0 ? 1
            : turn == 2 ? -1
            : 0,
            fy = turn == 1 ? 1
            : turn == 3 ? -1
            : 0,
            sx = -fy, // a lo largo del ataúd
            sy = fx,
            z = W.Sectors[W.StartSect].Floor;
        float Free(float dx, float dy) => W.Ray(W.StartX, W.StartY, z - 24 * 16, dx, dy, 0, 4096, false).Dist;
        float back = Free(-fx, -fy),
            a = Free(sx, sy),
            b = Free(-sx, -sy);
        if (a + b < 76 * Px || back < (StandZ + 17) * Px)
            return;
        float along = (a - b) / 2,
            deep = back - 17 * Px;
        var s = new Spr
        {
            X = W.StartX + sx * along - fx * deep,
            Y = W.StartY + sy * along - fy * deep,
            Z = z,
            Ang = W.StartAng,
            Pic = T.D_CASKET,
            Stat = Stat.Decor,
            Rep = 32,
            Clip = 16,
            Shade = W.Sectors[W.StartSect].FloorShade,
            Sect = W.StartSect,
            Lotag = turn + 1,
        };
        var (w, d) = World.BoxOf(s.Pic);
        float hx = fx != 0 ? d : w,
            hy = fx != 0 ? w : d;
        foreach (var (i, j) in new[] { (-1, -1), (-1, 1), (1, -1), (1, 1) })
            if (W.SectAt(s.X + i * hx, s.Y + j * hy) != W.StartSect)
                return;
        bool Solid(Spr o) => (o.Cstat & 1) != 0 || o.Stat != Stat.Decor;
        bool Touches(Spr o, float gap) => Mathf.Abs(o.X - s.X) < hx + gap && Mathf.Abs(o.Y - s.Y) < hy + gap;
        if (W.Sprites.Exists(o => Solid(o) && Mathf.Abs(o.X - s.X) < hx + o.BoxX && Mathf.Abs(o.Y - s.Y) < hy + o.BoxY))
            return;
        // los huesos y manchas que quedarían debajo
        W.Sprites.RemoveAll(o => !Solid(o) && Touches(o, 64));
        W.Sprites.Add(s);
        W.Solidify();
        casket = s;
        // un sitio libre delante para quedarse de pie
        foreach (float x in new[] { -4f, 4, -10, 10, -16, 16, -22, 22 })
        {
            standX = x;
            var (px, py) = Stand();
            if (
                W.SectAt(px, py) == W.StartSect
                && !W.Sprites.Exists(o =>
                    (o.Cstat & 1) != 0 && Mathf.Abs(px - o.X) < World.Slim + o.BoxX && Mathf.Abs(py - o.Y) < World.Slim + o.BoxY
                )
            )
                return;
        }
        standX = 0;
    }

    Matrix4x4 CasketMatrix()
    {
        float a = casket.Ang * Mathf.PI / 1024;
        return Matrix4x4.TRS(
            World.Pos(casket.X, casket.Y, casket.Z),
            Quaternion.LookRotation(new Vector3(Mathf.Cos(a), 0, -Mathf.Sin(a))),
            Vector3.one / 32
        );
    }

    (float x, float y) Stand()
    {
        var p = CasketMatrix().MultiplyPoint3x4(new Vector3(standX, 0, StandZ));
        return (p.x / World.Scale, -p.z / World.Scale);
    }

    void StopWake()
    {
        WakeTime = -1;
        Decor3D.Lid = 0;
        Decor3D.Dim = 1;
    }

    /// <summary>Empieza la escena; si no cupo el ataúd, no hace nada.</summary>
    public void Wake()
    {
        if (casket == null)
            return;
        WakeTime = 0;
        MessageUntil = 0;
        (X, Y) = Stand();
        oldX = X;
        oldY = Y;
        Sect = W.StartSect;
    }

    /// <summary>De pie junto al ataúd cerrado, y a jugar.</summary>
    public void EndWake()
    {
        StopWake();
        Raise = 12;
        waitFire = true;
        Say(LevelNames[Level]);
    }

    void WakeTick()
    {
        if (
            !Scripted
            && (
                Enter()
                || Down(KeyCode.Escape)
                || Down(KeyCode.Space)
                || Down(KeyCode.E)
                || (WakeTime > 0.3f && Input.GetMouseButtonDown(0))
            )
        )
        {
            EndWake();
            return;
        }
        float was = WakeTime;
        WakeTime += Mathf.Min(Time.deltaTime, 0.1f);
        foreach (var (t, name, pitch, vol) in wakeSounds)
            if (was < t && WakeTime >= t)
                sfx.Play(name, pitch, vol);
        if (WakeTime >= WakeLength)
            EndWake();
    }

    // ------------------------------------------------------------------ los movimientos, en píxeles desde el centro del ataúd
    static float Ease(float a, float b) => Mathf.SmoothStep(0, 1, (now - a) / (b - a));

    static float now;

    static float Track(params (float t, float v)[] k)
    {
        for (int i = 1; i < k.Length; i++)
            if (now < k[i].t)
                return Mathf.Lerp(k[i - 1].v, k[i].v, Ease(k[i - 1].t, k[i].t));
        return k[k.Length - 1].v;
    }

    struct Grip
    {
        public Vector3 At;
        public Quaternion Turn;
        public float Curl;

        public static Grip Mix(Grip a, Grip b, float k) =>
            new Grip
            {
                At = Vector3.Lerp(a.At, b.At, k),
                Turn = Quaternion.Slerp(a.Turn, b.Turn, k),
                Curl = Mathf.Lerp(a.Curl, b.Curl, k),
            };
    }

    /// <summary>Coloca la cámara, la tapa y los brazos. Devuelve hacia dónde se mira, en grados.</summary>
    float WakeView(Camera cam)
    {
        now = WakeTime;
        const float Shut = 10.3f,
            Shutting = 1.4f; // cuándo empieza a cerrar la tapa y cuánto tarda en caer
        // un primer empujón que no puede con ella, y el bueno
        float lid =
            now < Shut
                ? Track((1.9f, 0), (2.3f, 7), (2.62f, 0), (3, 0), (3.7f, 13), (5.2f, 96), (5.35f, 93), (5.5f, 95))
                : 95 * (1 - Mathf.Pow(Mathf.Clamp01((now - Shut) / Shutting), 2.1f));
        Decor3D.Lid = lid;
        Decor3D.Dim = now < 6 ? Mathf.Lerp(0.24f, 1, Mathf.SmoothStep(0, 1, lid / 60)) : 1;

        var eye = new Vector3(
            Track((5.3f, -27), (6.8f, -13), (7.3f, -13), (9.2f, standX)),
            Track((5.3f, 7), (6.8f, 31), (7.3f, 31), (8.4f, 54), (9.2f, 56), (9.6f, 56), (10.2f, 50), (11.7f, 51), (12.6f, 56)),
            Track((7.3f, 0), (9.2f, StandZ), (9.6f, StandZ), (10.2f, 9), (11.6f, 27), (12.6f, StandZ))
        );
        float yaw = Track((6.6f, 90), (7.2f, 62), (7.6f, 62), (9.4f, 180), (12, 180), (WakeLength - 0.1f, 360)),
            pitch = Track(
                (5, 79),
                (6.7f, -8),
                (7.3f, -6),
                (8.3f, -30),
                (9.4f, -22),
                (10.2f, -8),
                (11.7f, -50),
                (12, -46),
                (WakeLength - 0.1f, 0)
            );
        // tiembla con el esfuerzo y con los golpes de la tapa
        float shake = 0;
        if (now > 1.9f && now < 2.6f || now > 3 && now < 4)
            shake = 0.5f;
        foreach (float hit in new[] { 2.62f, 5.2f, Shut + Shutting })
            if (now > hit)
                shake += 1.6f * Mathf.Exp(-(now - hit) * 9);
        pitch += (Mathf.PerlinNoise(now * 22, 1) - 0.5f) * 2 * shake;
        yaw += (Mathf.PerlinNoise(now * 22, 5) - 0.5f) * 2 * shake;
        eye.y += Mathf.Sin(now * 2.2f) * 0.12f; // la respiración

        var box = CasketMatrix();
        var look = Quaternion.Euler(-pitch, yaw, 0);
        cam.transform.position = box.MultiplyPoint3x4(eye);
        cam.transform.rotation = box.rotation * look;
        cam.fieldOfView = 60;

        var body = Quaternion.Euler(pitch > 0 ? -pitch : -pitch * 0.3f, yaw, 0);
        foreach (bool right in new[] { false, true })
        {
            float s = right ? 1 : -1;
            var g = Rest(s, eye, look);
            g = Grip.Mix(g, Under(s), Ease(0.9f, 1.7f));
            g = Grip.Mix(g, Rim(s), Ease(4.5f, 5.6f));
            g = Grip.Mix(g, Rest(s, eye, look), right ? Ease(7.2f, 7.8f) : Ease(8.3f, 8.9f));
            g = Grip.Mix(g, Edge(s, lid), Ease(9.6f, 10.2f));
            g = Grip.Mix(g, Rest(s, eye, look), Ease(Shut + Shutting + 0.1f, Shut + Shutting + 0.7f));
            Decor3D.Arm(
                box,
                cam,
                right,
                eye + body * new Vector3(s * 6, -6.5f, -1),
                g.At,
                g.Turn,
                g.Curl,
                body * new Vector3(s * 0.8f, -1, -0.2f)
            );
        }
        return cam.transform.eulerAngles.y;
    }

    /// <summary>Fuera de la vista, por debajo.</summary>
    static Grip Rest(float s, Vector3 eye, Quaternion look) =>
        new Grip
        {
            At = eye + look * new Vector3(s * 8, -14, 5),
            Turn = look * Quaternion.Euler(-30, 0, 0),
            Curl = 0.3f,
        };

    /// <summary>La palma contra la tapa, por dentro.</summary>
    static Grip Under(float s)
    {
        Vector3 up = Decor3D.LidTurn * Vector3.up,
            fingers = Decor3D.LidTurn * new Vector3(-1, 0, s * 0.12f).normalized;
        return new Grip
        {
            At = Decor3D.OnLid(new Vector3(-20.5f, Decor3D.CasketTop, -s * 4.6f)) - fingers * 1.9f - up * 0.8f,
            Turn = Quaternion.LookRotation(fingers, -up),
            Curl = 0.06f,
        };
    }

    /// <summary>Agarrada al borde de la caja, para incorporarse.</summary>
    static Grip Rim(float s)
    {
        var fingers = new Vector3(0.35f, 0, -s).normalized;
        return new Grip
        {
            At = new Vector3(3, Decor3D.CasketTop + 0.9f, -s * (Decor3D.CasketEdge(3) - 0.8f)) - fingers * 2.2f,
            Turn = Quaternion.LookRotation(fingers, Vector3.up),
            Curl = 0.7f,
        };
    }

    /// <summary>En el canto de la tapa abierta y, según baja, empujándola por encima.</summary>
    Grip Edge(float s, float lid)
    {
        float k = Mathf.Clamp01(lid / 95),
            x = standX - s * 6.5f;
        var on = Decor3D.OnLid(new Vector3(x, Decor3D.CasketTop + 2.2f, Decor3D.CasketEdge(x) - 3.4f * (1 - k)));
        var fingers = new Vector3(s * 0.12f, 0, -1).normalized;
        return new Grip
        {
            At = on + Vector3.up * 0.8f - fingers * 2.4f,
            Turn = Quaternion.LookRotation(fingers, Vector3.up),
            Curl = Mathf.Lerp(0.1f, 0.65f, k),
        };
    }
}

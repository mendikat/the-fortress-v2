using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Cómo cae cada muerto según dónde le han dado: posturas clave de un esqueleto sencillo entre las que se pasa poco a poco. Las
/// manos buscan la herida de verdad, así que no hace falta una animación por cada punto del cuerpo. Todo en píxeles de la tesela,
/// con z hacia donde mira y la x positiva a la izquierda de quien lo ve de frente.
/// </summary>
public static class Agony
{
    public const int Head = 0,
        Chest = 1,
        Belly = 2,
        Arm = 3,
        Leg = 4,
        Blown = 5,
        Tumble = 6;

    /// <summary>Huesos del cuerpo; los brazos van detrás, los del lado +x primero.</summary>
    public const int Pelvis = 0,
        Torso = 1,
        Skull = 2,
        Thigh = 3, // y espinilla en el siguiente; el otro lado, dos más allá
        Upper = 7,
        Bones = 11;

    /// <summary>Las articulaciones, con el cuerpo de pie.</summary>
    public static readonly Vector3 Hip = new Vector3(0, 32, 2),
        Waist = new Vector3(0, 38, 2),
        Neck = new Vector3(0, 54, 2),
        Joint = new Vector3(5, 31, 2),
        Knee = new Vector3(5.5f, 17, 2),
        Shoulder = new Vector3(11, 50, 3);
    public const float ArmLen = 14,
        HandLen = 17;

    // lo que dura cada caída, en movimientos (40 por segundo), y en qué momento da el cuerpo en el suelo
    static readonly int[] ticks = { 36, 72, 80, 66, 104, 40, 40 };
    static readonly float[] thud = { 0.78f, 0.88f, 0.9f, 0.88f, 0.92f, 0.72f, 0.72f };

    // cuánto se alarga o se acorta según el arma (la 0, sin arma): un escopetazo tumba; con la pistola, se va cayendo
    static readonly float[] pace = { 1, 1.1f, 1.3f, 0.6f, 0.5f, 0.85f, 1, 1, 1.15f, 1.1f };

    public static int Ticks(Spr s) => Mathf.RoundToInt(ticks[Kind(s)] * pace[Gun(s)]);

    public static float Thud(Spr s) => thud[Kind(s)];

    /// <summary>Boca abajo: la cabeza queda hacia donde miraba.</summary>
    public static bool Prone(int kind) => kind == Belly || kind == Tumble;

    // un muerto ya no usa Cool ni Hp: llevan la caída, el arma y la herida, y así van también en las partidas guardadas
    const int Mark = 1000,
        PerArm = 20;

    public static void Set(Spr s, int kind, int weapon, float x, float y)
    {
        s.Cool = Mark + weapon * PerArm + kind * 2 + (x >= 0 ? 1 : 0);
        s.Hp = -(Mathf.Clamp(Mathf.RoundToInt(y), 2, 76) * 100 + Mathf.Clamp(Mathf.RoundToInt(x), -16, 16) + 50);
    }

    public static bool Known(Spr s) =>
        s.Cool >= Mark && s.Cool < Mark + pace.Length * PerArm && (s.Cool - Mark) % PerArm < ticks.Length * 2 && s.Hp < 0;

    public static int Kind(Spr s) => Known(s) ? (s.Cool - Mark) % PerArm / 2 : Head;

    static int Gun(Spr s) => Known(s) ? (s.Cool - Mark) / PerArm : 0;

    static float Side(Spr s) => Known(s) && (s.Cool & 1) == 0 ? -1 : 1;

    static Vector2 Wound(Spr s) => Known(s) ? new Vector2(-s.Hp % 100 - 50, -s.Hp / 100) : new Vector2(0, 62);

    // ------------------------------------------------------------------ las posturas
    const int T0 = 0,
        Ease = 1,
        Foot = 2,
        Up = 3,
        Go = 4,
        Pitch = 5,
        Yaw = 6,
        Roll = 7,
        Bend = 8,
        Lean = 9,
        Nod = 10,
        Tilt = 11,
        ThN = 12,
        KnN = 13,
        ThF = 14,
        KnF = 15,
        HandN = 16,
        HoldN = 19,
        HandF = 20,
        HoldF = 23,
        Size = 24;

    /// <summary>
    /// Una postura en el instante t (de 0 a 1). N, el lado de la herida; F, el otro. foot: por dónde va el tobillo sano; go: parte
    /// del camino hecha; pitch: -90 tendido boca arriba, 90 boca abajo; bend y nod, tronco y cabeza hacia delante; th y kn, muslo
    /// y rodilla; n y f, las manos, desde el hombro y hacia fuera; cn y cf, cuánto se agarran la herida; drop: se deja caer.
    /// </summary>
    static float[] K(
        float t,
        float go = 0,
        float foot = 0,
        float up = 0,
        float pitch = 0,
        float yaw = 0,
        float roll = 0,
        float bend = 0,
        float lean = 0,
        float nod = 0,
        float tilt = 0,
        float thN = 0,
        float knN = 0,
        float thF = 0,
        float knF = 0,
        (float x, float y, float z)? n = null,
        float cn = 0,
        (float x, float y, float z)? f = null,
        float cf = 0,
        bool drop = false
    )
    {
        var a = n ?? (-5, -17, 9); // como si aún tuviera el arma
        var b = f ?? (-5, -17, 9);
        return new[]
        {
            t,
            drop ? 1 : 0,
            foot,
            up,
            go,
            pitch,
            yaw,
            roll,
            bend,
            lean,
            nod,
            tilt,
            thN,
            knN,
            thF,
            knF,
            a.x,
            a.y,
            a.z,
            cn,
            b.x,
            b.y,
            b.z,
            cf,
        };
    }

    static readonly float[][][] falls =
    {
        // en la cabeza: el golpe se la echa atrás y se desploma
        new[]
        {
            K(0),
            K(0.1f, bend: -16, nod: -42, thN: -6, knN: 8, n: (8, -12, 12), f: (8, -14, 12)),
            K(
                0.34f,
                go: 0.1f,
                pitch: -16,
                bend: -16,
                nod: -48,
                tilt: 14,
                thN: -22,
                knN: 48,
                thF: -18,
                knF: 42,
                n: (17, -4, 6),
                f: (18, -6, 4)
            ),
            K(0.78f, go: 1, pitch: -90, nod: -8, tilt: 10, thN: -16, knN: 26, thF: -8, knF: 14, n: (18, 6, 2), f: (19, 3, 2), drop: true),
            K(0.86f, go: 1, pitch: -86, bend: 5, nod: 14, tilt: 20, thN: -14, knN: 20, thF: -6, knF: 10, n: (18, 4, 5), f: (19, 0, 5)),
            K(1, go: 1, pitch: -90, tilt: 34, thN: -9, knN: 17, n: (18, 2, -2), f: (17, -10, -2), drop: true),
        },
        // en el pecho: retrocede, se lleva las manos, cae de rodillas y luego de espaldas
        new[]
        {
            K(0),
            K(0.07f, pitch: -5, bend: -15, nod: 12, n: (3, -14, 12), cn: 0.3f, f: (6, -16, 10)),
            K(0.2f, foot: -5, pitch: -5, bend: 14, nod: 24, thN: -24, knN: 30, thF: 6, knF: 12, cn: 1, cf: 0.6f),
            K(0.3f, foot: -5, pitch: 2, roll: 4, bend: 18, nod: 20, thN: -16, knN: 30, thF: -14, knF: 32, cn: 1, cf: 1),
            K(0.46f, foot: -16, pitch: 2, bend: 24, nod: 30, thN: -12, knN: 100, thF: -12, knF: 100, cn: 1, cf: 1, drop: true),
            K(0.66f, foot: -16, pitch: -8, roll: 5, bend: 2, nod: -18, tilt: 8, thN: -4, knN: 104, thF: -8, knF: 106, cn: 1, cf: 0.8f),
            K(
                0.88f,
                go: 1,
                foot: -4,
                pitch: -90,
                bend: 4,
                nod: 10,
                thN: -48,
                knN: 92,
                thF: -44,
                knF: 88,
                cn: 1,
                cf: 0.2f,
                f: (15, -8, 4),
                drop: true
            ),
            K(0.94f, go: 1, pitch: -88, nod: -4, tilt: -14, thN: -34, knN: 66, thF: -38, knF: 74, cn: 1, f: (16, -10, 1)),
            K(1, go: 1, pitch: -90, tilt: -30, thN: -8, knN: 15, thF: -30, knF: 58, cn: 1, f: (16, -11, -2)),
        },
        // en la tripa: se dobla, se la sujeta con las dos manos, se arrodilla y cae de bruces
        new[]
        {
            K(0),
            K(0.07f, foot: -2, bend: 26, nod: -12, thN: -10, knN: 12, thF: -8, knF: 10, cn: 0.6f, cf: 0.4f),
            K(0.2f, foot: -3, pitch: 10, bend: 46, nod: 12, thN: -34, knN: 40, thF: -26, knF: 34, cn: 1, cf: 1),
            K(0.32f, foot: -3, pitch: 14, roll: 4, bend: 52, nod: 2, thN: -40, knN: 50, thF: -32, knF: 42, cn: 1, cf: 1),
            K(0.47f, foot: -16, pitch: 10, bend: 44, nod: 22, thN: -24, knN: 110, thF: -22, knF: 108, cn: 1, cf: 1, drop: true),
            K(0.68f, foot: -16, pitch: 18, roll: -5, bend: 56, nod: 14, tilt: 8, thN: -34, knN: 112, thF: -34, knF: 112, cn: 1, cf: 1),
            K(0.9f, go: 1, pitch: 86, bend: 8, nod: -14, thN: -6, knN: 22, thF: 0, knF: 16, cn: 1, cf: 0.2f, f: (10, 12, 4), drop: true),
            K(0.95f, go: 1, pitch: 88, nod: -6, tilt: 12, thN: -2, knN: 14, knF: 10, cn: 1, f: (11, 14, 4)),
            K(1, go: 1, pitch: 90, tilt: 24, knN: 6, knF: 5, cn: 1, f: (12, 15, 6)),
        },
        // en un brazo o el hombro: el tiro lo gira, se lo agarra, trastabilla y cae de espaldas
        new[]
        {
            K(0),
            K(0.07f, yaw: 24, bend: -8, lean: -6, nod: 6, n: (6, -20, -6), f: (2, -14, 12), cf: 0.5f),
            K(0.2f, foot: -4, yaw: 34, roll: -4, bend: 16, lean: 6, nod: 20, thN: 8, knN: 16, thF: -18, knF: 24, n: (2, -27, 2), cf: 1),
            K(
                0.4f,
                foot: -7,
                yaw: 18,
                roll: 5,
                bend: 20,
                lean: 8,
                nod: 12,
                tilt: 10,
                thN: -24,
                knN: 34,
                thF: 2,
                knF: 16,
                n: (2, -27, 4),
                cf: 1
            ),
            K(
                0.62f,
                go: 0.1f,
                foot: -4,
                pitch: -14,
                yaw: 8,
                bend: 2,
                lean: 4,
                nod: -16,
                thN: -34,
                knN: 64,
                thF: -28,
                knF: 58,
                n: (5, -26, 2),
                cf: 1
            ),
            K(0.88f, go: 1, pitch: -90, nod: 8, thN: -30, knN: 52, thF: -22, knF: 38, n: (14, -20, 4), cf: 1, drop: true),
            K(0.94f, go: 1, pitch: -87, bend: 3, nod: 4, tilt: 10, thN: -22, knN: 40, thF: -16, knF: 30, n: (13, -22, 2), cf: 1),
            K(1, go: 1, pitch: -90, tilt: 26, thN: -14, knN: 27, thF: -4, knF: 8, n: (12, -23, -2), cf: 0.85f),
        },
        // en una pierna o un pie: la encoge, se queda a la pata coja, cae sentado agarrándosela, se mece y se vence hacia atrás
        new[]
        {
            K(0),
            K(0.05f, bend: 18, nod: 16, thN: -30, knN: 55, thF: -6, knF: 10, n: (4, -20, 8), f: (8, -12, 8)),
            K(0.16f, pitch: 8, bend: 36, nod: 18, thN: -78, knN: 100, thF: -14, knF: 20, cn: 0.9f, cf: 0.5f, f: (14, -6, 6)),
            K(
                0.21f,
                foot: -3,
                up: 4,
                pitch: 6,
                roll: -4,
                bend: 38,
                nod: 12,
                thN: -82,
                knN: 104,
                thF: -8,
                knF: 10,
                cn: 1,
                cf: 0.5f,
                f: (14, -6, 6)
            ),
            K(0.27f, foot: -6, pitch: 4, roll: 4, bend: 38, nod: 14, thN: -82, knN: 104, thF: -20, knF: 32, cn: 1, cf: 0.7f),
            K(0.42f, foot: -2, pitch: -22, bend: 40, nod: 10, thN: -84, knN: 104, thF: -72, knF: 20, cn: 1, cf: 1, drop: true),
            K(0.52f, pitch: -12, bend: 44, nod: 20, thN: -92, knN: 112, thF: -76, knF: 18, cn: 1, cf: 1),
            K(0.62f, pitch: -30, bend: 42, nod: -14, tilt: 8, thN: -88, knN: 112, thF: -62, knF: 20, cn: 1, cf: 1),
            K(0.72f, pitch: -16, bend: 44, nod: 18, tilt: -6, thN: -92, knN: 114, thF: -74, knF: 18, cn: 1, cf: 1),
            K(
                0.92f,
                go: 1,
                pitch: -90,
                bend: 6,
                nod: 8,
                thN: -62,
                knN: 100,
                thF: -8,
                knF: 12,
                cn: 0.5f,
                n: (10, -20, 6),
                f: (15, -8, 5),
                drop: true
            ),
            K(0.96f, go: 1, pitch: -88, nod: -2, tilt: 12, thN: -52, knN: 92, thF: -4, knF: 8, cn: 0.2f, n: (10, -20, 4), f: (16, -7, 1)),
            K(1, go: 1, pitch: -90, tilt: 30, thN: -40, knN: 76, n: (11, -21, -2), f: (16, -7, -2)),
        },
        // una explosión: sale por los aires y cae de espaldas
        new[]
        {
            K(0),
            K(
                0.12f,
                go: 0.15f,
                up: 8,
                pitch: -14,
                bend: -18,
                nod: 20,
                thN: -20,
                knN: 30,
                thF: -30,
                knF: 20,
                n: (12, 0, 12),
                f: (12, 4, 12)
            ),
            K(0.4f, go: 0.6f, up: 24, pitch: -52, bend: 14, nod: 24, thN: -50, knN: 46, thF: -30, knF: 30, n: (13, 8, 10), f: (14, 6, 12)),
            K(0.72f, go: 1, pitch: -94, bend: -4, nod: -14, thN: -36, knN: 30, thF: -20, knF: 20, n: (17, 8, 4), f: (17, 6, 4), drop: true),
            K(
                0.82f,
                go: 1,
                up: 4,
                pitch: -88,
                bend: 8,
                nod: 16,
                tilt: 12,
                thN: -24,
                knN: 34,
                thF: -14,
                knF: 22,
                n: (18, 5, 7),
                f: (18, 2, 7)
            ),
            K(1, go: 1, pitch: -90, tilt: 36, thN: -14, knN: 27, n: (17, 9, -2), f: (18, -7, -2), drop: true),
        },
        // lo mismo, de espaldas a la explosión: cae de bruces
        new[]
        {
            K(0),
            K(0.12f, go: 0.15f, up: 8, pitch: 12, bend: -24, nod: -24, thN: 20, knN: 20, thF: 10, knF: 30, n: (14, -2, -4), f: (14, 2, -4)),
            K(0.4f, go: 0.6f, up: 24, pitch: 48, bend: -12, nod: -18, thN: 16, knN: 40, thF: -10, knF: 50, n: (14, 8, 8), f: (14, 10, 6)),
            K(0.72f, go: 1, pitch: 90, nod: -16, thN: 0, knN: 34, thF: 0, knF: 20, n: (13, 12, 6), f: (13, 10, 6), drop: true),
            K(0.82f, go: 1, up: 3, pitch: 86, bend: -6, nod: -14, tilt: 10, knN: 22, knF: 30, n: (13, 13, 6), f: (13, 9, 6)),
            K(1, go: 1, pitch: 90, tilt: 26, knN: 6, knF: 4, n: (13, 14, 6), f: (15, -8, 5), drop: true),
        },
    };

    static readonly float[] now = new float[Size];

    static float[] At(int kind, float t)
    {
        var keys = falls[kind];
        int i = 1;
        while (i < keys.Length - 1 && t > keys[i][T0])
            i++;
        float[] a = keys[i - 1],
            b = keys[i];
        float u = Mathf.Clamp01((t - a[T0]) / (b[T0] - a[T0]));
        u = b[Ease] > 0 ? u * u : u * u * (3 - 2 * u);
        for (int k = 0; k < Size; k++)
            now[k] = Mathf.Lerp(a[k], b[k], u);
        return now;
    }

    /// <summary>Qué parte del camino hasta su sitio lleva hecha.</summary>
    public static float Moved(Spr s, float t) => At(Kind(s), t)[Go];

    // ------------------------------------------------------------------ el esqueleto
    public struct Body
    {
        public Matrix4x4[] Bone;
        public Vector3 Wound,
            Top, // la cabeza y los pies, para la sombra
            Feet;
        public float Grip; // a cuánto queda de la herida la mano que más cerca está
    }

    static readonly Matrix4x4[] bone = new Matrix4x4[Bones];

    static Matrix4x4 Turn(Matrix4x4 from, Vector3 at, Quaternion q) => from * Matrix4x4.TRS(at, q, Vector3.one) * Matrix4x4.Translate(-at);

    static Vector3 Flip(Vector3 p, float side) => new Vector3(p.x * side, p.y, p.z);

    // los puntos con los que se apoya: hueso (los de pierna y brazo, en los dos lados) y sitio; por detrás se hunde un poco
    static readonly (int bone, Vector3 at)[] rest =
    {
        (Thigh + 1, new Vector3(5, 0, -3)),
        (Thigh + 1, new Vector3(5, 0, 8)),
        (Thigh, new Vector3(5.5f, 16, 7)),
        (Pelvis, new Vector3(6, 30, -2)),
        (Pelvis, new Vector3(6, 32, 8)),
        (Torso, new Vector3(8, 48, -2)),
        (Torso, new Vector3(8, 44, 8)),
        (Skull, new Vector3(3, 64, -3)),
        (Skull, new Vector3(3, 60, 8)),
    };

    // el jefe abulta más: la armadura, el yelmo y las hombreras
    static readonly (int bone, Vector3 at)[] restLord =
    {
        (Thigh + 1, new Vector3(5, 0, -4)),
        (Thigh + 1, new Vector3(5, 0, 12)),
        (Thigh, new Vector3(5.3f, 18, 8)),
        (Thigh, new Vector3(5.3f, 26, -3.5f)),
        (Pelvis, new Vector3(6, 30, -7)),
        (Pelvis, new Vector3(5, 32, 10)),
        (Torso, new Vector3(8, 52, -7)),
        (Torso, new Vector3(6, 50, 10)),
        (Skull, new Vector3(3, 68, -5.5f)),
        (Skull, new Vector3(3, 66, 9)),
    };

    /// <summary>Dónde está cada hueso en el instante t de su caída. El resultado vale hasta la llamada siguiente.</summary>
    public static Body Solve(Spr s, float t)
    {
        int kind = Kind(s);
        float side = Side(s);
        var wound = Wound(s);
        var k = At(kind, t);
        int near = side > 0 ? 0 : 2; // las piernas y los brazos van por lados, no por heridas
        bone[Pelvis] =
            Matrix4x4.Rotate(
                Quaternion.Euler(0, k[Yaw] * side, 0) * Quaternion.Euler(k[Pitch], 0, 0) * Quaternion.Euler(0, 0, k[Roll] * side)
            ) * Matrix4x4.Translate(-Hip);
        bone[Torso] = Turn(bone[Pelvis], Waist, Quaternion.Euler(k[Bend], 0, k[Lean] * side));
        bone[Skull] = Turn(bone[Torso], Neck, Quaternion.Euler(k[Nod], k[Tilt] * side, 0));
        for (int i = 0; i < 2; i++)
        {
            float sx = i == 0 ? 1 : -1;
            bool hurt = i * 2 == near;
            int b = Thigh + i * 2;
            bone[b] = Turn(bone[Pelvis], Flip(Joint, sx), Quaternion.Euler(k[hurt ? ThN : ThF], 0, 0));
            bone[b + 1] = Turn(bone[b], Flip(Knee, sx), Quaternion.Euler(k[hurt ? KnN : KnF], 0, 0));
        }
        // se apoya en lo que tenga más bajo
        float low = float.MaxValue;
        foreach (var (b, at) in s.Type == Game.Lord ? restLord : rest)
            for (int i = 0; i < 2; i++)
            {
                int leg = b >= Thigh ? b + i * 2 : b;
                low = Mathf.Min(low, bone[leg].MultiplyPoint3x4(Flip(at, i == 0 ? 1 : -1)).y);
            }
        var ankle = bone[Thigh + 1 + (2 - near)].MultiplyPoint3x4(new Vector3(-5 * side, 3, 2));
        var shift = Matrix4x4.Translate(new Vector3(0, k[Up] - low, k[Foot] - ankle.z));
        for (int i = 0; i < Upper; i++)
            bone[i] = shift * bone[i];

        // la herida va pegada a su hueso
        int on =
            kind == Leg ? Thigh + (wound.y < Knee.y ? 1 : 0) + (wound.x >= 0 ? 0 : 2)
            : wound.y > Neck.y ? Skull
            : wound.y > Waist.y - 3 ? Torso
            : Pelvis;
        var hole = new Vector3(wound.x, wound.y, kind == Leg ? 7 : 10);
        var body = new Body
        {
            Bone = bone,
            Wound = bone[on].MultiplyPoint3x4(hole),
            Top = bone[Skull].MultiplyPoint3x4(new Vector3(0, 74, 2)),
            Feet = (bone[Thigh + 1].MultiplyPoint3x4(new Vector3(5, 2, 2)) + bone[Thigh + 3].MultiplyPoint3x4(new Vector3(-5, 2, 2))) / 2,
            Grip = 999,
        };
        for (int i = 0; i < 2; i++)
        {
            float sx = i == 0 ? 1 : -1;
            bool hurt = i * 2 == near;
            int o = hurt ? HandN : HandF;
            var from = bone[Torso].MultiplyPoint3x4(Flip(Shoulder, sx));
            var idle = bone[Torso].MultiplyPoint3x4(Flip(Shoulder + new Vector3(k[o], k[o + 1], k[o + 2]), sx));
            // cada mano, a un lado de la herida, que no se monten
            var grab = bone[on].MultiplyPoint3x4(hole + new Vector3(sx * 2.2f, sx * 1.2f, 1));
            var to = Vector3.Lerp(idle, grab, k[hurt ? HoldN : HoldF]);
            to.y = Mathf.Max(to.y, 2.5f);
            // si cruza el cuerpo, con el codo por delante: que no lo atraviese
            float cross = kind == Arm && !hurt ? k[HoldF] : 0;
            var hand = Reach(Upper + i * 2, Flip(Shoulder, sx), from, to, sx, cross);
            body.Grip = Mathf.Min(body.Grip, (hand - body.Wound).magnitude);
        }
        return body;
    }

    /// <summary>
    /// El jefe en pie: phase, por dónde va el paso; walk, cuánto anda y way hacia dónde (x, z); aim, el cañón de la cadera al pecho;
    /// kick, el retroceso; hurt, lo que acusa un tiro; pitch, hacia abajo, donde apunta; crowd, si te
    /// tiene encima y levanta el cañón. gun sale respecto del cuerpo.
    /// </summary>
    public static Matrix4x4[] Stand(
        float phase,
        float walk,
        Vector2 way,
        float aim,
        float kick,
        float hurt,
        float time,
        float pitch,
        float crowd,
        out Matrix4x4 gun
    )
    {
        float breath = Mathf.Sin(time * 1.9f),
            step = Mathf.Sin(phase) * walk;
        bone[Pelvis] = Matrix4x4.Rotate(Quaternion.Euler(3 * walk * way.y - 4 * kick, 7 * step, 3.5f * step)) * Matrix4x4.Translate(-Hip);
        bone[Torso] = Turn(
            bone[Pelvis],
            Waist,
            Quaternion.Euler(5 + breath * 1.1f - 9 * kick - 17 * hurt + 3 * aim, -12 * step - 9 * aim, -4.5f * step + 5 * hurt)
        );
        bone[Skull] = Turn(
            bone[Torso],
            Neck,
            Quaternion.Euler(
                -3 - breath * 0.8f + 6 * kick - 12 * hurt + pitch * 0.45f,
                5 * step + 9 * aim,
                step + 3 * Mathf.Sin(time * 0.7f) * (1 - aim)
            )
        );
        float low = float.MaxValue;
        for (int i = 0; i < 2; i++)
        {
            float sx = i == 0 ? 1 : -1,
                p = phase + i * Mathf.PI,
                swing = Mathf.Max(0, Mathf.Cos(p)) * walk;
            int b = Thigh + i * 2;
            // las piernas, abiertas; al apuntar, una delante y flexionadas
            var q =
                Quaternion.AngleAxis(-25 * Mathf.Sin(p) * walk - 10 * swing, new Vector3(way.y, 0, -way.x))
                * Quaternion.Euler(-6 - aim * (i == 0 ? -8 : 17) - 3 * kick, 0, 5.5f * sx);
            bone[b] = Turn(bone[Pelvis], Flip(Joint, sx), q);
            bone[b + 1] = Turn(bone[b], Flip(Knee, sx), Quaternion.Euler(8 + 40 * swing + aim * 9 + 5 * kick, 0, -3 * sx));
            foreach (float z in new[] { -4f, 11f })
                low = Mathf.Min(low, bone[b + 1].MultiplyPoint3x4(new Vector3(5.3f * sx, 0, z)).y);
        }
        for (int i = 0; i < Upper; i++)
            bone[i] = Matrix4x4.Translate(Vector3.down * low) * bone[i];
        var hold = bone[Torso]
            .MultiplyPoint3x4(
                new Vector3(
                    Mathf.Lerp(3.5f, 5, aim) + 5 * crowd,
                    Mathf.Lerp(36, 43, aim),
                    Mathf.Lerp(16.5f, 17, aim) - 4.5f * kick - 3 * crowd
                )
            );
        gun = Matrix4x4.TRS(
            hold,
            Quaternion.Euler(0, 0, -30 * crowd)
                * Quaternion.Euler(
                    Mathf.Lerp(20 + breath, pitch, aim) - 7 * kick - 62 * crowd,
                    Mathf.Lerp(-32 + 5 * step, -2, aim),
                    Mathf.Lerp(-8, 0, aim)
                ),
            Vector3.one
        );
        Reach(
            Upper,
            Flip(Shoulder, 1),
            bone[Torso].MultiplyPoint3x4(Flip(Shoulder, 1)),
            gun.MultiplyPoint3x4(new Vector3(0.5f, -4, -6.5f)),
            1,
            0
        );
        Reach(
            Upper + 2,
            Flip(Shoulder, -1),
            bone[Torso].MultiplyPoint3x4(Flip(Shoulder, -1)),
            gun.MultiplyPoint3x4(new Vector3(-0.5f, -3, 11)),
            -1,
            0.35f
        );
        return bone;
    }

    /// <summary>Dobla el brazo para que la mano llegue a to, o todo lo cerca que pueda.</summary>
    static Vector3 Reach(int b, Vector3 joint, Vector3 from, Vector3 to, float sx, float cross)
    {
        var d = to - from;
        float len = Mathf.Clamp(d.magnitude, HandLen - ArmLen + 3, ArmLen + HandLen - 0.3f);
        d = d.sqrMagnitude < 0.01f ? Vector3.down : d.normalized;
        float along = (ArmLen * ArmLen - HandLen * HandLen + len * len) / (2 * len),
            off = Mathf.Sqrt(Mathf.Max(ArmLen * ArmLen - along * along, 0));
        // el codo, hacia fuera y hacia atrás
        var bend = Vector3.Lerp(new Vector3(sx, -0.5f, -0.35f), new Vector3(sx * 0.3f, -0.45f, 1.2f), cross);
        var pole = Vector3.ProjectOnPlane(bone[Torso].MultiplyVector(bend), d).normalized;
        var elbow = from + d * along + pole * off;
        if (elbow.y < 2.5f)
            elbow.y = 2.5f;
        var hand = from + d * len;
        Matrix4x4 Along(Vector3 a, Vector3 z, Vector3 at) // el hueso cuelga de at en reposo
        {
            var w = (z - a).normalized;
            var f = Vector3.ProjectOnPlane(bone[Torso].MultiplyVector(Vector3.forward), w);
            if (f.sqrMagnitude < 0.01f)
                f = Vector3.ProjectOnPlane(bone[Torso].MultiplyVector(Vector3.up), w);
            return Matrix4x4.TRS(a, Quaternion.LookRotation(f, -w), Vector3.one) * Matrix4x4.Translate(-at);
        }
        bone[b] = Along(from, elbow, joint);
        bone[b + 1] = Along(elbow, hand, joint + Vector3.down * ArmLen);
        return hand;
    }
}

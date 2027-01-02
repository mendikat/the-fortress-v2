using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// La presentación: la fortaleza en 3D, de noche, con tres planos de cámara y, en el último, el rótulo. Luego se queda viva,
/// detrás del menú. Se monta la primera vez que hace falta y solo se dibuja cuando se ve.
/// </summary>
public sealed class TitleStage
{
    const float Shadow = 4096, // la imagen de sombra, en puntos, y lo que abarca, en metros
        Wide = 236;
    const int Layer = 31; // solo lo ven sus cámaras
    const float CutA = 6.5f,
        CutB = 13,
        Hero = CutB;

    /// <summary>Cuándo sale el rótulo.</summary>
    public const float LogoAt = Hero + 2.2f;

    readonly List<(Mesh mesh, Material mat)> solid = new List<(Mesh, Material)>();
    readonly List<(Vector3 pos, float reach, float size)> fires;
    readonly Camera cam,
        mirror;
    readonly Mesh sky,
        lake,
        fire;
    readonly Material skyMat,
        lakeMat,
        fireMat,
        depth,
        bake;
    RenderTexture shadow,
        open,
        reflect;
    readonly Vector4[] lampPos = new Vector4[32],
        lampCol = new Vector4[32];
    readonly System.Random rng = new System.Random();
    static readonly Vector3 KeyDir = new Vector3(0.80f, 0.50f, -0.30f).normalized, // la luz entra de lado, para que la piedra tenga relieve
        MapAt = new Vector3(0, 22, -28);

    /// <summary>Segundos de presentación. La prueba automática lo mueve.</summary>
    public float Now;

    /// <summary>Si los relámpagos salen solos.</summary>
    public bool Storms = true;
    public float Flash { get; private set; }

    /// <summary>Un trueno: volumen y de qué lado.</summary>
    public Action<float, float> Thunder;
    float strikeAt = -99,
        strikeDir,
        strikeTop,
        strikeSeed,
        next = 3.2f,
        peal = -1;

    // la definición baja un poco si el equipo no llega
    float scale = 1,
        slow;
    int frames;

    /// <summary>De 0 a 1: cuánto se ve la imagen (funde a negro entre planos).</summary>
    public float Fade
    {
        get
        {
            float f = Mathf.Clamp01(Now / 2.2f);
            foreach (float cut in new[] { CutA, CutB })
                f = Mathf.Min(f, Mathf.Clamp01(Mathf.Abs(Now - cut) / 0.55f));
            return f * f * (3 - 2 * f);
        }
    }

    static Material New(string shader) => new Material(Resources.Load<Shader>(shader));

    static Material Solid(int kind, Texture tex = null, float size = 4, float depth = 0.08f, float spec = 0.4f, float gloss = 24, Color? tint = null)
    {
        var m = New("FortTitleHD");
        m.SetFloat("_Kind", kind);
        if (tex != null)
            m.mainTexture = tex;
        m.SetFloat("_Size", size);
        m.SetFloat("_Depth", depth);
        m.SetFloat("_Spec", spec);
        m.SetFloat("_Gloss", gloss);
        m.SetColor("_Tint", tint ?? Color.white);
        return m;
    }

    public TitleStage()
    {
        var c = new TitleCastle();
        fires = c.Fires;
        for (int i = 0; i < c.Pieces.Length; i++)
        {
            var mat = (TitleCastle.Kind)i switch
            {
                TitleCastle.Kind.Stone => Solid(0, Hd.Tex(T.WALL_ASHLAR), 3.2f, 0.06f, 0.55f, 26, new Color(0.60f, 0.60f, 0.62f)),
                TitleCastle.Kind.Rubble => Solid(0, Hd.Tex(T.WALL_RUBBLE), 4, 0.11f, 0.5f, 20, new Color(0.9f, 0.9f, 0.92f)),
                TitleCastle.Kind.Slate => Solid(1),
                TitleCastle.Kind.Wood => Solid(0, Hd.Tex(T.FLOOR_PLANKS), 3, 0.04f, 0.5f, 30, new Color(0.55f, 0.5f, 0.47f)),
                TitleCastle.Kind.Ground => Solid(2, Hd.Tex(T.WALL_CAVE)),
                TitleCastle.Kind.Iron => Solid(3, null, 1, 0, 1.6f, 34, new Color(0.03f, 0.03f, 0.034f)),
                TitleCastle.Kind.Bark => Solid(3, null, 1, 0, 0.1f, 10, new Color(0.03f, 0.026f, 0.023f)),
                TitleCastle.Kind.Pine => Solid(3, null, 1, 0, 0.05f, 8, new Color(0.014f, 0.022f, 0.016f)),
                TitleCastle.Kind.Glass => Solid(4),
                TitleCastle.Kind.Banner => Solid(5, Hd.Tex(T.BANNER), 1, 0, 0.1f, 12),
                TitleCastle.Kind.Pennant => Solid(5, Hd.Tex(T.BANNER), 1, 0, 0.1f, 12),
                _ => Solid(6),
            };
            if ((TitleCastle.Kind)i == TitleCastle.Kind.Ground)
                mat.SetTexture("_Moss", Hd.Tex(T.FLOOR_GRASS));
            Vertices += c.Pieces[i].V.Count;
            solid.Add((c.Pieces[i].Make(), mat));
        }
        skyMat = New("FortTitleSkyHD");
        lakeMat = New("FortTitleWaterHD");
        fireMat = New("FortTitleFireHD");
        bake = New("FortTitleBakeHD");
        depth = New("FortTitleDepthHD");
        sky = Ball();
        lake = Lake();
        fire = Fire();
        cam = MakeCamera("Presentación");
        mirror = MakeCamera("Reflejo");
    }

    static Camera MakeCamera(string name)
    {
        var c = new GameObject(name).AddComponent<Camera>();
        c.enabled = false; // se dibuja a mano
        c.cullingMask = 0;
        c.clearFlags = CameraClearFlags.SolidColor;
        c.backgroundColor = Color.black;
        c.nearClipPlane = 0.3f;
        c.farClipPlane = 6000;
        c.allowHDR = true;
        c.useOcclusionCulling = false;
        return c;
    }

    static Mesh Ball()
    {
        var p = new TitleCastle.Piece();
        const int N = 24;
        for (int j = 0; j <= N; j++)
        for (int i = 0; i <= N * 2; i++)
        {
            float a = i * Mathf.PI / N,
                e = (j / (float)N - 0.5f) * Mathf.PI;
            p.Add(new Vector3(Mathf.Cos(a) * Mathf.Cos(e), Mathf.Sin(e), Mathf.Sin(a) * Mathf.Cos(e)), default, default, default);
        }
        for (int j = 0; j < N; j++)
        for (int i = 0; i < N * 2; i++)
        {
            int k = j * (N * 2 + 1) + i;
            p.Quad(k, k + 1, k + N * 2 + 2, k + N * 2 + 1);
        }
        return p.Make();
    }

    static Mesh Lake()
    {
        var p = new TitleCastle.Piece();
        const float R = 900;
        p.Quad(
            p.Add(new Vector3(-R, 0, -R), Vector3.up, default, default),
            p.Add(new Vector3(R, 0, -R), Vector3.up, default, default),
            p.Add(new Vector3(R, 0, R), Vector3.up, default, default),
            p.Add(new Vector3(-R, 0, R), Vector3.up, default, default)
        );
        return p.Make();
    }

    Mesh Fire()
    {
        var p = new TitleCastle.Piece();
        var r = new System.Random(5);
        float Rn() => (float)r.NextDouble();
        void Card(Vector3 at, Vector3 n, float kind)
        {
            var s = new Vector2(kind, 0);
            p.Quad(
                p.Add(at, n, new Vector2(-1, -1), default, s),
                p.Add(at, n, new Vector2(1, -1), default, s),
                p.Add(at, n, new Vector2(1, 1), default, s),
                p.Add(at, n, new Vector2(-1, 1), default, s)
            );
        }
        int lamp = 0;
        foreach (var f in fires)
        {
            Card(f.pos, new Vector3(2.5f * f.size, 2.1f * f.size, Rn()), 0);
            Card(f.pos, new Vector3(1.9f * f.size, 1.5f * f.size, Rn()), 0);
            Card(f.pos + Vector3.up * 0.55f * f.size, new Vector3(14, lamp++, 0), 3);
            for (int i = 0; i < 16; i++)
                Card(f.pos + Vector3.up * 0.5f, new Vector3(1, 1, Rn()), 1);
        }
        for (int i = 0; i < 90; i++)
            Card(new Vector3(Rn(), Rn(), Rn()), new Vector3(1, 1, Rn()), 2);
        return p.Make();
    }

    // ------------------------------------------------------------------ lo que se calcula una vez
    void Depth(RenderTexture to, Vector3 at, Vector3 right, Vector3 up, Vector3 dir, float wide, float deep)
    {
        var cmd = new CommandBuffer();
        cmd.SetRenderTarget(to);
        cmd.ClearRenderTarget(true, true, new Color(-9999, 0, 0, 0));
        cmd.SetGlobalVector("_BAt", at);
        cmd.SetGlobalVector("_BR", new Vector4(right.x, right.y, right.z, 1 / wide));
        cmd.SetGlobalVector("_BU", new Vector4(up.x, up.y, up.z, 1 / wide));
        cmd.SetGlobalVector("_BDir", new Vector4(dir.x, dir.y, dir.z, 1 / deep));
        foreach (TitleCastle.Kind k in Enum.GetValues(typeof(TitleCastle.Kind)))
            if (k < TitleCastle.Kind.Banner)
                cmd.DrawMesh(solid[(int)k].mesh, Matrix4x4.identity, bake, 0, 0);
        Graphics.ExecuteCommandBuffer(cmd);
        cmd.Release();
    }

    static readonly Vector3 openLo = new Vector3(-85, 0, -110),
        openSize = new Vector3(170, 100, 170);

    void Bake()
    {
        var old = RenderTexture.active;
        if (shadow == null)
        {
            shadow = new RenderTexture((int)Shadow, (int)Shadow, 24, RenderTextureFormat.RFloat) { filterMode = FilterMode.Point, name = "Sombra" };
            open = new RenderTexture(128, 128, 0, RenderTextureFormat.RHalf)
            {
                dimension = TextureDimension.Tex3D,
                volumeDepth = 64,
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
                name = "Cielo abierto",
            };
        }
        shadow.Create();
        open.Create();
        var right = Vector3.Cross(Vector3.up, KeyDir).normalized;
        var up = Vector3.Cross(KeyDir, right);
        Depth(shadow, MapAt, right, up, KeyDir, Wide, 700);

        const int Size = 1024;
        var top = RenderTexture.GetTemporary(Size, Size, 24, RenderTextureFormat.RFloat);
        var mid = openLo + openSize / 2;
        Depth(top, mid, Vector3.right, Vector3.forward, Vector3.up, openSize.x + 20, 700);
        // el volumen va en capas de altura: u es x, v es z
        bake.SetTexture("_BTop", top);
        bake.SetFloat("_BSize", Size);
        bake.SetVector("_BAt", mid);
        bake.SetVector("_BR", new Vector4(1, 0, 0, 1 / (openSize.x + 20)));
        OpenBox();
        for (int i = 0; i < open.volumeDepth; i++)
        {
            bake.SetFloat("_BSlice", (i + 0.5f) / open.volumeDepth);
            Graphics.Blit(null, open, bake, 1, i);
        }
        RenderTexture.ReleaseTemporary(top);
        RenderTexture.active = old;
    }

    static void OpenBox()
    {
        Shader.SetGlobalVector("_TOpenLo", openLo);
        Shader.SetGlobalVector("_TOpenInv", new Vector4(1 / openSize.x, 1 / openSize.y, 1 / openSize.z));
    }

    // ------------------------------------------------------------------ la cámara
    static float Ease(float t)
    {
        t = Mathf.Clamp01(t);
        return t * t * (3 - 2 * t);
    }

    void Shot(out Vector3 eye, out Vector3 look, out float fov, out float roll)
    {
        // temblor de cámara en mano, muy leve
        float N(float seed, float f) => Mathf.PerlinNoise(Now * f, seed) * 2 - 1;
        var hand = new Vector3(N(1, 0.5f), N(5, 0.6f), N(9, 0.4f));
        roll = 0;
        if (Now < CutA) // a ras de agua, entre las rocas, con el castillo asomando
        {
            float t = Now / CutA;
            eye = Vector3.Lerp(new Vector3(-66, 1.6f, -128), new Vector3(-50, 3.4f, -116), t);
            look = Vector3.Lerp(new Vector3(-22, 20, -30), new Vector3(-8, 30, -20), Ease(t));
            fov = 40;
            roll = -1.5f + t * 1.5f;
        }
        else if (Now < CutB) // por el puente, entre los fuegos, hacia la puerta
        {
            float t = (Now - CutA) / (CutB - CutA);
            eye = Vector3.Lerp(new Vector3(-1.6f, 14.2f, -112), new Vector3(0.9f, 15.4f, -74), t * 0.92f + 0.08f * Ease(t));
            look = Vector3.Lerp(new Vector3(0, 21, -38), new Vector3(0, 33, -20), Ease(t));
            fov = 46;
        }
        else
        {
            float t = Now - Hero,
                k = 1 - Mathf.Exp(-t * 0.28f); // llega frenando y se queda meciéndose
            eye = Vector3.Lerp(new Vector3(-66, 21, -194), new Vector3(-47, 6.5f, -166), k);
            eye += new Vector3(Mathf.Sin(t * 0.055f) * 5, Mathf.Sin(t * 0.083f) * 0.9f, Mathf.Sin(t * 0.041f) * 3) * k;
            look = Vector3.Lerp(new Vector3(2, 34, -10), new Vector3(1, 33.2f, -8), k);
            fov = Mathf.Lerp(42, 40, k);
        }
        eye += hand * 0.12f;
        look += hand * 0.16f;
    }

    /// <summary>Un relámpago tras el castillo; u: hacia dónde, en radianes desde el norte (+z).</summary>
    public void Strike(float u)
    {
        strikeAt = Now;
        strikeDir = u;
        strikeTop = 0.34f + 0.2f * (float)rng.NextDouble();
        strikeSeed = 1 + 80 * (float)rng.NextDouble();
        peal = Now + 1.1f + 1.2f * (float)rng.NextDouble();
    }

    void Lightning()
    {
        if (Storms && Now > next)
        {
            Strike(-0.75f + 1.3f * (float)rng.NextDouble());
            next = Now + 7 + 10 * (float)rng.NextDouble();
        }
        if (peal > 0 && Now >= peal)
        {
            peal = -1;
            if (Storms)
                Thunder?.Invoke(0.55f, Mathf.Sin(strikeDir) * 0.6f);
        }
        float t = Now - strikeAt,
            v = 0;
        if (t >= 0 && t < 2.5f)
            foreach (var (at, k) in new[] { (0f, 1f), (0.13f, 0.5f), (0.34f, 0.8f) })
                if (t > at)
                    v = Mathf.Max(v, k * Mathf.Exp(-(t - at) * 6));
        Flash = v;
        Shader.SetGlobalVector("_TStrike", new Vector4(strikeDir, strikeTop, 0.33f, v));
        Shader.SetGlobalVector("_TBolt", new Vector4(strikeSeed, v, 1 - t / 0.05f, 0.0017f));
        Shader.SetGlobalVector("_TFlashDir", new Vector3(Mathf.Sin(strikeDir) * 0.9f, 0.5f, 0.25f).normalized);
        Shader.SetGlobalVector("_TFlash", new Vector4(0.62f, 0.75f, 1.1f, 1) * (v * 0.75f));
    }

    void Lights(float t)
    {
        int n = Mathf.Min(fires.Count, lampPos.Length);
        for (int i = 0; i < n; i++)
        {
            var (pos, reach, size) = fires[i];
            float f = 0.82f + 0.36f * (Mathf.PerlinNoise(t * 5.5f, i * 7.3f) - 0.5f) + 0.3f * (Mathf.PerlinNoise(t * 13, i * 3.1f + 40) - 0.5f);
            pos += new Vector3(Mathf.PerlinNoise(t * 6, i + 70f) - 0.5f, 0.55f, Mathf.PerlinNoise(t * 6, i + 90f) - 0.5f) * size;
            lampPos[i] = new Vector4(pos.x, pos.y, pos.z, reach);
            lampCol[i] = new Vector4(1, 0.40f, 0.115f) * (f * size * size * 17);
        }
        Shader.SetGlobalInt("_TLamps", n);
        Shader.SetGlobalVectorArray("_TLamp", lampPos);
        Shader.SetGlobalVectorArray("_TLampCol", lampCol);
        var moon = new Vector3(0.33f, 0.325f, 0.89f).normalized;
        Shader.SetGlobalVector("_TMoon", new Vector4(moon.x, moon.y, moon.z, 0.052f));
        Shader.SetGlobalVector("_TMoonCol", new Vector4(0.62f, 0.74f, 1));
        Shader.SetGlobalVector("_TKey", KeyDir);
        Shader.SetGlobalVector("_TKeyCol", new Vector4(0.50f, 0.62f, 0.92f));
        Shader.SetGlobalVector("_TSkyCol", new Vector4(0.060f, 0.078f, 0.125f));
        Shader.SetGlobalFloat("_TTime", t);
        Shader.SetGlobalTexture("_TShadow", shadow);
        Shader.SetGlobalTexture("_TOpen", open);
        OpenBox();
        var right = Vector3.Cross(Vector3.up, KeyDir).normalized;
        var up = Vector3.Cross(KeyDir, right);
        Shader.SetGlobalVector("_TMapAt", new Vector4(MapAt.x, MapAt.y, MapAt.z, Shadow));
        Shader.SetGlobalVector("_TMapR", new Vector4(right.x, right.y, right.z, 1 / Wide));
        Shader.SetGlobalVector("_TMapU", new Vector4(up.x, up.y, up.z, 1 / Wide));
        Shader.SetGlobalTexture("_FClouds", Weather.Clouds);
        // del revelado, que es el mismo del juego
        Shader.SetGlobalFloat("_FUnder", 0);
        Shader.SetGlobalFloat("_FClock", t);
    }

    void Queue(Camera c, bool water)
    {
        void Put(Mesh m, Material mat) => Graphics.DrawMesh(m, Matrix4x4.identity, mat, Layer, c, 0, null, ShadowCastingMode.Off, false);
        for (int i = 0; i < solid.Count; i++)
        {
            if (i < (int)TitleCastle.Kind.Banner)
                Put(solid[i].mesh, depth);
            Put(solid[i].mesh, solid[i].mat);
        }
        Put(sky, skyMat);
        if (water)
            Put(lake, lakeMat);
        Put(fire, fireMat);
    }

    /// <summary>Se acaba la espera: directo al último plano, con el rótulo puesto.</summary>
    public void Skip()
    {
        if (Now < LogoAt + 6)
        {
            Now = LogoAt + 6;
            next = Mathf.Max(next, Now + 3);
        }
    }

    /// <summary>Un fotograma, en la imagen HDR del juego.</summary>
    public void Draw(float dt)
    {
        Now += Mathf.Min(dt, 0.1f);
        if (shadow == null || !shadow.IsCreated() || !open.IsCreated())
            Bake();
        Adapt();
        float fit = scale * Mathf.Min(1, 1080f / Screen.height); // los textos van aparte, siempre a toda definición
        int w = Mathf.RoundToInt(Screen.width * fit),
            h = Mathf.RoundToInt(Screen.height * fit);
        var to = Hd.Scene(w, h);
        if (reflect == null || reflect.width != to.width * 2 / 5 || reflect.height != to.height * 2 / 5)
        {
            if (reflect != null)
            {
                reflect.Release();
                UnityEngine.Object.Destroy(reflect);
            }
            reflect = new RenderTexture(to.width * 2 / 5, to.height * 2 / 5, 24, RenderTextureFormat.ARGBHalf) { name = "Reflejo" };
        }
        Lightning();
        Lights(Now);

        Shot(out var eye, out var look, out float fov, out float roll);
        cam.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(look - eye) * Quaternion.Euler(0, 0, roll));
        cam.targetTexture = to;
        cam.aspect = Screen.width / (float)Screen.height;
        // en pantallas estrechas se abre el ángulo para que quepa el castillo
        cam.fieldOfView = cam.aspect < 1.6f ? Mathf.Atan(Mathf.Tan(fov * Mathf.Deg2Rad / 2) * 1.6f / cam.aspect) * 2 * Mathf.Rad2Deg : fov;
        cam.cullingMask = 1 << Layer;

        mirror.transform.SetPositionAndRotation(new Vector3(eye.x, -eye.y, eye.z), cam.transform.rotation);
        mirror.targetTexture = reflect;
        mirror.aspect = cam.aspect;
        mirror.fieldOfView = cam.fieldOfView;
        mirror.cullingMask = 1 << Layer;
        mirror.worldToCameraMatrix = cam.worldToCameraMatrix * Matrix4x4.Scale(new Vector3(1, -1, 1));
        Shader.SetGlobalFloat("_TMirror", 1);
        Queue(mirror, false);
        mirror.Render();
        Shader.SetGlobalFloat("_TMirror", 0);
        Shader.SetGlobalTexture("_TReflect", reflect);
        Queue(cam, true);
        cam.Render();
    }

    void Adapt()
    {
        if (!Adaptive || Now < 1.5f || scale <= 0.5f)
            return;
        slow += Time.unscaledDeltaTime;
        if (++frames < 40)
            return;
        if (slow / frames > 1 / 38f)
            scale = Mathf.Max(scale * 0.8f, 0.5f);
        slow = frames = 0;
    }

    /// <summary>La prueba automática lo quita para medir siempre lo mismo.</summary>
    public bool Adaptive = true;

    /// <summary>La definición a la que se está dibujando, de 0.5 a 1.</summary>
    public float Scale => scale;

    /// <summary>Cuántos vértices tiene la escena.</summary>
    public int Vertices { get; private set; }
}

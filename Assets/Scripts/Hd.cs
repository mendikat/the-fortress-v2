using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Los gráficos del juego: las teselas a x4 en color real (StreamingAssets/hd/ART.HD, lo hace tools/hd-art), sus materiales y
/// el revelado de la imagen.
/// </summary>
public static class Hd
{
    static byte[][] files,
        parts; // de cada tipo de enemigo: el cuerpo sin brazos por delante, por detrás y el arma (BODIES.HD); y las imágenes del zombi
    static Texture2D[] tex;
    static Material[] mats;

    /// <summary>Lee el paquete. Devuelve null si todo va bien o, si no se puede jugar, el motivo.</summary>
    public static string Load()
    {
        if (files != null)
            return null;
        if (SystemInfo.graphicsShaderLevel < 50 || !SystemInfo.supportsComputeShaders)
            return "El juego necesita una tarjeta gráfica con DirectX 11.";
        string path = Path.Combine(Application.streamingAssetsPath, "hd", "ART.HD");
        if (!File.Exists(path))
            return "Falta el fichero hd/ART.HD. Vuelve a instalar el juego.";
        using var f = new BinaryReader(File.OpenRead(path));
        int n = f.ReadInt32();
        if (n != T.NUMTILES_FORT || BuildData.Tiles.Length != n + T.Own.Length)
            return "El fichero hd/ART.HD no es de esta versión. Vuelve a instalar el juego.";
        string body = Path.Combine(Application.streamingAssetsPath, "hd", "BODIES.HD");
        if (!File.Exists(body))
            return "Falta el fichero hd/BODIES.HD. Vuelve a instalar el juego.";
        using (var b = new BinaryReader(File.OpenRead(body)))
        {
            const int Parts = Kinds * 3 + T.ZOMBIE_PAIN - T.ZOMBIE + 1;
            if (b.ReadInt32() != Parts)
                return "El fichero hd/BODIES.HD no es de esta versión. Vuelve a instalar el juego.";
            var size = new int[Parts];
            for (int i = 0; i < Parts; i++)
                size[i] = b.ReadInt32();
            parts = System.Array.ConvertAll(size, b.ReadBytes);
        }
        var len = new int[n];
        for (int i = 0; i < n; i++)
            len[i] = f.ReadInt32();
        int all = BuildData.Tiles.Length;
        tex = new Texture2D[all];
        mats = new Material[all];
        files = new byte[all][];
        for (int i = 0; i < n; i++)
            files[i] = f.ReadBytes(len[i]);
        for (int i = n; i < all; i++)
            files[i] = System.Array.Empty<byte>();
        for (int i = T.ZOMBIE; i <= T.ZOMBIE_PAIN; i++)
            files[i] = parts[Kinds * 3 + i - T.ZOMBIE];
        return null;
    }

    public static byte[] Png(int pic) => files[pic];

    const int Kinds = 8; // los que tienen cuerpo: todos menos la piraña, cuyo hueco ocupa el zombi

    public static byte[] BodyPng(int type, int part) => parts[(type == Game.Zombie ? Kinds - 1 : type) * 3 + part];

    static bool Surface(int pic) => pic <= T.WALL_CAVE && pic != T.BARS;

    public static Texture2D Tex(int pic)
    {
        if (tex[pic] != null)
            return tex[pic];
        var t = new Texture2D(2, 2, TextureFormat.RGBA32, true)
        {
            filterMode = FilterMode.Trilinear,
            anisoLevel = pic <= T.WALL_CAVE ? 8 : 2,
            wrapMode = pic <= T.WALL_CAVE ? TextureWrapMode.Repeat : TextureWrapMode.Clamp,
        };
        if (files[pic].Length > 0)
            t.LoadImage(files[pic], !Surface(pic));
        else if (pic >= T.NUMTILES_FORT)
            Decor3D.Outline(pic, t); // los muebles sin dibujo: su silueta, para la sombra
        if (pic == T.SKY)
        {
            t.wrapModeU = TextureWrapMode.Repeat;
        }
        return tex[pic] = t;
    }

    static bool In(int p, int a, int b) => p >= a && p <= b;

    static Material New(string shader) => new Material(Resources.Load<Shader>(shader));

    /// <summary>El material de una superficie o de un objeto, con su brillo, su relieve y si lleva fuego propio.</summary>
    public static Material Mat(int pic, bool see)
    {
        int k = pic;
        if (mats[k] != null)
            return mats[k];
        if (In(pic, T.WATER, T.WATERS3))
            return mats[k] = Water;
        Material m;
        if (pic <= T.WALL_CAVE)
        {
            m = New("FortWorldHD");
            m.mainTexture = Tex(pic);
            var (depth, spec, gloss) = pic switch
            {
                T.WALL_RUBBLE or T.WALL_RUBBLE_MOSS => (0.09f, 0.3f, 18f),
                T.WALL_BRICK => (0.045f, 0.15f, 14f),
                T.FLOOR_FLAG => (0.04f, 0.9f, 46f),
                T.FLOOR_DIRT => (0.05f, 0.05f, 8f),
                T.FLOOR_PLANKS => (0.035f, 0.5f, 34f),
                T.CEIL_BEAMS => (0.12f, 0.15f, 18f),
                T.DOOR or T.PORTON or T.PORTON_OPEN => (0.05f, 0.5f, 34f),
                T.FLOOR_GRASS => (0.05f, 0.06f, 8f),
                T.HILL => (0.12f, 0.1f, 10f),
                T.FLOOR_MUD => (0.05f, 0.25f, 30f),
                T.WALL_BONES => (0.12f, 0.35f, 26f),
                T.WALL_CAVE => (0.14f, 0.45f, 30f),
                _ => (0.055f, 0.35f, 24f),
            };
            m.SetTexture("_Grain", Grain);
            m.SetFloat("_Depth", depth);
            m.SetFloat("_Spec", spec);
            m.SetFloat("_Gloss", gloss);
            if (pic == T.FLOOR_MUD)
                m.SetFloat("_Puddle", 1);
            if (pic == T.PORTON_OPEN)
                m.SetFloat("_Seal", 1);
            if (pic == T.BARS)
            {
                m.SetFloat("_Cut", 1);
                m.SetFloat("_Mask", 1);
                m.renderQueue = 2450;
            }
            return mats[k] = m;
        }
        m = New("FortSpriteHD");
        m.mainTexture = Tex(pic);
        bool explo = In(pic, T.EXPLO0, T.EXPLO5),
            zap = In(pic, T.ZAP0, T.ZAP3),
            smoke = In(pic, T.PUFF0, T.PUFF3),
            blood = In(pic, T.BLOOD0, T.BLOOD3);
        if (In(pic, T.TORCH, T.TORCH3))
            m.SetFloat("_Fire", 3.4f);
        else if (In(pic, T.D_OVEN, T.D_OVEN_C) || pic is T.D_NICHE or T.D_TABLE or T.D_CAULDRON or T.D_CANDLES or T.D_ALTAR or T.D_LAMP)
        {
            m.SetFloat("_Fire", 3f);
            m.SetFloat("_Warm", 0.3f);
        }
        else if (pic == T.CHEST_OPEN)
            m.SetFloat("_Fire", 0.6f);
        else if (In(pic, T.JAILER, T.LORD_DIE3))
        {
            int f = (pic - T.JAILER) % 11,
                who = (pic - T.JAILER) / 11;
            if (f < 7 && who != Game.Captain)
                m.SetFloat("_Eyes", 5);
            if (f == 5)
                m.SetFloat("_Fire", 5);
        }
        if (In(pic, T.ZOMBIE, T.ZOMBIE_PAIN))
            m.SetFloat("_Eyes", 3);
        if (pic == T.D_MUSH)
            m.SetFloat("_All", 0.35f);
        if (pic == T.PIECE)
            m.SetFloat("_All", 0.3f);
        if (explo || zap || smoke || blood || pic == T.ROCKET || pic == T.BUBBLE || see)
        {
            m.SetFloat("_Soft", 1);
            m.SetFloat("_ZWrite", 0);
            m.SetFloat("_Src", (float)BlendMode.One);
            m.SetFloat("_Dst", (float)BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_Mask", 0);
            m.renderQueue = 3000;
            m.SetFloat("_Round", 0.3f);
            if (explo)
                m.SetFloat("_Fire", new[] { 2.6f, 2.4f, 2.6f, 2.8f, 2.6f, 1f }[pic - T.EXPLO0]);
            if (zap)
                m.SetFloat("_All", 2);
            if (pic == T.ROCKET)
            {
                m.SetFloat("_Fire", 5);
                m.SetFloat("_All", 1);
            }
            if (pic == T.BUBBLE || (see && !explo && !zap && !smoke && !blood))
                m.SetFloat("_Alpha", 0.6f);
        }
        return mats[k] = m;
    }

    static Texture2D grain;

    /// <summary>Un ruido fino que se repite: el grano de la piedra al acercarse (gris: altura).</summary>
    static Texture2D Grain
    {
        get
        {
            if (grain != null)
                return grain;
            const int N = 512;
            var v = new float[N * N];
            var rnd = new System.Random(7);
            float amp = 1,
                tot = 0;
            for (int cells = 8; cells <= 256; cells *= 2, amp *= 0.72f)
            {
                var g = new float[cells * cells];
                for (int i = 0; i < g.Length; i++)
                    g[i] = (float)rnd.NextDouble();
                tot += amp;
                for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++)
                {
                    float fx = x * cells / (float)N,
                        fy = y * cells / (float)N;
                    int ix = (int)fx,
                        iy = (int)fy;
                    fx -= ix;
                    fy -= iy;
                    fx = fx * fx * (3 - 2 * fx);
                    fy = fy * fy * (3 - 2 * fy);
                    int jx = (ix + 1) % cells,
                        jy = (iy + 1) % cells;
                    v[y * N + x] +=
                        amp
                        * Mathf.Lerp(
                            Mathf.Lerp(g[iy * cells + ix], g[iy * cells + jx], fx),
                            Mathf.Lerp(g[jy * cells + ix], g[jy * cells + jx], fx),
                            fy
                        );
                }
            }
            var p = new byte[N * N];
            for (int i = 0; i < p.Length; i++)
                p[i] = (byte)Mathf.Clamp((v[i] / tot - 0.5f) * 1.9f * 255 + 128, 0, 255);
            grain = new Texture2D(N, N, TextureFormat.R8, true, true) { filterMode = FilterMode.Trilinear, anisoLevel = 4 };
            grain.SetPixelData(p, 0);
            grain.Apply(true, true);
            return grain;
        }
    }

    static Material sky,
        water,
        shadow,
        glow,
        post,
        weapon,
        bolt;
    public static Material Sky => sky != null ? sky : sky = New("FortSkyHD");
    public static Material Water => water != null ? water : water = New("FortWaterHD");
    public static Material Shadow => shadow != null ? shadow : shadow = New("FortShadowHD");
    public static Material Glow => glow != null ? glow : glow = New("FortGlowHD");
    public static Material Weapon => weapon != null ? weapon : weapon = New("FortHudHD");
    public static Material Bolt
    {
        get
        {
            if (bolt == null)
            {
                bolt = New("FortHudHD");
                bolt.SetFloat("_Dst", (float)BlendMode.One);
            }
            return bolt;
        }
    }

    static Texture2DArray surfaces;

    /// <summary>Todas las superficies juntas, para los reflejos.</summary>
    public static Texture2DArray Surfaces
    {
        get
        {
            if (surfaces != null)
                return surfaces;
            var a = Tex(0);
            surfaces = new Texture2DArray(a.width, a.height, T.WALL_CAVE + 1, a.format, true)
            {
                filterMode = FilterMode.Trilinear,
                wrapMode = TextureWrapMode.Repeat,
            };
            for (int i = 0; i <= T.WALL_CAVE; i++)
                if (Tex(i).width == a.width && Tex(i).format == a.format)
                    Graphics.CopyTexture(Tex(i), 0, surfaces, i);
            return surfaces;
        }
    }

    // ------------------------------------------------------------------ la imagen: escena en HDR con suavizado, y su revelado
    static RenderTexture scene,
        shown;

    public static RenderTexture Scene(int w, int h)
    {
        w = Mathf.Max(w, 16);
        h = Mathf.Max(h, 16);
        if (scene != null && scene.width == w && scene.height == h && scene.IsCreated())
            return scene;
        Release();
        scene = new RenderTexture(w, h, 24, RenderTextureFormat.ARGBHalf) { antiAliasing = 4, name = "Escena" };
        scene.Create();
        shown = new RenderTexture(w, h, 0, RenderTextureFormat.ARGB32) { name = "Revelada" };
        shown.Create();
        return scene;
    }

    static void Release()
    {
        if (scene != null)
        {
            scene.Release();
            Object.Destroy(scene);
            shown.Release();
            Object.Destroy(shown);
            scene = shown = null;
        }
    }

    /// <summary>Lo último que se ha visto de la partida, en pequeño y en JPG, para enseñarlo junto a la partida guardada.</summary>
    public static byte[] Snap()
    {
        if (shown == null)
            return null;
        const int W = 384,
            H = 216;
        float k = Mathf.Min(1, shown.height * 16 / 9f / shown.width); // la escena es más apaisada: se recortan los lados
        var old = RenderTexture.active;
        var r = RenderTexture.GetTemporary(W, H, 0, RenderTextureFormat.ARGB32);
        Graphics.Blit(shown, r, new Vector2(k, 1), new Vector2((1 - k) / 2, 0));
        RenderTexture.active = r;
        var t = new Texture2D(W, H, TextureFormat.RGB24, false);
        t.ReadPixels(new Rect(0, 0, W, H), 0, 0);
        RenderTexture.active = old;
        RenderTexture.ReleaseTemporary(r);
        var jpg = t.EncodeToJPG(85);
        Object.Destroy(t);
        return jpg;
    }

    static readonly List<RenderTexture> chain = new List<RenderTexture>();

    public static Texture Develop() => scene == null ? Texture2D.blackTexture : Develop(scene, shown);

    public static Texture Develop(RenderTexture scene, RenderTexture shown)
    {
        if (post == null)
            post = New("FortPostHD");
        var old = RenderTexture.active;
        int w = scene.width / 2,
            h = scene.height / 2;
        chain.Clear();
        // resuelve el suavizado una sola vez
        var one = RenderTexture.GetTemporary(scene.width, scene.height, 0, RenderTextureFormat.ARGBHalf);
        Graphics.Blit(scene, one);
        one.filterMode = FilterMode.Bilinear;
        for (int i = 0; i < 6 && h > 8; i++, w /= 2, h /= 2)
        {
            var r = RenderTexture.GetTemporary(w, h, 0, RenderTextureFormat.ARGBHalf);
            r.filterMode = FilterMode.Bilinear;
            r.wrapMode = TextureWrapMode.Clamp;
            Graphics.Blit(i == 0 ? one : chain[i - 1], r, post, i == 0 ? 0 : 1);
            chain.Add(r);
        }
        for (int i = chain.Count - 2; i >= 0; i--)
            Graphics.Blit(chain[i + 1], chain[i], post, 2);
        post.SetTexture("_Bloom", chain[0]);
        Graphics.Blit(one, shown, post, 3);
        foreach (var r in chain)
            RenderTexture.ReleaseTemporary(r);
        RenderTexture.ReleaseTemporary(one);
        RenderTexture.active = old;
        return shown;
    }
}

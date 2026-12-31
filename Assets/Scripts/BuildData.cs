using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

/// <summary>Los ficheros del juego de DOS (ART, paleta, mapas y sonidos), leídos tal cual de StreamingAssets/fort.</summary>
public static class BuildData
{
    public sealed class Tile
    {
        public int W, H, Frames, AnimType, Speed;
        public byte[] Pix;                 // por filas, de arriba abajo; 255 = transparente
        public Texture2D Tex;
        public readonly Material[] Mats = new Material[2];     // 0 opaco, 1 translúcido
    }

    public static Tile[] Tiles;
    public static Color32[] Pal;
    public static Texture2D Shades;        // 256 colores x 32 grados de sombra
    public static readonly Dictionary<string, AudioClip> Sounds = new Dictionary<string, AudioClip>();
    public static byte[] ShadeTab;         // lo mismo, en números de color
    static Shader world;

    public static string PathOf(string name) => Path.Combine(Application.streamingAssetsPath, "fort", name);

    public static void Load()
    {
        if (Tiles != null) return;
        world = Resources.Load<Shader>("FortWorld");
        LoadPalette(); LoadArt(); LoadSounds();
    }

    static void LoadPalette()
    {
        var b = File.ReadAllBytes(PathOf("PALETTE.DAT"));
        Pal = new Color32[256];
        for (int i = 0; i < 256; i++) Pal[i] = new Color32((byte)(b[i * 3] * 255 / 63), (byte)(b[i * 3 + 1] * 255 / 63), (byte)(b[i * 3 + 2] * 255 / 63), 255);
        int n = b[768] | b[769] << 8;
        ShadeTab = new byte[256 * n]; Array.Copy(b, 770, ShadeTab, 0, ShadeTab.Length);
        var px = new Color32[256 * n];
        for (int i = 0; i < px.Length; i++) px[i] = Pal[b[770 + i]];
        Shades = new Texture2D(256, n, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
        Shades.SetPixels32(px); Shades.Apply();
        Shader.SetGlobalTexture("_FortShades", Shades);
        Shader.SetGlobalFloat("_FortNumShades", n);
    }

    static void LoadArt()
    {
        using var f = new BinaryReader(File.OpenRead(PathOf("TILES000.ART")));
        f.ReadInt32(); f.ReadInt32();
        int n = -f.ReadInt32() + f.ReadInt32() + 1;
        Tiles = new Tile[n];
        for (int i = 0; i < n; i++) Tiles[i] = new Tile { W = f.ReadInt16() };
        foreach (var t in Tiles) t.H = f.ReadInt16();
        foreach (var t in Tiles) { int a = f.ReadInt32(); t.Frames = a & 63; t.AnimType = a >> 6 & 3; t.Speed = a >> 24 & 15; }
        foreach (var t in Tiles)
        {
            var c = f.ReadBytes(t.W * t.H);
            t.Pix = new byte[c.Length];
            for (int x = 0; x < t.W; x++) for (int y = 0; y < t.H; y++) t.Pix[y * t.W + x] = c[x * t.H + y];
        }
    }

    /// <summary>La tesela con su animación, si la tiene.</summary>
    public static int Anim(int pic, long clock)
    {
        var t = Tiles[pic];
        if (t.Frames == 0) return pic;
        int k = (int)(clock >> t.Speed);
        switch (t.AnimType)
        {
            case 1: k %= t.Frames * 2; return pic + (k < t.Frames ? k : t.Frames * 2 - k);
            case 2: return pic + k % (t.Frames + 1);
            case 3: return pic - k % (t.Frames + 1);
        }
        return pic;
    }

    static Texture2D MakeTex(int w, int h, byte[] pix)
    {
        var t = new Texture2D(w, h, TextureFormat.R8, false, true) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Repeat };
        t.SetPixelData(pix, 0); t.Apply(false, true);          // la fila 0 es la de arriba: la v crece hacia abajo
        return t;
    }

    public static Material Mat(int pic, bool translucent = false)
    {
        var t = Tiles[pic]; int k = translucent ? 1 : 0;
        if (t.Mats[k] != null) return t.Mats[k];
        if (t.Tex == null) t.Tex = MakeTex(t.W, t.H, t.Pix);
        var m = new Material(world) { mainTexture = t.Tex };
        if (translucent)
        {
            m.SetFloat("_Alpha", 0.55f); m.SetFloat("_ZWrite", 0);
            m.SetFloat("_Dst", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            m.renderQueue = 3000;
        }
        return t.Mats[k] = m;
    }

    static Material sky;
    /// <summary>El cielo: cuatro teselas seguidas que dan la vuelta al horizonte.</summary>
    public static Material Sky()
    {
        if (sky != null) return sky;
        var t = Tiles[T.SKY]; int w = t.W * 4;
        var p = new byte[w * t.H];
        for (int k = 0; k < 4; k++) for (int y = 0; y < t.H; y++) Array.Copy(Tiles[T.SKY + k].Pix, y * t.W, p, y * w + k * t.W, t.W);
        return sky = new Material(Resources.Load<Shader>("FortSky")) { mainTexture = MakeTex(w, t.H, p) };
    }

    static void LoadSounds()
    {
        using var f = new BinaryReader(File.OpenRead(PathOf("WAVES.KWV")));
        f.ReadInt32(); int n = f.ReadInt32();
        var head = new (string name, int len)[n];
        for (int i = 0; i < n; i++)
        {
            head[i].name = System.Text.Encoding.ASCII.GetString(f.ReadBytes(16)).TrimEnd('\0', ' ').ToUpperInvariant();
            head[i].len = f.ReadInt32(); f.ReadInt32(); f.ReadInt32(); f.ReadInt32();
        }
        foreach (var (name, len) in head) Sounds[name] = Clip(name, f.ReadBytes(len), 11025);
    }

    static AudioClip Clip(string name, byte[] b, int rate)
    {
        var d = new float[Mathf.Max(b.Length, 1)];
        for (int i = 0; i < b.Length; i++) d[i] = (b[i] - 128) / 128f;
        var c = AudioClip.Create(name, d.Length, 1, rate, false);
        c.SetData(d, 0);
        return c;
    }

    public static AudioClip Song(string file)
    {
        if (!Sounds.TryGetValue(file, out var c)) Sounds[file] = c = Clip(file, File.ReadAllBytes(PathOf(file)), 22222);
        return c;
    }
}

using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

/// <summary>
/// Los ficheros del juego de DOS, leídos tal cual de StreamingAssets/fort: las medidas y la animación de las teselas, la paleta y
/// los sonidos. Los dibujos salen de Hd.
/// </summary>
public static class BuildData
{
    public sealed class Tile
    {
        public int W,
            H,
            Frames,
            AnimType,
            Speed;
    }

    public static Tile[] Tiles;
    public static Color32[] Pal;
    public static readonly Dictionary<string, AudioClip> Sounds = new Dictionary<string, AudioClip>();

    public static string PathOf(string name) => Path.Combine(Application.streamingAssetsPath, "fort", name);

    public static void Load()
    {
        if (Tiles != null)
            return;
        LoadPalette();
        LoadArt();
        LoadSounds();
    }

    static void LoadPalette()
    {
        var b = File.ReadAllBytes(PathOf("PALETTE.DAT"));
        Pal = new Color32[256];
        for (int i = 0; i < 256; i++)
            Pal[i] = new Color32((byte)(b[i * 3] * 255 / 63), (byte)(b[i * 3 + 1] * 255 / 63), (byte)(b[i * 3 + 2] * 255 / 63), 255);
    }

    static void LoadArt()
    {
        using var f = new BinaryReader(File.OpenRead(PathOf("TILES000.ART")));
        f.ReadInt32();
        f.ReadInt32();
        int n = -f.ReadInt32() + f.ReadInt32() + 1;
        var art = new Tile[n];
        for (int i = 0; i < n; i++)
            art[i] = new Tile { W = f.ReadInt16() };
        foreach (var t in art)
            t.H = f.ReadInt16();
        foreach (var t in art)
        {
            int a = f.ReadInt32();
            t.Frames = a & 63;
            t.AnimType = a >> 6 & 3;
            t.Speed = a >> 24 & 15;
        }
        Tiles = art;
        if (n != T.NUMTILES_FORT)
            return; // Hd.Load avisa de que los ficheros no casan
        Array.Resize(ref Tiles, n + T.Own.Length);
        foreach (var o in T.Own)
            Tiles[o.Pic] = new Tile { W = o.W, H = o.H };
    }

    /// <summary>La tesela con su animación, si la tiene.</summary>
    public static int Anim(int pic, long clock)
    {
        var t = Tiles[pic];
        if (t.Frames == 0)
            return pic;
        int k = (int)(clock >> t.Speed);
        switch (t.AnimType)
        {
            case 1:
                k %= t.Frames * 2;
                return pic + (k < t.Frames ? k : t.Frames * 2 - k);
            case 2:
                return pic + k % (t.Frames + 1);
            case 3:
                return pic - k % (t.Frames + 1);
        }
        return pic;
    }

    static void LoadSounds()
    {
        using var f = new BinaryReader(File.OpenRead(PathOf("WAVES.KWV")));
        f.ReadInt32();
        int n = f.ReadInt32();
        var head = new (string name, int len)[n];
        for (int i = 0; i < n; i++)
        {
            head[i].name = System.Text.Encoding.ASCII.GetString(f.ReadBytes(16)).TrimEnd('\0', ' ').ToUpperInvariant();
            head[i].len = f.ReadInt32();
            f.ReadInt32();
            f.ReadInt32();
            f.ReadInt32();
        }
        foreach (var (name, len) in head)
            Sounds[name] = Clip(name, f.ReadBytes(len), 11025);
    }

    static AudioClip Clip(string name, byte[] b, int rate)
    {
        var d = new float[Mathf.Max(b.Length, 1)];
        for (int i = 0; i < b.Length; i++)
            d[i] = (b[i] - 128) / 128f;
        var c = AudioClip.Create(name, d.Length, 1, rate, false);
        c.SetData(d, 0);
        return c;
    }

    public static AudioClip Song(string file)
    {
        if (!Sounds.TryGetValue(file, out var c))
            Sounds[file] = c = Clip(file, File.ReadAllBytes(PathOf(file)), 22222);
        return c;
    }
}

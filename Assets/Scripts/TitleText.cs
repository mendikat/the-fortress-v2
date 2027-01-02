using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using UnityEngine;

/// <summary>
/// Los letreros de la presentación, con la fuente Cinzel. Lo que se guarda (Resources/title-font.bytes, lo hace
/// tools/title-font) es la distancia al borde de cada letra, y el sombreador las talla a cualquier tamaño.
/// </summary>
public static class TitleText
{
    static Material mat;
    static Texture2D logo,
        letters;
    static int logoSpan,
        cell,
        margin,
        span;
    static float size;
    static readonly Dictionary<char, (int at, float wide)> glyphs = new Dictionary<char, (int, float)>();

    static void Load()
    {
        using var z = new DeflateStream(new MemoryStream(Resources.Load<TextAsset>("title-font").bytes), CompressionMode.Decompress);
        using var m = new MemoryStream();
        z.CopyTo(m);
        m.Position = 0;
        using var r = new BinaryReader(m);
        byte[] Upright(byte[] b, int row) // Unity empieza las imágenes por abajo
        {
            var o = new byte[b.Length];
            for (int i = 0; i < b.Length / row; i++)
                System.Buffer.BlockCopy(b, i * row, o, b.Length - (i + 1) * row, row);
            return o;
        }
        int w = r.ReadInt32(),
            h = r.ReadInt32();
        logoSpan = r.ReadInt32();
        logo = new Texture2D(w, h, TextureFormat.R16, true, true) { filterMode = FilterMode.Trilinear, wrapMode = TextureWrapMode.Clamp };
        logo.SetPixelData(Upright(r.ReadBytes(w * h * 2), w * 2), 0);
        logo.Apply(true, true);
        w = r.ReadInt32();
        h = r.ReadInt32();
        cell = r.ReadInt32();
        margin = r.ReadInt32();
        span = r.ReadInt32();
        size = r.ReadSingle();
        int n = r.ReadInt32();
        for (int i = 0; i < n; i++)
            glyphs[(char)r.ReadUInt16()] = (i, r.ReadSingle());
        letters = new Texture2D(w, h, TextureFormat.R8, true, true) { filterMode = FilterMode.Trilinear, wrapMode = TextureWrapMode.Clamp };
        letters.SetPixelData(Upright(r.ReadBytes(w * h), w), 0);
        letters.Apply(true, true);
        mat = new Material(Resources.Load<Shader>("FortLogoHD"));
        mat.SetTexture("_Clouds", Weather.Clouds);
    }

    /// <summary>El rótulo. mid: su centro; wide: su anchura en puntos de pantalla; glint: por dónde va el destello, de 0 a 1.</summary>
    public static void Logo(Vector2 mid, float wide, float alpha, float heat, float glint, float flare)
    {
        if (mat == null)
            Load();
        mat.SetFloat("_Span", logoSpan);
        mat.SetFloat("_Heat", heat);
        mat.SetFloat("_Glint", glint);
        mat.SetFloat("_Flare", flare);
        float h = wide * logo.height / logo.width;
        Graphics.DrawTexture(
            new Rect(mid.x - wide / 2, mid.y - h / 2, wide, h),
            logo,
            new Rect(0, 0, 1, 1),
            0,
            0,
            0,
            0,
            new Color(1, 1, 1, alpha),
            mat,
            0
        );
    }

    /// <summary>Lo que ocupa un texto de ancho.</summary>
    public static float Width(string s, float em, float space)
    {
        if (mat == null)
            Load();
        float w = -space * em;
        foreach (char ch in s)
            w += (glyphs.TryGetValue(ch, out var g) ? g.wide * em / size : em * 0.3f) + space * em;
        return w;
    }

    /// <summary>Un texto centrado en mid (y: la línea base). em: el tamaño de la letra; space: lo que se separan, en emes.</summary>
    public static void Line(Vector2 mid, string s, float em, float space, Color c) => Line(mid, s, em, space, c, 0.5f);

    /// <summary>align: qué parte del texto queda a la izquierda de at: 0, empieza ahí; 1, acaba ahí.</summary>
    public static void Line(Vector2 at, string s, float em, float space, Color c, float align)
    {
        if (c.a <= 0.003f)
            return;
        if (mat == null)
            Load();
        float k = em / size,
            gap = space * em,
            x = at.x - Width(s, em, space) * align;
        mat.SetFloat("_Span", span);
        float cw = cell / (float)letters.width,
            ch2 = cell / (float)letters.height;
        const int Trim = 4; // el borde de la casilla no se pinta: al reducirla asomarían las letras vecinas
        float tw = Trim / (float)letters.width,
            th = Trim / (float)letters.height;
        int across = letters.width / cell;
        foreach (char ch in s)
        {
            if (!glyphs.TryGetValue(ch, out var g))
            {
                x += em * 0.3f + gap;
                continue;
            }
            Graphics.DrawTexture(
                new Rect(x - (margin - Trim) * k, at.y - (cell - margin - 16 - Trim) * k, (cell - 2 * Trim) * k, (cell - 2 * Trim) * k),
                letters,
                new Rect(g.at % across * cw + tw, 1 - (g.at / across + 1) * ch2 + th, cw - 2 * tw, ch2 - 2 * th),
                0,
                0,
                0,
                0,
                c,
                mat,
                1
            );
            x += g.wide * k + gap;
        }
    }
}

namespace Forge;

public sealed class Tile
{
    public string Name = "";
    public int W,
        H;
    public byte[] Pix = Array.Empty<byte>(); // por filas (y*W+x)
    public int AnimFrames,
        AnimType,
        AnimSpeed; // tipo: 0 nada, 1 vaivén, 2 adelante, 3 atrás
    public int XOff,
        YOff; // desplazamiento del centro (sprites)
}

/// <summary>Las teselas del juego, en orden; genera TILES000.ART, NAMES.H y una hoja de muestra.</summary>
public sealed class Art
{
    public readonly List<Tile> Tiles = new();
    public readonly List<Img> Images = new();

    public int Add(string name, Img img, double dither = 6, int xoff = 0, int yoff = 0)
    {
        var t = new Tile
        {
            Name = name,
            W = img.W,
            H = img.H,
            Pix = img.Quantize(dither),
            XOff = xoff,
            YOff = yoff,
        };
        Tiles.Add(t);
        Images.Add(img);
        return Tiles.Count - 1;
    }

    public readonly List<(string name, int value)> Defines = new();

    public void Define(string name, int value) => Defines.Add((name, value));

    public int Index(string name) => Tiles.FindIndex(t => t.Name == name);

    public void WriteArt(string path)
    {
        using var f = new BinaryWriter(File.Create(path));
        f.Write(1);
        f.Write(Tiles.Count);
        f.Write(0);
        f.Write(Tiles.Count - 1);
        foreach (var t in Tiles)
            f.Write((short)t.W);
        foreach (var t in Tiles)
            f.Write((short)t.H);
        foreach (var t in Tiles)
        {
            int a =
                (t.AnimFrames & 63) | ((t.AnimType & 3) << 6) | ((t.XOff & 255) << 8) | ((t.YOff & 255) << 16) | ((t.AnimSpeed & 15) << 24);
            f.Write(a);
        }
        foreach (var t in Tiles)
            for (int x = 0; x < t.W; x++) // el ART va por columnas
            for (int y = 0; y < t.H; y++)
                f.Write(t.Pix[y * t.W + x]);
    }

    public void WriteNames(string path)
    {
        using var w = new StreamWriter(path);
        w.WriteLine("// Generado por tools/forge: indices de las teselas de TILES000.ART. No editar a mano.");
        for (int i = 0; i < Tiles.Count; i++)
            w.WriteLine($"#define {Tiles[i].Name} {i}");
        w.WriteLine($"#define NUMTILES_FORT {Tiles.Count}");
        foreach (var (n, v) in Defines)
            w.WriteLine($"#define {n} {v}");
    }

    /// <summary>Hoja con todas las teselas a escala 1, para revisarlas.</summary>
    public void Sheet(string path, int width = 1024)
    {
        int x = 0,
            y = 0,
            rowH = 0;
        var pos = new List<(int x, int y)>();
        foreach (var t in Tiles)
        {
            if (x + t.W > width)
            {
                x = 0;
                y += rowH + 4;
                rowH = 0;
            }
            pos.Add((x, y));
            x += t.W + 4;
            rowH = Math.Max(rowH, t.H);
        }
        int h = y + rowH;
        var pix = new byte[width * h];
        Array.Fill(pix, (byte)255);
        for (int i = 0; i < Tiles.Count; i++)
        {
            var t = Tiles[i];
            for (int ty = 0; ty < t.H; ty++)
            for (int tx = 0; tx < t.W; tx++)
                pix[(pos[i].y + ty) * width + pos[i].x + tx] = t.Pix[ty * t.W + tx];
        }
        Png.Save(path, width, h, pix);
    }
}

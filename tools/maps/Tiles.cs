using System.Text.RegularExpressions;

namespace Forge;

/// <summary>Los números de las teselas, leídos del código del juego, y sus medidas, de TILES000.ART.</summary>
public sealed class Tiles
{
    readonly Dictionary<string, int> ids = new();
    readonly short[] w,
        h;

    public Tiles(string names, string art)
    {
        foreach (Match m in Regex.Matches(File.ReadAllText(names), @"const int (\w+) = (\d+);"))
            ids[m.Groups[1].Value] = int.Parse(m.Groups[2].Value);
        using var f = new BinaryReader(File.OpenRead(art));
        f.ReadInt32();
        f.ReadInt32();
        int a = f.ReadInt32(),
            n = f.ReadInt32() - a + 1;
        w = new short[n];
        h = new short[n];
        for (int i = 0; i < n; i++)
            w[i] = f.ReadInt16();
        for (int i = 0; i < n; i++)
            h[i] = f.ReadInt16();
    }

    public int Index(string name) => ids.GetValueOrDefault(name, -1);

    public (int w, int h) Size(string name) => (w[ids[name]], h[ids[name]]);
}

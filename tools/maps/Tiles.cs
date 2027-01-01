using System.Text.RegularExpressions;

namespace Forge;

/// <summary>Los números de las teselas, leídos del código del juego, y sus medidas, de TILES000.ART.</summary>
public sealed class Tiles
{
    readonly Dictionary<string, int> ids = new();
    readonly Dictionary<string, (int w, int h)> own = new(); // los muebles que no están en el fichero del juego de DOS
    readonly Dictionary<string, (int w, int d)> box = new(); // media caja de cada mueble, en unidades, como en el juego
    readonly short[] w,
        h;

    public Tiles(string names, string art, string world)
    {
        string code = File.ReadAllText(names);
        foreach (Match m in Regex.Matches(code, @"const int (\w+) = (\d+);"))
            ids[m.Groups[1].Value] = int.Parse(m.Groups[2].Value);
        int N(Match m, int i) => int.Parse(m.Groups[i].Value);
        foreach (Match m in Regex.Matches(File.ReadAllText(world), @"T\.D_(\w+) => \((\d+), (\d+)\)"))
            box[m.Groups[1].Value] = (N(m, 2), N(m, 3));
        foreach (Match m in Regex.Matches(code, @"\(D_(\w+), (\d+), (\d+), (\d+)\)"))
        {
            own["D_" + m.Groups[1].Value] = (N(m, 2), N(m, 3));
            box.TryAdd(m.Groups[1].Value, (N(m, 2) * 4, N(m, 4) * 4));
        }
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

    public (int w, int h) Size(string name) => own.TryGetValue(name, out var o) ? o : (w[ids[name]], h[ids[name]]);

    public (int w, int d) Box(string name) => box[name];
}

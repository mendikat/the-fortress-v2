using Forge;

// dotnet run -c Release: genera los mapas en Assets/StreamingAssets/fort y sus planos en tools/maps/out.
// Con --dos hace los ocho mapas sueltos del juego de MS-DOS (en out, sin tocar los del proyecto).
var d = new DirectoryInfo(Environment.CurrentDirectory);
while (d != null && !Directory.Exists(Path.Combine(d.FullName, "Assets", "StreamingAssets", "fort")))
    d = d.Parent;
string root = d?.FullName ?? throw new Exception("No encuentro la raíz del proyecto");
string fort = Path.Combine(root, "Assets", "StreamingAssets", "fort"),
    plans = Path.Combine(root, "tools", "maps", "out");
Directory.CreateDirectory(plans);
var tiles = new Tiles(
    Path.Combine(root, "Assets", "Scripts", "Tiles.cs"),
    Path.Combine(fort, "TILES000.ART"),
    Path.Combine(root, "Assets", "Scripts", "World.cs")
);
Decor.Tiles = tiles;
bool dos = args.Contains("--dos");
if (dos)
{
    foreach (
        var (file, map) in new[]
        {
            ("DUNGEON", Levels.Mazmorras()),
            ("YARD", Levels.Patio()),
            ("KEEP", Levels.Torre()),
            ("WALLS", Levels.Murallas()),
            ("CRYPTS", Levels.Catacumbas()),
            ("GRAVES", Levels.Cementerio()),
            ("MINES", Levels.Minas()),
            ("LORD", Levels.Senor()),
        }
    )
    {
        Furnisher.Plans[file](new Furnisher(map, 4321));
        File.WriteAllBytes(Path.Combine(plans, file + ".MAP"), map.Compile(tiles, out var rep));
        Console.WriteLine(file + ": " + rep);
    }
    return;
}
bool bad = false;
Parallel.ForEach(Huge.All, l =>
{
    var (file, make) = l;
    string text;
    try
    {
        var map = make();
        var data = map.Compile(tiles, out var rep);
        map.Preview(Path.Combine(plans, file.ToLowerInvariant() + ".png"));
        var problems = map.Check(file == "LORD" ? 0 : 6);
        text =
            $"{file}: {map.W}x{map.H}, {rep}, {map.Objects.Count(o => "ghjloqWu".Contains(o.Kind))} enemigos, {map.Objects.Count(o => o.Kind == 'u')} zombis"
            + string.Concat(problems.Take(12).Select(p => "\n   MAL " + p))
            + (problems.Count > 12 ? $"\n   y {problems.Count - 12} más" : "");
        if (problems.Count > 0)
            bad = true;
        File.WriteAllBytes(Path.Combine(problems.Count > 0 ? plans : fort, file + ".MAP"), data);
    }
    catch (Exception e)
    {
        bad = true;
        text = file + ": " + e;
    }
    lock (tiles)
        Console.WriteLine(text);
});
Environment.ExitCode = bad ? 1 : 0;

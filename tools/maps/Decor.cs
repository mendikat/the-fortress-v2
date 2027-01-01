namespace Forge;

/// <summary>Los muebles y adornos de las salas. Un píxel son 8 unidades del mapa (una celda, 32 píxeles; un hombre, unos 64).</summary>
public static class Decor
{
    /// <summary>Dónde va: Wall colgado en la pared; Stand plano, de pie contra la pared; Side estorba, junto a la pared;
    /// Center estorba, en medio; Free no estorba, en cualquier parte; Tree estorba, al raso; Hang del techo; Flat tendido en el
    /// suelo.</summary>
    public enum At
    {
        Wall,
        Stand,
        Side,
        Center,
        Free,
        Tree,
        Hang,
        Flat,
    }

    public sealed record Item(At Where, int Lift = 0, bool Glow = false);

    public static Tiles Tiles = null!;

    /// <summary>A qué altura se cuelga en una sala así de alta; -1 si no cabe.</summary>
    public static int LiftIn(string name, int height, int head)
    {
        int want = Items[name].Lift,
            l = Math.Min(want, head - 16 - height);
        return l >= (height > 560 ? Math.Min(want, 12) : want * 2 / 5) ? l : -1;
    }

    public static bool Blocks(At w) => w is At.Side or At.Center or At.Tree;

    public static readonly Dictionary<string, Item> Items = new()
    {
        ["OVEN"] = new(At.Stand, Glow: true),
        ["KNIVES"] = new(At.Wall, 330),
        ["SHELF"] = new(At.Wall, 300),
        ["BOOKS"] = new(At.Stand),
        ["ARMS"] = new(At.Wall, 230),
        ["TAPESTRY"] = new(At.Wall, 90),
        ["PAINTING"] = new(At.Wall, 260),
        ["CHAINS"] = new(At.Wall, 190),
        ["PRISONER"] = new(At.Wall, 60),
        ["NICHE"] = new(At.Wall, 220, true),
        ["TOOLS"] = new(At.Wall, 200),
        ["TABLE"] = new(At.Center),
        ["CAULDRON"] = new(At.Side, 0, true),
        ["SACKS"] = new(At.Side),
        ["CRATE"] = new(At.Side),
        ["STOOL"] = new(At.Free),
        ["BED"] = new(At.Side),
        ["CANDLES"] = new(At.Free, 0, true),
        ["ANVIL"] = new(At.Center),
        ["STATUE"] = new(At.Side),
        ["COFFIN"] = new(At.Side),
        ["CROSS"] = new(At.Free),
        ["TREE"] = new(At.Tree),
        ["WEEDS"] = new(At.Free),
        ["CART"] = new(At.Side),
        ["ORE"] = new(At.Free),
        ["STALAG"] = new(At.Side),
        ["MUSH"] = new(At.Free, 0, true),
        ["HAY"] = new(At.Side),
        ["URN"] = new(At.Free),
        ["PEW"] = new(At.Center),
        ["ALTAR"] = new(At.Center, 0, true),
        ["RACK"] = new(At.Center),
        ["MAIDEN"] = new(At.Side),
        ["CAGE"] = new(At.Hang),
        ["DUMMY"] = new(At.Tree),
        ["HAMS"] = new(At.Hang),
        ["LAMP"] = new(At.Hang, 0, true),
        ["BONEPILE"] = new(At.Free),
        ["RUG"] = new(At.Flat),
        ["STAIN"] = new(At.Flat),
        // los de esta versión (Assets/Scripts/Furniture.cs)
        ["TOMB"] = new(At.Side),
        ["TROPHY"] = new(At.Wall, 330),
        ["BOOKCASE"] = new(At.Side),
        ["BOOKROW"] = new(At.Side),
        ["DESK"] = new(At.Side),
        ["STOVE"] = new(At.Side),
        ["COUNTER"] = new(At.Side),
        ["DRESSER"] = new(At.Side),
        ["SINK"] = new(At.Side),
        ["CASKS"] = new(At.Side),
        ["WINERACK"] = new(At.Side),
        ["HEARTH"] = new(At.Side),
        ["CANOPY"] = new(At.Side),
        ["WARDROBE"] = new(At.Side),
        ["VANITY"] = new(At.Side),
        ["CHAIR"] = new(At.Side),
        ["BENCH"] = new(At.Side),
        ["BANQUET"] = new(At.Side),
        ["ARMOR"] = new(At.Side),
        ["SPEARS"] = new(At.Side),
        ["FORGE"] = new(At.Side),
        ["WORKBENCH"] = new(At.Side),
        ["GRINDER"] = new(At.Side),
        ["FONT"] = new(At.Side),
        ["ORGAN"] = new(At.Side),
        ["ALCHEMY"] = new(At.Side),
        ["JARS"] = new(At.Side),
        ["TUB"] = new(At.Side),
        ["THRONE"] = new(At.Side),
        ["HARP"] = new(At.Side),
        ["GAMES"] = new(At.Side),
        ["PLANTER"] = new(At.Side),
        ["COINS"] = new(At.Side),
        ["LOOM"] = new(At.Side),
        ["MAPTABLE"] = new(At.Side),
        ["GLOBE"] = new(At.Side),
        ["LECTERN"] = new(At.Side),
        ["BASKET"] = new(At.Side),
        ["BOOKPILE"] = new(At.Side),
    };
}

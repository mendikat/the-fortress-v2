namespace Forge;

/// <summary>Las teselas en el mismo orden que el juego de DOS (copiado de tools/forge/Program.cs).</summary>
public static class ArtList
{
    public static void Build(Art art, string outDir)
    {
        (double, double, double) stone = (112, 112, 116),
            sand = (150, 132, 104),
            dark = (84, 82, 80);

        // superficies (128x128)
        art.Add("WALL_RUBBLE", Textures.Rubble(11, dark, 5, false));
        art.Add("WALL_RUBBLE_MOSS", Textures.Rubble(12, dark, 5, true));
        art.Add("WALL_ASHLAR", Textures.Ashlar(21, stone));
        art.Add("WALL_ASHLAR_MOSS", Textures.Ashlar(22, stone, moss: true));
        art.Add("WALL_SAND", Textures.Ashlar(23, sand, 32, 48, 88));
        art.Add("WALL_BRICK", Textures.Brick(31));
        art.Add("DOORFRAME", Textures.Ashlar(41, stone, 16, 24, 40, 0.3));
        art.Add("FLOOR_FLAG", Textures.Flagstones(51, stone));
        art.Add("FLOOR_DIRT", Textures.Dirt(52));
        art.Add("FLOOR_PLANKS", Textures.Planks(53, false, (120, 82, 50)));
        art.Add("CEIL_VAULT", Textures.Vault(61));
        art.Add("CEIL_BEAMS", Textures.Beams(62));
        art.Add("DOOR", Textures.Door(71));
        art.Add("PORTON", Textures.Door(72, big: true));
        art.Add("PORTON_OPEN", Textures.Door(72, big: true, glow: true));
        art.Add("BARS", Textures.Bars(81), dither: 0);
        art.Add("FLOOR_GRASS", Textures.Grass(54));
        art.Add("FLOOR_MUD", Textures.Mud(55));
        art.Add("HILL", Textures.Hill(56));
        art.Add("WALL_BONES", Textures.Bones(57));
        art.Add("WALL_CAVE", Textures.Cave(58));
        // el cielo de los exteriores: cuatro teselas seguidas (el juego pone pskybits = 2 y pskyoff[i] = i)
        {
            var sky = Sky.Render();
            for (int k = 0; k < sky.Length; k++)
                art.Add(k == 0 ? "SKY" : "SKY" + k, sky[k], dither: 3);
            var pano = new byte[Sky.W * Sky.H];
            for (int k = 0; k < sky.Length; k++)
            {
                var t = art.Tiles[art.Index(k == 0 ? "SKY" : "SKY" + k)];
                for (int y = 0; y < t.H; y++)
                    Array.Copy(t.Pix, y * t.W, pano, y * Sky.W + k * t.W, t.W);
            }
            Png.Save(Path.Combine(outDir, "cielo.png"), Sky.W, Sky.H, pano);
        }

        // objetos
        for (int f = 0; f < 4; f++)
            art.Add(f == 0 ? "TORCH" : "TORCH" + f, Sprites.Torch(f), dither: 2);
        art.Tiles[art.Index("TORCH")].AnimFrames = 3;
        art.Tiles[art.Index("TORCH")].AnimType = 2;
        art.Tiles[art.Index("TORCH")].AnimSpeed = 3;
        art.Add("CHEST", Sprites.Chest(false));
        art.Add("CHEST_OPEN", Sprites.Chest(true));
        art.Add("PIECE", Sprites.Piece(), dither: 2);
        art.Add("PIECE_OFF", Sprites.Piece(24, true), dither: 2);
        art.Add("POTION", Sprites.Potion(), dither: 2);
        art.Add("BOLTS", Sprites.Bolts(), dither: 2);
        art.Add("BONES", Sprites.Bones());
        art.Add("BARREL", Sprites.Barrel());
        art.Add("BANNER", Sprites.Banner());
        for (int f = 0; f < 4; f++)
            art.Add("PUFF" + f, Sprites.Puff(f), dither: 2);
        for (int f = 0; f < 4; f++)
            art.Add("BLOOD" + f, Sprites.Blood(f), dither: 2);
        Arsenal.Build(art, outDir);

        // los enemigos: once teselas seguidas por tipo (el juego cuenta con ese orden)
        for (int t = 0; t < Sprites.EnemyNames.Length; t++)
        {
            string n = Sprites.EnemyNames[t];
            art.Add(n, Sprites.Enemy(t, 0, 0));
            for (int f = 1; f < 4; f++)
                art.Add(n + f, Sprites.Enemy(t, f, 0));
            art.Add(n + "_AIM", Sprites.Enemy(t, 0, 1));
            art.Add(n + "_FIRE", Sprites.Enemy(t, 0, 2));
            art.Add(n + "_PAIN", Sprites.Enemy(t, 0, 3));
            for (int f = 0; f < 4; f++)
                art.Add(n + "_DIE" + f, Sprites.EnemyDeath(t, f));
        }

        // interfaz
        art.Add("STATUSBAR", Ui.StatusBar());
        art.Add("TITLE", Title3D.Render(), dither: 4);
        Png.Save(Path.Combine(outDir, "titulo.png"), 320, 200, art.Tiles[^1].Pix);
        {
            var red = new Img(8, 8);
            red.Fill(200, 0, 0);
            art.Add("REDFLASH", red, dither: 0);
        }
        int ci = 0;
        foreach (char ch in Ui.FontChars)
        {
            art.Add(ci == 0 ? "FONT" : "FONT_" + ci, Ui.Glyph(ch), dither: 0);
            ci++;
        }
        ci = 0;
        foreach (char ch in Ui.FontChars)
        {
            art.Add(ci == 0 ? "FONTW" : "FONTW_" + ci, Ui.Glyph(ch, true), dither: 0);
            ci++;
        }

        // el final del juego: detrás de todo lo demás, para no mover los números que guardan las partidas
        Ending.Build(art, outDir);
        MenuArt.Build(art);
        Decor.Build(art);
        Water.Build(art);
    }
}

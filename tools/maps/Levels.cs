namespace Forge;

static partial class Levels
{
    const string Ash = "WALL_ASHLAR",
        Flag = "FLOOR_FLAG";

    static char Cells(GridMap m, int x, int y) => m.Cells[x, y];

    static void Many(GridMap m, char kind, params (int x, int y)[] at)
    {
        foreach (var (x, y) in at)
            m.Put(x, y, kind);
    }

    /// <summary>
    /// Nivel 1: las mazmorras. Dos bloques de celdas, cuerpo de guardia, sala de torturas, sala del pozo, cisterna y catacumbas.
    /// </summary>
    public static GridMap Mazmorras()
    {
        var m = new GridMap(70, 52);
        m.Room(new('C', 0, 640, "WALL_RUBBLE", Flag, "CEIL_VAULT", 6)); // pasillos de las celdas
        m.Room(new('c', 0, 640, "WALL_RUBBLE_MOSS", "FLOOR_DIRT", "CEIL_VAULT", 12, RoomKind.Bars)); // celdas con reja
        m.Room(new('p', 0, 640, "WALL_RUBBLE_MOSS", "FLOOR_DIRT", "CEIL_VAULT", 10)); // la celda del jugador (reja rota)
        m.Room(new('D', 0, 640, "DOORFRAME", Flag, "DOORFRAME", 6, RoomKind.Door));
        m.Room(new('u', 0, 640, Ash, Flag, "CEIL_VAULT", 6)); // umbral junto a las salas altas
        m.Room(new('G', 0, 640, Ash, Flag, "CEIL_BEAMS", 2)); // cuerpo de guardia
        m.Room(new('X', 0, 896, "DOORFRAME", Flag, "DOORFRAME", 2, RoomKind.ExitDoor));
        m.Room(new('E', 0, 896, Ash, Flag, "CEIL_VAULT", 0, RoomKind.Exit));
        m.Room(new('T', 0, 896, "WALL_BRICK", Flag, "CEIL_VAULT", 8)); // sala de torturas
        m.Room(new('k', 0, 896, "WALL_RUBBLE_MOSS", "FLOOR_DIRT", "CEIL_VAULT", 12, RoomKind.Bars)); // jaulas
        m.Room(new('N', 0, 576, "WALL_BRICK", Flag, "CEIL_VAULT", 8)); // pasadizo estrecho
        m.Room(new('H', 0, 1536, "WALL_ASHLAR_MOSS", Flag, "CEIL_VAULT", 6)); // sala abovedada
        m.Room(new('S', 0, 896, "WALL_BRICK", "FLOOR_PLANKS", "CEIL_BEAMS", 4)); // almacén
        m.Room(new('Q', 0, 512, "WALL_BRICK", "FLOOR_PLANKS", "CEIL_BEAMS", 6, RoomKind.SecretDoor));
        m.Room(new('Z', 0, 576, "WALL_BRICK", "FLOOR_PLANKS", "CEIL_BEAMS", 10, RoomKind.Secret));
        m.Room(new('L', -384, 640, "WALL_RUBBLE_MOSS", "FLOOR_DIRT", "CEIL_VAULT", 12)); // cisterna
        m.Room(new('q', -384, 128, "WALL_RUBBLE_MOSS", "FLOOR_DIRT", "CEIL_VAULT", 12, RoomKind.SecretDoor));
        m.Room(new('Y', -384, 256, "WALL_RUBBLE_MOSS", "FLOOR_DIRT", "CEIL_VAULT", 14, RoomKind.Secret));
        m.Room(new('O', -640, 0, "WALL_RUBBLE", "FLOOR_DIRT", "CEIL_VAULT", 14)); // catacumbas
        m.Room(new('V', -640, 0, "WALL_RUBBLE_MOSS", "FLOOR_DIRT", "CEIL_VAULT", 14)); // cripta pequeña
        m.Room(new('R', -640, 128, "WALL_ASHLAR_MOSS", Flag, "CEIL_VAULT", 12)); // cripta grande
        m.Room(new('K', 0, 1280, "WALL_RUBBLE", Flag, "CEIL_VAULT", 8)); // repisa alrededor del pozo
        m.Room(new('P', -512, 1280, "WALL_RUBBLE_MOSS", "FLOOR_DIRT", "CEIL_VAULT", 14)); // el fondo del pozo
        m.Room(new('I', -1800, 640, "WALL_RUBBLE_MOSS", "FLOOR_MUD", "CEIL_VAULT", 13)); // el aljibe, en medio de la cisterna
        m.Room(new('i', -1800, -1350, "WALL_RUBBLE_MOSS", "FLOOR_MUD", "CEIL_VAULT", 15)); // cloaca: un túnel bajo el agua...
        m.Room(new('U', -1800, -240, "WALL_ASHLAR_MOSS", "FLOOR_MUD", "CEIL_VAULT", 13, RoomKind.Secret)); // ...hasta una cámara con aire
        m.Room(new('B', 0, 1280, "WALL_RUBBLE", "FLOOR_PLANKS", "CEIL_VAULT", 10)); // puente de tablas
        m.Room(new('J', 0, 640, "WALL_BRICK", Flag, "CEIL_BEAMS", 6)); // cocina de la guardia
        m.Paint(
            0,
            0,
            "######################################################################",
            "######################EEEE",
            "######################EEEE",
            "#######################XX",
            "##################GGGGGGGGGGGG###################TTTTTTTTTTTTTT",
            "##################GGGGGGGGGGGG###################TTTTTTTTTTTTTT",
            "#ccc#ccc#ccc#ccc##GGGGGGGGGGGG#ccc#ccc#ccc#ccc###TTkkkTTTTkkkTT",
            "#ccc#ccc#ccc#ccc##GGGGGGGGGGGG#ccc#ccc#ccc#ccc###TTkkkTTTTkkkTT",
            "#ccc#ccc#ccc#ccc##GGGGGGGGGGGG#ccc#ccc#ccc#ccc###TTkkkTTTTkkkTT",
            "#CCCCCCCCCCCCCCCCDGGGGGGGGGGGGDCCCCCCCCCCCCCCCCDuTTTTTTTTTTTTTT",
            "#CCCCCCCCCCCCCCCCDGGGGGGGGGGGGDCCCCCCCCCCCCCCCCDuTTTTTTTTTTTTTT",
            "#ppp#ccc#ccc#ccc##GGGGGGGGGGGG#ccc#ccc#ccc#ccc###TTTTTTTTTTTTTT",
            "#ppp#ccc#ccc#ccc##GGGGGGGGGGGG#ccc#ccc#ccc#ccc###TTTTTTTTTTTTTT",
            "#ppp#ccc#ccc#ccc##GGGGGGGGGGGG#ccc#ccc#ccc#ccc###TTTTTTTTTTTTTT",
            "##################GGGGGGGGGGGG###################TTTTTTTTTTTTTT",
            "#######################DD########################TTTTTTTTTTTTTT",
            "#####ZZZZZZ############NN",
            "#####ZZZZZZ############NN",
            "#####ZZZZZZ############NN",
            "#####ZZZZZZ############NN##############KKKKKKKKKKKKKKKKKK",
            "#######QQ#######HHHHHHHHHHHHHHHHHHHH###KKKKKKKKKKKKKKKKKK##JJJJJJJJJJ",
            "###SSSSSSSSSS###HHHHHHHHHHHHHHHHHHHH###KKPPPPPPBBPPPPPPKK##JJJJJJJJJJ",
            "###SSSSSSSSSS###HHHHHHHHHHHHHHHHHHHH###KKPPPPPPBBPPPPPwKK##JJJJJJJJJJ",
            "###SSSSSSSSSS###HHHH##HHHHHHHH##HHHH###KKPPPPPPBBPPPPPwKK##JJJJJJJJJJ",
            "###SSSSSSSSSS###HHHH##HHHHHHHH##HHHH###KKPPPPPPBBPPPPPwKK##JJJJJJJJJJ",
            "###SSSSSSSSSSuDuHHHHHHHHHHHHHHHHHHHHuDuKKPPPPPPBBPPPPPwKK##JJJJJJJJJJ",
            "###SSSSSSSSSSuDuHHHHHHHHHHHHHHHHHHHHuDuKKPPPPPPBBPPPPPwKKuDJJJJJJJJJJ",
            "###SSSSSSSSSS###HHHHHHHHHHHHHHHHHHHH###KKPPPPPPBBPPPPPwKKuDJJJJJJJJJJ",
            "###SSSSSSSSSS###HHHH##HHHHHHHH##HHHH###KKPPPPPPBBPPPPPwKK##JJJJJJJJJJ",
            "###SSSSSSSSSS###HHHH##HHHHHHHH##HHHH###KKPPPPPPBBPPPPPPKK##JJJJJJJJJJ",
            "###SSSSSSSSSS###HHHHHHHHHHHHHHHHHHHH###KKPPPPPPBBPPPPPPKK##JJJJJJJJJJ",
            "################HHHHHHHHHHHHHHHHHHHH###KKPbbbbbbbPPPPPPKK##JJJJJJJJJJ",
            "#OOOOOOOOOOOO###HHHHHHHHHHHHHHHHHHHH###KKPbbbbbbbPPPPPPKK##JJJJJJJJJJ",
            "#OOOOOOOOOOOO############aa############KKKKKKKKKKKKKKKKKK##JJJJJJJJJJ",
            "#OO###OO###OO############aa############KKKKKKKKKKKKKKKKKK",
            "#OO#VVVVVV#OO############aa",
            "#OO#VVVVVV#OO############aa",
            "#OO#VVVVVV#OO############aa",
            "#OO#VVVVVV#OO#####LLLLLLLLLLLLLLLLLLLLLLL",
            "#OO#VVVVVV#OO#####LLLLLLLLLLLLLLLLLLLLLLL",
            "#OO########OO#####LLLLLLLLLLLLLLLLLLLLLLL",
            "#OOOOOOOOOOOOffffLLLLLLL#LLLLLLLLL#LLLLLL#YYYYY",
            "#OOOOOOOOOOOOffffLLLLLLLLLLLLLLLLLLLLLLLL#YYYYY",
            "#OO###OO##########LLLLLLLLLLLLLLLLLLLLLLLqYYYYY",
            "#OO###OO##########LLLLLL#LLLLLLLLL#LLLLLLqYYYYY",
            "#OO###OO##########LLLLLLLLLLLLLLLLLLLLLLL#YYYYY",
            "#OO###OO##########LLLLLLLLLLLLLLLLLLLLLLL#YYYYY",
            "#RRRRRRRRRRRR",
            "#RRRRRRRRRRRR",
            "#RRRRRRRRRRRR",
            "#RRRRRRRRRRRR"
        );
        for (int y = 40; y <= 46; y++)
        for (int x = 21; x <= 37; x++)
            if (Cells(m, x, y) != '#')
                m.Fill(x, y, x, y, 'I');
        m.Fill(18, 47, 37, 50, 'I');
        m.Fill(38, 49, 42, 50, 'i');
        m.Fill(43, 48, 54, 50, 'U');
        m.Flood(18, 40, 54, 50, -432);
        // escaleras: de la sala abovedada a la cisterna, de la cisterna a las catacumbas y la del fondo del pozo
        m.StairsAt('a', 0, -1, -320, 64, f => f + 704, "WALL_RUBBLE", Flag, "CEIL_VAULT", 9);
        m.StairsAt('f', 1, 0, -592, 48, f => f + 640, "WALL_RUBBLE", "FLOOR_DIRT", "CEIL_VAULT", 13);
        m.StairsAt('b', 1, 0, -448, 64, f => 1280, "WALL_RUBBLE_MOSS", Flag, "CEIL_VAULT", 12);
        // y la de la otra mitad del pozo (la del cofre), junto a la pared este
        m.StairsAt('w', 0, -1, -448, 64, f => 1280, "WALL_RUBBLE_MOSS", Flag, "CEIL_VAULT", 12);

        m.Start = (2, 12, 1536);
        // los cuatro cofres: sala de torturas, fondo del pozo, cripta grande y cocina
        Many(m, 'c', (60, 13), (51, 27), (6, 49), (66, 31));
        // enemigos: carceleros (g), guardias con pistola (h), soldados con escopeta (j), artilleros (l) y granaderos (o)
        foreach (
            var (k, x, y) in new[]
            {
                ('g', 10, 9),
                ('g', 20, 6),
                ('h', 27, 12),
                ('h', 24, 8),
                ('g', 38, 10),
                ('h', 44, 9),
                ('j', 55, 10),
                ('g', 51, 13),
                ('h', 60, 5),
                ('g', 18, 21),
                ('g', 33, 31),
                ('j', 26, 26),
                ('h', 22, 30),
                ('l', 34, 21),
                ('g', 6, 22),
                ('h', 11, 29),
                ('g', 20, 39),
                ('o', 38, 45),
                ('g', 32, 39),
                ('h', 28, 39),
                ('g', 2, 37),
                ('g', 8, 41),
                ('j', 6, 37),
                ('g', 3, 48),
                ('h', 10, 50),
                ('l', 45, 19),
                ('g', 55, 30),
                ('h', 47, 25),
                ('g', 44, 24),
                ('g', 52, 22),
                ('j', 62, 23),
                ('h', 66, 29),
                ('g', 60, 31),
            }
        )
            m.Put(x, y, k, 512);
        Many(m, 'z', (23, 42), (31, 41), (36, 46), (27, 45), (21, 49), (31, 49)); // pirañas
        // el botín de la cloaca
        m.Put(53, 48, 's');
        m.Put(53, 50, 'k');
        m.Put(50, 48, 'T');
        m.Put(48, 50, 'C');
        Many(m, 'k', (28, 5), (39, 46)); // botiquines (+75), pocos
        Many(m, 'm', (14, 10), (50, 12), (34, 32), (11, 48), (67, 21), (56, 33)); // pociones (+50), lo habitual
        Many(m, 'm', (3, 11), (8, 38));
        m.Put(9, 17, 's');
        m.Put(46, 45, 'x');
        Many(m, 'a', (12, 9), (25, 13), (18, 32), (19, 46), (9, 32), (45, 10), (50, 21));
        Many(m, 'B', (29, 13), (36, 9), (6, 28), (62, 33));
        Many(m, 'C', (12, 26), (60, 20));
        m.Put(19, 13, '2');
        m.Put(5, 23, '3');
        m.Put(6, 17, '4');
        m.Put(53, 31, '5');
        m.Put(44, 42, '6');
        m.Put(57, 14, '7');
        m.Put(45, 43, 'R');
        m.Put(58, 14, 'T');
        Many(m, 'r', (4, 29), (10, 29), (11, 29), (19, 5), (61, 22), (62, 22), (19, 39));
        Many(m, 'b', (2, 6), (10, 7), (32, 12), (44, 7), (1, 36), (12, 47), (5, 36), (52, 7), (59, 7), (43, 28));
        Many(
            m,
            't',
            (4, 9),
            (12, 10),
            (16, 9),
            (18, 5),
            (29, 12),
            (22, 4),
            (49, 5),
            (62, 12),
            (55, 4),
            (34, 9),
            (42, 10),
            (20, 25),
            (31, 25),
            (20, 27),
            (31, 27),
            (16, 21),
            (35, 31),
            (3, 21),
            (12, 22),
            (23, 17),
            (18, 40),
            (40, 39),
            (29, 38),
            (1, 33),
            (12, 40),
            (1, 47),
            (12, 50),
            (4, 35),
            (39, 19),
            (56, 19),
            (39, 34),
            (56, 34),
            (59, 20),
            (68, 25),
            (64, 33),
            (5, 16),
            (46, 41)
        );
        Many(m, 'n', (20, 4), (26, 20), (63, 20));
        return m;
    }

    /// <summary>
    /// Nivel 2: el patio de armas. Dos patios de noche, adarve con almenas sobre el valle, andamio, tribuna, capilla con cripta y
    /// cuerpo de guardia.
    /// </summary>
    public static GridMap Patio()
    {
        var m = new GridMap(84, 52);
        // el valle que se ve por encima de las almenas (no se puede bajar): bancales cada vez más altos
        m.Room(new('f', 1000, 1300, "HILL", "FLOOR_GRASS", "SKY", 16, Sky: true));
        m.Room(new('e', 600, 1300, "HILL", "FLOOR_GRASS", "SKY", 14, Sky: true));
        m.Room(new('d', 200, 1300, "HILL", "FLOOR_GRASS", "SKY", 13, Sky: true));
        m.Room(new('a', -300, 1300, "HILL", "FLOOR_GRASS", "SKY", 12, Sky: true));
        m.Fill(1, 1, 78, 1, 'f');
        m.Fill(1, 2, 78, 3, 'e');
        m.Fill(1, 4, 78, 5, 'd');
        m.Fill(1, 6, 78, 7, 'a');
        // la muralla norte: almenas, adarve a 512 y escaleras que bajan a los dos patios
        m.Crenel(1, 8, 78, 8, 512, 10);
        m.Room(new('W', 512, 2048, Ash, Flag, "SKY", 10, Sky: true));
        m.Fill(1, 9, 78, 10, 'W');
        foreach (int sx in new[] { 1, 37, 77 })
        {
            m.Fill(sx, 11, sx + 1, 11, 'W');
            m.Stairs(sx, 12, sx + 1, 18, 0, -1, 0, 64, f => 2048, Ash, Flag, "SKY", 10, sky: true);
        }
        // el patio de armas
        m.Room(new('P', 0, 2048, Ash, "FLOOR_DIRT", "SKY", 10, Sky: true));
        m.Fill(3, 11, 36, 33, 'P');
        m.Fill(1, 19, 2, 33, 'P');
        m.Fill(37, 19, 38, 33, 'P');
        m.Room(new('O', 384, 2048, Ash, "FLOOR_PLANKS", "SKY", 10, Sky: true)); // andamio
        m.Fill(17, 18, 22, 21, 'O');
        m.Stairs(19, 22, 20, 26, 0, -1, 0, 64, f => 2048, Ash, "FLOOR_PLANKS", "SKY", 10, sky: true);
        // el arco que lleva al segundo patio (la liza)
        m.Room(new('w', 0, 896, Ash, Flag, "CEIL_VAULT", 6));
        m.Fill(39, 25, 42, 28, 'w');
        m.Room(new('F', 0, 2048, Ash, "FLOOR_DIRT", "SKY", 10, Sky: true));
        m.Fill(43, 11, 76, 34, 'F');
        m.Fill(77, 19, 78, 34, 'F');
        m.Room(new('K', 320, 2048, Ash, "FLOOR_PLANKS", "SKY", 10, Sky: true)); // tribuna
        m.Fill(50, 13, 59, 16, 'K');
        m.Stairs(54, 17, 55, 20, 0, -1, 0, 64, f => 2048, Ash, "FLOOR_PLANKS", "SKY", 10, sky: true);
        m.Room(new('j', 96, 2048, Ash, Flag, "SKY", 10, Sky: true)); // brocal del pozo
        m.Fill(63, 26, 64, 27, 'j');
        // al sur del primer patio: por donde se sale de las mazmorras, las cuadras y la armería
        m.Room(new('v', 0, 512, Ash, Flag, "CEIL_VAULT", 8));
        m.Room(new('A', 0, 640, "WALL_RUBBLE", Flag, "CEIL_VAULT", 8));
        m.Fill(19, 34, 20, 35, 'v');
        m.Fill(16, 36, 23, 42, 'A');
        m.Room(new('u', 0, 640, Ash, Flag, "CEIL_VAULT", 8));
        m.Room(new('D', 0, 640, "DOORFRAME", Flag, "DOORFRAME", 8, RoomKind.Door));
        m.Room(new('S', 0, 640, "WALL_BRICK", "FLOOR_DIRT", "CEIL_BEAMS", 8));
        m.Fill(6, 34, 7, 34, 'u');
        m.Fill(6, 35, 7, 35, 'D');
        m.Fill(2, 36, 12, 42, 'S');
        m.Room(new('R', 0, 640, Ash, "FLOOR_PLANKS", "CEIL_BEAMS", 6));
        m.Fill(31, 34, 32, 34, 'u');
        m.Fill(31, 35, 32, 35, 'D');
        m.Fill(27, 36, 37, 42, 'R');
        m.Room(new('Q', 0, 512, Ash, "FLOOR_PLANKS", "CEIL_BEAMS", 8, RoomKind.SecretDoor));
        m.Room(new('Z', 0, 576, "WALL_BRICK", "FLOOR_PLANKS", "CEIL_BEAMS", 10, RoomKind.Secret));
        m.Fill(38, 39, 38, 40, 'Q');
        m.Fill(39, 37, 42, 42, 'Z');
        // al sur de la liza: la capilla (con una cripta secreta) y el cuerpo de guardia
        m.Room(new('Y', 0, 1280, Ash, Flag, "CEIL_VAULT", 6));
        m.Fill(51, 35, 52, 35, 'u');
        m.Fill(51, 36, 52, 36, 'D');
        m.Fill(51, 37, 52, 37, 'u');
        m.Fill(46, 38, 58, 44, 'Y');
        m.Room(new('q', 0, 512, Ash, Flag, "CEIL_VAULT", 8, RoomKind.SecretDoor));
        m.Room(new('z', 0, 576, "WALL_RUBBLE_MOSS", Flag, "CEIL_VAULT", 12, RoomKind.Secret));
        m.Fill(51, 45, 52, 45, 'q');
        m.Fill(49, 46, 54, 50, 'z');
        m.Room(new('H', 0, 640, "WALL_BRICK", "FLOOR_PLANKS", "CEIL_BEAMS", 6));
        m.Fill(67, 35, 68, 35, 'u');
        m.Fill(67, 36, 68, 36, 'D');
        m.Fill(62, 37, 74, 44, 'H');
        // el portón del este, hacia la torre del homenaje
        m.Room(new('x', 0, 896, Ash, Flag, "CEIL_VAULT", 6));
        m.Room(new('X', 0, 896, "DOORFRAME", Flag, "DOORFRAME", 2, RoomKind.ExitDoor));
        m.Room(new('E', 0, 896, Ash, Flag, "CEIL_VAULT", 0, RoomKind.Exit));
        m.Fill(79, 21, 79, 22, 'x');
        m.Fill(80, 21, 80, 22, 'X');
        m.Fill(81, 19, 82, 24, 'E');

        m.Start = (19, 40, 1536);
        Many(m, 'c', (20, 19), (3, 41), (57, 15), (73, 43));
        foreach (
            var (k, x, y) in new[]
            {
                ('h', 12, 10),
                ('h', 26, 9),
                ('o', 40, 9),
                ('h', 60, 10),
                ('l', 70, 9),
                ('j', 18, 20),
                ('g', 8, 22),
                ('h', 30, 15),
                ('g', 4, 26),
                ('j', 20, 13),
                ('h', 25, 29),
                ('g', 8, 39),
                ('j', 30, 39),
                ('h', 47, 15),
                ('j', 66, 14),
                ('h', 70, 30),
                ('l', 56, 14),
                ('l', 52, 15),
                ('j', 60, 28),
                ('g', 48, 31),
                ('q', 75, 24),
                ('h', 48, 40),
                ('j', 56, 42),
                ('o', 52, 39),
                ('j', 64, 39),
                ('h', 72, 38),
                ('l', 68, 43),
                ('g', 51, 48),
            }
        )
            m.Put(x, y, k, 1536);
        Many(m, 'k', (35, 31), (57, 43)); // botiquines (+75), pocos
        Many(m, 'm', (5, 40), (2, 30), (60, 33), (63, 43), (76, 12)); // pociones (+50), lo habitual
        m.Put(41, 40, 's');
        m.Put(2, 10, 'x');
        m.Put(50, 48, 's');
        m.Put(53, 49, 'x');
        Many(m, 'a', (18, 37), (22, 41), (10, 12), (44, 20));
        Many(m, 'B', (33, 38), (24, 12), (65, 20), (70, 42));
        Many(m, 'C', (28, 41), (47, 43));
        Many(m, 'R', (40, 39), (74, 13));
        Many(m, 'T', (21, 20), (55, 13));
        m.Put(9, 41, '3');
        m.Put(34, 40, '5');
        m.Put(41, 38, '6');
        m.Put(49, 47, '4');
        m.Put(66, 42, '7');
        m.Put(66, 21, '8'); // el tesla
        Many(m, 'e', (25, 13), (34, 39), (71, 42)); // pilas
        Many(
            m,
            'r',
            (4, 12),
            (5, 12),
            (33, 30),
            (34, 30),
            (10, 32),
            (12, 36),
            (37, 36),
            (45, 13),
            (46, 13),
            (72, 15),
            (72, 16),
            (63, 38),
            (74, 44)
        );
        Many(
            m,
            't',
            (4, 33),
            (10, 33),
            (17, 33),
            (22, 33),
            (28, 33),
            (35, 33),
            (38, 23),
            (38, 30),
            (3, 36),
            (11, 36),
            (17, 36),
            (22, 36),
            (28, 36),
            (36, 36),
            (40, 37),
            (43, 22),
            (43, 31),
            (78, 30),
            (50, 34),
            (60, 34),
            (72, 34),
            (78, 19),
            (46, 38),
            (58, 38),
            (46, 44),
            (58, 44),
            (62, 37),
            (74, 37),
            (49, 46)
        );
        Many(m, 'n', (14, 33), (25, 33), (49, 38), (55, 38));
        Many(m, 'b', (4, 42), (10, 38), (54, 50));
        return m;
    }

    /// <summary>
    /// Nivel 3: la torre del homenaje. Gran salón con galería, biblioteca, cocina, ala de los aposentos, salón del trono y
    /// escalera de caracol.
    /// </summary>
    public static GridMap Torre()
    {
        var m = new GridMap(84, 42);
        m.Room(new('A', 0, 640, Ash, Flag, "CEIL_BEAMS", 6));
        m.Room(new('v', 0, 512, Ash, Flag, "CEIL_VAULT", 6));
        m.Fill(16, 35, 23, 40, 'A');
        m.Fill(19, 32, 20, 34, 'v');
        // el gran salón (techo a 1536) con una galería a 512 en tres lados y su barandilla
        m.Room(new('H', 0, 1536, Ash, Flag, "CEIL_BEAMS", 4));
        m.Room(new('g', 512, 1536, Ash, "FLOOR_PLANKS", "CEIL_BEAMS", 4));
        m.Room(new('b', 736, 1536, Ash, "FLOOR_PLANKS", "CEIL_BEAMS", 4));
        m.Fill(8, 12, 31, 31, 'H');
        m.Fill(8, 12, 31, 13, 'g');
        m.Fill(8, 12, 9, 24, 'g');
        m.Fill(30, 12, 31, 24, 'g');
        m.Stairs(8, 25, 9, 31, 0, -1, 0, 64, f => 1536, Ash, "FLOOR_PLANKS", "CEIL_BEAMS", 4);
        m.Stairs(30, 25, 31, 31, 0, -1, 0, 64, f => 1536, Ash, "FLOOR_PLANKS", "CEIL_BEAMS", 4);
        m.Fill(10, 14, 10, 23, 'b');
        m.Fill(10, 14, 29, 14, 'b');
        m.Fill(29, 14, 29, 23, 'b');
        foreach (var (x, y) in new[] { (14, 20), (25, 20), (14, 27), (25, 27) })
            m.Fill(x, y, x, y, '#'); // pilares
        // biblioteca, a la altura de la galería
        m.Room(new('u', 512, 1152, Ash, "FLOOR_PLANKS", "CEIL_BEAMS", 6));
        m.Room(new('d', 512, 1152, "DOORFRAME", "FLOOR_PLANKS", "DOORFRAME", 6, RoomKind.Door));
        m.Room(new('L', 512, 1152, "WALL_BRICK", "FLOOR_PLANKS", "CEIL_BEAMS", 8));
        m.Fill(7, 18, 7, 19, 'u');
        m.Fill(6, 18, 6, 19, 'd');
        m.Fill(1, 15, 5, 22, 'L');
        // cocina, junto a la entrada, y la zona secreta detrás
        m.Room(new('D', 0, 640, "DOORFRAME", Flag, "DOORFRAME", 6, RoomKind.Door));
        m.Room(new('K', 0, 640, "WALL_BRICK", Flag, "CEIL_VAULT", 8));
        m.Fill(24, 37, 24, 38, 'D');
        m.Fill(25, 34, 33, 40, 'K');
        m.Room(new('Q', 0, 512, "WALL_BRICK", Flag, "CEIL_VAULT", 8, RoomKind.SecretDoor));
        m.Room(new('Z', 0, 576, "WALL_BRICK", Flag, "CEIL_VAULT", 12, RoomKind.Secret));
        m.Fill(34, 36, 34, 37, 'Q');
        m.Fill(35, 34, 38, 39, 'Z');
        // ala de los aposentos, a la altura de la galería: pasillo, dos dormitorios, la armería y una sala de guardia
        m.Room(new('e', 512, 1152, Ash, "FLOOR_PLANKS", "CEIL_BEAMS", 6));
        m.Room(new('M', 512, 1024, "WALL_BRICK", "FLOOR_PLANKS", "CEIL_BEAMS", 8));
        m.Room(new('U', 512, 1024, Ash, "FLOOR_PLANKS", "CEIL_BEAMS", 6));
        m.Fill(32, 18, 32, 19, 'u');
        m.Fill(33, 18, 33, 19, 'd');
        m.Fill(34, 18, 59, 19, 'e');
        m.Fill(36, 12, 42, 16, 'M');
        m.Fill(38, 17, 39, 17, 'd');
        m.Fill(46, 12, 52, 16, 'M');
        m.Fill(48, 17, 49, 17, 'd');
        m.Fill(36, 21, 44, 27, 'U');
        m.Fill(39, 20, 40, 20, 'd');
        m.Fill(48, 21, 56, 27, 'U');
        m.Fill(51, 20, 52, 20, 'd');
        // escalinata que baja al salón del trono
        m.Stairs(60, 18, 66, 19, -1, 0, 0, 64, f => f + 640, Ash, Flag, "CEIL_BEAMS", 6);
        m.Room(new('R', 0, 1280, Ash, Flag, "CEIL_BEAMS", 4));
        m.Room(new('r', 128, 1280, Ash, "FLOOR_PLANKS", "CEIL_BEAMS", 2)); // estrado del trono
        m.Room(new('y', 64, 1280, Ash, Flag, "CEIL_BEAMS", 3));
        m.Fill(67, 10, 80, 30, 'R');
        m.Fill(71, 11, 76, 13, 'r');
        m.Fill(71, 14, 76, 14, 'y');
        foreach (var (x, y) in new[] { (69, 16), (78, 16), (69, 24), (78, 24) })
            m.Fill(x, y, x, y, '#');
        m.Room(new('w', 128, 640, Ash, "FLOOR_PLANKS", "CEIL_VAULT", 8, RoomKind.SecretDoor)); // detrás del trono
        m.Room(new('W', 128, 704, "WALL_BRICK", "FLOOR_PLANKS", "CEIL_VAULT", 12, RoomKind.Secret));
        // el estrado llega hasta la puerta secreta
        m.Fill(73, 9, 74, 9, 'w');
        m.Fill(71, 4, 76, 8, 'W');
        m.Fill(73, 10, 74, 10, 'r');
        // escalera de caracol: doce tramos de 2x2 alrededor de un macizo, de 576 a 1280
        m.Fill(21, 11, 22, 11, 'u');
        m.Fill(21, 10, 22, 10, 'd');
        var order = new[] { (2, 3), (1, 3), (0, 3), (0, 2), (0, 1), (0, 0), (1, 0), (2, 0), (3, 0), (3, 1), (3, 2), (3, 3) };
        for (int i = 0; i < order.Length; i++)
        {
            int f = 576 + 64 * i;
            char c = m.Def(f, f + 768, Ash, Flag, "CEIL_VAULT", 8);
            var (bx, by) = order[i];
            m.Fill(17 + 2 * bx, 2 + 2 * by, 18 + 2 * bx, 3 + 2 * by, c);
        }
        // arriba: pasillo al portón que da a las murallas
        m.Room(new('p', 1280, 2176, Ash, Flag, "CEIL_VAULT", 6));
        m.Room(new('X', 1280, 2176, "DOORFRAME", Flag, "DOORFRAME", 2, RoomKind.ExitDoor));
        m.Room(new('E', 1280, 2176, Ash, Flag, "CEIL_VAULT", 0, RoomKind.Exit));
        m.Fill(25, 8, 30, 9, 'p');
        m.Fill(31, 8, 31, 9, 'X');
        m.Fill(32, 6, 35, 11, 'E');

        m.Start = (19, 39, 1536);
        Many(m, 'c', (2, 16), (32, 39), (51, 13), (74, 12));
        foreach (
            var (k, x, y) in new[]
            {
                ('g', 12, 17),
                ('h', 27, 17),
                ('j', 20, 24),
                ('h', 15, 30),
                ('h', 16, 13),
                ('l', 24, 12),
                ('g', 8, 16),
                ('o', 31, 20),
                ('g', 4, 20),
                ('j', 28, 37),
                ('g', 17, 3),
                ('h', 23, 4),
                ('h', 45, 18),
                ('h', 56, 19),
                ('g', 40, 14),
                ('j', 50, 15),
                ('j', 40, 24),
                ('l', 43, 26),
                ('h', 50, 23),
                ('h', 54, 25),
                ('o', 52, 26),
                ('h', 70, 20),
                ('h', 77, 20),
                ('j', 72, 27),
                ('l', 68, 12),
                ('l', 79, 12),
                ('q', 73, 12),
            }
        )
            m.Put(x, y, k, 1536);
        Many(m, 'k', (26, 35), (31, 13)); // botiquines (+75), pocos
        Many(m, 'm', (5, 21), (30, 30), (18, 8), (58, 18), (79, 29), (37, 26)); // pociones (+50), lo habitual
        m.Put(37, 38, 's');
        m.Put(8, 12, 'x');
        m.Put(72, 6, 's');
        m.Put(75, 7, 'x');
        Many(m, 'a', (21, 37), (12, 31), (24, 9), (41, 13));
        Many(m, 'B', (36, 35), (18, 31), (27, 30), (55, 22));
        Many(m, 'C', (3, 21), (44, 22));
        Many(m, 'R', (24, 3), (73, 5), (68, 29));
        m.Put(17, 8, 'T');
        m.Put(31, 35, '4');
        m.Put(36, 36, '6');
        m.Put(2, 20, '5');
        m.Put(80, 29, '7');
        m.Put(56, 22, '8');
        Many(m, 'e', (22, 37), (19, 31), (69, 29));
        Many(m, 'r', (25, 34), (33, 34), (12, 24), (33, 40), (36, 21), (56, 27), (67, 10), (80, 10));
        Many(
            m,
            't',
            (14, 21),
            (25, 21),
            (14, 28),
            (25, 28),
            (12, 12),
            (27, 12),
            (16, 35),
            (23, 35),
            (1, 15),
            (5, 22),
            (25, 40),
            (35, 34),
            (17, 2),
            (24, 9),
            (28, 8),
            (35, 18),
            (44, 19),
            (57, 18),
            (36, 12),
            (46, 12),
            (44, 27),
            (48, 21),
            (67, 15),
            (80, 15),
            (67, 25),
            (80, 25),
            (69, 17),
            (78, 17),
            (71, 4)
        );
        Many(m, 'n', (16, 31), (23, 31), (8, 15), (70, 10), (77, 10));
        Many(m, 'b', (36, 39));
        return m;
    }

    /// <summary>
    /// Nivel 4: las murallas. Adarve con cuatro torres, el patio exterior con sus casas, el foso con su puente y la salida.
    /// </summary>
    public static GridMap Murallas()
    {
        var m = new GridMap(80, 40);
        // el recinto interior (se ve por encima de las almenas, no se baja) y el patio exterior
        m.Room(new('I', 0, 2048, Ash, "FLOOR_GRASS", "SKY", 12, Sky: true));
        m.Room(new('B', 0, 2048, Ash, "FLOOR_GRASS", "SKY", 10, Sky: true));
        m.Fill(1, 1, 78, 12, 'I');
        m.Fill(1, 17, 78, 30, 'B');
        // el adarve a 768, con almenas a los dos lados
        m.Room(new('W', 768, 2048, Ash, Flag, "SKY", 10, Sky: true));
        m.Fill(3, 14, 76, 15, 'W');
        m.Crenel(3, 13, 76, 13, 768, 10);
        m.Crenel(3, 16, 76, 16, 768, 10);
        // cuatro torres a 1024 que cortan el adarve; se sube y se baja por peldaños
        m.Room(new('T', 1024, 2048, Ash, Flag, "SKY", 10, Sky: true));
        foreach (int tx in new[] { 14, 30, 46, 62 })
        {
            m.Crenel(tx - 1, 11, tx + 4, 12, 1024, 10);
            m.Crenel(tx - 1, 17, tx + 4, 18, 1024, 10);
            m.Fill(tx, 12, tx + 3, 17, 'T');
            m.Crenel(tx - 1, 12, tx - 1, 12, 1024, 10, allMerlons: true);
            m.Crenel(tx + 4, 12, tx + 4, 12, 1024, 10, allMerlons: true);
            m.Crenel(tx - 1, 17, tx - 1, 17, 1024, 10, allMerlons: true);
            m.Crenel(tx + 4, 17, tx + 4, 17, 1024, 10, allMerlons: true);
            m.Stairs(tx - 3, 14, tx - 1, 15, 1, 0, 768, 64, f => 2048, Ash, Flag, "SKY", 10, sky: true);
            m.Stairs(tx + 4, 14, tx + 6, 15, -1, 0, 768, 64, f => 2048, Ash, Flag, "SKY", 10, sky: true);
            m.Crenel(tx - 3, 13, tx - 1, 13, 768, 10, allMerlons: true);
            m.Crenel(tx - 3, 16, tx - 1, 16, 768, 10, allMerlons: true);
            m.Crenel(tx + 4, 13, tx + 6, 13, 768, 10, allMerlons: true);
            m.Crenel(tx + 4, 16, tx + 6, 16, 768, 10, allMerlons: true);
        }
        // escalera larga del adarve al patio exterior, al final de la muralla
        m.Stairs(75, 16, 76, 26, 0, 1, 768, -64, f => 2048, Ash, Flag, "SKY", 10, sky: true);
        // la cabaña, la herrería, el cuartel y el pozo del patio
        m.Fill(1, 25, 10, 30, '#');
        m.Fill(29, 21, 38, 29, '#');
        m.Fill(50, 20, 62, 29, '#');
        m.Room(new('u', 0, 640, Ash, Flag, "CEIL_VAULT", 8));
        m.Room(new('D', 0, 640, "DOORFRAME", Flag, "DOORFRAME", 8, RoomKind.Door));
        m.Room(new('S', 0, 640, "WALL_BRICK", "FLOOR_PLANKS", "CEIL_BEAMS", 8));
        m.Room(new('F', 0, 640, "WALL_BRICK", "FLOOR_DIRT", "CEIL_BEAMS", 6));
        m.Room(new('K', 0, 640, "WALL_BRICK", "FLOOR_PLANKS", "CEIL_BEAMS", 6));
        m.Fill(2, 26, 8, 29, 'S');
        m.Fill(9, 27, 9, 28, 'D');
        m.Fill(10, 27, 10, 28, 'u');
        m.Fill(31, 22, 37, 28, 'F');
        m.Fill(30, 24, 30, 25, 'D');
        m.Fill(29, 24, 29, 25, 'u');
        m.Fill(52, 21, 61, 28, 'K');
        m.Fill(51, 24, 51, 25, 'D');
        m.Fill(50, 24, 50, 25, 'u');
        m.Room(new('j', 96, 2048, Ash, Flag, "SKY", 10, Sky: true));
        m.Fill(44, 24, 45, 25, 'j');
        // el foso, el puente y la barbacana
        m.Room(new('o', -1500, 2048, "WALL_ASHLAR_MOSS", "FLOOR_MUD", "SKY", 13, Sky: true));
        m.Flood(1, 31, 78, 38, -64);
        m.Room(new('k', 0, 2048, Ash, "FLOOR_PLANKS", "SKY", 10, Sky: true));
        m.Fill(1, 31, 78, 34, 'o');
        m.Fill(22, 31, 25, 34, 'k');
        // hacia el campo se ensancha
        m.Fill(1, 35, 17, 38, 'o');
        m.Fill(30, 35, 36, 38, 'o');
        m.Fill(45, 35, 78, 38, 'o');
        // peldaños para salir del foso, a los dos lados del puente
        m.Stairs(20, 31, 21, 34, 1, 0, -160, 53, f => 2048, Ash, "FLOOR_MUD", "SKY", 11, sky: true);
        m.Stairs(26, 31, 27, 34, -1, 0, -160, 53, f => 2048, Ash, "FLOOR_MUD", "SKY", 11, sky: true);
        m.Room(new('v', 0, 896, Ash, Flag, "CEIL_VAULT", 6));
        m.Room(new('X', 0, 896, "DOORFRAME", Flag, "DOORFRAME", 2, RoomKind.ExitDoor));
        m.Room(new('E', 0, 896, Ash, "FLOOR_GRASS", "CEIL_VAULT", 0, RoomKind.Exit));
        m.Fill(22, 35, 25, 36, 'v');
        m.Fill(22, 37, 25, 37, 'X');
        m.Fill(20, 38, 27, 38, 'E');
        // zona secreta: un túnel en la pared del foso, bajo el agua
        m.Room(new('Q', -1500, -900, Ash, "FLOOR_MUD", "CEIL_VAULT", 12, RoomKind.SecretDoor));
        m.Room(new('Z', -1500, 416, "WALL_RUBBLE_MOSS", "FLOOR_MUD", "CEIL_VAULT", 14, RoomKind.Secret));
        m.Fill(40, 35, 41, 35, 'Q');
        m.Fill(38, 36, 43, 38, 'Z');

        m.Start = (4, 14, 0);
        Many(m, 'c', (15, 13), (48, 16), (36, 27), (60, 27));
        foreach (
            var (k, x, y) in new[]
            {
                ('h', 22, 14),
                ('h', 40, 15),
                ('h', 56, 14),
                ('l', 72, 15),
                ('g', 16, 16),
                ('j', 31, 13),
                ('l', 47, 13),
                ('j', 63, 16),
                ('g', 10, 20),
                ('h', 20, 24),
                ('h', 26, 19),
                ('j', 38, 19),
                ('g', 14, 29),
                ('l', 46, 20),
                ('h', 66, 22),
                ('j', 70, 28),
                ('o', 58, 18),
                ('q', 24, 29),
                ('j', 33, 23),
                ('h', 35, 26),
                ('g', 6, 27),
                ('j', 54, 22),
                ('h', 59, 23),
                ('l', 57, 27),
                ('h', 23, 32),
                ('o', 40, 23),
            }
        )
            m.Put(x, y, k, 1024);
        Many(m, 'z', (5, 32), (12, 36), (32, 34), (44, 33), (52, 36), (62, 33), (72, 36), (39, 36)); // pirañas en el foso
        Many(m, 'k', (35, 27), (54, 27)); // botiquines (+75), pocos
        Many(m, 'm', (5, 29), (45, 29), (24, 15), (77, 29)); // pociones (+50), lo habitual
        m.Put(39, 37, 's');
        m.Put(42, 37, 'x');
        m.Put(64, 14, 's');
        Many(m, 'a', (6, 15), (20, 28));
        Many(m, 'B', (17, 15), (60, 22), (70, 15));
        Many(m, 'C', (34, 22), (53, 28));
        Many(m, 'R', (32, 12), (41, 36), (48, 12));
        Many(m, 'T', (7, 29), (61, 21));
        m.Put(42, 20, '5');
        m.Put(40, 36, '6');
        m.Put(12, 20, '7');
        m.Put(55, 25, '4');
        m.Put(61, 22, '8');
        Many(m, 'e', (18, 15), (35, 22), (71, 15));
        Many(m, 'r', (18, 22), (19, 22), (37, 22), (2, 2), (3, 2), (40, 10), (8, 2), (61, 28));
        Many(
            m,
            't',
            (2, 26),
            (8, 26),
            (31, 22),
            (37, 28),
            (11, 26),
            (28, 22),
            (28, 27),
            (21, 34),
            (26, 34),
            (49, 22),
            (49, 27),
            (52, 21),
            (61, 21)
        );
        Many(m, 'b', (43, 38));
        return m;
    }

    /// <summary>
    /// Nivel 5: las catacumbas. Osarios de calaveras, la cripta de los abades, el gran osario con galería, un canal hundido, la
    /// fosa común y la cripta del obispo.
    /// </summary>
    public static GridMap Catacumbas()
    {
        const string Bone = "WALL_BONES";
        var m = new GridMap(80, 48);
        m.Room(new('A', 0, 640, "WALL_RUBBLE", "FLOOR_DIRT", "CEIL_VAULT", 10));
        m.Room(new('C', 0, 640, Bone, Flag, "CEIL_VAULT", 10));
        m.Room(new('D', 0, 640, "DOORFRAME", Flag, "DOORFRAME", 8, RoomKind.Door));
        m.Room(new('u', 0, 640, Bone, Flag, "CEIL_VAULT", 8));
        m.Room(new('K', 0, 896, "WALL_ASHLAR_MOSS", Flag, "CEIL_VAULT", 8));
        m.Room(new('H', 0, 1536, Bone, "FLOOR_DIRT", "CEIL_VAULT", 6));
        m.Room(new('G', 448, 1536, Bone, "FLOOR_PLANKS", "CEIL_VAULT", 6));
        m.Room(new('b', 0, 640, "WALL_RUBBLE_MOSS", Flag, "CEIL_VAULT", 12));
        m.Room(new('L', -256, 640, "WALL_RUBBLE_MOSS", "FLOOR_MUD", "CEIL_VAULT", 14));
        m.Room(new('c', -256, 384, Bone, "FLOOR_DIRT", "CEIL_VAULT", 14));
        m.Room(new('O', -256, 512, Bone, "FLOOR_DIRT", "CEIL_VAULT", 16));
        m.Room(new('R', -256, 1024, "WALL_ASHLAR_MOSS", Flag, "CEIL_VAULT", 10));
        m.Room(new('p', -192, 1024, "WALL_ASHLAR", Flag, "CEIL_VAULT", 8));
        m.Room(new('q', -128, 1024, "WALL_ASHLAR", Flag, "CEIL_VAULT", 6));
        m.Room(new('v', -256, 512, Ash, Flag, "CEIL_VAULT", 6));
        m.Room(new('X', -256, 512, "DOORFRAME", Flag, "DOORFRAME", 2, RoomKind.ExitDoor));
        m.Room(new('E', -256, 512, Ash, Flag, "CEIL_VAULT", 0, RoomKind.Exit));
        m.Room(new('Q', -256, 256, Bone, "FLOOR_DIRT", "CEIL_VAULT", 12, RoomKind.SecretDoor));
        m.Room(new('Z', -256, 320, Bone, "FLOOR_DIRT", "CEIL_VAULT", 14, RoomKind.Secret));
        // arriba: la cripta del principio, el osario, la cripta de los abades y el gran osario con su galería
        m.Fill(2, 2, 9, 9, 'A');
        m.Fill(10, 5, 27, 6, 'C');
        m.Fill(28, 5, 28, 6, 'D');
        m.Fill(29, 5, 29, 6, 'u');
        m.Fill(30, 2, 41, 10, 'K');
        m.Fill(42, 5, 42, 6, 'u');
        m.Fill(43, 5, 43, 6, 'D');
        m.Fill(44, 5, 55, 6, 'C');
        m.Fill(56, 2, 77, 18, 'H');
        m.Fill(56, 2, 77, 4, 'G');
        m.Fill(75, 2, 77, 18, 'G');
        m.Stairs(58, 5, 59, 11, 0, -1, 0, 64, f => 1536, Bone, "FLOOR_PLANKS", "CEIL_VAULT", 7);
        foreach (var (x, y) in new[] { (63, 9), (69, 9), (63, 14), (69, 14) })
            m.Fill(x, y, x, y, '#'); // pilares
        // de la cripta de los abades, al sur, hasta el canal
        m.Fill(35, 11, 36, 11, 'u');
        m.Fill(35, 12, 36, 12, 'D');
        m.Fill(35, 13, 36, 18, 'C');
        m.Fill(20, 19, 60, 20, 'b');
        m.Fill(20, 21, 60, 24, 'L');
        m.Stairs(20, 21, 23, 24, -1, 0, -256, 64, f => 640, "WALL_RUBBLE_MOSS", Flag, "CEIL_VAULT", 13);
        m.Stairs(57, 21, 60, 24, 1, 0, -256, 64, f => 640, "WALL_RUBBLE_MOSS", Flag, "CEIL_VAULT", 13);
        // abajo: la fosa común, la cripta del obispo con su estrado y la salida
        m.Fill(24, 25, 25, 27, 'c');
        m.Fill(50, 25, 51, 29, 'c');
        m.Fill(6, 28, 30, 44, 'O');
        foreach (var (x, y) in new[] { (10, 32), (10, 38), (16, 32), (16, 38), (22, 32), (22, 38), (27, 35) })
            m.Fill(x, y, x, y, '#');
        m.Fill(40, 30, 72, 45, 'R');
        m.Fill(50, 34, 62, 42, 'p');
        m.Fill(52, 36, 60, 40, 'q');
        foreach (var (x, y) in new[] { (44, 34), (44, 41), (67, 34), (67, 41) })
            m.Fill(x, y, x + 1, y, '#');
        m.Fill(31, 36, 39, 37, 'c');
        m.Fill(73, 37, 73, 38, 'v');
        m.Fill(74, 37, 74, 38, 'X');
        m.Fill(75, 36, 78, 39, 'E');
        m.Fill(5, 35, 5, 36, 'Q');
        m.Fill(1, 32, 4, 39, 'Z');

        m.Start = (5, 5, 0);
        Many(m, 'c', (39, 8), (76, 12), (8, 42), (56, 38));
        foreach (
            var (k, x, y) in new[]
            {
                ('g', 33, 4),
                ('h', 38, 3),
                ('j', 34, 9),
                ('g', 50, 6),
                ('g', 20, 6),
                ('h', 62, 11),
                ('j', 68, 16),
                ('g', 65, 7),
                ('l', 71, 12),
                ('o', 66, 3),
                ('l', 76, 16),
                ('h', 60, 3),
                ('g', 30, 22),
                ('g', 45, 23),
                ('j', 40, 22),
                ('h', 52, 20),
                ('g', 12, 30),
                ('h', 20, 35),
                ('o', 26, 42),
                ('j', 14, 41),
                ('g', 24, 30),
                ('l', 8, 30),
                ('h', 45, 32),
                ('l', 68, 33),
                ('j', 66, 43),
                ('q', 58, 39),
                ('g', 44, 44),
                ('h', 70, 39),
                ('o', 48, 37),
            }
        )
            m.Put(x, y, k, 512);
        Many(m, 'a', (7, 7), (25, 6), (40, 4), (30, 23));
        Many(m, 'B', (32, 9), (63, 17), (20, 42));
        Many(m, 'C', (70, 3), (47, 31));
        Many(m, 'R', (76, 5), (71, 44));
        Many(m, 'T', (28, 43));
        Many(m, 'e', (46, 31), (12, 43), (60, 3));
        Many(m, 'k', (59, 17)); // botiquines (+75), pocos
        Many(m, 'm', (3, 3), (18, 43), (62, 44), (36, 15)); // pociones (+50), lo habitual
        m.Put(2, 38, 'k');
        m.Put(3, 33, 's');
        m.Put(2, 35, 'x');
        m.Put(8, 3, '3');
        m.Put(64, 3, '6');
        m.Put(70, 44, '8');
        m.Put(48, 44, '5');
        Many(m, 'b', (14, 6), (20, 5), (48, 5), (12, 36), (27, 40), (45, 40), (8, 34), (60, 12));
        Many(
            m,
            't',
            (2, 5),
            (9, 2),
            (30, 3),
            (41, 8),
            (56, 16),
            (77, 8),
            (6, 30),
            (30, 30),
            (40, 33),
            (72, 32),
            (20, 19),
            (60, 19),
            (24, 26)
        );
        Many(m, 'r', (41, 44), (7, 44), (31, 2), (57, 2));
        Many(m, 'n', (33, 2), (38, 2));
        return m;
    }

    /// <summary>
    /// Nivel 6: el cementerio, de noche. Hileras de lápidas, tumbas abiertas, cuatro mausoleos (un cofre en cada uno) y la
    /// capilla con su cripta.
    /// </summary>
    public static GridMap Cementerio()
    {
        const string Moss = "WALL_ASHLAR_MOSS";
        var m = new GridMap(84, 58);
        m.Room(new('F', 0, 2048, Moss, "FLOOR_GRASS", "SKY", 12, Sky: true));
        m.Room(new('p', 0, 2048, Moss, "FLOOR_MUD", "SKY", 11, Sky: true));
        m.Room(new('T', 192, 2048, Ash, Flag, "SKY", 10, Sky: true)); // lápidas
        m.Room(new('o', -64, 2048, Moss, "FLOOR_MUD", "SKY", 14, Sky: true)); // tumbas abiertas
        m.Room(new('M', 0, 640, Ash, Flag, "CEIL_VAULT", 10));
        m.Room(new('D', 0, 640, "DOORFRAME", Flag, "DOORFRAME", 8, RoomKind.Door));
        m.Room(new('u', 0, 640, Ash, Flag, "CEIL_VAULT", 8));
        m.Room(new('K', 0, 1280, Moss, Flag, "CEIL_BEAMS", 6));
        m.Room(new('Y', -512, 256, "WALL_BONES", "FLOOR_DIRT", "CEIL_VAULT", 14));
        m.Room(new('v', 0, 896, Ash, Flag, "CEIL_VAULT", 6));
        m.Room(new('X', 0, 896, "DOORFRAME", Flag, "DOORFRAME", 2, RoomKind.ExitDoor));
        m.Room(new('E', 0, 896, Ash, "FLOOR_GRASS", "CEIL_VAULT", 0, RoomKind.Exit));
        m.Room(new('Q', 0, 512, Ash, Flag, "CEIL_VAULT", 8, RoomKind.SecretDoor));
        m.Room(new('Z', 0, 576, Ash, Flag, "CEIL_VAULT", 12, RoomKind.Secret));
        m.Fill(1, 1, 82, 52, 'F');
        m.Fill(40, 1, 43, 52, 'p');
        m.Fill(1, 26, 82, 29, 'p');
        // lápidas en hileras por los cuatro cuadros
        foreach (int y in new[] { 17, 21 })
            for (int x = 4; x <= 37; x += 3)
                m.Fill(x, y, x, y, 'T');
        foreach (int y in new[] { 17, 21 })
            for (int x = 47; x <= 80; x += 3)
                m.Fill(x, y, x, y, 'T');
        foreach (int y in new[] { 5, 9 })
            for (int x = 47; x <= 62; x += 4)
                m.Fill(x, y, x, y, 'T');
        foreach (int y in new[] { 32, 36 })
            for (int x = 4; x <= 37; x += 3)
                m.Fill(x, y, x, y, 'T');
        foreach (int y in new[] { 32, 36 })
            for (int x = 47; x <= 80; x += 3)
                m.Fill(x, y, x, y, 'T');
        foreach (int y in new[] { 43, 48 })
            for (int x = 47; x <= 62; x += 4)
                m.Fill(x, y, x, y, 'T');
        foreach (int x in new[] { 20, 24, 28, 32, 36 })
            m.Fill(x, 50, x, 50, 'T');
        foreach (var (x, y) in new[] { (24, 44), (30, 47), (50, 45), (56, 51), (34, 41), (60, 39), (20, 24), (66, 24) })
            m.Fill(x, y, x + 1, y, 'o');
        // los cuatro mausoleos: muros de piedra, la sala y una puerta con su umbral
        void Mausoleum(int x0, int y0, bool doorSouth)
        {
            m.Fill(x0, y0, x0 + 11, y0 + 9, '#');
            m.Fill(x0 + 1, y0 + 1, x0 + 10, y0 + 8, 'M');
            int dy = doorSouth ? y0 + 9 : y0,
                uy = doorSouth ? y0 + 10 : y0 - 1;
            m.Fill(x0 + 5, dy, x0 + 6, dy, 'D');
            m.Fill(x0 + 5, uy, x0 + 6, uy, 'u');
        }
        Mausoleum(5, 4, true);
        Mausoleum(66, 4, true);
        Mausoleum(5, 40, false);
        Mausoleum(66, 40, false);
        // la capilla, con la escalera que baja a la cripta (bajo tierra, al oeste)
        m.Fill(30, 3, 53, 18, '#');
        m.Fill(31, 4, 52, 17, 'K');
        m.Fill(40, 18, 43, 18, 'D');
        m.Fill(40, 19, 43, 19, 'u');
        m.Fill(40, 17, 43, 17, 'u');
        m.Fill(19, 3, 29, 13, '#');
        m.Fill(20, 4, 29, 12, 'Y');
        m.Fill(30, 6, 30, 7, 'Y');
        m.Stairs(31, 6, 38, 7, 1, 0, -512, 64, f => f + 768, "WALL_BONES", Flag, "CEIL_VAULT", 10);
        foreach (var (x, y) in new[] { (35, 11), (48, 11), (35, 14), (48, 14) })
            m.Fill(x, y, x, y, '#');
        // la puerta del cementerio, al sur
        m.Fill(40, 53, 43, 53, 'v');
        m.Fill(40, 54, 43, 54, 'X');
        m.Fill(39, 55, 44, 56, 'E');
        // zona secreta: detrás del mausoleo del nordeste
        m.Fill(78, 3, 82, 14, '#');
        m.Fill(77, 8, 77, 9, 'Q');
        m.Fill(78, 6, 81, 11, 'Z');

        m.Start = (2, 27, 0);
        Many(m, 'c', (13, 7), (69, 7), (13, 46), (69, 46));
        foreach (
            var (k, x, y) in new[]
            {
                ('g', 12, 24),
                ('h', 22, 19),
                ('j', 30, 23),
                ('g', 34, 15),
                ('h', 8, 34),
                ('g', 18, 38),
                ('j', 28, 34),
                ('l', 36, 45),
                ('o', 24, 52),
                ('h', 50, 19),
                ('j', 60, 23),
                ('l', 72, 19),
                ('g', 55, 7),
                ('o', 62, 11),
                ('h', 52, 34),
                ('j', 64, 38),
                ('l', 78, 34),
                ('g', 56, 47),
                ('o', 80, 51),
                ('h', 8, 9),
                ('j', 70, 10),
                ('g', 10, 44),
                ('h', 72, 44),
                ('q', 41, 10),
                ('j', 36, 8),
                ('l', 48, 8),
                ('g', 24, 8),
                ('h', 26, 10),
                ('g', 41, 40),
                ('l', 42, 24),
                ('q', 74, 27),
            }
        )
            m.Put(x, y, k, 1024);
        Many(m, 'a', (6, 30), (38, 52), (25, 5));
        Many(m, 'B', (20, 30), (60, 30), (33, 16), (75, 52));
        Many(m, 'C', (46, 23), (14, 50));
        Many(m, 'R', (50, 5), (22, 11), (80, 2));
        Many(m, 'T', (36, 30));
        Many(m, 'e', (4, 23), (79, 23), (45, 15), (28, 48));
        Many(m, 'k', (71, 6)); // botiquines (+75), pocos
        Many(m, 'm', (10, 6), (10, 47), (71, 47), (44, 33), (21, 6)); // pociones (+50), lo habitual
        m.Put(79, 7, 's');
        m.Put(80, 10, 'x');
        m.Put(79, 10, 'k');
        m.Put(38, 33, '7');
        m.Put(45, 30, '8');
        m.Put(33, 16, '4');
        Many(m, 'b', (24, 46), (31, 47), (51, 45), (57, 51), (22, 7), (27, 11), (25, 9));
        Many(
            m,
            't',
            (31, 4),
            (52, 4),
            (31, 17),
            (52, 17),
            (6, 5),
            (15, 5),
            (67, 5),
            (76, 5),
            (6, 48),
            (15, 48),
            (67, 48),
            (76, 48),
            (20, 4),
            (29, 12)
        );
        Many(m, 'r', (51, 16), (32, 16));
        Many(m, 'n', (36, 4), (47, 4));
        return m;
    }

    /// <summary>
    /// Nivel 7: las minas de hierro. La boca de la mina, una caverna enorme con un abismo y un puente de tablas, repisas altas,
    /// la fragua y el almacén.
    /// </summary>
    public static GridMap Minas()
    {
        const string Cave = "WALL_CAVE";
        var m = new GridMap(80, 50);
        m.Room(new('G', 0, 640, Cave, "FLOOR_DIRT", "CEIL_BEAMS", 12));
        m.Room(new('V', 0, 1792, Cave, "FLOOR_DIRT", "CEIL_VAULT", 10));
        // el lago
        m.Room(new('P', -2000, 1792, Cave, "FLOOR_MUD", "CEIL_VAULT", 15));
        m.Flood(32, 13, 56, 37, -472);
        m.Room(new('B', 0, 1792, Cave, "FLOOR_PLANKS", "CEIL_VAULT", 10));
        m.Room(new('U', 512, 1792, Cave, "FLOOR_PLANKS", "CEIL_VAULT", 8));
        m.Room(new('g', 512, 1152, Cave, "FLOOR_DIRT", "CEIL_BEAMS", 10));
        m.Room(new('F', 0, 896, "WALL_BRICK", Flag, "CEIL_BEAMS", 6));
        m.Room(new('S', 0, 640, "WALL_BRICK", "FLOOR_PLANKS", "CEIL_BEAMS", 8));
        m.Room(new('D', 0, 640, "DOORFRAME", Flag, "DOORFRAME", 8, RoomKind.Door));
        m.Room(new('u', 0, 640, Cave, "FLOOR_DIRT", "CEIL_BEAMS", 8));
        m.Room(new('X', 0, 896, "DOORFRAME", Flag, "DOORFRAME", 2, RoomKind.ExitDoor));
        m.Room(new('E', 0, 896, Cave, "FLOOR_DIRT", "CEIL_BEAMS", 0, RoomKind.Exit));
        m.Room(new('Q', 0, 512, Cave, "FLOOR_DIRT", "CEIL_BEAMS", 10, RoomKind.SecretDoor));
        m.Room(new('Z', 0, 576, Cave, "FLOOR_DIRT", "CEIL_BEAMS", 14, RoomKind.Secret));
        // la boca de la mina y la galería hasta la caverna
        m.Fill(2, 20, 11, 27, 'G');
        m.Fill(12, 22, 25, 23, 'G');
        m.Fill(6, 19, 7, 19, 'Q');
        m.Fill(4, 14, 9, 18, 'Z');
        // la caverna: el abismo, el puente y la rampa que sube del fondo
        m.Fill(26, 8, 62, 40, 'V');
        m.Fill(32, 13, 56, 37, 'P');
        m.Fill(32, 23, 56, 24, 'B');
        m.Stairs(49, 32, 56, 33, 1, 0, -512, 64, f => 1792, Cave, "FLOOR_DIRT", "CEIL_VAULT", 14);
        m.Stairs(32, 15, 39, 16, -1, 0, -512, 64, f => 1792, Cave, "FLOOR_DIRT", "CEIL_VAULT", 14); // y otra en la mitad norte del abismo
        foreach (var (x, y) in new[] { (30, 30), (31, 30), (58, 16), (58, 17), (30, 36), (58, 36) })
            m.Fill(x, y, x, y, '#');
        // repisa alta al norte, con su escalera; sigue por una galería alta y baja a la fragua
        m.Fill(26, 8, 62, 10, 'U');
        m.Stairs(28, 11, 29, 18, 0, -1, 0, 64, f => 1792, Cave, "FLOOR_PLANKS", "CEIL_VAULT", 9);
        m.Fill(63, 8, 74, 9, 'g');
        m.Fill(73, 10, 74, 20, 'g');
        m.Stairs(73, 21, 74, 28, 0, -1, 0, 64, f => f + 640, Cave, "FLOOR_DIRT", "CEIL_BEAMS", 9);
        m.Fill(66, 29, 78, 40, 'F');
        m.Fill(63, 32, 64, 33, 'G');
        m.Fill(65, 32, 65, 33, 'D');
        m.Fill(66, 32, 66, 33, 'u');
        // el almacén, al sur de la caverna
        m.Fill(30, 41, 31, 44, 'G');
        m.Fill(30, 45, 31, 45, 'D');
        m.Fill(24, 46, 40, 48, 'S');
        // salida: el pozo de la fragua
        m.Fill(71, 41, 72, 41, 'X');
        m.Fill(70, 42, 73, 45, 'E');

        m.Start = (4, 23, 0);
        Many(m, 'c', (40, 29), (60, 9), (37, 47), (75, 37));
        foreach (
            var (k, x, y) in new[]
            {
                ('h', 20, 22),
                ('g', 24, 23),
                ('h', 30, 13),
                ('j', 30, 25),
                ('g', 28, 38),
                ('l', 59, 20),
                ('h', 58, 28),
                ('j', 55, 39),
                ('g', 29, 33),
                ('o', 40, 9),
                ('l', 50, 9),
                ('h', 34, 9),
                ('q', 58, 9),
                ('o', 46, 9),
                ('g', 30, 20),
                ('g', 58, 32),
                ('j', 44, 12),
                ('h', 68, 9),
                ('g', 73, 15),
                ('j', 70, 31),
                ('l', 76, 34),
                ('h', 68, 38),
                ('q', 72, 36),
                ('o', 77, 30),
                ('g', 26, 47),
                ('h', 33, 46),
                ('j', 39, 47),
            }
        )
            m.Put(x, y, k, 0);
        Many(m, 'a', (3, 21), (27, 22), (60, 39));
        Many(m, 'B', (10, 26), (61, 30), (69, 9), (38, 46));
        Many(m, 'C', (27, 39), (26, 9));
        Many(m, 'R', (62, 8), (78, 29), (42, 31));
        Many(m, 'T', (55, 9), (25, 47));
        Many(m, 'e', (61, 12), (37, 31), (67, 40), (73, 12));
        Many(m, 'z', (42, 20), (47, 17), (53, 20), (36, 28), (45, 29), (52, 28), (40, 35)); // pirañas
        Many(m, 'k', (62, 24)); // botiquines (+75), pocos
        Many(m, 'm', (2, 27), (27, 14), (77, 40), (40, 33), (32, 48)); // pociones (+50), lo habitual
        m.Put(5, 15, 's');
        m.Put(8, 17, 'x');
        m.Put(5, 17, 'k');
        m.Put(11, 20, '5');
        m.Put(39, 33, '6');
        m.Put(36, 9, '8');
        Many(m, 'r', (60, 38), (61, 38), (27, 28), (76, 29), (77, 29), (24, 48), (40, 48), (60, 39));
        Many(m, 'b', (38, 20), (48, 30), (43, 33));
        Many(m, 't', (2, 22), (11, 25), (26, 12), (62, 14), (26, 34), (62, 34), (66, 30), (78, 35), (24, 47), (40, 47), (74, 12), (63, 9));
        return m;
    }

    /// <summary>
    /// Nivel 8: el salón del Señor. Antecámara, sala de paso, dos alas con galerías (las cuatro piezas) y el salón del trono con
    /// columnas, balcones y el Señor de la Fortaleza.
    /// </summary>
    public static GridMap Senor()
    {
        var m = new GridMap(84, 60);
        m.Room(new('A', 0, 896, Ash, Flag, "CEIL_BEAMS", 8));
        m.Room(new('C', 0, 640, "WALL_BRICK", Flag, "CEIL_VAULT", 8));
        m.Room(new('J', 0, 896, Ash, Flag, "CEIL_VAULT", 6));
        m.Room(new('D', 0, 640, "DOORFRAME", Flag, "DOORFRAME", 6, RoomKind.Door));
        m.Room(new('u', 0, 640, Ash, Flag, "CEIL_VAULT", 6));
        m.Room(new('L', 0, 1024, "WALL_BRICK", "FLOOR_PLANKS", "CEIL_BEAMS", 6));
        m.Room(new('R', 0, 1024, "WALL_ASHLAR_MOSS", Flag, "CEIL_BEAMS", 6));
        m.Room(new('U', 512, 1024, "WALL_BRICK", "FLOOR_PLANKS", "CEIL_BEAMS", 4));
        m.Room(new('T', 0, 2048, Ash, Flag, "CEIL_VAULT", 4));
        m.Room(new('b', 640, 2048, Ash, "FLOOR_PLANKS", "CEIL_VAULT", 4));
        m.Room(new('z', 64, 2048, Ash, Flag, "CEIL_VAULT", 2));
        m.Room(new('y', 128, 2048, Ash, "FLOOR_PLANKS", "CEIL_VAULT", 0));
        m.Room(new('v', 128, 768, Ash, Flag, "CEIL_VAULT", 4));
        m.Room(new('X', 128, 768, "DOORFRAME", Flag, "DOORFRAME", 0, RoomKind.ExitDoor));
        m.Room(new('E', 128, 768, Ash, Flag, "CEIL_VAULT", 0, RoomKind.Exit));
        m.Room(new('Q', 0, 512, "WALL_BRICK", Flag, "CEIL_VAULT", 8, RoomKind.SecretDoor));
        m.Room(new('Z', 0, 576, "WALL_BRICK", Flag, "CEIL_VAULT", 12, RoomKind.Secret));
        // antecámara, pasillo y la sala de paso
        m.Fill(36, 50, 47, 57, 'A');
        m.Fill(40, 44, 43, 49, 'C');
        m.Fill(20, 38, 63, 43, 'J');
        // las dos alas, cada una con su galería alta y su escalera
        m.Fill(19, 40, 19, 41, 'u');
        m.Fill(18, 40, 18, 41, 'D');
        m.Fill(17, 40, 17, 41, 'u');
        m.Fill(4, 30, 16, 52, 'L');
        m.Fill(64, 40, 64, 41, 'u');
        m.Fill(65, 40, 65, 41, 'D');
        m.Fill(66, 40, 66, 41, 'u');
        m.Fill(67, 30, 79, 52, 'R');
        m.Fill(4, 30, 16, 33, 'U');
        m.Fill(67, 30, 79, 33, 'U');
        m.Stairs(5, 34, 6, 41, 0, -1, 0, 64, f => 1024, "WALL_BRICK", "FLOOR_PLANKS", "CEIL_BEAMS", 5);
        m.Stairs(77, 34, 78, 41, 0, -1, 0, 64, f => 1024, "WALL_ASHLAR_MOSS", "FLOOR_PLANKS", "CEIL_BEAMS", 5);
        foreach (var (x, y) in new[] { (10, 38), (10, 45), (72, 38), (72, 45) })
            m.Fill(x, y, x + 1, y + 1, '#');
        // el salón del trono: la gran puerta, columnas, balcones a los lados y el estrado del trono
        m.Fill(40, 37, 43, 37, 'u');
        m.Fill(40, 36, 43, 36, 'D');
        m.Fill(40, 35, 43, 35, 'u');
        m.Fill(16, 6, 67, 34, 'T');
        foreach (int x in new[] { 24, 32, 50, 58 })
        foreach (int y in new[] { 13, 21, 28 })
            m.Fill(x, y, x + 1, y + 1, '#');
        m.Fill(16, 6, 18, 23, 'b');
        m.Fill(65, 6, 67, 23, 'b');
        m.Stairs(16, 24, 18, 33, 0, -1, 0, 64, f => 2048, Ash, "FLOOR_PLANKS", "CEIL_VAULT", 4);
        m.Stairs(65, 24, 67, 33, 0, -1, 0, 64, f => 2048, Ash, "FLOOR_PLANKS", "CEIL_VAULT", 4);
        m.Fill(32, 6, 51, 12, 'z');
        m.Fill(34, 6, 49, 10, 'y');
        m.Fill(40, 5, 43, 5, 'v');
        m.Fill(40, 4, 43, 4, 'X');
        m.Fill(39, 1, 44, 3, 'E');
        // zona secreta, al sur de la sala de paso
        m.Fill(25, 44, 26, 44, 'Q');
        m.Fill(22, 45, 29, 48, 'Z');

        m.Start = (41, 55, 1536);
        Many(m, 'c', (10, 31), (73, 31), (10, 50), (73, 50));
        m.Put(41, 8, 'W', 512); // el Señor de la Fortaleza, en su trono
        foreach (
            var (k, x, y) in new[]
            {
                ('g', 34, 41),
                ('h', 48, 40),
                ('h', 25, 40),
                ('j', 58, 41),
                ('l', 30, 42),
                ('g', 52, 39),
                ('h', 8, 48),
                ('j', 13, 44),
                ('g', 6, 36),
                ('o', 12, 31),
                ('l', 7, 31),
                ('q', 14, 50),
                ('h', 75, 48),
                ('j', 70, 44),
                ('g', 77, 36),
                ('o', 71, 31),
                ('l', 76, 31),
                ('q', 69, 50),
                ('q', 17, 10),
                ('q', 66, 10),
                ('l', 17, 18),
                ('l', 66, 18),
                ('o', 17, 14),
                ('o', 66, 14),
                ('j', 28, 30),
                ('j', 55, 30),
                ('h', 36, 20),
                ('h', 47, 20),
            }
        )
            m.Put(x, y, k, 512);
        Many(m, 'a', (37, 56), (22, 42), (8, 51));
        Many(m, 'B', (46, 56), (61, 42), (75, 51), (14, 36));
        Many(m, 'C', (5, 44), (78, 44), (21, 39));
        Many(m, 'R', (16, 31), (67, 31), (62, 38), (5, 31), (78, 31));
        Many(m, 'T', (24, 47), (28, 46));
        Many(m, 'e', (12, 33), (71, 33), (42, 40), (36, 30), (47, 30), (23, 46));
        Many(m, 'k', (45, 50), (4, 52)); // botiquines (+75), pocos
        Many(m, 'm', (38, 50), (20, 43), (63, 43), (79, 52), (20, 33), (63, 33), (17, 7), (66, 7)); // pociones (+50), lo habitual
        m.Put(41, 41, 's');
        m.Put(27, 47, 'x');
        m.Put(22, 48, 'k');
        m.Put(26, 46, 's');
        m.Put(36, 53, '8');
        m.Put(47, 53, '6');
        m.Put(9, 41, '7');
        m.Put(74, 41, '5');
        Many(
            m,
            't',
            (36, 51),
            (47, 51),
            (20, 38),
            (63, 38),
            (4, 40),
            (79, 40),
            (16, 34),
            (67, 34),
            (30, 6),
            (53, 6),
            (16, 20),
            (67, 20),
            (39, 1),
            (44, 1)
        );
        Many(m, 'n', (35, 6), (38, 6), (45, 6), (48, 6), (24, 34), (59, 34));
        Many(m, 'r', (37, 57), (46, 57), (5, 52), (78, 52));
        return m;
    }
}

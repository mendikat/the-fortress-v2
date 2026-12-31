# The Fortress, versión de Unity

Versión paralela del juego de DOS (`F:\mendikat\the-fortress`). Lee directamente sus mapas, dibujos, paleta y sonidos,
que están en `Assets/StreamingAssets/fort`. Si cambian en el juego de DOS, basta con copiar aquí los ficheros de `run/`
(y, si cambian los números de las teselas, rehacer `Assets/Scripts/Tiles.cs` a partir de `game/TILES.H`).

- Editor: Unity 6000.3.31f1. Escena: `Assets/Scenes/Fortress.unity`; se juega con Play.
- Compilar: menú **Fortress > Compilar para Windows**; el juego sale en `Build/Fortress.exe`.
- Prueba automática: `Build/Fortress.exe -prueba carpeta` recorre el juego y deja capturas y `informe.txt`.
  Con `-solo menus`, `-solo juego` o `-solo niveles` hace solo esa parte; `-solo ritmo` mide los milisegundos por fotograma y `-clasicos` usa los gráficos de DOS.
- Gráficos mejorados: `Hd.cs`, `HdView.cs` y los sombreadores `*HD`. Sus dibujos están en `Assets/StreamingAssets/hd/ARTE.HD`, que hace
  `tools/arte-hd` (copia de `tools/forge` del juego de DOS que pinta a x4): `dotnet run -c Release`, un minuto. Se cambia en el menú, en **Gráficos**.

Los menús (principal y de pausa, con Esc) son los del juego de DOS, ampliados, y van con el teclado o el ratón: nueva partida, cargar,
guardar, volumen, sensibilidad y teclas, gráficos (mejorados o clásicos) y récords (los ocho mejores). En **Sensibilidad y teclas** se elige
la sensibilidad del ratón, con una barra, y el juego de teclas; en **Volumen**, los efectos y la música.

| Acción | Teclas estándar | Teclas clásicas (las de DOS) |
|---|---|---|
| moverse | W A S D, flechas arriba y abajo | flechas arriba y abajo, W y S |
| paso lateral | A y D | `,` y `.` |
| mirar | ratón, flechas izquierda y derecha | flechas izquierda y derecha, Re Pág y Av Pág, O y L, Inicio (centrar), ratón |
| disparar | botón izquierdo | Ctrl, botón izquierdo |
| abrir puertas y cofres | E, botón derecho | Espacio, E, Intro, botón derecho |
| saltar; en el agua, subir | Espacio | A |
| agacharse; en el agua, bucear | Ctrl o C | Z |
| correr / correr siempre | Mayús / Bloq Mayús | Mayús / Bloq Mayús |
| recargar, elegir arma | R, 1 a 9 o rueda | R, 1 a 9 o rueda |
| pausa | Esc | Esc |
| ir al final del juego | F | F |

Motor original: Build, (c) 1993-1997 Ken Silverman (`BUILDLIC.TXT`). Aquí solo se usan sus formatos de fichero.

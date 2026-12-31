# The Fortress, versión de Unity

Versión paralela del juego de DOS (`F:\mendikat\the-fortress`). Lee directamente sus mapas, dibujos, paleta y sonidos,
que están en `Assets/StreamingAssets/fort`. Si cambian en el juego de DOS, basta con copiar aquí los ficheros de `run/`
(y, si cambian los números de las teselas, rehacer `Assets/Scripts/Tiles.cs` a partir de `game/TILES.H`).

- Editor: Unity 6000.3.31f1. Escena: `Assets/Scenes/Fortress.unity`; se juega con Play.
- Compilar: menú **Fortress > Compilar para Windows**; el juego sale en `Build/Fortress.exe`.
- Prueba automática: `Build/Fortress.exe -prueba carpeta` recorre el juego y deja capturas y `informe.txt`.

| Tecla | Acción |
|---|---|
| W A S D o flechas arriba y abajo | moverse |
| Ratón o flechas izquierda y derecha | mirar |
| Botón izquierdo | disparar |
| E o botón derecho | abrir puertas y cofres |
| Espacio | saltar; en el agua, subir |
| Ctrl o C | agacharse; en el agua, bucear |
| Mayús / Bloq Mayús | correr / correr siempre |
| R, 1 a 9 o rueda | recargar, elegir arma |
| Esc | pausa |

Motor original: Build, (c) 1993-1997 Ken Silverman (`BUILDLIC.TXT`). Aquí solo se usan sus formatos de fichero.

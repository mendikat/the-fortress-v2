# The Fortress: la fuga del castillo (versión de Unity)

Un juego de acción en primera persona con aspecto de los años 90. Empiezas preso en las mazmorras de una fortaleza y tienes que abrirte paso por ocho niveles hasta el salón de su Señor.

![Pantalla de título](docs/capturas/titulo.png)

## Objetivo del proyecto

Esta es la versión en Unity de [The Fortress](https://github.com/mendikat/the-fortress), un juego para MS-DOS hecho sobre el motor Build de Ken Silverman. Busca llevar el mismo juego a Windows, sin emulador, y conservar su forma de jugar y, si se quiere, también su aspecto original. Para ello lee directamente los mapas, dibujos, paleta y sonidos del original.

Está en desarrollo.

- Ocho niveles, con cofres, puertas y zonas secretas.
- Nueve armas, del cuchillo y la ballesta al bazoka y el rayo tesla.
- Siete tipos de enemigos y un jefe final.
- Zonas inundadas para nadar y bucear, con oxígeno limitado y pirañas.
- Cinco ranuras para guardar la partida y tabla con los ocho mejores récords.
- Dos aspectos, que se cambian desde el menú: gráficos mejorados o los del juego de MS-DOS.
- Volumen, sensibilidad del ratón y dos juegos de teclas: estándar y clásicas.

## Galería

![Menú principal](docs/capturas/menu.png)

### Los niveles

Con los gráficos mejorados:

| | |
|:---:|:---:|
| ![Las mazmorras](docs/capturas/nivel1.png)<br>Nivel 1: Las mazmorras | ![El patio de armas](docs/capturas/nivel2.png)<br>Nivel 2: El patio de armas |
| ![La torre del homenaje](docs/capturas/nivel3.png)<br>Nivel 3: La torre del homenaje | ![Las murallas](docs/capturas/nivel4.png)<br>Nivel 4: Las murallas |
| ![Las catacumbas](docs/capturas/nivel5.png)<br>Nivel 5: Las catacumbas | ![El cementerio](docs/capturas/nivel6.png)<br>Nivel 6: El cementerio |
| ![Las minas de hierro](docs/capturas/nivel7.png)<br>Nivel 7: Las minas de hierro | ![El salón del Señor](docs/capturas/nivel8.png)<br>Nivel 8: El salón del Señor |

### Enemigos

| | |
|:---:|:---:|
| ![Monje tenebroso](docs/capturas/monje-tenebroso.png)<br>Monje tenebroso: ballesta | ![Monje gris](docs/capturas/monje-gris.png)<br>Monje gris: pistola |
| ![Monje azul](docs/capturas/monje-azul.png)<br>Monje azul: escopeta | ![Granadero](docs/capturas/granadero.png)<br>Granadero: dinamita |

### Armas, agua y fin de nivel

| | |
|:---:|:---:|
| ![Ametralladora](docs/capturas/ametralladora.png)<br>Ametralladora | ![Rayo tesla](docs/capturas/tesla.png)<br>Rayo tesla |
| ![Bazoka](docs/capturas/explosion.png)<br>Bazoka | ![Zona inundada](docs/capturas/agua.png)<br>Zona inundada |
| ![Nivel superado](docs/capturas/nivel-superado.png)<br>Nivel superado | ![Gráficos clásicos](docs/capturas/clasicos.png)<br>El nivel 2 con los gráficos clásicos |

## Instalar

Todavía no hay una versión compilada para descargar: hay que compilar el juego una vez. Necesitas:

- Windows de 64 bits.
- [Git](https://git-scm.com/downloads).
- [Unity Hub](https://unity.com/download) con el editor **Unity 6000.3.31f1** y una licencia activada (sirve la personal, que es gratuita).

Descarga el proyecto:

```sh
git clone https://github.com/mendikat/the-fortress-v2.git
```

En Unity Hub, elige *Add > Add project from disk* y selecciona la carpeta `the-fortress-v2`. La primera vez que se abre tarda más, porque Unity importa todos los recursos.

Para jugar sin compilar, abre la escena `Assets/Scenes/Fortress.unity` y pulsa **Play**.

## Compilar

**Desde el editor:** elige el menú **Fortress > Compilar para Windows**.

**Desde PowerShell:** cierra antes el proyecto en el editor y ejecuta esto en la raíz del proyecto, con la ruta de tu instalación de Unity:

```powershell
& "C:\Program Files\Unity\Hub\Editor\6000.3.31f1\Editor\Unity.exe" -batchmode -quit -projectPath "$PWD" -executeMethod BuildGame.Windows -logFile - | Out-Host
```

En ambos casos el juego queda en `Build/Fortress.exe`. Para llevarlo a otro equipo, copia la carpeta `Build` entera; allí no hace falta Unity.

**Desde Visual Studio Code:** la opción «Fortress: compilar y jugar» de *Ejecutar y depurar* hace todo el proceso. Antes, pon la ruta de tu Unity en `.vscode/tasks.json`.

### Prueba automática

```powershell
.\Build\Fortress.exe -prueba "$PWD\Logs\prueba"
```

El juego se maneja solo durante cerca de un minuto y se cierra. En la carpeta indicada deja capturas de pantalla y un `informe.txt`, donde cada comprobación aparece como `BIEN` o `MAL`. Con `-solo menus`, `-solo juego` o `-solo niveles` hace solo esa parte, y con `-solo capturas` rehace las imágenes de este documento. Además, `-solo efectos` fotografía paso a paso las explosiones y el tesla, `-solo tormenta` hace lo mismo con los relámpagos y la niebla, `-solo ritmo` mide los milisegundos por fotograma de cada nivel y `-clasicos` usa los gráficos del juego de MS-DOS.

## Cómo se juega

Cada nivel esconde cuatro cofres con una pieza cada uno. Reúne las cuatro para abrir el portón y llega a la salida. En el último nivel, además, tendrás que derrotar al Señor de la Fortaleza.

### Controles

Las teclas se eligen en el menú, en *Sensibilidad y teclas*. Las clásicas son las del juego de MS-DOS.

| Acción | Estándar | Clásicas |
|---|---|---|
| Moverse | W, A, S, D, o flechas arriba y abajo | Flechas arriba y abajo, o W y S |
| Paso lateral | A y D | `,` y `.` |
| Mirar | Ratón, o flechas izquierda y derecha | Flechas izquierda y derecha, Re Pág y Av Pág, u O y L; Inicio centra; también el ratón |
| Disparar | Botón izquierdo | Ctrl o botón izquierdo |
| Abrir puertas y cofres | E o botón derecho | Espacio, E, Intro o botón derecho |
| Saltar; en el agua, subir | Espacio | A |
| Agacharse; en el agua, bucear | Ctrl o C | Z |
| Correr | Mayúsculas | Mayúsculas |
| Correr siempre | Bloq Mayús | Bloq Mayús |
| Recargar | R | R |
| Elegir arma | 1 a 9, o rueda del ratón | 1 a 9, o rueda del ratón |
| Menú de pausa | Esc | Esc |
| Ir a la escena final | F | F |

Los menús van con las flechas, Intro y Esc, o con el ratón.

### Gráficos

En el menú principal y en el de pausa, *Gráficos* cambia entre dos aspectos en cualquier momento:

- **Mejorados:** dibujos a cuatro veces la resolución y en color real, paredes con relieve, luces con sombras, luna, nubes y relámpagos en los exteriores, niebla baja en el cementerio, agua con reflejos y resplandor del fuego. Necesitan una tarjeta gráfica con DirectX 11.
- **Clásicos:** la paleta de 256 colores y los píxeles del juego de MS-DOS.

### Armas

Empiezas con el cuchillo y la ballesta. Las demás hay que encontrarlas.

| Tecla | Arma | Munición |
|:---:|---|---|
| 1 | Cuchillo | No gasta |
| 2 | Ballesta | Flechas |
| 3 | Pistola | Balas |
| 4 | Escopeta | Cartuchos |
| 5 | Escopeta de dos cañones | Cartuchos |
| 6 | Ametralladora | Balas |
| 7 | Bazoka | Cohetes |
| 8 | Dinamita | Cartuchos de dinamita |
| 9 | Tesla | Carga |

### Consejos

- Apunta a la cabeza: casi todos los enemigos caen de un solo disparo.
- Bajo el agua tienes oxígeno para 20 segundos, y bucear también va restando algo de vida.
- La dinamita también te hiere a ti: lánzala y aléjate.
- Desconfía de algunas paredes: puede haber una zona secreta detrás.
- El doblador duplica el daño y la cadencia durante 30 segundos.
- Tienes tres vidas. Ganas otra cada 10 000 puntos, pero no en los niveles en los que uses el ratón. Superar un nivel no da vidas.
- Hay puntos extra por acabar un nivel en menos de ocho minutos y por eliminar a todos los enemigos.

## Estructura del proyecto

| Carpeta | Contenido |
|---|---|
| `Assets/Scripts/` | El código del juego |
| `Assets/Editor/` | El menú de compilación |
| `Assets/Resources/` | Los sombreadores; los que acaban en `HD` son los de los gráficos mejorados |
| `Assets/StreamingAssets/fort/` | Mapas, dibujos, paleta y sonidos de la versión de MS-DOS |
| `Assets/StreamingAssets/hd/` | Los dibujos en alta resolución, en un solo fichero |
| `tools/arte-hd/` | El programa que genera ese fichero (necesita el SDK de .NET 10): `dotnet run -c Release` |
| `docs/capturas/` | Las imágenes de este documento |

Si cambian los recursos del juego de MS-DOS, copia los nuevos ficheros de su carpeta `run/` a `Assets/StreamingAssets/fort/`. Si además cambian los números de las teselas, hay que actualizar `Assets/Scripts/Tiles.cs` a partir de `game/TILES.H` y volver a generar los dibujos en alta resolución; mientras no coincidan, el juego usa los gráficos clásicos.

## Créditos y licencia

© 2026-2027 Jon Urrutia y Javi Urrutia.

"Build Engine & Tools" Copyright (c) 1993-1997 Ken Silverman. Web oficial: <http://www.advsys.net/ken>. Esta versión solo usa los formatos de fichero del motor Build; su licencia está en [BUILDLIC.TXT](Assets/StreamingAssets/fort/BUILDLIC.TXT).

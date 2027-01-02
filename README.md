# The Fortress: la fuga del castillo (versión de Unity)

Un juego de acción en primera persona con aspecto de los años 90. Empiezas preso en las mazmorras de una fortaleza y tienes que abrirte paso por ocho niveles hasta el salón de su Señor.

[![Vídeo promocional de The Fortress](www/poster.jpg)](promo/the-fortress-promo.mp4)

**[🌐 Página web del juego](https://mendikat.github.io/the-fortress-v2/)** · **[▶ Ver el vídeo promocional](promo/the-fortress-promo.mp4)**

## Objetivo del proyecto

Esta es la versión en Unity de [The Fortress](https://github.com/mendikat/the-fortress), un juego para MS-DOS hecho sobre el motor Build de Ken Silverman. Busca llevar el mismo juego a Windows, sin emulador, y conservar su forma de jugar, con gráficos nuevos en alta resolución. Del original lee directamente los sonidos, la paleta y las medidas de los dibujos. Los mapas usan el mismo formato, pero son nuevos y mucho más grandes.

Está en desarrollo.

- Ocho niveles enormes. Cada uno tiene sus propios lugares, que no se repiten en ningún otro: una cárcel redonda, un pozo en espiral, una arena, un puerto, una cisterna, una catedral, un salón que es un tablero de ajedrez…
- Un comienzo de ultratumba: despiertas dentro de un ataúd de madera, lo abres con tus brazos, sales y lo cierras.
- Cofres, puertas y zonas secretas, y un minimapa que señala dónde están las medallas.
- Nueve armas, del cuchillo y la ballesta al bazoka y el rayo tesla.
- Ocho tipos de enemigos y un jefe final.
- Zonas inundadas para nadar y bucear, con oxígeno limitado y pirañas.
- Cinco ranuras para guardar la partida y tabla con los ocho mejores récords.
- Dibujos en alta resolución, luces con sombras, tormentas, niebla y agua con reflejos.
- Menús sobre el castillo en 3D, con el resumen de la partida en la pausa y una foto en cada partida guardada.
- Volumen, sensibilidad del ratón y dos juegos de teclas: estándar y clásicas.

## Galería

![Pantalla de presentación](docs/screenshots/title.png)

![Menú principal](docs/screenshots/menu.png)

![Menú de pausa](docs/screenshots/pause.png)

### Los niveles

| | |
|:---:|:---:|
| ![Las mazmorras](docs/screenshots/level1.png)<br>Nivel 1: Las mazmorras | ![El patio de armas](docs/screenshots/level2.png)<br>Nivel 2: El patio de armas |
| ![La torre del homenaje](docs/screenshots/level3.png)<br>Nivel 3: La torre del homenaje | ![Las murallas](docs/screenshots/level4.png)<br>Nivel 4: Las murallas |
| ![Las catacumbas](docs/screenshots/level5.png)<br>Nivel 5: Las catacumbas | ![El cementerio](docs/screenshots/level6.png)<br>Nivel 6: El cementerio |
| ![Las minas de hierro](docs/screenshots/level7.png)<br>Nivel 7: Las minas de hierro | ![El salón del Señor](docs/screenshots/level8.png)<br>Nivel 8: El salón del Señor |

### Algunas de las zonas

| | |
|:---:|:---:|
| ![Las alcantarillas](docs/screenshots/zone-sewers.png)<br>Las alcantarillas | ![La aldea](docs/screenshots/zone-village.png)<br>La aldea |
| ![La mansión](docs/screenshots/zone-mansion.png)<br>La mansión | ![El foso](docs/screenshots/zone-moat.png)<br>El foso |
| ![La cantera](docs/screenshots/zone-quarry.png)<br>La cantera | ![Los jardines](docs/screenshots/zone-gardens.png)<br>Los jardines |
| ![La abadía en ruinas](docs/screenshots/zone-abbey.png)<br>La abadía en ruinas | ![La cárcel redonda](docs/screenshots/zone-prison.png)<br>La cárcel redonda |
| ![El pozo en espiral](docs/screenshots/zone-spiral.png)<br>El pozo en espiral | ![La arena](docs/screenshots/zone-arena.png)<br>La arena |
| ![La gran biblioteca](docs/screenshots/zone-library.png)<br>La gran biblioteca | ![El puerto](docs/screenshots/zone-harbor.png)<br>El puerto |
| ![El gran puente](docs/screenshots/zone-bridge.png)<br>El gran puente | ![La cisterna](docs/screenshots/zone-cistern.png)<br>La cisterna |
| ![El zigurat](docs/screenshots/zone-ziggurat.png)<br>El zigurat | ![La fundición](docs/screenshots/zone-foundry.png)<br>La fundición |

### Enemigos

| | |
|:---:|:---:|
| ![Monje tenebroso](docs/screenshots/dark-monk.png)<br>Monje tenebroso: ballesta | ![Monje gris](docs/screenshots/grey-monk.png)<br>Monje gris: pistola |
| ![Monje azul](docs/screenshots/blue-monk.png)<br>Monje azul: escopeta | ![Granadero](docs/screenshots/grenadier.png)<br>Granadero: dinamita |
| ![Zombi](docs/screenshots/zombie.png)<br>Zombi: tridente | |

### Armas, agua y fin de nivel

| | |
|:---:|:---:|
| ![Ametralladora](docs/screenshots/machine-gun.png)<br>Ametralladora | ![Rayo tesla](docs/screenshots/tesla.png)<br>Rayo tesla |
| ![Bazoka](docs/screenshots/bazooka.png)<br>Bazoka | ![Zona inundada](docs/screenshots/water.png)<br>Zona inundada |
| ![Nivel superado](docs/screenshots/level-complete.png)<br>Nivel superado | |

## Instalar

Los instaladores de cada versión están en la página de [Releases](https://github.com/mendikat/the-fortress-v2/releases), en *Assets*. Descarga el que acaba en `-Setup.exe` y ábrelo; necesitas Windows de 64 bits y una tarjeta gráfica con DirectX 11. Si Windows avisa de que el editor es desconocido, es porque el instalador no está firmado.

Si todavía no hay ninguna versión publicada, o quieres modificar el juego, puedes compilarlo tú. Necesitas:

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

En ambos casos el juego queda en `Build/Fortress.exe`. Para llevarlo a otro equipo, copia la carpeta `Build` entera; allí no hace falta Unity. También puedes [crear un instalador](#crear-los-instaladores).

**Desde Visual Studio Code:** la opción «Fortress: compilar y jugar» de *Ejecutar y depurar* hace todo el proceso. Antes, pon la ruta de tu Unity en `.vscode/tasks.json`.

### Prueba automática

```powershell
.\Build\Fortress.exe -prueba "$PWD\Logs\prueba"
```

El juego se maneja solo durante cerca de un minuto y se cierra. En la carpeta indicada deja capturas de pantalla y un `report.txt`, donde cada comprobación aparece como `BIEN` o `MAL`. Con `-solo menus`, `-solo juego`, `-solo niveles`, `-solo poderes`, `-solo secretos`, `-solo muertos`, `-solo caidas` o `-solo zombis` hace solo esa parte (`-solo secretos3`, los secretos del nivel 3), y con `-solo capturas` rehace las imágenes de este documento. Además, `-solo opciones` fotografía todas las pantallas de los menús y comprueba que caben y responden al ratón, `-solo presentacion` fotografía los planos de la presentación y mide su ritmo, `-solo ataud` fotografía la escena del principio, `-solo efectos` fotografía paso a paso las explosiones y el tesla, `-solo tormenta` hace lo mismo con los relámpagos y la niebla y `-solo ritmo` mide los milisegundos por fotograma de cada nivel.

### Las letras de la presentación

El castillo de la presentación se construye por código al arrancar, en `TitleCastle.cs`. Las letras usan la fuente [Cinzel](https://github.com/NDISCOVER/Cinzel), con licencia [OFL](tools/title-font/OFL.txt). Para cambiarlas, edita `tools/title-font/Program.cs` y ejecuta esto en la raíz del proyecto:

```powershell
dotnet run --project tools/title-font
```

## Crear los instaladores

El script `installer/build.ps1` genera tres instaladores a partir del juego ya compilado en `Build`. Además de lo anterior, necesitas el [SDK de .NET](https://dotnet.microsoft.com/download) 9 o posterior y conexión a Internet la primera vez, para que se descarguen WiX y las herramientas de Windows.

Desde PowerShell, en la raíz del proyecto:

```powershell
.\installer\build.ps1 -TestCertificate
```

Los instaladores quedan en `installer/output`, con la versión en el nombre:

| Fichero | Qué es |
|---|---|
| `TheFortress-1.0.0-Setup.exe` | Instalador de un solo fichero, con su propia ventana. Es el más sencillo para repartir el juego |
| `TheFortress-1.0.0.msi` | Paquete de Windows Installer, con asistente para elegir la carpeta |
| `TheFortress-1.0.0.msix` | Paquete de aplicación de Windows. Solo se puede instalar si está firmado |

Opciones del script:

| Opción | Para qué sirve |
|---|---|
| `-Only msi` | Hace solo los formatos indicados: `msi`, `exe` o `msix`, separados por comas. El EXE lleva dentro el MSI, así que `-Only exe` genera los dos |
| `-Unity "C:\...\Unity.exe"` | Compila antes el juego; el proyecto tiene que estar cerrado en el editor |
| `-Version 1.2.0` | Cambia la versión. Si no se indica, se usa la del proyecto de Unity (*Project Settings > Player > Version*) |
| `-TestCertificate` | Firma los instaladores con un certificado de prueba, que se crea la primera vez |
| `-Pfx mio.pfx` | Los firma con tu propio certificado; pide la contraseña |

Sin `-TestCertificate` ni `-Pfx`, los instaladores van sin firmar: el MSI y el EXE funcionan, aunque Windows puede avisar de que el editor es desconocido, pero el MSIX no se puede instalar.

Para instalar un MSIX firmado con el certificado de prueba, hay que dar antes por bueno ese certificado en cada equipo. Copia allí `installer/output/test.cer` y ejecuta esto en PowerShell como administrador, en la carpeta donde lo hayas dejado:

```powershell
Import-Certificate -FilePath .\test.cer -CertStoreLocation Cert:\LocalMachine\TrustedPeople
```

El certificado de prueba es solo para probar en equipos propios. No compartas `test.pfx`, que contiene la clave privada.

### Publicar una versión

Al publicar una release en GitHub, el flujo [Instaladores](.github/workflows/release.yml) compila el juego, crea los instaladores y los adjunta a ella. La etiqueta tiene que ser la versión, como `v1.2.0`, y cada release debe llevar un número mayor que la anterior, para que el instalador sustituya a la versión ya instalada.

La [página web](https://mendikat.github.io/the-fortress-v2/) está en [www/](www/). El flujo [Página](.github/workflows/page.yml) la despliega en GitHub Pages cada vez que cambian la página o el vídeo en `main`. Sus imágenes, sin marcador y en WebP, están en [www/images/](www/images/).

Antes de la primera vez, añade estos secretos en *Settings > Secrets and variables > Actions*:

| Secreto | Contenido |
|---|---|
| `UNITY_EMAIL` y `UNITY_PASSWORD` | La cuenta de Unity con la que se compila. Tiene que entrar con contraseña, no con Google u otro servicio, y sin verificación en dos pasos |
| `UNITY_SERIAL` | Opcional: el número de serie, solo con una licencia de pago |
| `FIRMA_PFX` y `FIRMA_PASSWORD` | Opcionales: el certificado de firma, en base64, y su contraseña |

Sin certificado se publican el EXE y el MSI sin firmar; con él, los tres instaladores firmados.

Para hacer un ensayo sin publicar nada, ejecuta el flujo a mano desde la pestaña *Actions*: los instaladores quedan como artefactos de esa ejecución.

## Cómo se juega

Cada nivel, salvo el último, esconde seis cofres con una medalla cada uno. Reúne las seis para abrir el portón y llega a la salida. En el último no hay medallas: empiezas ante la puerta del salón del trono, con una capa de invisibilidad y un doblador a mano, y el portón se abre al derrotar al Señor de la Fortaleza.

### El minimapa

Está arriba a la izquierda, con el norte arriba, y se mueve contigo. La flecha eres tú y los discos dorados son los cofres que todavía tienen su medalla; los que quedan lejos aparecen en el borde, en la dirección en la que están. Con las seis medallas, señala la salida.

Para ver el nivel entero, entra en *Mapa* en el menú de pausa. Las zonas secretas no aparecen.

También puedes fijar un destino: haz clic en un sitio del mapa, o mueve la marca con W, A, S y D, y elige *Fijar destino*. Se ve como un rombo turquesa en el mapa y en el minimapa; si queda lejos, aparece en el borde, en su dirección. Se quita solo al llegar, o con *Quitar destino*. No se guarda con la partida.

### El modo desarrollador

Se activa en el menú de pausa: da todas las armas y te hace invencible. Además, en *Mapa* puedes ir a cualquier sitio de cualquier nivel:

1. Elige el nivel con las flechas izquierda y derecha, o con un clic en sus flechas.
2. Marca el sitio con un clic en el mapa, o mueve la marca con W, A, S y D. Si no la mueves, irás al destino que hayas fijado en ese nivel o, si no hay, a la entrada.
3. Pulsa *Teletransportar*. Apareces en el hueco libre más cercano a la marca.

Ir a otro nivel lo empieza de nuevo, pero conservas los puntos, las vidas y las armas.

Detrás del último nivel está *Final*: enseña la escena final en pequeño y, con *Teletransportar*, la pone entera. Como al terminar el juego, acaba en el menú principal y la partida en curso se pierde si no la has guardado.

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

Los menús van con las flechas, Intro y Esc, o con el ratón. Con una opción abierta, un clic en la lista de la izquierda salta a otra.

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
- Bajo el agua tienes oxígeno para 20 segundos. Mientras te quede no pierdes vida; cuando se acaba, te ahogas enseguida.
- Los zombis esperan enterrados y salen del suelo cuando te acercas. Son lentos: no dejes que lleguen a tu lado, que pinchan con el tridente. Están en los niveles 2, 4, 5, 6 y 7, sobre todo en el cementerio.
- La dinamita también te hiere a ti: lánzala y aléjate.
- Cada nivel tiene dos o tres zonas secretas. Pueden estar detrás de una pared, un mueble, un cuadro o una lápida: acércate y pulsa la tecla de abrir.
- El doblador duplica el daño y la cadencia durante 30 segundos.
- Con la capa de invisibilidad, los enemigos no te ven durante 20 segundos.
- Con el espejo, durante 20 segundos las balas, los cohetes y la dinamita vuelven hacia quien te los lanza. Las explosiones cercanas sí te hieren.
- Tienes tres vidas. Ganas otra cada 10 000 puntos, pero no en los niveles en los que uses el ratón. Superar un nivel no da vidas.
- Hay puntos extra por acabar un nivel en menos de veinte minutos y por eliminar a todos los enemigos.

## Estructura del proyecto

| Carpeta | Contenido |
|---|---|
| `Assets/Scripts/` | El código del juego |
| `Assets/Editor/` | El menú de compilación |
| `Assets/Resources/` | Los sombreadores |
| `Assets/StreamingAssets/fort/` | Los mapas, y los sonidos, la paleta y las medidas de los dibujos de la versión de MS-DOS |
| `Assets/StreamingAssets/hd/` | Los dibujos en alta resolución, en un solo fichero |
| `tools/hd-art/` | El programa que genera ese fichero (necesita el SDK de .NET 10): `dotnet run -c Release` |
| `installer/` | El script y los ficheros para crear los instaladores MSI, EXE y MSIX |
| `tools/maps/` | El programa que genera los mapas (necesita el SDK de .NET 10): `dotnet run -c Release`. Cada lugar tiene su propia planta (`Zones.cs` y `Places.cs`) y sale en un solo nivel (`Huge.cs`). Las salas se amueblan por temas (cocina, biblioteca, forja, bodega…), definidos en `Rooms.cs`; los muebles son modelos 3D de `Assets/Scripts/Furniture.cs`. Comprueba que se llega a todo y deja un plano de cada nivel en `tools/maps/out/` |
| `.github/workflows/` | El flujo que publica los instaladores con cada release |
| `docs/screenshots/` | Las imágenes de este documento |

Si cambian los recursos del juego de MS-DOS, copia los nuevos ficheros de su carpeta `run/` a `Assets/StreamingAssets/fort/`, menos los `.MAP`, que son propios de esta versión. Si además cambian los números de las teselas, hay que actualizar `Assets/Scripts/Tiles.cs` a partir de `game/TILES.H` y volver a generar los dibujos en alta resolución; mientras no coincidan, el juego avisa al arrancar y no deja jugar.

## Créditos y licencia

© 2026-2027 Jon Urrutia y Javi Urrutia.

"Build Engine & Tools" Copyright (c) 1993-1997 Ken Silverman. Web oficial: <http://www.advsys.net/ken>. Esta versión solo usa los formatos de fichero del motor Build; su licencia está en [BUILDLIC.TXT](Assets/StreamingAssets/fort/BUILDLIC.TXT).

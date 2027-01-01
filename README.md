# The Fortress: la fuga del castillo (versión de Unity)

Un juego de acción en primera persona con aspecto de los años 90. Empiezas preso en las mazmorras de una fortaleza y tienes que abrirte paso por ocho niveles hasta el salón de su Señor.

![Pantalla de título](docs/capturas/titulo.png)

## Objetivo del proyecto

Esta es la versión en Unity de [The Fortress](https://github.com/mendikat/the-fortress), un juego para MS-DOS hecho sobre el motor Build de Ken Silverman. Busca llevar el mismo juego a Windows, sin emulador, y conservar su forma de jugar y, si se quiere, también su aspecto original. Para ello lee directamente los dibujos, la paleta y los sonidos del original. Los mapas usan el mismo formato, pero son nuevos y mucho más grandes.

Está en desarrollo.

- Ocho niveles enormes. Cada uno pasa por varios lugares distintos: torres, alcantarillas, aldeas, murallas, jardines, criptas, palacios…
- Cofres, puertas y zonas secretas, y un minimapa que señala dónde están las medallas.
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

### Algunas de las zonas

| | |
|:---:|:---:|
| ![Las alcantarillas](docs/capturas/zona-alcantarillas.png)<br>Las alcantarillas | ![La aldea](docs/capturas/zona-aldea.png)<br>La aldea |
| ![La mansión](docs/capturas/zona-mansion.png)<br>La mansión | ![El foso](docs/capturas/zona-foso.png)<br>El foso |
| ![La cantera](docs/capturas/zona-cantera.png)<br>La cantera | ![Los jardines](docs/capturas/zona-jardines.png)<br>Los jardines |
| ![La abadía en ruinas](docs/capturas/zona-abadia.png)<br>La abadía en ruinas | ![El palacio](docs/capturas/zona-palacio.png)<br>El palacio |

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

Los instaladores de cada versión están en la página de [Releases](https://github.com/mendikat/the-fortress-v2/releases), en *Assets*. Descarga el que acaba en `-Setup.exe` y ábrelo; necesitas Windows de 64 bits. Si Windows avisa de que el editor es desconocido, es porque el instalador no está firmado.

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

El juego se maneja solo durante cerca de un minuto y se cierra. En la carpeta indicada deja capturas de pantalla y un `informe.txt`, donde cada comprobación aparece como `BIEN` o `MAL`. Con `-solo menus`, `-solo juego` o `-solo niveles` hace solo esa parte, y con `-solo capturas` rehace las imágenes de este documento. Además, `-solo efectos` fotografía paso a paso las explosiones y el tesla, `-solo tormenta` hace lo mismo con los relámpagos y la niebla, `-solo ritmo` mide los milisegundos por fotograma de cada nivel y `-clasicos` usa los gráficos del juego de MS-DOS.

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

Antes de la primera vez, añade estos secretos en *Settings > Secrets and variables > Actions*:

| Secreto | Contenido |
|---|---|
| `UNITY_EMAIL` y `UNITY_PASSWORD` | La cuenta de Unity con la que se compila. Tiene que entrar con contraseña, no con Google u otro servicio, y sin verificación en dos pasos |
| `UNITY_SERIAL` | Opcional: el número de serie, solo con una licencia de pago |
| `FIRMA_PFX` y `FIRMA_PASSWORD` | Opcionales: el certificado de firma, en base64, y su contraseña |

Sin certificado se publican el EXE y el MSI sin firmar; con él, los tres instaladores firmados.

Para hacer un ensayo sin publicar nada, ejecuta el flujo a mano desde la pestaña *Actions*: los instaladores quedan como artefactos de esa ejecución.

## Cómo se juega

Cada nivel esconde seis cofres con una medalla cada uno. Reúne las seis para abrir el portón y llega a la salida. En el último nivel, además, tendrás que derrotar al Señor de la Fortaleza.

### El minimapa

Está arriba a la izquierda, con el norte arriba, y se mueve contigo. La flecha eres tú y los discos dorados son los cofres que todavía tienen su medalla; los que quedan lejos aparecen en el borde, en la dirección en la que están. Con las seis medallas, señala la salida.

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
- Hay puntos extra por acabar un nivel en menos de veinte minutos y por eliminar a todos los enemigos.

## Estructura del proyecto

| Carpeta | Contenido |
|---|---|
| `Assets/Scripts/` | El código del juego |
| `Assets/Editor/` | El menú de compilación |
| `Assets/Resources/` | Los sombreadores; los que acaban en `HD` son los de los gráficos mejorados |
| `Assets/StreamingAssets/fort/` | Los mapas, y los dibujos, la paleta y los sonidos de la versión de MS-DOS |
| `Assets/StreamingAssets/hd/` | Los dibujos en alta resolución, en un solo fichero |
| `tools/arte-hd/` | El programa que genera ese fichero (necesita el SDK de .NET 10): `dotnet run -c Release` |
| `installer/` | El script y los ficheros para crear los instaladores MSI, EXE y MSIX |
| `tools/maps/` | El programa que genera los mapas (necesita el SDK de .NET 10): `dotnet run -c Release`. Comprueba que se llega a todo y deja un plano de cada nivel en `tools/maps/out/` |
| `.github/workflows/` | El flujo que publica los instaladores con cada release |
| `docs/capturas/` | Las imágenes de este documento |

Si cambian los recursos del juego de MS-DOS, copia los nuevos ficheros de su carpeta `run/` a `Assets/StreamingAssets/fort/`, menos los `.MAP`, que son propios de esta versión. Si además cambian los números de las teselas, hay que actualizar `Assets/Scripts/Tiles.cs` a partir de `game/TILES.H` y volver a generar los dibujos en alta resolución; mientras no coincidan, el juego usa los gráficos clásicos.

## Créditos y licencia

© 2026-2027 Jon Urrutia y Javi Urrutia.

"Build Engine & Tools" Copyright (c) 1993-1997 Ken Silverman. Web oficial: <http://www.advsys.net/ken>. Esta versión solo usa los formatos de fichero del motor Build; su licencia está en [BUILDLIC.TXT](Assets/StreamingAssets/fort/BUILDLIC.TXT).

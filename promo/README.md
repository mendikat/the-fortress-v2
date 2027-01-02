# Vídeo promocional

`the-fortress-promo.mp4`: 30 segundos, 1920x1080 a 60 fotogramas por segundo. Sin voz: música, imágenes y textos.

- **Imagen:** todo sale del propio juego, sin marcador. Empieza y acaba con la presentación en 3D, y la huida es la escena del final. En los tiroteos y entre los zombis, los enemigos están colocados a propósito.
- **Música:** `music/the-castle-stone.wav`. Es lo único que suena, y los cortes caen en sus golpes.
- **Textos:** van dentro de la imagen, con la letra de la presentación (Cinzel).

## Cambiar el montaje

- **Cortes:** al principio de `edit.mjs`.
- **Textos y sus tiempos:** en `promoLines`, al final de `capture/Promo.cs`. Se graban aparte del resto, sobre negro y sobre blanco, y el montaje los pone encima.
- **Tomas:** en `PromoTakes`, en `capture/Promo.cs`.

Las tomas no se guardan aquí porque ocupan varios gigas. Este script las graba de nuevo y monta el vídeo; necesita Unity, Node y [ffmpeg](https://ffmpeg.org/download.html):

```powershell
.\promo\capture\record.ps1 -Unity "C:\...\Unity.exe" -Ffmpeg "C:\...\ffmpeg.exe"
```

Trabaja sobre una copia del proyecto tal como está, en la carpeta temporal, sin tocar el juego. `capture/hooks.mjs` hace en esa copia los cambios que necesita para grabar; si el código del juego ha cambiado y alguno no encaja, avisa de cuál. Con las tomas ya grabadas, basta con repetir el montaje:

```powershell
node promo\edit.mjs "$env:TEMP\fortress-promo\tomas" "C:\...\ffmpeg.exe"
```

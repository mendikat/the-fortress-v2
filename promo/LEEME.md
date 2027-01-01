# Vídeo promocional

`the-fortress-promo.mp4`: 30 segundos, 1920x1080 a 60 fotogramas por segundo.

- **Imagen:** tomas del propio juego, sin marcador. En los planos de cámara los enemigos están quietos, y en los tiroteos están colocados a propósito.
- **Música:** `ORGANO.RAW`, la que suena al empezar cada nivel.
- **Voz:** sintética, hecha con [Piper](https://github.com/OHF-Voice/piper1-gpl) y la voz `es_ES-davefx-medium` (CC0). Cada frase está en `voz/`.
- **Subtítulos:** `guion.srt`, para subirlo junto al vídeo. No van dentro de la imagen.

## Cambiar el montaje

Los cortes y el momento en que entra cada frase están al principio de `montar.mjs`. Para usar otra voz, sustituye los seis ficheros de `voz/` y ajusta ahí los tiempos.

Las tomas no se guardan aquí porque ocupan cerca de 1 GB. Este script las graba de nuevo y monta el vídeo; necesita Unity, Node y [ffmpeg](https://ffmpeg.org/download.html):

```powershell
.\promo\captura\grabar.ps1 -Unity "C:\...\Unity.exe" -Ffmpeg "C:\...\ffmpeg.exe"
```

Trabaja sobre una copia del commit `de2062f`, en la carpeta temporal, sin tocar el juego. Con las tomas ya grabadas, basta con repetir el montaje:

```powershell
node promo\montar.mjs "$env:TEMP\fortress-promo\tomas" "C:\...\ffmpeg.exe"
```

Para grabar una versión más nueva del juego, añade `-Commit` a `grabar.ps1`; si el código ha cambiado mucho, habrá que rehacer `captura/promo.patch`.

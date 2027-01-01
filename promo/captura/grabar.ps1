<#
Graba las tomas del vídeo y lo monta. Trabaja sobre una copia del commit indicado: no toca el juego ni Build/.
Necesita Unity, Node y ffmpeg. Abre cuatro ventanas del juego durante cerca de un minuto.
  .\promo\captura\grabar.ps1 -Unity "F:\Unity\Editor\6000.3.31f1\Editor\Unity.exe" -Ffmpeg "C:\...\ffmpeg.exe"
#>
param(
    [Parameter(Mandatory)][string]$Unity,
    [Parameter(Mandatory)][string]$Ffmpeg,
    [string]$Work = (Join-Path $env:TEMP 'fortress-promo'),
    [string]$Commit = 'de2062f' # con el que se hizo promo.patch
)
$ErrorActionPreference = 'Stop'
$root = (Resolve-Path "$PSScriptRoot\..\..").Path
if (Test-Path $Work) { throw "Ya existe $Work; bórrala o elige otra carpeta con -Work" }
$game = "$Work\juego"
New-Item -ItemType Directory $game, "$Work\tomas" | Out-Null

git -C $root archive -o "$Work\juego.tar" $Commit Assets Packages ProjectSettings
if ($LASTEXITCODE) { throw 'No se ha podido copiar el proyecto' }
tar -xf "$Work\juego.tar" -C $game
git -C $game init -q
git -C $game apply --ignore-whitespace "$PSScriptRoot\promo.patch"
if ($LASTEXITCODE) { throw 'El parche no encaja con $Commit' }
Copy-Item "$PSScriptRoot\Promo.cs" "$game\Assets\Scripts\"

$exe = "$Work\bin\Fortress.exe"
$p = Start-Process $Unity "-batchmode -quit -projectPath `"$game`" -executeMethod BuildGame.Windows -salida `"$exe`" -logFile `"$Work\unity.log`"" -PassThru
$null = $p.Handle
$p.WaitForExit()
if ($p.ExitCode) { throw "No compila; mira $Work\unity.log" }

$runs = foreach ($t in 'combate,jefe,carrera,tormenta', 'cohete,granadero,murallas,antorcha', 'tesla,carcelero,catacumbas,foso', 'escopeta,titulo,celda') {
    $name = ($t -split ',')[0]
    Start-Process $exe "-prueba `"$Work\grupos\$name`" -solo promo -tomas $t -ffmpeg `"$Ffmpeg`" -popupwindow -screen-fullscreen 0 -screen-width 1920 -screen-height 1080 -logFile `"$Work\$name.log`"" -PassThru
}
$runs | Wait-Process
Get-ChildItem "$Work\grupos" -Recurse -Include *.mp4, *.f32 | Move-Item -Destination "$Work\tomas"
node "$PSScriptRoot\..\montar.mjs" "$Work\tomas" $Ffmpeg
if ($LASTEXITCODE) { throw 'El montaje ha fallado' }

<#
Graba las tomas del vídeo y lo monta. Trabaja sobre una copia del proyecto tal como está ahora: no toca el juego ni Build/.
Necesita Unity, Node y ffmpeg. Tarda unos siete minutos, casi todos grabando, con cuatro copias del juego fuera de la pantalla.
  .\promo\capture\record.ps1 -Unity "F:\Unity\Editor\6000.3.31f1\Editor\Unity.exe" -Ffmpeg "C:\...\ffmpeg.exe"
#>
param(
    [Parameter(Mandatory)][string]$Unity,
    [Parameter(Mandatory)][string]$Ffmpeg,
    [string]$Work = (Join-Path $env:TEMP 'fortress-promo')
)
$ErrorActionPreference = 'Stop'
$root = (Resolve-Path "$PSScriptRoot\..\..").Path
if (Test-Path $Work) { throw "Ya existe $Work; bórrala o elige otra carpeta con -Work" }
$game = "$Work\juego"
New-Item -ItemType Directory $game, "$Work\tomas" | Out-Null

foreach ($d in 'Assets', 'Packages', 'ProjectSettings') { Copy-Item "$root\$d" $game -Recurse }
node "$PSScriptRoot\hooks.mjs" $game
if ($LASTEXITCODE) { throw 'Los cambios para grabar no encajan con el código del juego; mira hooks.mjs' }

$exe = "$Work\bin\Fortress.exe"
$p = Start-Process $Unity "-batchmode -quit -projectPath `"$game`" -executeMethod BuildGame.Windows -salida `"$exe`" -logFile `"$Work\unity.log`"" -PassThru
$null = $p.Handle
$p.WaitForExit()
if ($p.ExitCode) { throw "No compila; mira $Work\unity.log" }

$groups = 'textos-negro-1,ataud,muelle,jefe,catacumbas',
    'textos-negro-2,agua,castillo,carcel,arena,cohete',
    'textos-blanco-1,puente,barca,zombis,biblioteca,granpuente,combate',
    'textos-blanco-2,luna,abadia,cantera,jardines,escopeta,tesla'
$runs = foreach ($t in $groups) {
    $name = ($t -split ',')[0]
    Start-Process $exe "-prueba `"$Work\grupos\$name`" -solo promo -tomas $t -ffmpeg `"$Ffmpeg`" -popupwindow -screen-fullscreen 0 -screen-width 1920 -screen-height 1080 -logFile `"$Work\$name.log`"" -PassThru
}
$runs | Wait-Process
Get-ChildItem "$Work\grupos" -Recurse -Filter *.mp4 | Move-Item -Destination "$Work\tomas"
node "$PSScriptRoot\..\edit.mjs" "$Work\tomas" $Ffmpeg
if ($LASTEXITCODE) { throw 'El montaje ha fallado' }

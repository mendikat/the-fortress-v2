<#
.SYNOPSIS
    Hace los instaladores de The Fortress para Windows: MSI, EXE y MSIX. Quedan en installer\output.
.EXAMPLE
    .\installer\build.ps1                      Los tres, con lo que haya en Build. El MSIX sin firmar no se puede instalar.
.EXAMPLE
    .\installer\build.ps1 -TestCertificate     Los firma con un certificado de prueba propio, que hay que dar por bueno en cada equipo.
.EXAMPLE
    .\installer\build.ps1 -Pfx mio.pfx         Los firma con un certificado de verdad (pide la contraseña).
.EXAMPLE
    .\installer\build.ps1 -Unity "C:\Program Files\Unity\Hub\Editor\6000.3.31f1\Editor\Unity.exe"      Antes, compila el juego.
#>
[CmdletBinding()]
param(
    [ValidateSet('msi', 'exe', 'msix')][string[]]$Only = @('msi', 'exe', 'msix'),
    [string]$Version,                   # si no, la de ProjectSettings (bundleVersion)
    [string]$Unity,
    [string]$Pfx, [securestring]$Password,
    [switch]$TestCertificate,
    [string]$Timestamp = 'http://timestamp.digicert.com'
)
$ErrorActionPreference = 'Stop'; $raiz = Split-Path $PSScriptRoot; $juego = Join-Path $raiz 'Build'; $output = Join-Path $PSScriptRoot 'output'; $work = Join-Path $output 'work'
function Invoke-Paso([string]$que, [scriptblock]$orden) { Write-Host "== $que" -ForegroundColor Cyan; & $orden | Out-Host; if ($LASTEXITCODE -ne 0) { throw "Ha fallado: $que" } }

if (-not $Version) { $Version = (Select-String -Path "$raiz\ProjectSettings\ProjectSettings.asset" -Pattern '^\s*bundleVersion:\s*(\S+)').Matches[0].Groups[1].Value }
if ($Version -notmatch '^\d+(\.\d+){1,2}$') { throw "La versión '$Version' tiene que ser de dos o tres números, como 1.2 o 1.2.3." }
if ($Version.Split('.').Count -eq 2) { $Version += '.0' }
if ($Unity) { Invoke-Paso 'Compilar el juego' { & $Unity -batchmode -quit -projectPath $raiz -executeMethod BuildGame.Windows -logFile - } }
if (-not (Test-Path "$juego\Fortress.exe")) { throw 'No hay juego en Build: compílalo primero (menú Fortress > Compilar para Windows) o usa -Unity.' }
New-Item -ItemType Directory -Force $work | Out-Null

# una copia limpia, sin las carpetas de depuración de Unity
robocopy $juego "$work\game" /MIR /XD *DoNotShip *BackUpThisFolder* /NJH /NJS /NDL /NFL /NP | Out-Null; if ($LASTEXITCODE -ge 8) { throw 'No se ha podido copiar el juego.' }
$juego = "$work\game"; $total = @(Get-ChildItem $juego -Recurse -File).Count

# las herramientas de Microsoft para el MSIX y para firmar: se bajan una vez, a la carpeta de paquetes de NuGet
if ($Only -contains 'msix' -or $Pfx -or $TestCertificate)
{
    $sdk = '10.0.26100.1742'; $paquetes = if ($env:NUGET_PACKAGES) { $env:NUGET_PACKAGES } else { "$env:USERPROFILE\.nuget\packages" }; $bin = "$paquetes\microsoft.windows.sdk.buildtools\$sdk\bin\10.0.26100.0\x64"
    if (-not (Test-Path "$bin\makeappx.exe"))
    {
        "<Project Sdk=`"Microsoft.NET.Sdk`"><PropertyGroup><TargetFramework>net9.0</TargetFramework></PropertyGroup><ItemGroup><PackageReference Include=`"Microsoft.Windows.SDK.BuildTools`" Version=`"$sdk`" /></ItemGroup></Project>" | Out-File "$work\tools.proj" -Encoding utf8
        Invoke-Paso 'Bajar las herramientas de Windows' { dotnet restore "$work\tools.proj" }
    }
}

# el certificado
$editor = 'CN=The Fortress'; $env:FIRMA_HERRAMIENTA = $null; $env:FIRMA_ARGS = $null; $sello = "/tr $Timestamp /td SHA256"
if ($TestCertificate -and -not $Pfx)
{
    $Pfx = "$output\test.pfx"; $Password = ConvertTo-SecureString 'prueba' -AsPlainText -Force; $sello = ''
    if (-not (Test-Path $Pfx))
    {
        $pedido = New-Object Security.Cryptography.X509Certificates.CertificateRequest $editor, ([Security.Cryptography.RSA]::Create(2048)), ([Security.Cryptography.HashAlgorithmName]::SHA256), ([Security.Cryptography.RSASignaturePadding]::Pkcs1)
        $usos = New-Object Security.Cryptography.OidCollection; [void]$usos.Add((New-Object Security.Cryptography.Oid '1.3.6.1.5.5.7.3.3'))
        $pedido.CertificateExtensions.Add((New-Object Security.Cryptography.X509Certificates.X509BasicConstraintsExtension $false, $false, 0, $true))
        $pedido.CertificateExtensions.Add((New-Object Security.Cryptography.X509Certificates.X509KeyUsageExtension 'DigitalSignature', $true))
        $pedido.CertificateExtensions.Add((New-Object Security.Cryptography.X509Certificates.X509EnhancedKeyUsageExtension $usos, $false))
        $nuevo = $pedido.CreateSelfSigned([DateTimeOffset]::Now.AddDays(-1), [DateTimeOffset]::Now.AddYears(3))
        [IO.File]::WriteAllBytes($Pfx, $nuevo.Export('Pfx', 'prueba')); [IO.File]::WriteAllBytes("$output\test.cer", $nuevo.Export('Cert'))
    }
}
if ($Pfx)
{
    $Pfx = (Resolve-Path $Pfx).Path; if (-not $Password) { $Password = Read-Host 'Contraseña del certificado' -AsSecureString }
    $texto = (New-Object Management.Automation.PSCredential 'x', $Password).GetNetworkCredential().Password
    $editor = (New-Object Security.Cryptography.X509Certificates.X509Certificate2 $Pfx, $Password).Subject       # el MSIX tiene que llevar el mismo titular
    $env:FIRMA_HERRAMIENTA = "$bin\signtool.exe"; $env:FIRMA_ARGS = "/q /fd SHA256 $sello /f `"$Pfx`" /p `"$texto`""
}

try
{
    $hechos = @(); $msi = "$output\TheFortress-$Version.msi"
    if ($Only -contains 'msi' -or $Only -contains 'exe')
    {
        Invoke-Paso 'MSI' { dotnet build "$PSScriptRoot\msi\Fortress.Msi.wixproj" -c Release --nologo -v minimal -p:Juego=$juego -p:VersionJuego=$Version -o "$work\msi" }
        Copy-Item (Get-ChildItem "$work\msi" -Recurse -Filter TheFortress.msi | Sort-Object LastWriteTime | Select-Object -Last 1).FullName $msi -Force; $hechos += $msi
        # que no falte nada: se cuentan los ficheros de dentro
        $w = New-Object -ComObject WindowsInstaller.Installer; $db = $w.GetType().InvokeMember('OpenDatabase', 'InvokeMethod', $null, $w, @($msi, 0)); $v = $db.GetType().InvokeMember('OpenView', 'InvokeMethod', $null, $db, @('SELECT `File` FROM `File`')); [void]$v.GetType().InvokeMember('Execute', 'InvokeMethod', $null, $v, $null)
        $n = 0; while ($v.GetType().InvokeMember('Fetch', 'InvokeMethod', $null, $v, $null)) { $n++ }; [void]$v.GetType().InvokeMember('Close', 'InvokeMethod', $null, $v, $null); foreach ($o in $v, $db, $w) { [void][Runtime.InteropServices.Marshal]::FinalReleaseComObject($o) }
        if ($n -ne $total) { throw "El MSI lleva $n ficheros y el juego tiene $total." }; Write-Host "   $n ficheros, como el juego"
    }
    if ($Only -contains 'exe')
    {
        Invoke-Paso 'EXE' { dotnet build "$PSScriptRoot\exe\Fortress.Exe.wixproj" -c Release --nologo -v minimal -p:Msi=$msi -p:VersionJuego=$Version -o "$work\exe" }
        $exe = "$output\TheFortress-$Version-Setup.exe"; Copy-Item (Get-ChildItem "$work\exe" -Recurse -Filter TheFortress-Setup.exe | Sort-Object LastWriteTime | Select-Object -Last 1).FullName $exe -Force; $hechos += $exe
    }
    if ($Only -contains 'msix')
    {
        $msix = "$output\TheFortress-$Version.msix"; $manifiesto = (Get-Content "$PSScriptRoot\msix\AppxManifest.xml" -Raw -Encoding utf8).Replace('@EDITOR@', [Security.SecurityElement]::Escape($editor)).Replace('@VERSION@', "$Version.0")
        [IO.File]::WriteAllText("$work\AppxManifest.xml", $manifiesto)
        $lista = @('[Files]', "`"$work\AppxManifest.xml`" `"AppxManifest.xml`""); foreach ($l in 'StoreLogo', 'Logo44', 'Logo150') { $lista += "`"$PSScriptRoot\icons\$l.png`" `"Logos\$l.png`"" }
        foreach ($f in Get-ChildItem $juego -Recurse -File) { $r = $f.FullName.Substring($juego.Length + 1); $lista += "`"$($f.FullName)`" `"$r`"" }
        [IO.File]::WriteAllLines("$work\msix.txt", $lista)
        Invoke-Paso 'MSIX' { & "$bin\makeappx.exe" pack /o /h SHA256 /f "$work\msix.txt" /p $msix | Select-Object -Last 2 }
        if ($Pfx) { Invoke-Paso 'Firmar el MSIX' { cmd /c "`"`"$env:FIRMA_HERRAMIENTA`" sign $env:FIRMA_ARGS `"$msix`"`"" } } else { Write-Warning 'El MSIX va sin firmar y Windows no dejará instalarlo: usa -TestCertificate o -Pfx.' }
        $hechos += $msix
    }
    Get-Item $hechos | Select-Object Name, @{ n = 'MB'; e = { [math]::Round($_.Length / 1MB, 1) } } | Format-Table | Out-Host
}
finally { $env:FIRMA_HERRAMIENTA = $null; $env:FIRMA_ARGS = $null }

<#
.SYNOPSIS
  Genera la copia publicable (portafolio) de este repositorio, con el historial limpio.

.DESCRIPTION
  1. Clona este repo en una carpeta aparte (por defecto ..\Organizador-portafolio). El
     repo de trabajo NO se modifica.
  2. Reescribe el historial de la copia con git-filter-repo:
     - reemplaza toda clave JWT que haya existido en appsettings.json por un valor de ejemplo;
     - reemplaza las credenciales de ejemplo que usaban los documentos antiguos;
     - pone como autor de todos los commits el correo noreply de GitHub.
  3. Renombra la rama master a main en la copia.
  4. Verifica que no quede ninguna clave vieja, que todos los autores usen el noreply y,
     si gitleaks está instalado, que no detecte filtraciones.

  Este script se publica junto con el repo, así que NO contiene ningún secreto ni correo
  personal: las claves viejas se leen del historial en el momento de correr, y el correo
  de autor se reemplaza sin nombrar el original.

  La limpieza es determinista: los mismos commits dan los mismos identificadores. Por eso,
  al regenerar la copia, en GitHub solo aparecen los commits nuevos.

  Requisitos: git, Python con git-filter-repo (py -m pip install --user git-filter-repo).
  No hace push: subir la copia es un paso manual. Al regenerarla, la carpeta se borra y
  pierde su remote: hay que volver a hacer "git remote add origin <url>" antes del push.

.EXAMPLE
  .\scripts\exportar-portafolio.ps1
#>
param(
    [string]$Destino = (Join-Path (Split-Path (Split-Path $PSScriptRoot -Parent) -Parent) 'Organizador-portafolio'),
    # Exporta aunque haya cambios sin commitear (la copia igual lleva solo lo commiteado).
    [switch]$IgnorarCambiosSinCommitear
)

$ErrorActionPreference = 'Stop'

$Origen          = Split-Path $PSScriptRoot -Parent
$ArchivoConfig   = 'backend/MediaOrganizer.API/appsettings.json'
$ClaveDeEjemplo  = 'CAMBIAR-ESTA-CLAVE-EN-USER-SECRETS-min-32-caracteres'
$CorreoPublico   = '33675452+IrvingDevBo@users.noreply.github.com'

# Credenciales de ejemplo de los documentos antiguos (no son reales, pero lo parecían).
# Van como REGEX escrita de forma que no coincida consigo misma ("12[3]" no contiene
# "123"): si fueran texto literal, filter-repo también las reescribiría dentro de
# este mismo script, que se publica.
$EjemplosViejos = @{
    'irving@test\.com' = 'ejemplo@test.local'
    'password12[3]'    = 'contrasena-de-ejemplo'
    'Test1234[!]'      = 'contrasena-de-ejemplo'
}

function Stop-WithError([string]$Mensaje) {
    Write-Host "ERROR: $Mensaje" -ForegroundColor Red
    exit 1
}

# --- 0. Comprobaciones previas -------------------------------------------------------
if ((-not $IgnorarCambiosSinCommitear) -and (git -C $Origen status --porcelain)) {
    Stop-WithError "El repo de trabajo tiene cambios sin commitear. Commitea antes de exportar (la copia solo lleva lo commiteado)."
}
& py -m git_filter_repo --version *> $null
if ($LASTEXITCODE -ne 0) {
    Stop-WithError "Falta git-filter-repo. Instálalo con: py -m pip install --user git-filter-repo"
}

# --- 1. Clon limpio ------------------------------------------------------------------
if (Test-Path $Destino) {
    Write-Host "Borrando la copia anterior: $Destino"
    Remove-Item -Recurse -Force $Destino
}
Write-Host "Clonando $Origen -> $Destino"
git clone --quiet --no-local $Origen $Destino
if ($LASTEXITCODE -ne 0) { Stop-WithError "Falló el clon." }

# --- 2. Claves JWT que existieron en el historial (se leen, no se escriben aquí) -----
$historial = git -C $Destino log -p --all -- $ArchivoConfig
$clavesViejas = [regex]::Matches(($historial -join "`n"), '"Key"\s*:\s*"([^"]+)"') |
    ForEach-Object { $_.Groups[1].Value } |
    Where-Object { $_ -ne $ClaveDeEjemplo } |
    Sort-Object -Unique

$reemplazos = @($clavesViejas | ForEach-Object { "$_==>$ClaveDeEjemplo" })
$reemplazos += $EjemplosViejos.GetEnumerator() | ForEach-Object { "regex:$($_.Key)==>$($_.Value)" }

$archivoReemplazos = Join-Path $env:TEMP "organizador-reemplazos-$PID.txt"
$utf8SinBom = New-Object System.Text.UTF8Encoding($false)
[IO.File]::WriteAllLines($archivoReemplazos, [string[]]$reemplazos, $utf8SinBom)
Write-Host "Claves a reemplazar encontradas en el historial: $(@($clavesViejas).Count)"

# --- 3. Reescritura del historial ----------------------------------------------------
try {
    Push-Location $Destino
    & py -m git_filter_repo --quiet `
        --email-callback "return b'$CorreoPublico'" `
        --replace-text $archivoReemplazos
    if ($LASTEXITCODE -ne 0) { Stop-WithError "Falló git-filter-repo." }

    # La rama pública se llama main (el repo de trabajo sigue con master).
    if (git branch --list master) { git branch -m master main }
}
finally {
    Pop-Location
    Remove-Item -Force -ErrorAction SilentlyContinue $archivoReemplazos
}

# --- 4. Verificación -----------------------------------------------------------------
$fallas = 0
foreach ($clave in $clavesViejas) {
    if (git -C $Destino log --all --format=%h -S $clave) {
        Write-Host "FALLA: una clave vieja sigue en el historial." -ForegroundColor Red; $fallas++
    }
}
foreach ($patron in $EjemplosViejos.Keys) {
    if (git -C $Destino log --all --format=%h -G $patron) {
        Write-Host "FALLA: una credencial de ejemplo vieja sigue en el historial." -ForegroundColor Red; $fallas++
    }
}
$correos = git -C $Destino log --all --format='%ae%n%ce' | Sort-Object -Unique
$ajenos = @($correos | Where-Object { $_ -ne $CorreoPublico })
if ($ajenos.Count -gt 0) {
    Write-Host "FALLA: hay commits con otro correo de autor." -ForegroundColor Red; $fallas++
}
if (Get-Command gitleaks -ErrorAction SilentlyContinue) {
    gitleaks git $Destino --no-banner --log-level error
    if ($LASTEXITCODE -ne 0) { Write-Host "FALLA: gitleaks detectó posibles filtraciones." -ForegroundColor Red; $fallas++ }
}
else {
    Write-Host "AVISO: gitleaks no está instalado; se omite ese control." -ForegroundColor Yellow
}

if ($fallas -gt 0) { Stop-WithError "La copia NO está lista para publicar ($fallas fallas)." }

$commits = git -C $Destino rev-list --count HEAD
Write-Host ""
Write-Host "Copia lista para publicar: $Destino ($commits commits, rama main)." -ForegroundColor Green
Write-Host "Siguiente paso (manual): revisar la copia y hacer push desde ahí."

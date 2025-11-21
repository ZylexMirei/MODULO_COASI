<#
Start-All.ps1
Script para iniciar API, frontend y WPF en el orden correcto en entorno de desarrollo.
Ejecutar desde la carpeta raíz de la solución (donde está la carpeta ProyectoLoginOTP.Api).
#>

$ErrorActionPreference = 'Stop'

function Find-ProjectFile($pattern) {
    $cwd = Get-Location
    for ($i = 0; $i -lt 6; $i++) {
        $paths = Get-ChildItem -Path $cwd -Directory -ErrorAction SilentlyContinue
        foreach ($p in $paths) {
            $match = Get-ChildItem -Path (Join-Path $p.FullName $pattern) -ErrorAction SilentlyContinue
            if ($match) { return $match.FullName }
        }
        $cwd = $cwd.Parent
        if (-not $cwd) { break }
    }
    return $null
}

Write-Host "Buscando proyectos en el repositorio..." -ForegroundColor Cyan

# Buscar frontend folder (solo rutas relativas dentro del repositorio)
$scriptDir = Split-Path -Parent $MyInvocation.MyCommand.Path
$repoRoot = Resolve-Path (Join-Path $scriptDir '..')
$searchCandidates = @(
    (Join-Path $repoRoot 'FrontendWeb'),
    (Join-Path $repoRoot 'frontpeticion'),
    (Join-Path $scriptDir 'FrontendWeb'),
    (Join-Path $scriptDir '..\FrontendWeb')
)

$frontendDir = $null
foreach ($c in $searchCandidates) {
    $full = Resolve-Path -Path $c -ErrorAction SilentlyContinue
    if ($full) { $frontendDir = $full.Path; break }
}

if (-not $frontendDir) {
    Write-Warning "No se encontró la carpeta FrontendWeb en ubicaciones estándar del repositorio. Introduce la ruta del frontend RELATIVA al paquete (o presiona Enter para omitir):"
    $inputPath = Read-Host "Ruta del frontend (relativa a la carpeta del script)"
    if ($inputPath) {
        $candidate = Resolve-Path -Path (Join-Path $scriptDir $inputPath) -ErrorAction SilentlyContinue
        if ($candidate) { $frontendDir = $candidate.Path }
    }
}

if ($frontendDir) { Write-Host "Frontend encontrado en: $frontendDir" -ForegroundColor Green } else { Write-Warning "Frontend no localizado. El script continuará intentando iniciar API y WPF." }

# Buscar API csproj
$apiCsproj = Find-ProjectFile('ProyectoLoginOTP.Api.csproj')
if ($apiCsproj) { Write-Host "API csproj encontrado: $apiCsproj" -ForegroundColor Green } else { Write-Warning "No se encontró ProyectoLoginOTP.Api.csproj automáticamente." }

# Buscar WPF csproj
$wpfCsproj = Find-ProjectFile('ProyectoLoginOTP.Wpf.csproj')
if ($wpfCsproj) { Write-Host "WPF csproj encontrado: $wpfCsproj" -ForegroundColor Green } else { Write-Warning "No se encontró ProyectoLoginOTP.Wpf.csproj automáticamente." }

# Start API
if ($apiCsproj) {
    Write-Host "Iniciando API..." -ForegroundColor Cyan
    Start-Process -FilePath dotnet -ArgumentList "run --project `"$apiCsproj`"" -NoNewWindow
    Start-Sleep -Seconds 2
} else { Write-Warning "API no iniciada (csproj no localizado)." }

# Start frontend (npm)
if ($frontendDir) {
    if (Get-Command npm -ErrorAction SilentlyContinue) {
        Write-Host "Instalando dependencias npm (si hace falta)..." -ForegroundColor Cyan
        Push-Location $frontendDir
        # Ejecutar npm install (no falla si ya está instalado)
        try {
            Start-Process -FilePath npm -ArgumentList 'install' -NoNewWindow -Wait
        } catch {
            Write-Warning "npm install falló o no está disponible en PATH. Continúo..."
        }

        Write-Host "Arrancando servidor dev del frontend (npm run dev)..." -ForegroundColor Cyan
        Start-Process -FilePath npm -ArgumentList 'run dev' -WorkingDirectory $frontendDir
        Pop-Location
        Start-Sleep -Seconds 2
    } else {
        Write-Warning "npm no está en PATH. Instala Node.js y npm para arrancar el frontend automáticamente." -ForegroundColor Yellow
    }
} else {
    Write-Warning "Frontend no localizado; omitiendo arranque del dev server." -ForegroundColor Yellow
}

# Start WPF
if ($wpfCsproj) {
    Write-Host "Iniciando WPF..." -ForegroundColor Cyan
    Start-Process -FilePath dotnet -ArgumentList "run --project `"$wpfCsproj`"" -NoNewWindow
} else { Write-Warning "WPF no iniciada (csproj no localizado)." }

Write-Host "Script finalizado: API / Frontend / WPF iniciados (si se localizaron)." -ForegroundColor Green

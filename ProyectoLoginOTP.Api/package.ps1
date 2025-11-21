# package.ps1
# Crea un ZIP listo para compartir que incluye:
# - ProyectoLoginOTP.Api
# - ProyectoLoginOTP.Wpf (sin bin/obj)
# - FrontendWeb/dist (si existe)
# Ejecuta este script desde la raíz de la solución.

param(
    [string]$OutputZipName = "ProyectoLoginOTP_Package.zip"
)

$ErrorActionPreference = 'Stop'

$root = Get-Location
Write-Host "Root: $root"

$apiDir = Join-Path $root "ProyectoLoginOTP.Api"
$wpfDir = Join-Path $root "ProyectoLoginOTP.Wpf"
$frontendDir = Join-Path $root "FrontendWeb"
$staging = Join-Path $root "_package_staging"

if (Test-Path $staging) { Remove-Item $staging -Recurse -Force }
New-Item -Path $staging -ItemType Directory | Out-Null

# Copiar API
if (Test-Path $apiDir) {
    Write-Host "Copiando API..."
    Copy-Item $apiDir (Join-Path $staging "ProyectoLoginOTP.Api") -Recurse -Force
} else { Write-Warning "No se encontró ProyectoLoginOTP.Api en la raíz." }

# Copiar WPF excluyendo bin/obj
if (Test-Path $wpfDir) {
    Write-Host "Copiando WPF (excluyendo bin/obj)..."
    $wpfTarget = Join-Path $staging "ProyectoLoginOTP.Wpf"
    New-Item -Path $wpfTarget -ItemType Directory | Out-Null
    Get-ChildItem -Path $wpfDir -Force | Where-Object { $_.Name -notin @('bin','obj') } | ForEach-Object {
        Copy-Item $_.FullName (Join-Path $wpfTarget $_.Name) -Recurse -Force
    }
} else { Write-Warning "No se encontró ProyectoLoginOTP.Wpf en la raíz." }

# Copiar Frontend dist si existe
$dist = Join-Path $frontendDir "dist"
if (Test-Path $dist) {
    Write-Host "Copiando FrontendWeb/dist..."
    $frontendTarget = Join-Path $staging "FrontendWeb"
    New-Item -Path $frontendTarget -ItemType Directory | Out-Null
    Copy-Item $dist (Join-Path $frontendTarget "dist") -Recurse -Force
} else {
    Write-Warning "No se encontró FrontendWeb/dist. Si quieres incluir el frontend, ejecuta 'npm run build' en FrontendWeb y vuelve a correr este script." 
}

# Crear README
$readme = @"
INSTRUCCIONES

1) Instalar .NET 8 Runtime en la máquina receptora.
2) (Opcional) Si el navegador muestra advertencia HTTPS: ejecutar una vez: dotnet dev-certs https --trust
3) Editar ProyectoLoginOTP.Api\appsettings.json si la cadena de conexión debe cambiarse.
4) En la carpeta descomprimida, abrir PowerShell y ejecutar:
   cd ProyectoLoginOTP.Api
   dotnet run
5) Ejecutar la WPF desde Visual Studio o el exe en ProyectoLoginOTP.Wpf\bin\Debug\net8.0-windows (si la compilaste).

Notas:
- Incluye FrontendWeb/dist para evitar que el receptor necesite Node.
- Asegúrate de configurar EmailSettings en appsettings.json para que los OTP lleguen por correo.
"@
$readme | Out-File -FilePath (Join-Path $staging "README.txt") -Encoding UTF8

# Crear ZIP
$zipPath = Join-Path $root $OutputZipName
if (Test-Path $zipPath) { Remove-Item $zipPath -Force }
Write-Host "Creando ZIP en: $zipPath"
Compress-Archive -Path (Join-Path $staging '*') -DestinationPath $zipPath -Force
Write-Host "ZIP creado: $zipPath"

# Limpiar staging
Remove-Item $staging -Recurse -Force
Write-Host "Hecho."
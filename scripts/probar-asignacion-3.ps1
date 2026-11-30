# Un solo comando para toda la suite ejecutable desde un clon limpio.
# El nombre del archivo se conserva para no romper el comando publicado; desde la
# Asignación 4 incluye también la suite de auditoría.
# Las nueve suites de pieza no necesitan base ni red (RD-12). Biblioteca.Api.Tests se
# ejecuta sólo si el entorno ya tiene SQL accesible desde el host; si no, se omite con
# un aviso explícito porque su ejecución en contenedor se documenta aparte en el README.

$ErrorActionPreference = 'Stop'

$proyectos = @(
    'Biblioteca.Nucleo.Tests',
    'Biblioteca.Identidad.Tests',
    'Biblioteca.Permisos.Tests',
    'Biblioteca.Documentos.Tests',
    'Biblioteca.Biblioteca.Tests',
    'Biblioteca.Notificaciones.Tests',
    'Biblioteca.Correo.Tests',
    'Biblioteca.Reportes.Tests',
    'Biblioteca.Auditoria.Tests'
)

foreach ($proyecto in $proyectos) {
    Write-Host "`n== $proyecto =="
    dotnet test "tests/$proyecto"
    if ($LASTEXITCODE -ne 0) {
        throw "Falló la suite $proyecto (código $LASTEXITCODE)."
    }
}

if ($env:ConnectionStrings__Biblioteca -and $env:Correo__UrlBasePublica) {
    Write-Host "`n== Biblioteca.Api.Tests =="
    dotnet test 'tests/Biblioteca.Api.Tests'
    if ($LASTEXITCODE -ne 0) {
        throw "Falló la suite Biblioteca.Api.Tests (código $LASTEXITCODE)."
    }
}
else {
    Write-Host "`n== Biblioteca.Api.Tests =="
    Write-Host 'Omitida: requiere ConnectionStrings__Biblioteca y Correo__UrlBasePublica con SQL accesible desde el host.'
    Write-Host 'La verificación de la aplicación real se documenta con GET /salud en el README.'
}

Write-Host "`nTodas las suites ejecutadas pasaron."
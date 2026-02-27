# Powershell helper to stop any running ProyectoAPI.exe instances
# Usage: from repo root: .\Scripts\kill-api.ps1

Get-Process -Name ProyectoAPI -ErrorAction SilentlyContinue | ForEach-Object {
    try {
        Write-Host "Killing PID $($_.Id) (ProyectoAPI.exe)..." -ForegroundColor Yellow
        Stop-Process -Id $_.Id -Force
    } catch {
        Write-Warning "Failed to stop process ID $($_.Id): $_"
    }
}

if (-not (Get-Process -Name ProyectoAPI -ErrorAction SilentlyContinue)) {
    Write-Host "No ProyectoAPI process running." -ForegroundColor Green
} else {
    Write-Host "Some ProyectoAPI processes remain; check manually." -ForegroundColor Red
}
# SmartDesk - Start Backend + Frontend together

$root = $PSScriptRoot

Write-Host "Stopping any existing SmartDesk processes..." -ForegroundColor Yellow

# Kill any dotnet process running our API
Get-Process -Name "dotnet" -ErrorAction SilentlyContinue |
    Where-Object { $_.Path -like "*dotnet*" } |
    Stop-Process -Force -ErrorAction SilentlyContinue

# Kill any node/vite process on port 5173
$nodeProcs = Get-NetTCPConnection -LocalPort 5173 -ErrorAction SilentlyContinue
if ($nodeProcs) {
    $nodeProcs | ForEach-Object {
        Stop-Process -Id $_.OwningProcess -Force -ErrorAction SilentlyContinue
    }
}

# Kill any process on port 5089 (API)
$apiProcs = Get-NetTCPConnection -LocalPort 5089 -ErrorAction SilentlyContinue
if ($apiProcs) {
    $apiProcs | ForEach-Object {
        Stop-Process -Id $_.OwningProcess -Force -ErrorAction SilentlyContinue
    }
}

Start-Sleep -Seconds 2
Write-Host "Starting SmartDesk..." -ForegroundColor Cyan

# Start API in a new window
Start-Process powershell -ArgumentList "-NoExit", "-Command",
    "cd '$root\src\SmartDesk.API'; Write-Host 'Starting API on http://localhost:5089' -ForegroundColor Green; & 'C:\Program Files\dotnet\dotnet.exe' run --launch-profile http"

# Give the API time to begin startup
Start-Sleep -Seconds 4

# Start React frontend in a new window
Start-Process powershell -ArgumentList "-NoExit", "-Command",
    "cd '$root\src\SmartDesk.Web'; Write-Host 'Starting React on http://localhost:5173' -ForegroundColor Green; npm run dev"

# Open browser after servers are ready
Start-Sleep -Seconds 5
Start-Process "http://localhost:5173"

Write-Host ""
Write-Host "Both servers are starting!" -ForegroundColor Green
Write-Host "API    -> http://localhost:5089" -ForegroundColor Yellow
Write-Host "App    -> http://localhost:5173" -ForegroundColor Yellow
Write-Host ""
Write-Host "Browser will open automatically." -ForegroundColor Cyan

# SmartDesk - Start Backend + Frontend together

$root = $PSScriptRoot

Write-Host "Starting SmartDesk..." -ForegroundColor Cyan

# Start API in a new window
Start-Process powershell -ArgumentList "-NoExit", "-Command",
    "cd '$root\src\SmartDesk.API'; Write-Host 'Starting API on http://localhost:5089' -ForegroundColor Green; & 'C:\Program Files\dotnet\dotnet.exe' run --launch-profile http"

# Give the API 3 seconds to begin startup
Start-Sleep -Seconds 3

# Start React frontend in a new window
Start-Process powershell -ArgumentList "-NoExit", "-Command",
    "cd '$root\src\SmartDesk.Web'; Write-Host 'Starting React on http://localhost:5173' -ForegroundColor Green; npm run dev"

# Open browser after a short delay
Start-Sleep -Seconds 4
Start-Process "http://localhost:5173"

Write-Host ""
Write-Host "Both servers are starting!" -ForegroundColor Green
Write-Host "API    -> http://localhost:5089" -ForegroundColor Yellow
Write-Host "App    -> http://localhost:5173" -ForegroundColor Yellow
Write-Host ""
Write-Host "Browser will open automatically." -ForegroundColor Cyan

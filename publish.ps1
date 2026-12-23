# Builds one folder (publish\) holding the API and the website, ready to upload to the host.
#   powershell -ExecutionPolicy Bypass -File .\publish.ps1
$root = $PSScriptRoot
$out = Join-Path $root "publish"
$settingsPath = Join-Path $root "src\SmartDesk.API\appsettings.Production.json"

function Assert-Ok($step) {
    if ($LASTEXITCODE -ne 0) { throw "$step failed. Fix the error above and run the script again." }
}

if (-not (Test-Path $settingsPath)) {
    throw "Missing $settingsPath. See 'Deploy' in README.md."
}
$settings = Get-Content $settingsPath -Raw | ConvertFrom-Json
if ($settings.ConnectionStrings.DefaultConnection -like "*PASTE*") {
    throw "Put your database connection string in $settingsPath first."
}
if (-not $settings.Admin.Email -or -not $settings.Admin.Password) {
    Write-Warning "Admin email or password is empty. A new database will have no admin."
}

if (Test-Path $out) { Remove-Item $out -Recurse -Force }

# Without the trained models every ticket would be tagged Bug / Medium
dotnet run --project "$root\src\SmartDesk.ML"
Assert-Ok "Training the models"

Push-Location "$root\src\SmartDesk.Web"
try {
    npm ci
    Assert-Ok "Installing website packages"
    npm run build
    Assert-Ok "Building the website"
}
finally { Pop-Location }

dotnet publish "$root\src\SmartDesk.API" -c Release -o $out
Assert-Ok "Publishing the API"

New-Item -ItemType Directory -Force (Join-Path $out "wwwroot") | Out-Null
Copy-Item "$root\src\SmartDesk.Web\dist\*" (Join-Path $out "wwwroot") -Recurse -Force

Write-Host ""
Write-Host "Ready. Upload everything inside: $out" -ForegroundColor Green
Write-Host "That folder contains your database password. Do not share it." -ForegroundColor Yellow

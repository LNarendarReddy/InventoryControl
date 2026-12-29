# Builds the install package for the server: package\NSRetailWeb-<version>.zip. Copy it to the server and follow DEPLOYMENT.md.
# The package holds the password key of the Windows app, so keep it private. Git ignores the package folder.
$ErrorActionPreference = 'Stop'
$api = Join-Path $PSScriptRoot 'api\NSRetail.Web.Api'
$web = Join-Path $PSScriptRoot 'web'
$scripts = Join-Path (Split-Path $PSScriptRoot) 'Database\Scripts'
$version = (Get-Content (Join-Path $web 'package.json') -Raw | ConvertFrom-Json).version
$folder = Join-Path $PSScriptRoot "package\NSRetailWeb-$version"

if (-not (Get-Command node -ErrorAction SilentlyContinue)) {
    $node = Get-ChildItem "$env:ProgramFiles\Microsoft Visual Studio\2022\*\MSBuild\Microsoft\VisualStudio\NodeJs\node.exe" -ErrorAction SilentlyContinue |
        Select-Object -First 1
    if (-not $node) { throw 'Node was not found. Install Node 20.19 or later.' }
    $env:Path = "$($node.DirectoryName);$env:Path"
}
if (Test-Path $folder) { Remove-Item $folder -Recurse -Force }
New-Item -ItemType Directory -Force "$folder\sql" | Out-Null

Push-Location $web
try {
    npm.cmd run build
    if ($LASTEXITCODE -ne 0) { throw 'The web pages did not build.' }
}
finally { Pop-Location }

# Self-contained, so nothing has to be installed on the server and the .NET of the mobile API is not touched.
dotnet publish $api -c Release -r win-x64 --self-contained true -o "$folder\app" --nologo -v quiet
if ($LASTEXITCODE -ne 0) { throw 'The API did not build.' }
Copy-Item (Join-Path $web 'dist') "$folder\app\wwwroot" -Recurse

$local = Get-Content (Join-Path $api 'appsettings.Local.json') -Raw | ConvertFrom-Json
@{ PasswordCipher = $local.PasswordCipher } | ConvertTo-Json | Set-Content "$folder\password-cipher.json" -Encoding UTF8

Copy-Item (Join-Path $PSScriptRoot 'deploy\*.ps1'), (Join-Path $PSScriptRoot 'deploy\DEPLOYMENT.md') $folder
# Only a first installation needs this script. Migration scripts are removed after they run on production.
$dashboard = Join-Path $scripts 'Migrations\20261228_Dashboard.sql'
if (Test-Path $dashboard) { Copy-Item $dashboard "$folder\sql\1-Dashboard.sql" }
# Scripts of this release that are still to be run on production.
Get-ChildItem (Join-Path $scripts 'Migrations') -ErrorAction SilentlyContinue | Where-Object Name -Match '_(Dashboard.+|Admin)\.sql$' | Copy-Item -Destination "$folder\sql"
Copy-Item (Join-Path $scripts 'Jobs\NSRetail\DashboardData-01-Install.sql') "$folder\sql\2-DashboardJob-Install.sql"
Copy-Item (Join-Path $scripts 'Jobs\NSRetail\DashboardData-02-RunNow.sql') "$folder\sql\3-DashboardJob-RunNow.sql"
Copy-Item (Join-Path $scripts 'Jobs\NSRetail\DashboardData-03-Status.sql') "$folder\sql\4-DashboardJob-Status.sql"
Copy-Item (Join-Path $PSScriptRoot 'deploy\WebLogin.sql') "$folder\sql\5-WebLogin.sql"
Copy-Item (Join-Path $PSScriptRoot 'deploy\CloudLogin.sql') "$folder\sql\6-CloudLogin.sql"

$zip = "$folder.zip"
if (Test-Path $zip) { Remove-Item $zip }
Compress-Archive "$folder\*" $zip
"Ready: $zip ($([math]::Round((Get-Item $zip).Length / 1MB)) MB)"

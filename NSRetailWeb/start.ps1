# Starts the API and the web application on this computer. Press Ctrl+C to stop both.
$ErrorActionPreference = 'Stop'
$apiFolder = Join-Path $PSScriptRoot 'api\NSRetail.Web.Api'
$webFolder = Join-Path $PSScriptRoot 'web'

if (-not (Test-Path (Join-Path $apiFolder 'appsettings.Local.json'))) {
    throw 'Copy appsettings.Local.example.json to appsettings.Local.json in api\NSRetail.Web.Api and fill it in first.'
}
if (-not (Get-Command node -ErrorAction SilentlyContinue)) {
    $node = Get-ChildItem "$env:ProgramFiles\Microsoft Visual Studio\2022\*\MSBuild\Microsoft\VisualStudio\NodeJs\node.exe" -ErrorAction SilentlyContinue |
        Select-Object -First 1
    if (-not $node) { throw 'Node was not found. Install Node 20.19 or later.' }
    $env:Path = "$($node.DirectoryName);$env:Path"
}

dotnet build $apiFolder --nologo -v quiet
if ($LASTEXITCODE -ne 0) { throw 'The API did not build.' }

$api = Start-Process dotnet -ArgumentList 'run', '--no-build', '--no-launch-profile' -WorkingDirectory $apiFolder -NoNewWindow -PassThru
try {
    Set-Location $webFolder
    if (-not (Test-Path 'node_modules')) { npm ci }
    npm run dev
}
finally {
    # dotnet run starts the API as a child process, so stop the whole tree.
    if (-not $api.HasExited) { taskkill /PID $api.Id /T /F | Out-Null }
}

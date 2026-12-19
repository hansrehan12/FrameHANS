param([string]$Output = "app")
$ErrorActionPreference = "Stop"
Set-Location -LiteralPath $PSScriptRoot
$local = "D:\program files apk\FrameHANS-SDK"
if (Test-Path "$local\dotnet.exe") {
    $env:PATH = "$local;$env:PATH"
    $env:DOTNET_ROOT = $local
    $env:DOTNET_CLI_HOME = "$local\home"
    $env:NUGET_PACKAGES = "$local\packages"
}
$env:DOTNET_CLI_TELEMETRY_OPTOUT = "1"
$pm = Join-Path $PSScriptRoot "tools\PresentMon.exe"
if (!(Test-Path $pm)) {
    Invoke-WebRequest -Uri "https://github.com/GameTechDev/PresentMon/releases/download/v2.6.1/PresentMon-2.6.1-x64.exe" -OutFile $pm -UseBasicParsing
}
if ((Get-FileHash $pm -Algorithm SHA256).Hash -ne "809C339627136CB618B1C702A330045614D90BED42A9A4C74F0D817D8142845A") {
    throw "Hash PresentMon tidak sesuai"
}
dotnet restore src --locked-mode
if ($LASTEXITCODE) { throw "Restore gagal" }
dotnet publish src --no-restore -c Release -o $Output
if ($LASTEXITCODE) { throw "Build gagal" }

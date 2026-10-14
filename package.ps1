# Собирает Release и упаковывает zip для GitHub Releases / Nexus.
# Запуск: powershell -ExecutionPolicy Bypass -File package.ps1
$ErrorActionPreference = 'Stop'
Set-Location $PSScriptRoot

$version = ([xml](Get-Content 'NR.PhoneTrackPicker.csproj')).Project.PropertyGroup.Version | Where-Object { $_ } | Select-Object -First 1
dotnet build -c Release -p:SkipCopy=true -nologo -v q
if ($LASTEXITCODE -ne 0) { throw 'Build failed' }

$stage = Join-Path 'dist' 'stage'
Remove-Item 'dist' -Recurse -Force -ErrorAction SilentlyContinue
New-Item -ItemType Directory -Force "$stage\BepInEx\plugins\NR.PhoneTrackPicker" | Out-Null

Copy-Item 'bin\Release\NR.PhoneTrackPicker.dll' "$stage\BepInEx\plugins\NR.PhoneTrackPicker\"
Copy-Item 'README.md', 'LICENSE' "$stage\BepInEx\plugins\NR.PhoneTrackPicker\"

$zip = Join-Path $PSScriptRoot "dist\NR.PhoneTrackPicker-$version.zip"
# Compress-Archive в Windows PowerShell пишет пути через '\', это ломает Vortex и часть архиваторов.
Add-Type -AssemblyName System.IO.Compression, System.IO.Compression.FileSystem
$root = (Resolve-Path $stage).Path
$archive = [IO.Compression.ZipFile]::Open($zip, 'Create')
try {
    Get-ChildItem $root -Recurse -File | ForEach-Object {
        $entry = $_.FullName.Substring($root.Length + 1).Replace('\', '/')
        [IO.Compression.ZipFileExtensions]::CreateEntryFromFile($archive, $_.FullName, $entry) | Out-Null
    }
} finally { $archive.Dispose() }
Remove-Item $stage -Recurse -Force
Write-Host "Done: $zip"

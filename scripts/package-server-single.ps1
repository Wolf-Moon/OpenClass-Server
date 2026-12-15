$ErrorActionPreference='Stop'
$projectRoot=Split-Path -Parent $PSScriptRoot
$metadata=Get-Content -LiteralPath (Join-Path $projectRoot 'outputs/standalone-server-latest.json') -Raw | ConvertFrom-Json
$compiler=Join-Path $env:WINDIR 'Microsoft.NET/Framework64/v4.0.30319/csc.exe'
$version=(Get-Content -Raw -LiteralPath (Join-Path $projectRoot 'package.json') | ConvertFrom-Json).version
$delivery=Join-Path $projectRoot "outputs/OpenClass-Server-$version-win-x64"
New-Item -ItemType Directory -Path $delivery -Force -ErrorAction Stop | Out-Null
$output=Join-Path $delivery "OpenClass-Server-$version-win-x64.exe"
Copy-Item -LiteralPath (Join-Path $PSScriptRoot "../.env.example") -Destination (Join-Path $delivery "OpenClass-Server.env.example")
$framework=Split-Path -Parent $compiler
& $compiler /nologo /codepage:65001 /target:winexe /platform:x64 /optimize+ "/win32manifest:$PSScriptRoot/StandaloneLauncher.manifest" "/out:$output" /reference:System.Windows.Forms.dll /reference:System.Drawing.dll "/reference:$framework/System.IO.Compression.dll" "/resource:$($metadata.archive),server.zip" (Join-Path $PSScriptRoot 'StandaloneLauncher.cs')
if($LASTEXITCODE -ne 0){throw 'Launcher compilation failed'}
$sha=[System.Security.Cryptography.SHA256]::Create()
$stream=[System.IO.File]::OpenRead($output)
try {
  $hash=[BitConverter]::ToString($sha.ComputeHash($stream)).Replace('-','').ToLowerInvariant()
} finally {
  $stream.Dispose()
  $sha.Dispose()
}
Set-Content -LiteralPath "$output.sha256" -Value "$hash  $([IO.Path]::GetFileName($output))" -Encoding ascii
@{executable=$output;archive=$metadata.archive;sha256=$hash} | ConvertTo-Json | Set-Content -LiteralPath (Join-Path $projectRoot 'outputs/standalone-single-latest.json') -Encoding utf8
Write-Output $output

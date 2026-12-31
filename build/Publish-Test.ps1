param([Parameter(Mandatory)][version]$Version)
$ErrorActionPreference = 'Stop'
Set-Location "$PSScriptRoot/.."
if ($Version.Revision -lt 0 -or $Version.Revision -gt 65534) { throw 'Expected yyyy.M.d.sequence' }
if (!$env:SYNCFUSION_LICENSE_KEY) { throw 'Missing registration' }
$key = New-TemporaryFile
$out = Join-Path $PWD "Builds/Publish/$Version"
if (Test-Path $out) { throw "Use a clean output directory: $out" }
try {
    [IO.File]::WriteAllText($key.FullName, $env:SYNCFUSION_LICENSE_KEY.Trim())
    Remove-Item Env:SYNCFUSION_LICENSE_KEY
    dotnet publish src/EbookManager.App -c Release -r win-x64 --self-contained true -o $out `
        -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:PublishTrimmed=false `
        -p:DebugType=None -p:DebugSymbols=false -p:ContinuousIntegrationBuild=true `
        -p:SagaTestRelease=true "-p:SagaRegistrationFile=$key" "-p:SagaDailyBuildVersion=$Version"
    if ($LASTEXITCODE) { throw 'Publish failed' }
} finally { Remove-Item -LiteralPath $key.FullName }
if (@(Get-ChildItem $out -Force).Count -ne 1 -or !(Test-Path "$out/Saga.exe")) { throw 'Unexpected publish output' }
# Reject developer paths even if a future package embeds source information.
Add-Type -TypeDefinition 'using System; public static class SagaPackageCheck { public static bool Contains(byte[] data, byte[] needle) => data.AsSpan().IndexOf(needle) >= 0; }'
$bytes = [IO.File]::ReadAllBytes("$out/Saga.exe")
foreach ($path in @($PWD.Path, $HOME)) {
    foreach ($encoding in @([Text.Encoding]::UTF8, [Text.Encoding]::Unicode)) {
        if ([SagaPackageCheck]::Contains($bytes, $encoding.GetBytes($path))) { throw 'Local path in package' }
    }
}
if ((Get-Item "$out/Saga.exe").VersionInfo.ProductVersion -ne "$Version") { throw 'Unexpected product version' }
$name = "Saga-Test-$Version-win-x64.exe"
Rename-Item -LiteralPath "$out/Saga.exe" -NewName $name
$hash = (Get-FileHash "$out/$name" -Algorithm SHA256).Hash.ToLowerInvariant()
"$hash  $name" | Set-Content "$out/$name.sha256" -Encoding ascii

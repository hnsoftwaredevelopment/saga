param([Parameter(Mandatory)][string]$Exe)
$ErrorActionPreference = 'Stop'
$Exe = (Resolve-Path -LiteralPath $Exe).Path
$hash = (Get-Content -LiteralPath "$Exe.sha256" -Raw).Split(' ')[0]
if ((Get-FileHash -LiteralPath $Exe -Algorithm SHA256).Hash -ne $hash) { throw 'Checksum mismatch' }
$id = [guid]::NewGuid().ToString('N')
$root = Join-Path ([IO.Path]::GetTempPath()) "Saga-$id"
$lib = Join-Path $root 'Test library'
$db = Join-Path $lib 'library.db'
New-Item -ItemType Directory -Path $lib | Out-Null
function Test-SagaStartup {
    $info = [Diagnostics.ProcessStartInfo]::new($Exe)
    $info.UseShellExecute = $false
    $info.WorkingDirectory = $root
    $info.Environment['SAGA_VERIFY_ID'] = $id
    $info.Environment['DOTNET_BUNDLE_EXTRACT_BASE_DIR'] = "$root/native"
    $info.Environment.Remove('SYNCFUSION_LICENSE_KEY') | Out-Null
    $process = [Diagnostics.Process]::Start($info)
    try {
        $limit = [datetime]::UtcNow.AddSeconds(90)
        do {
            Start-Sleep -Milliseconds 400
            $process.Refresh()
            if ($process.HasExited) { throw "Early exit: $($process.ExitCode)" }
            if ([datetime]::UtcNow -gt $limit) { throw "Startup timeout: $($process.MainWindowTitle)" }
        } until ($process.MainWindowTitle -like '*(Test)' -and $process.Responding)
        if (!$process.CloseMainWindow() -or !$process.WaitForExit(20000) -or $process.ExitCode -ne 0) { throw 'Shutdown failed' }
    } finally {
        if (!$process.HasExited) { $process.Kill(); $process.WaitForExit() }
        $process.Dispose()
    }
}
Test-SagaStartup
'Empty profile OK'
@{ lastLibraryPath=$lib; culture='nl-NL'; theme='Light'; defaultView='Detailed'; confirmDelete=$true } |
    ConvertTo-Json | Set-Content -LiteralPath "$root/settings.json" -Encoding utf8
Test-SagaStartup
if (!(Test-Path $db) -or (Get-Item $db).Length -lt 4096) { throw 'No SQLite database' }
if (!(Get-ChildItem "$root/native" -Recurse -Filter e_sqlite3.dll)) { throw 'Missing native SQLite' }
$created = (Get-Item $db).CreationTimeUtc
Test-SagaStartup
if ((Get-Item $db).CreationTimeUtc -ne $created) { throw 'Database replaced' }
'SQLite creation and reopen OK'
if ((Resolve-Path -LiteralPath $root).Path -eq [IO.Path]::GetFullPath($root) -and (Split-Path $root -Leaf) -eq "Saga-$id") {
    Remove-Item -LiteralPath $root -Recurse -Force
}

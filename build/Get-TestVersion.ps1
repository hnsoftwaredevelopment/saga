param([datetime]$Date = [TimeZoneInfo]::ConvertTimeBySystemTimeZoneId([datetime]::UtcNow,'W. Europe Standard Time'))
$ErrorActionPreference = 'Stop'
$day = $Date.ToString('yyyy.M.d',[cultureinfo]::InvariantCulture)
$tags = git tag --list "v$day.*"
if ($LASTEXITCODE) { throw 'Cannot read tags' }
$next = 1
foreach ($tag in $tags) {
    if ($tag -match "^v$([regex]::Escape($day))\.(\d+)$") {
        $next = [Math]::Max($next, 1 + [int]$Matches[1])
    }
}
if ($next -gt 65534) { throw 'Version range exhausted' }
"$day.$next"

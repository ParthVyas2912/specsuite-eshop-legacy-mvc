#requires -Version 7
# Hosts the published legacy app on IIS Express against SQL Server LocalDB
# (the connection string shipped in Web.config), then runs the behaviour probe.
param([Parameter(Mandatory)][string]$SiteDir, [Parameter(Mandatory)][string]$Evidence, [int]$Port = 8080)
$ErrorActionPreference = 'Stop'
New-Item -ItemType Directory -Force $Evidence | Out-Null

$iis = @("$env:ProgramFiles\IIS Express\iisexpress.exe", "${env:ProgramFiles(x86)}\IIS Express\iisexpress.exe") | Where-Object { Test-Path $_ } | Select-Object -First 1
if (-not $iis) {
  Write-Host 'IIS Express not found; installing'
  choco install iisexpress -y --no-progress | Out-Host
  $iis = "$env:ProgramFiles\IIS Express\iisexpress.exe"
}
Write-Host "IIS Express: $iis"

$localdb = Get-Command sqllocaldb -ErrorAction SilentlyContinue
if (-not $localdb) {
  Write-Host 'SQL LocalDB not found; installing'
  choco install sqllocaldb -y --no-progress | Out-Host
  $env:PATH += ";$((Get-ChildItem 'C:\Program Files\Microsoft SQL Server\*\Tools\Binn' -Directory | Select-Object -Last 1).FullName)"
}
sqllocaldb create MSSQLLocalDB -s 2>&1 | Out-Host
sqllocaldb info MSSQLLocalDB | Out-Host

$log = Join-Path $Evidence 'legacy-iisexpress.log'
$proc = Start-Process -FilePath $iis -ArgumentList "/path:$SiteDir", "/port:$Port", '/clr:v4.0', '/systray:false' `
  -RedirectStandardOutput $log -RedirectStandardError "$log.err" -PassThru -NoNewWindow
$base = "http://localhost:$Port"
$ok = $false
for ($i = 0; $i -lt 60 -and -not $ok; $i++) {
  if ($proc.HasExited) { Get-Content $log; throw "IIS Express exited with code $($proc.ExitCode)" }
  Start-Sleep 5
  try { $r = Invoke-WebRequest "$base/" -TimeoutSec 120 -SkipHttpErrorCheck; Write-Host "warm-up $i -> $($r.StatusCode)"; $ok = $r.StatusCode -eq 200 } catch { Write-Host "warm-up $i -> $_" }
}
if (-not $ok) { Get-Content $log -Tail 50; throw 'Legacy app did not start' }
(Invoke-WebRequest "$base/").Content | Set-Content -Encoding utf8 (Join-Path $Evidence 'legacy-home.html')

& "$PSScriptRoot/../tests/behavior-probe.ps1" -BaseUrl $base -Label legacy -Out (Join-Path $Evidence 'legacy-probe.json')
$probe = Get-Content (Join-Path $Evidence 'legacy-probe.json') | ConvertFrom-Json
Stop-Process -Id $proc.Id -Force -ErrorAction SilentlyContinue
"## Legacy app: $($probe.passed)/$($probe.total) behaviour cases passed" | Out-File -Append $env:GITHUB_STEP_SUMMARY
$probe.cases | ForEach-Object { "- $(if($_.pass){'✅'}else{'❌'}) ``$($_.id)`` $($_.description) ($($_.detail))" } | Out-File -Append $env:GITHUB_STEP_SUMMARY

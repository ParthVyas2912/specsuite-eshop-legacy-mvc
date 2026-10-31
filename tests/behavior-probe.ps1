#requires -Version 7
<#
.SYNOPSIS
  Black-box behaviour probe for the eShop catalog app. The same probe is run
  unchanged against the legacy ASP.NET MVC 5 app and the SpecSuite-modernized
  app, so the two result files can be compared case by case.
.EXAMPLE
  ./tests/behavior-probe.ps1 -BaseUrl http://localhost:5000 -Label modern -Out evidence/modern-probe.json
#>
param(
  [Parameter(Mandatory)][string]$BaseUrl,
  [Parameter(Mandatory)][string]$Label,
  [Parameter(Mandatory)][string]$Out
)
$ErrorActionPreference = 'Stop'
$BaseUrl = $BaseUrl.TrimEnd('/')
$session = New-Object Microsoft.PowerShell.Commands.WebRequestSession
$results = [System.Collections.Generic.List[object]]::new()

function Invoke-Probe([string]$Method, [string]$Path, $Body = $null, [string]$ContentType = $null) {
  $p = @{ Uri = "$BaseUrl$Path"; Method = $Method; WebSession = $session; MaximumRedirection = 0
          SkipHttpErrorCheck = $true; ErrorAction = 'SilentlyContinue'; TimeoutSec = 60 }
  if ($null -ne $Body) { $p.Body = $Body }
  if ($ContentType) { $p.ContentType = $ContentType }
  try { $r = Invoke-WebRequest @p } catch { return [pscustomobject]@{ StatusCode = -1; Content = "$_"; Headers = @{} } }
  $content = if ($r.Content -is [byte[]]) { "<binary $($r.Content.Length) bytes>" } else { [string]$r.Content }
  [pscustomobject]@{ StatusCode = [int]$r.StatusCode; Content = $content; Headers = $r.Headers }
}
function Header($r, $name) { $v = $r.Headers[$name]; if ($v -is [array]) { $v[0] } else { "$v" } }
function Add-Case([string]$Id, [string]$Description, [bool]$Pass, [string]$Detail) {
  $results.Add([pscustomobject]@{ id = $Id; description = $Description; pass = $Pass; detail = $Detail })
  Write-Host ("[{0}] {1} - {2} :: {3}" -f ($(if ($Pass) { 'PASS' } else { 'FAIL' })), $Id, $Description, $Detail)
}
function Get-Token([string]$Html) {
  $m = [regex]::Match($Html, 'name="__RequestVerificationToken"[^>]*value="([^"]+)"')
  if (-not $m.Success) { $m = [regex]::Match($Html, 'value="([^"]+)"[^>]*name="__RequestVerificationToken"') }
  if ($m.Success) { $m.Groups[1].Value } else { $null }
}
function Is-Redirect($r) { $r.StatusCode -in 301, 302, 303, 307, 308 }
function Form-Body([System.Collections.IDictionary]$Fields, [string]$Token) {
  $all = [ordered]@{}
  if ($Token) { $all['__RequestVerificationToken'] = $Token }
  foreach ($k in $Fields.Keys) { $all[$k] = $Fields[$k] }
  ($all.GetEnumerator() | ForEach-Object { [uri]::EscapeDataString($_.Key) + '=' + [uri]::EscapeDataString([string]$_.Value) }) -join '&'
}
function Find-ItemId([string]$Name) {
  for ($page = 0; $page -lt 20; $page++) {
    $r = Invoke-Probe GET "/Catalog/Index?pageSize=10&pageIndex=$page"
    if ($r.StatusCode -ne 200) { return $null }
    $idx = $r.Content.IndexOf([System.Net.WebUtility]::HtmlEncode($Name))
    if ($idx -lt 0) { $idx = $r.Content.IndexOf($Name) }
    if ($idx -ge 0) {
      $m = [regex]::Match($r.Content.Substring($idx), '(?i)/Catalog/Edit/(\d+)')
      if ($m.Success) { return [int]$m.Groups[1].Value }
    }
    if ($r.Content -notmatch '(?i)>\s*Next\s*<') { return $null }
  }
  $null
}

# --- Read paths --------------------------------------------------------------
$r = Invoke-Probe GET '/'
Add-Case 'home' 'GET / renders the catalog list with seeded items' ($r.StatusCode -eq 200 -and $r.Content -match '\.NET Bot Black Hoodie') "status=$($r.StatusCode)"

$r = Invoke-Probe GET '/Catalog/Index?pageSize=5&pageIndex=1'
Add-Case 'paging' 'GET /Catalog/Index?pageSize=5&pageIndex=1 returns page 2' ($r.StatusCode -eq 200 -and $r.Content -notmatch '\.NET Bot Black Hoodie') "status=$($r.StatusCode)"

$r = Invoke-Probe GET '/Catalog/Details/1'
Add-Case 'details' 'GET /Catalog/Details/1 shows item 1 with price 19.50' ($r.StatusCode -eq 200 -and $r.Content -match '\.NET Bot Black Hoodie' -and $r.Content -match '19[\.,]50') "status=$($r.StatusCode)"

$r = Invoke-Probe GET '/Catalog/Details/987654'
Add-Case 'details-404' 'GET /Catalog/Details/<unknown> returns 404' ($r.StatusCode -eq 404) "status=$($r.StatusCode)"

$r = Invoke-Probe GET '/Catalog/Details'
Add-Case 'details-400' 'GET /Catalog/Details without id returns 400' ($r.StatusCode -eq 400) "status=$($r.StatusCode)"

$r = Invoke-Probe GET '/items/1/pic'
Add-Case 'picture' 'GET /items/1/pic returns a PNG image' ($r.StatusCode -eq 200 -and (Header $r 'Content-Type') -match 'image/') "status=$($r.StatusCode) type=$(Header $r 'Content-Type')"

$r = Invoke-Probe GET '/api/brands'
$brands = try { $r.Content | ConvertFrom-Json } catch { $null }
Add-Case 'api-brands' 'GET /api/brands returns the 5 brands as JSON' ($r.StatusCode -eq 200 -and @($brands).Count -eq 5) "status=$($r.StatusCode) count=$(@($brands).Count)"

$r = Invoke-Probe GET '/api/brands/2'
Add-Case 'api-brand' 'GET /api/brands/2 returns the .NET brand' ($r.StatusCode -eq 200 -and $r.Content -match '\.NET') "status=$($r.StatusCode)"

$r = Invoke-Probe GET '/api/brands/999'
Add-Case 'api-brand-404' 'GET /api/brands/999 returns 404' ($r.StatusCode -eq 404) "status=$($r.StatusCode)"

$r = Invoke-Probe DELETE '/api/brands/2'
Add-Case 'api-brand-delete' 'DELETE /api/brands/2 returns 200 (demo: nothing deleted)' ($r.StatusCode -eq 200) "status=$($r.StatusCode)"
$r = Invoke-Probe GET '/api/brands/2'
Add-Case 'api-brand-delete-noop' 'Brand 2 still exists after DELETE' ($r.StatusCode -eq 200 -and $r.Content -match '\.NET') "status=$($r.StatusCode)"

$r = Invoke-Probe GET '/api'
# Legacy quirk: CatalogController2 has [Route("api")] but MVC attribute routes are never mapped, so /api is a 404.
Add-Case 'api-unrouted' 'GET /api is not routed in the legacy app (404) - dead "Hello World" controller' ($r.StatusCode -eq 404) "status=$($r.StatusCode)"

$r = Invoke-Probe GET '/api/files'
Add-Case 'api-files' 'GET /api/files returns a brand export payload' ($r.StatusCode -eq 200) "status=$($r.StatusCode) type=$(Header $r 'Content-Type')"

# --- Write paths: create -> edit -> delete -----------------------------------
$name = "SpecSuite Probe $([guid]::NewGuid().ToString('N').Substring(0,8))"
$r = Invoke-Probe GET '/Catalog/Create'
$token = Get-Token $r.Content
Add-Case 'create-form' 'GET /Catalog/Create renders the form with brand/type lists' ($r.StatusCode -eq 200 -and $r.Content -match 'CatalogBrandId' -and $r.Content -match 'CatalogTypeId') "status=$($r.StatusCode) antiforgery=$([bool]$token)"

$bad = Invoke-Probe POST '/Catalog/Create' (Form-Body @{ Name = ''; Price = '-5'; CatalogTypeId = 1; CatalogBrandId = 1; AvailableStock = 1; RestockThreshold = 0; MaxStockThreshold = 0 } $token) 'application/x-www-form-urlencoded'
Add-Case 'create-invalid' 'POST /Catalog/Create with no name / negative price is rejected and re-shows the form' ($bad.StatusCode -in 200, 400 -and -not (Is-Redirect $bad)) "status=$($bad.StatusCode)"

$r = Invoke-Probe GET '/Catalog/Create'; $token = Get-Token $r.Content
$fields = [ordered]@{ Name = $name; Description = 'created by behavior probe'; Price = '12.34'; PictureFileName = 'dummy.png'
             CatalogTypeId = 2; CatalogBrandId = 5; AvailableStock = 7; RestockThreshold = 1; MaxStockThreshold = 50; OnReorder = 'false' }
$r = Invoke-Probe POST '/Catalog/Create' (Form-Body $fields $token) 'application/x-www-form-urlencoded'
Add-Case 'create' 'POST /Catalog/Create redirects back to the list' (Is-Redirect $r) "status=$($r.StatusCode) location=$(Header $r 'Location')"

$id = Find-ItemId $name
Add-Case 'create-visible' 'Created item appears in the paged list' ($null -ne $id) "id=$id"

if ($id) {
  $r = Invoke-Probe GET "/Catalog/Edit/$id"; $token = Get-Token $r.Content
  Add-Case 'edit-form' "GET /Catalog/Edit/$id renders the edit form" ($r.StatusCode -eq 200 -and $r.Content -match [regex]::Escape($name)) "status=$($r.StatusCode)"
  $fields['Id'] = $id; $fields['Price'] = '45.67'
  $r = Invoke-Probe POST "/Catalog/Edit/$id" (Form-Body $fields $token) 'application/x-www-form-urlencoded'
  Add-Case 'edit' "POST /Catalog/Edit/$id redirects back to the list" (Is-Redirect $r) "status=$($r.StatusCode)"
  $r = Invoke-Probe GET "/Catalog/Details/$id"
  Add-Case 'edit-persisted' 'Edited price 45.67 is persisted' ($r.StatusCode -eq 200 -and $r.Content -match '45[\.,]67') "status=$($r.StatusCode)"

  $r = Invoke-Probe GET "/Catalog/Delete/$id"; $token = Get-Token $r.Content
  Add-Case 'delete-form' "GET /Catalog/Delete/$id renders the confirmation" ($r.StatusCode -eq 200 -and $r.Content -match [regex]::Escape($name)) "status=$($r.StatusCode)"
  $r = Invoke-Probe POST "/Catalog/Delete/$id" (Form-Body @{ Id = $id } $token) 'application/x-www-form-urlencoded'
  Add-Case 'delete' "POST /Catalog/Delete/$id redirects back to the list" (Is-Redirect $r) "status=$($r.StatusCode)"
  $r = Invoke-Probe GET "/Catalog/Details/$id"
  Add-Case 'delete-persisted' 'Deleted item now returns 404' ($r.StatusCode -eq 404) "status=$($r.StatusCode)"
}

$passed = @($results | Where-Object pass).Count
$summary = [pscustomobject]@{ label = $Label; baseUrl = $BaseUrl; timestampUtc = (Get-Date).ToUniversalTime().ToString('o')
                              passed = $passed; total = $results.Count; cases = $results }
New-Item -ItemType Directory -Force (Split-Path -Parent $Out) | Out-Null
$summary | ConvertTo-Json -Depth 5 | Set-Content -Encoding utf8 $Out
Write-Host "`n$Label behaviour probe: $passed / $($results.Count) passed -> $Out"

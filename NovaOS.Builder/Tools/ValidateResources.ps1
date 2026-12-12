param([string]$Root = (Split-Path -Parent (Split-Path -Parent $MyInvocation.MyCommand.Path)))
$ErrorActionPreference = 'Stop'
$langs = @('cs-CZ','sk-SK','en-US')
$stringsDir = Join-Path $Root 'Strings'
$fail = 0

# Parse resw data names
function Get-ReswKeys($path) {
  [xml]$x = Get-Content $path
  $x.root.data | ForEach-Object { $_.name }
}

# 1. malformed check
foreach ($l in $langs) {
  $p = Join-Path $stringsDir "$l/Resources.resw"
  try { [xml](Get-Content $p) | Out-Null } catch { Write-Host "MALFORMED: $p"; $fail++ }
}

# 2. all langs match keys
$keysByLang = @{}
foreach ($l in $langs) {
  $keysByLang[$l] = @(Get-ReswKeys (Join-Path $stringsDir "$l/Resources.resw"))
}
$all = $keysByLang.Values | ForEach-Object { $_ } | Sort-Object -Unique
foreach ($k in $all) {
  foreach ($l in $langs) {
    if ($keysByLang[$l] -notcontains $k) { Write-Host "MISSING in $l : $k"; $fail++ }
  }
}
# duplicates
foreach ($l in $langs) {
  $dups = $keysByLang[$l] | Group-Object | Where-Object { $_.Count -gt 1 }
  foreach ($d in $dups) { Write-Host "DUP in $l : $($d.Name)"; $fail++ }
}

# 3. x:Uid keys have definitions: for each uid, expect at least one resw key starting with uid.
$uids = (Get-ChildItem $Root -Recurse -Filter *.xaml | Select-String -Pattern 'x:Uid="([^"]+)"' -AllMatches | ForEach-Object { $_.Matches.Groups[1].Value }) | Sort-Object -Unique
foreach ($u in $uids) {
  $has = $all | Where-Object { $_ -eq $u -or $_ -like "$u.*" }
  if (-not $has) { Write-Host "UID without definition: $u"; $fail++ }
}

# 4. unresolved identifiers in known bindings: search for .GetString("...") calls
$csFiles = Get-ChildItem $Root -Recurse -Filter *.cs
$getStringKeys = @()
foreach ($f in $csFiles) {
  $m = Select-String -Path $f.FullName -Pattern 'GetString\(\s*"([^"]+)"\s*\)' -AllMatches
  foreach ($mm in $m) { foreach ($g in $mm.Matches) { $getStringKeys += $g.Groups[1].Value } }
}
foreach ($k in ($getStringKeys | Sort-Object -Unique)) {
  if ($all -notcontains $k) { Write-Host "UNRESOLVED GetString: $k"; $fail++ }
}

Write-Host "FAILURES: $fail"
exit $fail
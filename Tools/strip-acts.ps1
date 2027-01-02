<#
.SYNOPSIS
  공개본 폴더에서 뒷막(2·3막) 콘텐츠를 뺀다. publish-portfolio.ps1이 부른다 (원본에는 쓰지 않는다).

.DESCRIPTION
  1. 남길 막에서 참조를 따라가 닿지 않는 넋·넋 카드·묶음·이벤트·이벤트 전용 유물 에셋을 지운다.
  2. 데이터베이스의 목록에서 지운 에셋을 빼고 demo 칸을 켠다 (끝 화면이 데모 문구가 된다).
  3. 시트(CSV)에서 지운 id의 줄을 뺀다.
  4. 글 파일의 표시를 처리한다.
       "공개본 제외 시작" ~ "공개본 제외 끝"   사이를 표시 줄까지 지운다
       "공개본 제외"가 든 줄                 그 줄만 지운다
       <!-- 공개본에만: 글 -->               글만 남긴다
  5. 지운 것의 id나 이름이 어디든 남아 있으면 멈춘다.
#>
param(
    [Parameter(Mandatory = $true)][string]$Stage,
    [int]$MaxAct = 1
)

$ErrorActionPreference = "Stop"
if (Test-Path (Join-Path $Stage ".git")) { throw "git 저장소에는 쓰지 않는다: $Stage" }
$data = Join-Path $Stage "Test\Assets\Data"
$sheets = Join-Path $Stage "Test\DataSheets"

function Read-Text([string]$path) { [IO.File]::ReadAllText($path, [Text.Encoding]::UTF8) }

function Write-Text([string]$path, [string]$text) {
    $head = New-Object byte[] 3
    $fs = [IO.File]::OpenRead($path)
    try { $n = $fs.Read($head, 0, 3) } finally { $fs.Close() }
    $bom = $n -eq 3 -and $head[0] -eq 0xEF -and $head[1] -eq 0xBB -and $head[2] -eq 0xBF
    [IO.File]::WriteAllText($path, $text, (New-Object Text.UTF8Encoding($bom)))
}

# 에셋 YAML의 "\uD55C" 표기를 글자로 바꾼다
function Expand-Escape([string]$s) {
    [regex]::Replace($s, '\\u([0-9A-Fa-f]{4})', { param($m) [string][char][Convert]::ToInt32($m.Groups[1].Value, 16) })
}

function Get-Field([string]$text, [string]$name) {
    $m = [regex]::Match($text, "(?m)^  ${name}: (.+?)\r?$")
    if ($m.Success) { (Expand-Escape $m.Groups[1].Value).Trim('"') } else { "" }
}

# ---- 1. 남길 에셋 찾기 ----
$assets = @{}   # guid → 정보
foreach ($f in Get-ChildItem $data -Recurse -Filter *.asset) {
    $guid = [regex]::Match((Read-Text "$($f.FullName).meta"), "guid: ([0-9a-f]{32})").Groups[1].Value
    $text = Read-Text $f.FullName
    $assets[$guid] = [pscustomobject]@{
        Path = $f.FullName; Kind = $f.Directory.Name; Text = $text
        Refs = @([regex]::Matches($text, "guid: ([0-9a-f]{32})") | ForEach-Object { $_.Groups[1].Value })
    }
}

$queue = New-Object System.Collections.Queue
foreach ($guid in $assets.Keys) {
    $a = $assets[$guid]
    $root = switch ($a.Kind) {
        "Acts" { [int][regex]::Match($a.Path, "act(\d+)\.asset$").Groups[1].Value -le $MaxAct }
        "EnemyGroups" { [int](Get-Field $a.Text "act") -le $MaxAct }
        "Relics" { (Get-Field $a.Text "eventOnly") -ne "1" }
        default { $false }
    }
    if ($root) { $queue.Enqueue($guid) }
}
$keep = @{}
while ($queue.Count -gt 0) {
    $guid = $queue.Dequeue()
    if ($keep[$guid]) { continue }
    $keep[$guid] = $true
    foreach ($r in $assets[$guid].Refs) { if ($assets.ContainsKey($r)) { $queue.Enqueue($r) } }
}

$stripKinds = "Acts", "Enemies", "EnemyCards", "EnemyGroups", "Events", "Relics"
$dropped = @($assets.Keys | Where-Object { $stripKinds -contains $assets[$_].Kind -and -not $keep[$_] })
if ($dropped.Count -eq 0) { throw "뺄 뒷막 에셋을 찾지 못했다 (폴더 구조가 바뀌었는지 확인)" }

$names = @{}   # 남아 있으면 안 되는 글
$ids = @{}
foreach ($guid in $dropped) {
    $a = $assets[$guid]
    $id = Get-Field $a.Text "id"
    if ($id) { $ids[$id] = $true }
    foreach ($field in "displayName", "title") {
        $n = Get-Field $a.Text $field
        if ($n.Length -ge 3) { $names[$n] = $true }
    }
    Remove-Item $a.Path, "$($a.Path).meta" -Force
}
Write-Host "  뒷막 에셋 빼기: $($dropped.Count)개"

# ---- 2. 데이터베이스 목록 ----
$dbPath = Join-Path $data "Season1Database.asset"
$db = Read-Text $dbPath
foreach ($guid in $dropped) { $db = [regex]::Replace($db, "(?m)^  - \{[^\r\n]*$guid[^\r\n]*\}\r?\n", "") }
$db = [regex]::Replace($db, "(?m)^  demo: \d\r?\n", "").TrimEnd() + "`n  demo: 1`n"
Write-Text $dbPath $db

# ---- 3. 시트 ----
foreach ($f in Get-ChildItem $sheets -Filter *.csv) {
    $lines = @([IO.File]::ReadAllLines($f.FullName, [Text.Encoding]::UTF8))
    $left = @($lines | Where-Object { -not $ids.ContainsKey(($_ -split ",")[0]) })
    if ($left.Count -lt $lines.Count) {
        Write-Text $f.FullName (($left -join "`r`n") + "`r`n")
        Write-Host "  시트 줄 빼기: $($f.Name) $($lines.Count - $left.Count)줄"
    }
}

# ---- 4. 글 파일의 표시 ----
foreach ($f in Get-ChildItem $Stage -Recurse -File -Include *.cs, *.md) {
    $text = Read-Text $f.FullName
    if ($text -notmatch "공개본") { continue }
    $starts = [regex]::Matches($text, "공개본 제외 시작").Count
    if ($starts -ne [regex]::Matches($text, "공개본 제외 끝").Count) { throw "제외 표시의 시작과 끝이 맞지 않는다: $($f.FullName)" }
    $new = [regex]::Replace($text, "(?ms)^[^\r\n]*공개본 제외 시작.*?공개본 제외 끝[^\r\n]*(\r?\n|\z)", "")
    $new = [regex]::Replace($new, "(?m)^[^\r\n]*공개본 제외[^\r\n]*(\r?\n|\z)", "")
    $new = [regex]::Replace($new, "<!-- 공개본에만: (.*?) -->", '$1')
    if ($new -ne $text) { Write-Text $f.FullName $new }
}

# 규칙 설명은 코드와 시트가 같은 글이라 표시를 달 수 없다. 뒷막 이름만 바꿔 쓴다.
foreach ($path in (Join-Path $Stage "Test\Assets\Scripts\Core\Run\Rules.cs"), (Join-Path $sheets "rules.csv")) {
    $text = Read-Text $path
    foreach ($n in $names.Keys) { $text = $text.Replace($n, "뒷막 상차림") }
    Write-Text $path $text
}

# ---- 5. 남은 것 검사 ----
$bad = @()
$idPattern = "(?<![A-Za-z0-9_])(" + (($ids.Keys | ForEach-Object { [regex]::Escape($_) }) -join "|") + ")(?![A-Za-z0-9_])"
$namePattern = "(" + (($names.Keys | ForEach-Object { [regex]::Escape($_) }) -join "|") + ")"
$guidPattern = "(" + ($dropped -join "|") + ")"
foreach ($f in Get-ChildItem $Stage -Recurse -File -Include *.cs, *.md, *.csv, *.asset, *.prefab, *.unity, *.txt, *.json) {
    $n = 0
    foreach ($line in [IO.File]::ReadAllLines($f.FullName, [Text.Encoding]::UTF8)) {
        $n++
        if ($line.Contains("\u")) { $line = Expand-Escape $line }
        foreach ($p in $idPattern, $namePattern, $guidPattern) {
            $m = [regex]::Match($line, $p)
            if ($m.Success) { $bad += "$($f.FullName.Substring($Stage.Length + 1)):$n  $($m.Value)" }
        }
    }
}
if ($bad.Count -gt 0) {
    $bad | ForEach-Object { Write-Host "  남음: $_" }
    throw "뒷막 이름이 $($bad.Count)곳에 남아 있다. 원본에 '공개본 제외' 표시를 달거나 글을 고친다."
}
Write-Host "  뒷막 이름 검사 통과"

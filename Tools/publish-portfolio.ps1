<#
.SYNOPSIS
  비공개 저장소의 커밋을 공개 저장소(포트폴리오)로 찍어 낸다.

.DESCRIPTION
  공개본 = 원본(Ref 커밋) 전체 - Portfolio/exclude.txt + Portfolio/overlay - 2·3막(strip-acts.ps1)
  1. Ref 커밋을 git archive로 꺼낸다 (작업 중인 미커밋 파일은 섞이지 않는다).
  2. exclude.txt에 적힌 것을 지운다 (exclude.txt·overlay는 커밋이 아니라 작업 폴더에서 읽는다).
  3. overlay 파일을 같은 경로로 덮어쓴다.
  4. 공개 저장소 폴더를 결과와 똑같이 맞추고(.git 제외) 커밋한다. -Push면 push까지.
  공개 저장소는 직접 고치지 않는다 (다음 실행 때 덮인다).

.EXAMPLE
  .\Tools\publish-portfolio.ps1                       # 로컬 커밋까지
  .\Tools\publish-portfolio.ps1 -Push                 # push까지
  .\Tools\publish-portfolio.ps1 -Ref v0.3 -DryRun     # 결과 폴더만 만들고 멈춤
#>
param(
    [string]$PublicDir = "D:\Project\Neokteo-Public",
    [string]$Ref = "main",
    [string]$Message = "",
    [switch]$Push,
    [switch]$DryRun
)

$ErrorActionPreference = "Stop"
$Root = (Resolve-Path (Join-Path $PSScriptRoot "..")).Path

function Invoke-Git {
    # 고급 함수로 만들면 -o 같은 git 인자가 PowerShell 공통 매개변수로 잡히므로 $args를 그대로 넘긴다
    $Dir = $args[0]
    $GitArgs = @($args | Select-Object -Skip 1)
    $out = & git -C $Dir @GitArgs
    if ($LASTEXITCODE -ne 0) { throw "git $($GitArgs -join ' ') 실패 ($Dir)" }
    return $out
}

$sha = (Invoke-Git $Root rev-parse --short $Ref | Select-Object -First 1).Trim()
Write-Host "원본: $Ref ($sha)"

# ---- 1. 꺼내기 ----
$work = Join-Path ([IO.Path]::GetTempPath()) ("neokteo-publish-" + [Guid]::NewGuid().ToString("N").Substring(0, 8))
$stage = Join-Path $work "stage"
$overlaySave = Join-Path $work "overlay"
New-Item -ItemType Directory -Force $stage | Out-Null
$tarFile = Join-Path $work "src.tar"
Invoke-Git $Root archive --format=tar -o $tarFile $Ref | Out-Null
& "$env:SystemRoot\System32\tar.exe" -xf $tarFile -C $stage
if ($LASTEXITCODE -ne 0) { throw "tar 풀기 실패" }

# ---- 2. overlay 빼 두고, 빼기 목록 지우기 ----
# 빼기 목록과 overlay는 작업 폴더(지금 파일)에서 읽는다 (커밋 전에도 바로 시험할 수 있게)
$overlaySrc = Join-Path $Root "Portfolio\overlay"
if (Test-Path $overlaySrc) {
    Copy-Item $overlaySrc $overlaySave -Recurse
    Remove-Item (Join-Path $overlaySave "README.txt") -ErrorAction SilentlyContinue
}

$excludeFile = Join-Path $Root "Portfolio\exclude.txt"
if (Test-Path $excludeFile) {
    foreach ($line in Get-Content $excludeFile -Encoding UTF8) {
        $p = ($line -replace "#.*$", "").Trim()
        if ($p -eq "") { continue }
        $target = Join-Path $stage ($p -replace "/", "\")
        if (Test-Path $target) {
            Remove-Item $target -Recurse -Force
            Remove-Item "$target.meta" -Force -ErrorAction SilentlyContinue   # Unity 짝 파일
            Write-Host "  빼기: $p"
        } else {
            Write-Warning "빼기 목록에 있지만 원본에 없음: $p"
        }
    }
}

# ---- 3. overlay 덮어쓰기 ----
if (Test-Path $overlaySave) {
    Get-ChildItem $overlaySave -Recurse -File | ForEach-Object {
        $rel = $_.FullName.Substring($overlaySave.Length + 1)
        $dest = Join-Path $stage $rel
        New-Item -ItemType Directory -Force (Split-Path $dest) | Out-Null
        Copy-Item $_.FullName $dest -Force
        Write-Host "  바꿔 끼움: $($rel -replace '\\', '/')"
    }
}

# ---- 뒷막(2·3막) 빼기 ----
& (Join-Path $PSScriptRoot "strip-acts.ps1") -Stage $stage

if ($DryRun) {
    Write-Host "DryRun: 결과 폴더 $stage (공개 저장소는 건드리지 않음)"
    return
}

# ---- 4. 공개 저장소 맞추기 ----
if (-not (Test-Path (Join-Path $PublicDir ".git"))) {
    throw "공개 저장소 폴더가 git 저장소가 아니다: $PublicDir (먼저 git clone 또는 git init)"
}
# /MIR: 결과와 똑같이 (없는 파일은 지움). .git은 복사·삭제 모두 제외.
# 공개본을 Unity로 열어 데모를 빌드하므로 그때 생긴 폴더(git 제외)도 남겨 둔다.
$keepDirs = @(".git", "Test\Library", "Test\Temp", "Test\Logs", "Test\UserSettings", "Test\Builds", "Test\obj") | ForEach-Object { Join-Path $PublicDir $_ }
& robocopy $stage $PublicDir /MIR /XD $keepDirs /XF *.csproj *.sln *.slnx /NFL /NDL /NJH /NJS /NP | Out-Null
if ($LASTEXITCODE -ge 8) { throw "robocopy 실패 ($LASTEXITCODE)" }

Invoke-Git $PublicDir add -A | Out-Null
$changes = Invoke-Git $PublicDir status --porcelain
if (-not $changes) {
    Write-Host "바뀐 것이 없다."
} else {
    if ($Message -eq "") { $Message = "원본 $sha 기준 갱신" }
    Invoke-Git $PublicDir commit -q -m $Message | Out-Null
    Write-Host "공개 저장소 커밋: $Message"
    if ($Push) {
        Invoke-Git $PublicDir push -u origin HEAD | Out-Null
        Write-Host "push 완료"
    }
}

Remove-Item $work -Recurse -Force

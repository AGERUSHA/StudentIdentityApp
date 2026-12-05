# 7-апта: құпия тексеру → build → Development тесттері → Production (ThrowTest) → таза Release + smoke → IIS тексеру → тест есебі
# Commit/push бұл скриптте ЖОҚ (нәтижелерді қарап, қателерді түзеткен соң scripts\week7-commit.ps1 іске қосылады).
# Іске қосу: powershell -ExecutionPolicy Bypass -File scripts\week7.ps1
$ErrorActionPreference = 'Stop'
[Console]::OutputEncoding = [System.Text.Encoding]::UTF8
$root = Split-Path $PSScriptRoot -Parent
Set-Location $root
$out = Join-Path $root 'scripts\out'
New-Item -ItemType Directory -Force $out, (Join-Path $root 'docs') | Out-Null

function Step($t) { Write-Host "`n=== $t ===" -ForegroundColor Cyan }
function Run($exe, [string[]]$a) { & $exe @a; if ($LASTEXITCODE -ne 0) { throw "$exe $($a -join ' ') қатемен аяқталды ($LASTEXITCODE)" } }
function Wait-Url($url) {
    for ($i = 0; $i -lt 90; $i++) { Start-Sleep 1; try { Invoke-WebRequest $url -UseBasicParsing -TimeoutSec 2 | Out-Null; return } catch { if ($_.Exception.Response) { return } } }
    throw "$url 90 секундта ашылмады"
}
function Start-App($dir, $dll, $url, $envName, $log, [hashtable]$extraEnv) {
    # Айнымалылар осы процеске қойылады, Start-Process оларды бала процеске береді
    $script:setVars = @('ASPNETCORE_ENVIRONMENT')
    $env:ASPNETCORE_ENVIRONMENT = $envName
    if ($extraEnv) { foreach ($k in $extraEnv.Keys) { Set-Item "Env:$k" $extraEnv[$k]; $script:setVars += $k } }
    $p = Start-Process dotnet -ArgumentList "`"$dll`"", '--urls', $url -WorkingDirectory $dir `
         -RedirectStandardOutput $log -RedirectStandardError "$log.err" -PassThru -WindowStyle Hidden
    foreach ($k in $script:setVars) { Remove-Item "Env:$k" -ErrorAction SilentlyContinue }
    return $p
}
function Stop-App($p) {
    if ($p -and -not $p.HasExited) { & taskkill /PID $p.Id /T /F | Out-Null; $p.WaitForExit(5000) | Out-Null }
    Start-Sleep -Milliseconds 800
}
function Run-Tests($mode, $url, $log) {
    $env:MODE = $mode; $env:APP_URL = $url; $env:APP_LOG = $log
    Push-Location (Join-Path $root 'scripts')
    & node w7-tests.mjs
    Pop-Location
}

Step "0. Құралдар және Admin деректері (user-secrets)"
Run dotnet @('--version'); Run git @('--version'); Run node @('--version')
$secrets = dotnet user-secrets list
$adminEmail = ($secrets | Where-Object { $_ -like 'AdminUser:Email*' }) -replace '^AdminUser:Email\s*=\s*', ''
$adminPass  = ($secrets | Where-Object { $_ -like 'AdminUser:Password*' }) -replace '^AdminUser:Password\s*=\s*', ''
if (-not $adminEmail -or -not $adminPass) { throw "user-secrets ішінде AdminUser:Email / AdminUser:Password жоқ" }
$env:ADMIN_EMAIL = $adminEmail; $env:ADMIN_PASSWORD = $adminPass

# Алдыңғы іске қосудың нәтижелерін тазалау
Remove-Item (Join-Path $root 'screenshots\w7-*.png'), (Join-Path $out 'results-*.json') -ErrorAction SilentlyContinue

Step "1. Git тарихында құпия бар-жоғын тексеру"
$scan = @("# 7-апта: Git тарихындағы құпияларды тексеру", "", "Күні: $(Get-Date -Format 'dd.MM.yyyy HH:mm')  ", "Тексерілген commit саны: $((git rev-list --all | Measure-Object).Count)", "")
$hist = git log --all -p --no-color | Out-String
$checks = [ordered]@{
    'Нақты Admin құпиясөзі (user-secrets мәні)' = [regex]::Escape($adminPass)
    'secrets.json файлы'                         = 'secrets\.json\s*\|'
    'AdminUser:Password мәні жазылған'           = '"AdminUser:Password"\s*:\s*"[^<"]+'
    'Connection string ішіндегі Password='       = '(?i)(password|pwd)\s*=\s*[^;"\s<]+;'
    'API кілті / токен (sk-, ghp_, AKIA)'        = '(sk-[A-Za-z0-9]{20,}|ghp_[A-Za-z0-9]{20,}|AKIA[0-9A-Z]{16})'
    '.db дерекқор файлы commit-те'              = '(?m)^diff --git a/\S+\.db b/'
}
$scan += "| Тексеру | Табылды |"; $scan += "|---|---|"
$found = 0; $details = @()
foreach ($k in $checks.Keys) {
    $ms = [regex]::Matches($hist, $checks[$k])
    $n = $ms.Count
    if ($n -gt 0) { $found++ }
    $scan += "| $k | $(if ($n) { "⚠ $n рет" } else { 'жоқ' }) |"
    # Нақты құпиясөздің өзін ешқашан жазбаймыз; басқа тексерулерде табылған жолды көрсетеміз
    if ($n -gt 0 -and $k -notlike 'Нақты Admin*') {
        foreach ($m in ($ms | Select-Object -First 3)) {
            $start = $hist.LastIndexOf("`n", [Math]::Max(0, $m.Index)) + 1
            $end = $hist.IndexOf("`n", $m.Index); if ($end -lt 0) { $end = $hist.Length }
            $details += "- ${k}: ``$($hist.Substring($start, [Math]::Min(160, $end - $start)).Trim())``"
        }
    }
}
if ($details) { $scan += ""; $scan += "Табылған жолдар (қолмен тексеру үшін):"; $scan += $details }
$scan += ""; $scan += "Қорытынды: $(if ($found) { 'сәйкестік бар — жолдарды қолмен тексеру керек' } else { 'тарихта құпия табылмады' })"
$tracked = git ls-files | Where-Object { $_ -match '\.(db|db-shm|db-wal)$|secrets\.json|\.user$|^publish/|^bin/|^obj/|^wwwroot/uploads/.+\.(png|jpe?g)$' }
$scan += ""; $scan += "Репозиторийде болмауы керек файлдар (git ls-files): $(if ($tracked) { $tracked -join ', ' } else { 'жоқ' })"
$scan | Set-Content (Join-Path $root 'docs\w7-secret-scan.md') -Encoding UTF8
$scan | Select-Object -Last 3

Step "2. Build (Debug)"
Run dotnet @('build')

Step "3. Development тесттері (http://localhost:5080)"
Push-Location scripts
if (-not (Test-Path node_modules/playwright)) { Run npm @('install','--no-save','--no-audit','--no-fund','playwright@1') }
Run npx @('playwright','install','chromium')
Pop-Location
$devLog = Join-Path $out 'dev.log'
$app = Start-App $root (Join-Path $root 'bin\Debug\net8.0\StudentIdentityApp.dll') 'http://localhost:5080' 'Development' $devLog $null
try { Wait-Url 'http://localhost:5080'; Run-Tests 'dev' 'http://localhost:5080' $devLog } finally { Stop-App $app }

Step "4. Production: уақытша ThrowTest + бос дерекқор (T09, T17)"
$throwFile = Join-Path $root 'Controllers\ThrowTestController.cs'
@'
// УАҚЫТША ФАЙЛ: тек T09 тесті үшін (Production-да қате беті Stack Trace көрсетпейтінін тексеру).
// scripts\week7.ps1 тест біткен соң бұл файлды өшіреді; репозиторийге кірмейді.
using Microsoft.AspNetCore.Mvc;

namespace StudentIdentityApp.Controllers;

public class ThrowTestController : Controller
{
    [HttpGet("/Home/ThrowTest")]
    public IActionResult Index() => throw new InvalidOperationException("T09 тесті: әдейі туғызылған қате");
}
'@ | Set-Content $throwFile -Encoding UTF8
$prodDir = Join-Path $env:TEMP 'sia-prod-throwtest'
try {
    if (Test-Path $prodDir) { Remove-Item $prodDir -Recurse -Force }
    Run dotnet @('publish','-c','Release','-o',$prodDir)
} finally {
    Remove-Item $throwFile -Force   # уақытша кодты бірден алып тастаймыз
}
$prodLog = Join-Path $out 'prod-throwtest.log'
$prodEnv = @{ 'ConnectionStrings__DefaultConnection' = "Data Source=$prodDir\app.db"; 'AdminUser__Email' = $adminEmail; 'AdminUser__Password' = $adminPass }
$app = Start-App $prodDir (Join-Path $prodDir 'StudentIdentityApp.dll') 'http://localhost:5090' 'Production' $prodLog $prodEnv
try { Wait-Url 'http://localhost:5090'; Run-Tests 'prod' 'http://localhost:5090' $prodLog } finally { Stop-App $app }
Run-Tests 'prodlog' 'http://localhost:5090' $prodLog   # журналды қосымша тоқтаған соң тексереміз

Step "5. Таза Release жинағы: dotnet publish -c Release -o ./publish"
if (Test-Path (Join-Path $root 'publish')) { Remove-Item (Join-Path $root 'publish') -Recurse -Force }
Run dotnet @('publish','-c','Release','-o','./publish')
$listing = Get-ChildItem (Join-Path $root 'publish') | Select-Object Name, Length, LastWriteTime | Format-Table -AutoSize | Out-String -Width 200
$relDir = Join-Path $env:TEMP 'sia-release'
if (Test-Path $relDir) { Remove-Item $relDir -Recurse -Force }
Copy-Item (Join-Path $root 'publish') $relDir -Recurse
$relDb = Join-Path $relDir 'app.db'

Write-Host "Жариялау тәртібі: 1) резервтік көшірме  2) миграция  3) тексеру"
if (Test-Path $relDb) { Copy-Item $relDb "$relDb.backup-$(Get-Date -Format yyyyMMdd-HHmm)" }
Run dotnet @('ef','database','update','--connection',"Data Source=$relDb")

$relLog = Join-Path $out 'release.log'
$relEnv = @{ 'ConnectionStrings__DefaultConnection' = "Data Source=$relDb"; 'AdminUser__Email' = $adminEmail; 'AdminUser__Password' = $adminPass }
$app = Start-App $relDir (Join-Path $relDir 'StudentIdentityApp.dll') 'http://localhost:5091' 'Production' $relLog $relEnv
try { Wait-Url 'http://localhost:5091'; Run-Tests 'smoke' 'http://localhost:5091' $relLog } finally { Stop-App $app }

$evidence = @("# 7-апта: Release жинағының дәлелі", "", "Команда: ``dotnet publish -c Release -o ./publish``  ", "Іске қосылған орын: ``%TEMP%\sia-release`` (бөлек папка, жаңа дерекқор)  ",
  "Орта: ``ASPNETCORE_ENVIRONMENT=Production``, құпиялар environment variable арқылы  ", "Күні: $(Get-Date -Format 'dd.MM.yyyy HH:mm')", "",
  "web.config бар: $(Test-Path (Join-Path $root 'publish\web.config'))  ", "StudentIdentityApp.dll бар: $(Test-Path (Join-Path $root 'publish\StudentIdentityApp.dll'))", "", '```', $listing.Trim(), '```', "",
  "Release журналынан (алғашқы жолдар):", '```') + (Get-Content $relLog -TotalCount 15) + @('```')
$evidence | Set-Content (Join-Path $root 'docs\w7-publish.md') -Encoding UTF8

Step "6. IIS тексеру"
$iisSvc = Get-Service W3SVC -ErrorAction SilentlyContinue
$ancm = Test-Path "$env:ProgramFiles\IIS\Asp.Net Core Module\V2"
$isAdmin = ([Security.Principal.WindowsPrincipal][Security.Principal.WindowsIdentity]::GetCurrent()).IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)
$iis = @("IIS (W3SVC): $(if ($iisSvc) { $iisSvc.Status } else { 'орнатылмаған' })", "ASP.NET Core Module V2 (Hosting Bundle): $(if ($ancm) { 'бар' } else { 'жоқ' })", "Администратор құқығы: $isAdmin")
$iis | Set-Content (Join-Path $out 'iis.txt') -Encoding UTF8
$iis

Step "7. Тест есебі"
Push-Location scripts; Run node @('w7-report.mjs'); Pop-Location
Remove-Item Env:ADMIN_PASSWORD -ErrorAction SilentlyContinue
git status --short
Write-Host "`nДайын. Нәтижелер: docs\Test-josparы.md, журналдар: scripts\out\*.log" -ForegroundColor Green

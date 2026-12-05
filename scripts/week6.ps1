# 6-апта: build → миграция → тестілеу/скриншоттар → commit → push
# Іске қосу (жоба папкасында): powershell -ExecutionPolicy Bypass -File scripts\week6.ps1
$ErrorActionPreference = 'Stop'
[Console]::OutputEncoding = [System.Text.Encoding]::UTF8
$root = Split-Path $PSScriptRoot -Parent
Set-Location $root

function Step($text) { Write-Host "`n=== $text ===" -ForegroundColor Cyan }
function Run($exe, [string[]]$argList) {
    & $exe @argList
    if ($LASTEXITCODE -ne 0) { throw "$exe $($argList -join ' ') қатемен аяқталды (код $LASTEXITCODE)" }
}

Step "1. Құралдарды тексеру"
Run dotnet @('--version')
Run git @('--version')
Run node @('--version')
$efOk = $true
try { & dotnet ef --version | Out-Null; if ($LASTEXITCODE -ne 0) { $efOk = $false } } catch { $efOk = $false }
if (-not $efOk) { Run dotnet @('tool','install','--global','dotnet-ef','--version','8.0.11') }

Step "1b. Git репозиторийін қосу"
if (-not (Test-Path (Join-Path $root '.git'))) {
    Run git @('init','-b','main')
    Run git @('remote','add','origin','https://github.com/Agerusha/studentidentityapp.git')
    Run git @('fetch','origin','main')
    # Жұмыс файлдары өзгермейді, тек тарих GitHub-тағы main-ге қосылады
    Run git @('reset','--mixed','origin/main')
    Run git @('branch','--set-upstream-to=origin/main','main')
}
git status --short

Step "2. Build"
Run dotnet @('build')

Step "3. Миграция"
if (-not (Get-ChildItem Migrations -Filter '*_AddStudentSearchAndAvatar.cs' -ErrorAction SilentlyContinue)) {
    Run dotnet @('ef','migrations','add','AddStudentSearchAndAvatar')
}
Run dotnet @('ef','database','update')
Run dotnet @('build')

Step "4. Код commit-тері"
git add Models/Student.cs Data/ Migrations/
git commit -m "Student моделі: FirstName, LastName, Specialty, ProfileImagePath + миграция" 
git add ViewModels/ Controllers/StudentsController.cs Views/Students/Index.cshtml
git commit -m "Іздеу (аты, тегі, мамандығы) және пагинация (5 жазба/бет), searchString сақталады"
git add Services/ Program.cs Views/ wwwroot/uploads/students/.gitkeep .gitignore
git commit -m "Аватар жүктеу: өлшем/кеңейтім/мазмұн тексеру, Guid атау, uploads қорғау"

Step "5. Admin деректері (user-secrets)"
$secrets = dotnet user-secrets list
$adminEmail = ($secrets | Where-Object { $_ -like 'AdminUser:Email*' }) -replace '^AdminUser:Email\s*=\s*', ''
$adminPass  = ($secrets | Where-Object { $_ -like 'AdminUser:Password*' }) -replace '^AdminUser:Password\s*=\s*', ''
if (-not $adminEmail -or -not $adminPass) { throw "user-secrets ішінде AdminUser:Email / AdminUser:Password жоқ. README-дегі командамен орнатыңыз." }

Step "6. Playwright орнату"
Push-Location scripts
if (-not (Test-Path node_modules/playwright)) {
    Run npm @('install','--no-save','--no-audit','--no-fund','playwright@1')
}
Run npx @('playwright','install','chromium')
Pop-Location

Step "7. Қосымшаны іске қосу (http://localhost:5080)"
$env:ASPNETCORE_ENVIRONMENT = 'Development'
$dll = Join-Path $root 'bin\Debug\net8.0\StudentIdentityApp.dll'
$app = Start-Process dotnet -ArgumentList "`"$dll`"", '--urls', 'http://localhost:5080' -WorkingDirectory $root -PassThru -WindowStyle Minimized
try {
    $ready = $false
    for ($i = 0; $i -lt 60; $i++) {
        Start-Sleep -Seconds 1
        try { Invoke-WebRequest 'http://localhost:5080' -UseBasicParsing -TimeoutSec 2 | Out-Null; $ready = $true; break } catch { }
    }
    if (-not $ready) { throw "Қосымша 60 секундта іске қосылмады" }

    Step "8. Тестілеу және скриншоттар"
    $env:ADMIN_EMAIL = $adminEmail
    $env:ADMIN_PASSWORD = $adminPass
    Push-Location scripts
    & node w6-screenshots.mjs
    $testExit = $LASTEXITCODE
    Pop-Location
}
finally {
    if ($app -and -not $app.HasExited) { Stop-Process -Id $app.Id -Force }
    Remove-Item Env:ADMIN_PASSWORD -ErrorAction SilentlyContinue
}

Step "9. Скриншоттар commit"
git add screenshots/ docs/w6-test-results.md scripts/week6.ps1 scripts/w6-screenshots.mjs README.md
git commit -m "6-апта: README, тестілеу нәтижелері және скриншоттар"

Step "10. Push"
Run git @('push')

if ($testExit -ne 0) {
    Write-Host "`nКейбір тесттер өтпеді — docs/w6-test-results.md файлын қараңыз." -ForegroundColor Yellow
} else {
    Write-Host "`nБәрі дайын: build, миграция, 10 тест өтті, push жасалды." -ForegroundColor Green
}

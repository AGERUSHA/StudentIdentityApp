# 7-апта: мағыналы commit-тер және push (код, тесттер, README). Есеп/презентация — келесі қадамда.
$ErrorActionPreference = 'Stop'
[Console]::OutputEncoding = [System.Text.Encoding]::UTF8
Set-Location (Split-Path $PSScriptRoot -Parent)
function C($msg, [string[]]$paths) {
    git add -- @paths
    git diff --cached --quiet
    if ($LASTEXITCODE -ne 0) { git commit -q -m $msg; Write-Host "commit: $msg" -ForegroundColor Green } else { Write-Host "өзгеріс жоқ: $msg" }
}
git remote set-url origin https://github.com/AGERUSHA/StudentIdentityApp.git
C "Production баптауы: ExceptionHandler/HSTS, қысқа қате беті + журнал, миграция тек Development-та" @('Program.cs','Data/SeedData.cs','Controllers/HomeController.cs','Views/Shared/Error.cshtml','appsettings.Production.json')
C "Құпиялар: .gitignore толықтырылды, Git тарихы тексерілді" @('.gitignore','docs/w7-secret-scan.md')
C "Қате түзетулер: AccessDenied 403 қайтарады; 2 МБ-тан үлкен файл жіберу алдында тексеріледі" @('Controllers/AccountController.cs','Views/Students/_StudentForm.cshtml')
C "Тест жоспары: 23 сценарий (Playwright), Release дәлелі, скриншоттар" @('scripts/week7.ps1','scripts/w7-tests.mjs','scripts/w7-report.mjs','scripts/week7-commit.ps1','docs/Test-josparы.md','docs/w7-publish.md','screenshots')
C "README: орталар, құпиялар, жариялау тәртібі, rollback, IIS, табылған қателер; демо жоспары" @('README.md','docs/Demo-josparы.md')
git status --short
git push
if ($LASTEXITCODE -ne 0) { throw "git push сәтсіз" }
Write-Host "`nСоңғы commit: $(git rev-parse --short HEAD)" -ForegroundColor Cyan

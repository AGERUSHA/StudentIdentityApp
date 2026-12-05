# StudentIdentityApp

5-апта: **ASP.NET Core Identity** арқылы тіркелу, кіру және рөлдік рұқсаттар.  
6-апта: **іздеу, пагинация және қауіпсіз аватар жүктеу** ([төменде](#6-апта-іздеу-пагинация-және-қауіпсіз-файл-жүктеу)).  
7-апта: **тестілеу, қателерді түзету, Production баптауы және Release жинағы** ([төменде](#7-апта-тестілеу-жөндеу-жариялау)).

**Құжаттар:** [тест жоспары](docs/Test-josparы.md) · [демо жоспары](docs/Demo-josparы.md) · [Release дәлелі](docs/w7-publish.md) · [құпия тексеруі](docs/w7-secret-scan.md) · [7-апта есебі](docs/Esep-7-apta.pdf) · [презентация](docs/Presentation-7-apta.pptx)

## Жоба сипаттамасы

Студенттер тізімін басқаратын ASP.NET Core MVC қосымшасы.

- Пайдаланушы email және құпиясөз арқылы тіркеледі, кіреді, шығады.
- Жаңа тіркелген әр пайдаланушы серверде автоматты түрде **Student** рөлін алады (рөл формадан келмейді).
- **Admin** рөлі бар пайдаланушы студенттерді қосады, өзгертеді, жояды.
- **Student** рөлі тізімді және толық мәліметті ғана көреді; `/Students/Delete/1` сияқты адресті қолмен ашса, **AccessDenied** беті шығады.
- Кірмеген пайдаланушы `/Students` ашса, **Login** бетіне жіберіледі.

| Әрекет | Кірмеген | Student | Admin |
|---|---|---|---|
| Students/Index, Details | → Login | ✅ | ✅ |
| Students/Create, Edit, Delete | → Login | ⛔ AccessDenied | ✅ |

## Жүйелік талаптар

| Талап | Нұсқа / ескерту |
|---|---|
| ОЖ | Windows 10/11 (Linux/macOS-та да жұмыс істейді) |
| .NET SDK | 8.0 (`dotnet --version` → 8.x) |
| EF Core CLI | `dotnet-ef` 8.0.11 (`dotnet tool install --global dotnet-ef --version 8.0.11`) |
| Дерекқор | SQLite — бөлек сервер керек емес, файл автоматты құрылады |
| Тесттер үшін | Node.js 18+ (Playwright-ты скрипт өзі орнатады) |
| IIS-ке жариялау үшін | IIS + [.NET 8 Hosting Bundle](https://dotnet.microsoft.com/download/dotnet/8.0) |

## Қолданылған нұсқалар

| Құрал | Нұсқа |
|---|---|
| .NET | 8.0 (`net8.0`) |
| ASP.NET Core MVC | 8.0 |
| ASP.NET Core Identity (`Microsoft.AspNetCore.Identity.EntityFrameworkCore`) | 8.0.11 |
| EF Core (`Microsoft.EntityFrameworkCore.Sqlite`, `.Tools`, `.Design`) | 8.0.11 |
| Дерекқор | SQLite (`StudentIdentityApp.db`) |

## Іске қосу қадамдары

```powershell
# 1. Репозиторийді жүктеу
git clone https://github.com/Agerusha/StudentIdentityApp.git
cd StudentIdentityApp

# 2. Пакеттерді қалпына келтіру
dotnet restore

# 3. Admin деректерін user-secrets-ке орнату (төмендегі бөлімді қараңыз)
dotnet user-secrets set "AdminUser:Email" "<admin email>"
dotnet user-secrets set "AdminUser:Password" "<құпиясөз>"

# 4. Дерекқорды құру (миграцияларды қолдану)
dotnet tool install --global dotnet-ef --version 8.0.11   # dotnet-ef орнатылмаған болса ғана
dotnet ef database update                                 # Development-та іске қосқанда да автоматты қолданылады

# 5. Іске қосу
dotnet run
```

Қосымша `http://localhost:5276` адресінде ашылады. Бірінші іске қосылғанда `SeedData` автоматты түрде
Admin/Student рөлдерін, Admin пайдаланушыны және 13 тестілік студентті қосады (пагинацияда 3 бет).

## Admin-ді конфигурациялау

Admin email мен құпиясөзі кодта да, `appsettings.json`-да да жоқ. Олар **user-secrets** арқылы
компьютердің пайдаланушы профилінде сақталады (`%APPDATA%\Microsoft\UserSecrets\<UserSecretsId>\secrets.json`),
сондықтан репозиторийге ешқашан түспейді.

```powershell
dotnet user-secrets set "AdminUser:Email" "<admin email>"
dotnet user-secrets set "AdminUser:Password" "<құпиясөз>"
dotnet user-secrets list
```

Құпиясөз талаптары: кемінде 8 таңба, кемінде бір бас әріп (A-Z) және бір сан (0-9).

Конфигурация кілттері `SeedData.cs` ішінде `config["AdminUser:Email"]` және `config["AdminUser:Password"]` арқылы оқылады.
Егер олар орнатылмаса, қосымша іске қосылады, бірақ журналға ескерту жазылып, Admin құрылмайды.

## Жоба құрылымы

```
StudentIdentityApp/
├── Controllers/
│   ├── AccountController.cs      # Register, Login, Logout (POST), AccessDenied
│   ├── HomeController.cs
│   └── StudentsController.cs     # [Authorize] + [Authorize(Roles = "Admin")]
├── Data/
│   ├── AppDbContext.cs           # IdentityDbContext<ApplicationUser> + DbSet<Student>
│   └── SeedData.cs               # рөлдер, Admin (user-secrets), тестілік студенттер
├── Migrations/                   # InitialIdentity миграциясы (репозиторийде міндетті)
├── Models/
│   ├── ApplicationUser.cs        # IdentityUser + FirstName, LastName
│   ├── ErrorViewModel.cs
│   └── Student.cs                # Id, FullName, Group, Email
├── ViewModels/
│   ├── LoginViewModel.cs
│   └── RegisterViewModel.cs
├── Views/
│   ├── Account/                  # Register, Login, AccessDenied
│   ├── Students/                 # Index, Details, Create, Edit, Delete, _StudentForm
│   └── Shared/                   # _Layout, _LoginPartial (Сәлем, {FirstName} / Шығу)
├── screenshots/
├── appsettings.json              # тек SQLite жолы
├── Program.cs                    # DbContext, Identity, cookie, UseAuthentication → UseAuthorization
└── StudentIdentityApp.csproj
```

## Тестілеу чек-листі

- [ ] Кірмеген пайдаланушы `/Students` ашса, `/Account/Login?ReturnUrl=%2FStudents` бетіне жіберіледі.
- [ ] Бос формамен тіркелу мүмкін емес (әр өрістің астында қате шығады).
- [ ] Қате деректермен тіркелу мүмкін емес: дұрыс емес email, құпиясөздер сәйкес келмейді, құпиясөзде сан/бас әріп жоқ.
- [ ] Бұрын тіркелген email-мен тіркелгенде «Бұл email бұрын тіркелген...» хабарламасы шығады.
- [ ] Жаңа пайдаланушы Student рөлін алады. SQLite-та тексеру:
      ```sql
      SELECT u.Email, r.Name
      FROM AspNetUsers u
      JOIN AspNetUserRoles ur ON ur.UserId = u.Id
      JOIN AspNetRoles r ON r.Id = ur.RoleId;
      ```
- [ ] Student тізімді көреді, Өзгерту/Жою батырмалары көрінбейді.
- [ ] Student `/Students/Delete/1` (және `/Students/Create`) ашса, AccessDenied беті шығады.
- [ ] Admin тізімді көреді, студентті қосады, өзгертеді және жояды.
- [ ] Қате құпиясөзбен кіргенде «Email немесе құпиясөз қате» шығады.
- [ ] Logout тек POST арқылы жұмыс істейді: `/Account/Logout` адресін браузерде (GET) ашса, 405 қатесі шығады.
- [ ] Lockout: бір email-мен 5 рет қате құпиясөз енгізгенде «Тым көп қате әрекет жасалды. Аккаунт 5 минутқа құлыпталды...» шығады.
      Құлып кезінде дұрыс құпиясөзбен де кіруге болмайды, 5 минуттан кейін ашылады (`AspNetUsers.LockoutEnd`).
- [ ] Rollback: `AddToRoleAsync(user, "Student")` сәтсіз болса, пайдаланушы `DeleteAsync` арқылы өшіріледі,
      бетте «Тіркелу кезінде қате шықты. Қайталап көріңіз.» шығады. Рөлсіз пайдаланушы `AspNetUsers`-те қалмайды.

## Скриншоттар

Суреттер `screenshots/` папкасында:

| Файл | Не көрсетеді |
|---|---|
| `screenshots/register.png` | Тіркелу беті (валидация қателерімен) |
| `screenshots/login.png` | Кіру беті |
| `screenshots/student-denied.png` | Student рөлі `/Students/Delete/1` ашқанда AccessDenied |
| `screenshots/admin-delete.png` | Admin студентті жою беті |
| `screenshots/lockout.png` | 5 қате әрекеттен кейін аккаунт құлыпталғаны туралы хабар |

![Тіркелу](screenshots/register.png)
![Кіру](screenshots/login.png)
![Student — рұқсат жоқ](screenshots/student-denied.png)
![Admin — жою](screenshots/admin-delete.png)
![Lockout — аккаунт құлыпталды](screenshots/lockout.png)

## Кездескен мәселе және шешімі

### 1. Admin пайдаланушы құрылмады

**Мәселе:** Қосымша қатесіз іске қосылды, Admin және Student рөлдері құрылды, бірақ Admin есептік жазбасымен
кіру мүмкін болмады. `AspNetUsers` кестесінде Admin жоқ болып шықты, ал бетте ешқандай қате көрінбеді.

**Себебі:** `dotnet user-secrets set "AdminUser:Password" ...` арқылы 7 таңбалы құпиясөз орнатылған.
Program.cs ішінде `options.Password.RequiredLength = 8` қойылғандықтан, `userManager.CreateAsync(admin, password)`
сәтсіз аяқталды (`PasswordTooShort` қатесі). `SeedData` бұл қатені қосымшаны тоқтатпай, тек журналға
(`ILogger`) жазады, сондықтан оны консольді оқымай байқау қиын болды.

**Шешімі:**
1. `dotnet run` консолінен `Admin құрылмады: Passwords must be at least 8 characters` деген жазбаны таптым.
2. Талаптарға сай (кемінде 8 таңба, бас әріп, сан) жаңа құпиясөз орнаттым:
   ```powershell
   dotnet user-secrets set "AdminUser:Password" "<жаңа құпиясөз>"
   ```
3. Қосымшаны қайта іске қостым. `SeedData` Admin-ді құрып, оған Admin рөлін берді
   (`AspNetUserRoles` кестесінен тексердім).

**Қорытынды:** Seed кезінде Identity қателерін міндетті түрде журналға жазу керек, ал құпиясөз user-secrets-те
болғанда да Program.cs-тегі құпиясөз талаптарына сай болуы керек.

### 2. Email қайталанғанда бір қате екі рет шықты

**Мәселе:** Бұрын тіркелген email-мен тіркелгенде, қате хабары екі рет көрсетілді.

**Себебі:** Тіркелгенде `UserName = Email` қоямыз. Сондықтан Identity бір уақытта екі қате қайтарады:
`DuplicateUserName` және `DuplicateEmail`.

**Шешімі:** `AccountController` ішінде екі кодты да бір қазақша хабарға аударып, `Distinct()` арқылы
бірдей хабарларды бір рет қана `ModelState.AddModelError` арқылы қостым. Ал журналға (`ILogger`) екі қате де толық жазылады.

---

## 6-апта: іздеу, пагинация және қауіпсіз файл жүктеу

### Не қосылды

| Функция | Қайда | Қалай жұмыс істейді |
|---|---|---|
| Модель | `Models/Student.cs` | `FullName` орнына `FirstName`, `LastName`; жаңа `Specialty` және nullable `ProfileImagePath` |
| Миграция | `Migrations/*_AddStudentSearchAndAvatar.cs` | Students кестесіне жаңа бағандар |
| Іздеу | `StudentsController.Index` | Бір `searchString` арқылы аты, тегі, мамандығы бойынша; `Trim()`; бос болса толық тізім; регистрге тәуелсіз (кириллица да) |
| Пагинация | `StudentsController.Index`, `ViewModels/StudentIndexViewModel.cs` | `OrderBy(s => s.Id)` → `Skip` → `Take(5)`; бет нөмірі 1-ден кем емес, соңғы беттен аспайды |
| Параметрді сақтау | `Views/Students/Index.cshtml` | Бет сілтемелерінде `asp-route-searchString` |
| Аватар жүктеу | `Services/ImageUploadService.cs`, Create/Edit формалары | `enctype="multipart/form-data"`, `accept="image/jpeg,image/png"` |
| Файл тексеру | `ImageUploadService.Validate` | ≤ 2 МБ; `.jpg/.jpeg/.png`; Content-Type `image/jpeg`/`image/png`; файл басындағы байттар (JPEG `FF D8 FF`, PNG `89 50 4E 47`) |
| Сақтау | `ImageUploadService.SaveAsync` | `Directory.CreateDirectory`; атауы `Guid` (клиент атауы қолданылмайды); дерекқорда салыстырмалы жол `/uploads/students/<guid>.png` |
| Көрсету | `Views/Students/_Avatar.cshtml` | Сурет бар болса — сурет, жоқ болса — аты-жөнінің бас әріптері |
| uploads қорғау | `Program.cs` | `/uploads` ішінен тек `.jpg/.jpeg/.png` беріледі, қалғаны 404 (скрипт, html, exe ашылмайды) |

Қате файл жіберілсе, `ModelState`-ке қазақша хабар қосылады, форма қайта көрсетіледі және **студент сақталмайды**.
Edit кезінде жаңа сурет сақталған соң ескісі өшіріледі, Delete кезінде студентпен бірге аватары да өшеді.

### Миграцияны қолдану

```powershell
dotnet ef database update
```

Миграция `FullName` бағанын алып тастайды. Ескі жазбаларда аты бос қалатындықтан, `SeedData` оларды өшіріп,
жаңа құрылымдағы 13 тестілік студентті қосады (тек оқу дерекқоры үшін).

### Тестілеу

Барлығын бір команда орындайды (build, миграция, Playwright тесттері, скриншоттар, commit, push):

```powershell
powershell -ExecutionPolicy Bypass -File scripts\week6.ps1
```

Нәтижелер: [`docs/w6-test-results.md`](docs/w6-test-results.md).

- [ ] Мамандығы бойынша кіші әріппен іздеу («ақпараттық») — нәтиже шығады
- [ ] Ешнәрсе табылмайтын іздеу — «Ештеңе табылмады»
- [ ] Бос іздеу — толық тізім, бетте 5 жазба
- [ ] Іздеу шартымен келесі бетке өту — `searchString` сақталады
- [ ] `pageNumber=-3` — 1-бет
- [ ] Дұрыс PNG — профильде көрінеді, атауы Guid
- [ ] `.txt` файл — қате, студент сақталмайды
- [ ] 3 МБ файл — «2 МБ-тан аспауы керек», студент сақталмайды
- [ ] `.png` деп аталған, бірақ сурет емес файл — қабылданбайды
- [ ] `/uploads/students/x.html` — 404

### Скриншоттар

| Файл | Не көрсетеді |
|---|---|
| `screenshots/w6-search.png` | Іздеу нәтижесі |
| `screenshots/w6-empty.png` | Бос нәтиже |
| `screenshots/w6-page1.png` | Іздеу шартымен 1-бет |
| `screenshots/w6-page2.png` | Іздеу шартымен 2-бет (сүзгі сақталған) |
| `screenshots/w6-valid-image.png` | Дұрыс сурет жүктелген профиль |
| `screenshots/w6-list-avatars.png` | Тізімдегі аватарлар мен бас әріптер |
| `screenshots/w6-bad-extension.png` | Рұқсат етілмеген кеңейтім қатесі |
| `screenshots/w6-too-large.png` | Өлшем шегі қатесі |

### Техникалық мәселе және шешімі

**Мәселе:** SQLite-тің `lower()` және `LIKE` функциялары регистрді тек латын әріптері (A–Z) үшін елемейді.
Сондықтан қазақша/орысша іздегенде регистр маңызды болып шықты: «айдана» деп іздесе «Айдана» табылмайды,
«ақпараттық» деп іздесе «Ақпараттық жүйелер» табылмайды. `ToLower()` да SQL-де сол `lower()`-ге айналады.

**Шешімі:** `Data/SqliteUnicodeInterceptor.cs` әр қосылым ашылғанда SQLite-ке `kz_lower()` функциясын тіркейді
(ол .NET-тің `ToLowerInvariant()` әдісін шақырады). `AppDbContext.KzLower` осы функцияға `HasDbFunction` арқылы
байланыстырылған. Іздеу сұрауы: `AppDbContext.KzLower(s.FirstName).Contains(term)`. Іздеу бұрынғыдай серверде
(SQL ішінде) орындалады, барлық жазбаны жадқа жүктемейді.

---

## 7-апта: тестілеу, жөндеу, жариялау

### Орталар: Development және Production

| | Development | Production |
|---|---|---|
| Қате беті | DeveloperExceptionPage (толық Stack Trace) | `/Home/Error`: тек қысқа хабар және RequestId |
| Қате мәліметі | Бетте | Тек журналда (`ILogger`): exception, жол, RequestId |
| HSTS | Жоқ | `UseHsts()` |
| Миграция | Іске қосқанда автоматты | **Автоматты емес**: қолдан, резервтік көшірмеден кейін. Миграция қолданылмаса, журналға `Critical` жазылады |
| Құпиялар | `dotnet user-secrets` | Environment variables |
| Баптаулар | `appsettings.Development.json` | `appsettings.Production.json` (тек құпия емес мәндер: журнал деңгейлері) |

Middleware реті (`Program.cs`): ExceptionHandler/HSTS → HttpsRedirection → uploads сүзгісі → StaticFiles → Routing → Authentication → Authorization.

### Конфигурация және құпиялар

Репозиторийде құпия жоқ: `appsettings.json` ішінде тек SQLite файлының жолы бар. Production-да мәндер environment variable арқылы беріледі
(`:` орнына `__` жазылады). PowerShell мысалы (мәндерді өзіңіз қойыңыз):

```powershell
$env:ASPNETCORE_ENVIRONMENT = "Production"
$env:ConnectionStrings__DefaultConnection = "Data Source=<жол>\app.db"
$env:AdminUser__Email = "<admin email>"
$env:AdminUser__Password = "<құпиясөз>"
dotnet StudentIdentityApp.dll --urls http://localhost:5091
```

IIS-те дәл осы айнымалылар Application Pool-дың немесе `web.config`-тағы `<environmentVariables>` арқылы беріледі (сервердегі `web.config` репозиторийге түспейді).

Git тарихы тексерілді (`docs/w7-secret-scan.md`): нақты Admin құпиясөзі, `secrets.json`, `.db` файлдары, API кілттері табылмады.
Бір сәйкестік — `const password = process.env.ADMIN_PASSWORD;` (тест скрипті құпиясөзді env-тен оқиды, мәні жоқ) — жалған дабыл.

### Тесттік аккаунттар

- **Admin** — `SeedData` арқылы құрылады: Development-та user-secrets, Production-да `AdminUser__Email` / `AdminUser__Password` env мәндерінен.
- **Student** — кез келген пайдаланушы `/Account/Register` арқылы тіркеледі және серверде автоматты түрде **Student** рөлін алады.
- 13 тестілік студент жазбасы бос дерекқорға `SeedData` арқылы қосылады.

### Дерекқор және жариялау тәртібі (rollback жоспарымен)

```powershell
# 0. Жаңа нұсқаны жинау
dotnet publish -c Release -o ./publish

# 1. Резервтік көшірме (сервердегі дерекқор және ағымдағы сайт бумасы)
Copy-Item <сайт>\app.db <сайт>\app.db.backup-$(Get-Date -Format yyyyMMdd-HHmm)
Copy-Item <сайт> <сайт>-previous -Recurse

# 2. Миграция (қолмен; қосымша Production-да оны өзі жасамайды)
dotnet ef database update --connection "Data Source=<сайт>\app.db"
#    немесе DBA үшін SQL скрипт: dotnet ef migrations script --idempotent -o migrate.sql

# 3. Жаңа файлдарды көшіріп, қосымшаны қайта іске қосу

# 4. Тексеру (smoke): басты бет, Admin кіруі, /Students, іздеу, сурет жүктеу, Student → Delete = 403

# 5. Сәтсіз болса — ROLLBACK:
#    қосымшаны тоқтату → app.db.backup-ты app.db-ге қайтару → <сайт>-previous бумасын қайтару → қайта іске қосу
```

### Release жинағы

`dotnet publish -c Release -o ./publish` орындалды; жинақ бөлек папкада (`%TEMP%\sia-release`) жаңа дерекқормен,
`ASPNETCORE_ENVIRONMENT=Production` және env құпияларымен іске қосылып, smoke тесттері өтті (T10, S-T01, S-T03, S-T05, S-T07).
Дәлел: [`docs/w7-publish.md`](docs/w7-publish.md), `screenshots/w7-publish-*.png`. `publish/` бумасы `.gitignore`-да.

### IIS-ке жариялау

Бұл компьютерде IIS және Hosting Bundle орнатылмағандықтан, сайт IIS-те құрылмады; дәлел ретінде жоғарыдағы Release жинағы қолданылды.
IIS бар серверде қадамдар:

1. **.NET 8 Hosting Bundle** орнату (ASP.NET Core Module V2 қосылады), содан кейін `iisreset`.
2. `publish` бумасын мысалы `C:\inetpub\StudentIdentityApp` ішіне көшіру (`web.config` publish кезінде автоматты жасалады).
3. IIS Manager → Application Pools → жаңа pool: **.NET CLR version = No Managed Code**, Managed pipeline = Integrated.
4. Sites → Add Website: Physical path = `C:\inetpub\StudentIdentityApp`, жаңа pool-ды таңдау, порт/HTTPS байланысы.
5. Рұқсаттар: `icacls C:\inetpub\StudentIdentityApp /grant "IIS AppPool\StudentIdentityApp:(OI)(CI)RX"`;
   `wwwroot\uploads` және дерекқор файлы тұрған бумаға **Modify** рұқсаты.
6. Environment variables (жоғарыдағы бөлім) беру, резервтік көшірме → миграция → сайтты іске қосу → smoke тест.

### Тестілеу

Барлығын бір скрипт орындайды: құпия тексеру → build → Development тесттері → Production (уақытша `/Home/ThrowTest`, тест соң өшіріледі) → таза Release + smoke.

```powershell
powershell -ExecutionPolicy Bypass -File scripts\week7.ps1
```

Нәтиже: **23 тест, 23 өтті** — толық кесте: [`docs/Test-josparы.md`](docs/Test-josparы.md), скриншоттар: `screenshots/w7-*.png`.

### Табылған және түзетілген қателер

| # | Белгісі | Қалай табылды | Себебі | Шешімі | Файлдар |
|---|---|---|---|---|---|
| 1 | 6 МБ сурет жүктегенде бос бет, хабар жоқ, журналда да ештеңе жоқ | T16 тесті өтпеді (HTTP 0, бос скриншот); `dev.log`-та сұраныс туралы жазба жоқ | Сервердің жалпы шегі 5 МБ: Kestrel сұранысты контроллерге жеткізбей үзеді, сондықтан ImageUploadService-тің 2 МБ тексеруіне жетпейді | Файл өлшемі браузерде жіберу алдында тексеріледі; шектен үлкен сұраныс журналға Warning болып жазылады; сервердегі 2 МБ тексеруі өзгеріссіз (T13 тікелей POST-пен тексереді) | `Views/Students/_StudentForm.cshtml`, `Program.cs` |
| 2 | Рұқсаты жоқ Student-ке AccessDenied беті **HTTP 200** қайтарды | T03 тестінің нәтижесінде «HTTP 200» | `AccountController.AccessDenied` жай `View()` қайтарған | `Response.StatusCode = 403` + журналға Warning («Рұқсат жоқ: user → url») | `Controllers/AccountController.cs` |
| 3 | Production-да миграция автоматты қолданылатын еді | Код тексеру (Program.cs → SeedData) | `SeedData` әр іске қосылғанда `MigrateAsync()` шақыратын | Миграция тек Development-та; Production-да тек тексеріп, `Critical` жазады (T17) | `Data/SeedData.cs` |
| 4 | Production қате бетінде ағылшынша «Development Mode» нұсқауы тұрды | Код тексеру / T09 | Шаблондағы әдепкі Error.cshtml | Қысқа қазақша хабар + RequestId; қате `ILogger` арқылы журналға | `Views/Shared/Error.cshtml`, `Controllers/HomeController.cs` |

5-аптада табылған қателер: тіркелуде рөл берілмесе пайдаланушы рөлсіз қалатын (rollback қосылды), Login-де lockout өшірулі еді (`lockoutOnFailure: true`).

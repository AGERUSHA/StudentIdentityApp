# StudentIdentityApp

5-апта үй тапсырмасы: **ASP.NET Core Identity** арқылы тіркелу, кіру және рөлдік рұқсаттар.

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
dotnet tool install --global dotnet-ef --version 8.*   # dotnet-ef орнатылмаған болса ғана
dotnet ef database update

# 5. Іске қосу
dotnet run
```

Қосымша `http://localhost:5276` адресінде ашылады. Бірінші іске қосылғанда `SeedData` автоматты түрде
Admin/Student рөлдерін, Admin пайдаланушыны және 4 тестілік студентті қосады.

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

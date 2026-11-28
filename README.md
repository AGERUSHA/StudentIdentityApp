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

## Скриншоттар

Суреттер `screenshots/` папкасында:

| Файл | Не көрсетеді |
|---|---|
| `screenshots/register.png` | Тіркелу беті (валидация қателерімен) |
| `screenshots/login.png` | Кіру беті |
| `screenshots/student-denied.png` | Student рөлі `/Students/Delete/1` ашқанда AccessDenied |
| `screenshots/admin-delete.png` | Admin студентті жою беті |

![Тіркелу](screenshots/register.png)
![Кіру](screenshots/login.png)
![Student — рұқсат жоқ](screenshots/student-denied.png)
![Admin — жою](screenshots/admin-delete.png)

## Кездескен мәселе және шешімі

**Мәселе:**

_..._

**Себебі:**

_..._

**Шешімі:**

_..._

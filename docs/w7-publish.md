# 7-апта: Release жинағының дәлелі

Команда: `dotnet publish -c Release -o ./publish`  
Іске қосылған орын: `%TEMP%\sia-release` (бөлек папка, жаңа дерекқор)  
Орта: `ASPNETCORE_ENVIRONMENT=Production`, құпиялар environment variable арқылы  
Күні: 05.12.2026 17:44

web.config бар: True  
StudentIdentityApp.dll бар: True

```
Name                                                      Length  LastWriteTime      
----                                                      ------  -------------      
runtimes                                                          05.12.2026 17:43:45
scripts                                                           05.12.2026 17:43:45
wwwroot                                                           05.12.2026 17:43:45
appsettings.Development.json                              119     05.12.2026 17:09:27
appsettings.json                                          233     05.12.2026 17:09:27
appsettings.Production.json                               282     05.12.2026 17:35:18
Microsoft.AspNetCore.Cryptography.Internal.dll            53032   22.10.2024 04:55:18
Microsoft.AspNetCore.Cryptography.KeyDerivation.dll       23840   22.10.2024 04:55:36
Microsoft.AspNetCore.Identity.EntityFrameworkCore.dll     108856  22.10.2024 04:56:44
Microsoft.Data.Sqlite.dll                                 173104  22.10.2024 01:28:32
Microsoft.EntityFrameworkCore.Abstractions.dll            34888   22.10.2024 01:28:26
Microsoft.EntityFrameworkCore.dll                         2534432 22.10.2024 01:29:04
Microsoft.EntityFrameworkCore.Relational.dll              1994312 22.10.2024 01:29:24
Microsoft.EntityFrameworkCore.Sqlite.dll                  257576  22.10.2024 01:30:12
Microsoft.Extensions.Caching.Memory.dll                   45832   17.09.2024 04:10:10
Microsoft.Extensions.DependencyInjection.Abstractions.dll 63768   17.09.2024 04:09:34
Microsoft.Extensions.DependencyInjection.dll              92952   17.09.2024 04:09:36
Microsoft.Extensions.DependencyModel.dll                  79664   17.09.2024 04:09:50
Microsoft.Extensions.Identity.Core.dll                    177976  22.10.2024 04:56:16
Microsoft.Extensions.Identity.Stores.dll                  45368   22.10.2024 04:56:16
Microsoft.Extensions.Logging.Abstractions.dll             65320   17.09.2024 04:09:58
Microsoft.Extensions.Logging.dll                          50976   17.09.2024 04:10:06
Microsoft.Extensions.Options.dll                          64776   18.01.2024 08:05:26
SQLitePCLRaw.batteries_v2.dll                             5120    23.08.2023 23:41:24
SQLitePCLRaw.core.dll                                     50688   23.08.2023 23:38:38
SQLitePCLRaw.provider.e_sqlite3.dll                       35840   23.08.2023 23:38:52
StudentIdentityApp.deps.json                              20351   05.12.2026 17:38:48
StudentIdentityApp.dll                                    265216  05.12.2026 17:43:44
StudentIdentityApp.exe                                    152064  05.12.2026 17:43:44
StudentIdentityApp.pdb                                    91236   05.12.2026 17:43:44
StudentIdentityApp.runtimeconfig.json                     557     05.12.2026 17:38:47
StudentIdentityApp.staticwebassets.endpoints.json         75570   05.12.2026 17:38:48
web.config                                                504     05.12.2026 17:43:45
```

Release журналынан (алғашқы жолдар):
```
info: Microsoft.Hosting.Lifetime[14]
      Now listening on: http://localhost:5091
info: Microsoft.Hosting.Lifetime[0]
      Application started. Press Ctrl+C to shut down.
info: Microsoft.Hosting.Lifetime[0]
      Hosting environment: Production
info: Microsoft.Hosting.Lifetime[0]
      Content root path: C:\Users\Akerk\AppData\Local\Temp\sia-release
warn: Microsoft.AspNetCore.HttpsPolicy.HttpsRedirectionMiddleware[3]
      Failed to determine the https port for redirect.
info: StudentIdentityApp.Controllers.AccountController[0]
      Пайдаланушы кірді: admin@studentapp.local
info: StudentIdentityApp.Controllers.AccountController[0]
      Жаңа пайдаланушы тіркелді: smoke1796474647286@test.kz
warn: StudentIdentityApp.Controllers.AccountController[0]
```

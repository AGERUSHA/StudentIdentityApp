// SqliteUnicodeInterceptor — SQLite-ке kz_lower() функциясын қосады.
// Себебі: SQLite-тің lower() және LIKE регистрді тек латын әріптері (A-Z) үшін елемейді.
// Кириллица мен қазақ әріптерінде (А/а, Ә/ә, Қ/қ...) «айдана» деп іздесе, «Айдана» табылмайды.
// Сондықтан әр қосылым ашылғанда .NET-тің ToLowerInvariant() әдісін SQL функциясы ретінде тіркейміз.
using System.Data.Common;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace StudentIdentityApp.Data;

public class SqliteUnicodeInterceptor : DbConnectionInterceptor
{
    public override void ConnectionOpened(DbConnection connection, ConnectionEndEventData eventData)
        => Register(connection);

    public override Task ConnectionOpenedAsync(DbConnection connection, ConnectionEndEventData eventData,
        CancellationToken cancellationToken = default)
    {
        Register(connection);
        return Task.CompletedTask;
    }

    private static void Register(DbConnection connection)
    {
        if (connection is SqliteConnection sqlite)
        {
            sqlite.CreateFunction<string?, string?>("kz_lower", s => s?.ToLowerInvariant(), isDeterministic: true);
        }
    }
}

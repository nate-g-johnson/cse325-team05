using HireLine.Data;
using Microsoft.AspNetCore.Identity;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace HireLine.Tests;

// Base class for tests that need a database: a temporary SQLite database held in memory.
// xUnit creates a new instance of a test class for every test, so each test starts empty.
public abstract class DatabaseTest : IDisposable
{
    protected const string UserA = "user-a";
    protected const string UserB = "user-b";

    private readonly SqliteConnection _connection;

    // Same Identity schema version as Program.cs, so the model matches the migrations.
    private readonly ServiceProvider _services = new ServiceCollection()
        .Configure<IdentityOptions>(o => o.Stores.SchemaVersion = IdentitySchemaVersions.Version3)
        .BuildServiceProvider();

    protected DatabaseTest()
    {
        // The in-memory database exists only while this connection is open.
        _connection = new SqliteConnection("DataSource=:memory:");
        _connection.Open();

        using var db = CreateContext();
        db.Database.Migrate();
    }

    public void Dispose()
    {
        _connection.Dispose();
        _services.Dispose();
    }

    protected ApplicationDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseSqlite(_connection)
            .UseApplicationServiceProvider(_services)
            .Options;
        return new ApplicationDbContext(options);
    }
}

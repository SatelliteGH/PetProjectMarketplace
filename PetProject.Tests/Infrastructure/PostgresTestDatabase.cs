using Microsoft.EntityFrameworkCore;
using PetProject.API.Infrastructure.Persistence;

namespace PetProject.Tests.Infrastructure;

/// <summary>
/// A fresh PostgreSQL database copied from the migrated template database.
/// The database is dropped when the test disposes the instance.
/// </summary>
public sealed class PostgresTestDatabase : IAsyncDisposable
{
    private readonly string _connectionString;
    private readonly DbContextOptions<AppDbContext> _options;


    private PostgresTestDatabase(string connectionString)
    {
        _connectionString = connectionString;
        _options = new DbContextOptionsBuilder<AppDbContext>()
                   .UseNpgsql(connectionString)
                   .Options;
    }


    public static async Task<PostgresTestDatabase> CreateAsync()
    {
        string connectionString = await PostgresTestEnvironment.CreateDatabaseAsync();

        return new PostgresTestDatabase(connectionString);
    }


    public AppDbContext CreateContext()
    {
        return new AppDbContext(_options);
    }


    public async ValueTask DisposeAsync()
    {
        await PostgresTestEnvironment.DropDatabaseAsync(_connectionString);
    }
}

using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using PetProject.API.Infrastructure.Persistence;

namespace PetProject.Tests.Infrastructure;

/// <summary>
/// Relational test database backed by SQLite. Unlike the EF in-memory provider,
/// it supports transactions, ExecuteUpdate and filtered unique indexes.
/// </summary>
public sealed class SqliteTestDatabase : IDisposable
{
    private readonly SqliteConnection _connection;
    private readonly DbContextOptions<AppDbContext> _options;


    public SqliteTestDatabase()
    {
        _connection = new SqliteConnection("Data Source=:memory:");
        _connection.Open();

        _options = new DbContextOptionsBuilder<AppDbContext>()
                   .UseSqlite(_connection)
                   .Options;

        using AppDbContext dbContext = CreateContext();
        dbContext.Database.EnsureCreated();
    }


    public AppDbContext CreateContext()
    {
        return new AppDbContext(_options);
    }


    public void Dispose()
    {
        _connection.Dispose();
    }
}

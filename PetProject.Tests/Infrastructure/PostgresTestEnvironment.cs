using Castle.Core.Logging;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using PetProject.API.Infrastructure.Persistence;
using Testcontainers.PostgreSql;

namespace PetProject.Tests.Infrastructure;

/// <summary>
/// Starts a single PostgreSQL container per test run and keeps a template database
/// with all migrations applied. Every test gets an identical fresh database copied
/// from the template, so migrations are executed only once per run.
/// </summary>
public static class PostgresTestEnvironment
{
    private const string AdminDatabaseName = "petproject";
    private const string TemplateDatabaseName = "petproject_template";

    private static readonly SemaphoreSlim InitializationLock = new(1, 1);
    private static PostgreSqlContainer? _container;
    private static string _adminConnectionString = null!;
    private static bool _initialized;


    public static async Task<string> CreateDatabaseAsync()
    {
        await EnsureInitializedAsync();

        string databaseName = $"test_{Guid.NewGuid():N}";

        await using NpgsqlConnection connection = new(_adminConnectionString);
        await connection.OpenAsync();

        await using NpgsqlCommand command = connection.CreateCommand();
        command.CommandText = $"CREATE DATABASE \"{databaseName}\" TEMPLATE \"{TemplateDatabaseName}\"";
        await command.ExecuteNonQueryAsync();

        NpgsqlConnectionStringBuilder builder = new(_adminConnectionString) { Database = databaseName };

        return builder.ConnectionString;
    }


    public static async Task DropDatabaseAsync(string connectionString)
    {
        NpgsqlConnectionStringBuilder builder = new(connectionString);
        string databaseName = builder.Database!;
        builder.Database = AdminDatabaseName;

        NpgsqlConnection.ClearPool(new NpgsqlConnection(connectionString));

        await using NpgsqlConnection connection = new(builder.ConnectionString);
        await connection.OpenAsync();

        await using NpgsqlCommand command = connection.CreateCommand();
        command.CommandText = $"DROP DATABASE IF EXISTS \"{databaseName}\" WITH (FORCE)";
        await command.ExecuteNonQueryAsync();
    }


    public static async Task DisposeAsync()
    {
        if (_container is null)
            return;

        await _container.DisposeAsync();
        _container = null;
    }


    private static async Task EnsureInitializedAsync()
    {
        if (_initialized)
            return;

        await InitializationLock.WaitAsync();

        try
        {
            if (_initialized)
                return;

            _container = new PostgreSqlBuilder("postgres:17")
                        .WithDatabase(AdminDatabaseName)
                        .WithUsername("app")
                        .WithPassword("devpassword")
                        .Build();

            await _container.StartAsync();

            _adminConnectionString = _container.GetConnectionString();

            await CreateTemplateDatabaseAsync();

            _initialized = true;
        }
        finally
        {
            InitializationLock.Release();
        }
    }


    private static async Task CreateTemplateDatabaseAsync()
    {
        await using (NpgsqlConnection connection = new(_adminConnectionString))
        {
            await connection.OpenAsync();

            await using NpgsqlCommand command = connection.CreateCommand();
            command.CommandText = $"DROP DATABASE IF EXISTS \"{TemplateDatabaseName}\" WITH (FORCE)";
            await command.ExecuteNonQueryAsync();

            command.CommandText = $"CREATE DATABASE \"{TemplateDatabaseName}\"";
            await command.ExecuteNonQueryAsync();
        }

        NpgsqlConnectionStringBuilder builder = new(_adminConnectionString) { Database = TemplateDatabaseName };

        DbContextOptions<AppDbContext> options = new DbContextOptionsBuilder<AppDbContext>()
                                                .UseNpgsql(builder.ConnectionString)
                                                .Options;

        await using (AppDbContext dbContext = new(options))
        {
            await dbContext.Database.MigrateAsync();
        }

        NpgsqlConnection.ClearAllPools();
    }
}
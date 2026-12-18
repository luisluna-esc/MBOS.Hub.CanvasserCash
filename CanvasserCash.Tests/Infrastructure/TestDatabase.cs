using Microsoft.Extensions.Configuration;
using Npgsql;

namespace CanvasserCash.Tests.Infrastructure;

/// <summary>
/// Base de datos exclusiva de las pruebas: se borra y se vuelve a crear con los mismos scripts de
/// <c>Scrips/</c> que se usan en producción, así las pruebas validan también el DDL y los seeds.
/// </summary>
public static class TestDatabase
{
    public const string Name = "CanvasserCash_Test";

    /// <summary>Scripts en el orden documentado en dataBase.sql (sin datos demo: cada prueba crea los suyos).</summary>
    private static readonly string[] Scripts =
    [
        "dataBase.sql",
        "seedPermissions.sql",
        "seedRoles.sql",
        "seedUsers.sql",
        "seedMenus.sql",
        "seedMenuRoles.sql",
        "seedCampaign.sql",
    ];

    /// <summary>
    /// Cadena de conexión a la base de pruebas. Toma servidor y credenciales de
    /// CANVASSERCASH_TEST_CONNECTION o, si no existe, del appsettings.json del API.
    /// </summary>
    public static string ConnectionString { get; } = BuildConnectionString();

    public static async Task RecreateAsync()
    {
        var admin = new NpgsqlConnectionStringBuilder(ConnectionString) { Database = "postgres", Pooling = false };
        await using (var connection = new NpgsqlConnection(admin.ConnectionString))
        {
            await connection.OpenAsync();
            await Execute(connection, $"DROP DATABASE IF EXISTS \"{Name}\" WITH (FORCE)");
            await Execute(connection, $"CREATE DATABASE \"{Name}\" ENCODING 'UTF8'");
        }

        var scriptsFolder = Path.Combine(SolutionFolder(), "Scrips");
        await using var target = new NpgsqlConnection(ConnectionString);
        await target.OpenAsync();
        foreach (var script in Scripts)
        {
            var sql = await File.ReadAllTextAsync(Path.Combine(scriptsFolder, script));
            await Execute(target, sql);
        }
    }

    public static async Task<T> ScalarAsync<T>(string sql, params (string Name, object Value)[] parameters)
    {
        await using var connection = new NpgsqlConnection(ConnectionString);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand(sql, connection);
        foreach (var (name, value) in parameters) command.Parameters.AddWithValue(name, value);
        var result = await command.ExecuteScalarAsync();
        return (T)Convert.ChangeType(result!, typeof(T));
    }

    public static async Task ExecuteAsync(string sql)
    {
        await using var connection = new NpgsqlConnection(ConnectionString);
        await connection.OpenAsync();
        await Execute(connection, sql);
    }

    private static async Task Execute(NpgsqlConnection connection, string sql)
    {
        await using var command = new NpgsqlCommand(sql, connection);
        await command.ExecuteNonQueryAsync();
    }

    private static string BuildConnectionString()
    {
        var configured = Environment.GetEnvironmentVariable("CANVASSERCASH_TEST_CONNECTION");
        if (string.IsNullOrWhiteSpace(configured))
        {
            var settings = new ConfigurationBuilder()
                .AddJsonFile(Path.Combine(SolutionFolder(), "CanvasserCash.Web", "appsettings.json"))
                .Build();
            configured = settings.GetConnectionString("DefaultConnection")
                         ?? throw new InvalidOperationException("No hay ConnectionStrings:DefaultConnection en appsettings.json.");
        }

        // Nunca se trabaja sobre la base real, aunque la variable apunte a ella.
        return new NpgsqlConnectionStringBuilder(configured) { Database = Name }.ConnectionString;
    }

    private static string SolutionFolder()
    {
        var folder = new DirectoryInfo(AppContext.BaseDirectory);
        while (folder is not null && !File.Exists(Path.Combine(folder.FullName, "MBOS.Hub.CanvasserCash.sln")))
        {
            folder = folder.Parent;
        }
        return folder?.FullName ?? throw new InvalidOperationException("No se encontró MBOS.Hub.CanvasserCash.sln.");
    }
}

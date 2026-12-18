using System.Collections.Concurrent;
using System.Net;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

namespace CanvasserCash.Tests.Infrastructure;

/// <summary>
/// Levanta el API real en memoria contra la base <see cref="TestDatabase.Name"/>, recreada una vez
/// por corrida. Todas las clases de prueba comparten esta instancia (colección "Api").
/// </summary>
public sealed class ApiFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    public const string AdminUser = "admin";
    public const string LeaderUser = "lider";
    public const string MbosUser = "mbos";

    public static readonly Dictionary<string, string> Passwords = new()
    {
        [AdminUser] = "admin123",
        [LeaderUser] = "lider123",
        [MbosUser] = "mbos123",
    };

    private readonly ConcurrentDictionary<string, (string Token, long UserId)> _sessions = new();

    public async Task InitializeAsync() => await TestDatabase.RecreateAsync();

    async Task IAsyncLifetime.DisposeAsync() => await base.DisposeAsync();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");
        builder.UseSetting("ConnectionStrings:DefaultConnection", TestDatabase.ConnectionString);
    }

    /// <summary>Cliente sin token (para probar el 401).</summary>
    public ApiClient Anonymous() => new(CreateClient());

    /// <summary>Cliente autenticado; el login se hace una sola vez por usuario y se reutiliza el token.</summary>
    public async Task<ApiClient> As(string username)
    {
        var (token, _) = await Session(username);
        var http = CreateClient();
        http.Bearer(token);
        return new ApiClient(http);
    }

    public async Task<long> UserId(string username) => (await Session(username)).UserId;

    private async Task<(string Token, long UserId)> Session(string username)
    {
        if (_sessions.TryGetValue(username, out var session)) return session;

        var login = await Anonymous().Post("/api/Auth/login",
            new { usernameOrEmail = username, password = Passwords[username] });
        login.ShouldBe(HttpStatusCode.OK);
        session = (login.Data["accessToken"]!.GetValue<string>(), login.Data["appUserId"]!.GetValue<long>());
        _sessions[username] = session;
        return session;
    }
}

[CollectionDefinition(Name)]
public sealed class ApiCollection : ICollectionFixture<ApiFactory>
{
    public const string Name = "Api";
}

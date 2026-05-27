using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using FinanceFlow.Application.DTOs;
using FluentAssertions;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Testcontainers.PostgreSql;

namespace FinanceFlow.Tests.Api;

public sealed class AuthApiTests : IAsyncLifetime
{
    private const string AdminEmail = "admin.test@financeflow.local";
    private const string AdminPassword = "TestPassword123!";
    private readonly PostgreSqlContainer _postgres = new PostgreSqlBuilder()
        .WithImage("postgres:16-alpine")
        .WithDatabase("financeflow_tests")
        .WithUsername("postgres")
        .WithPassword("postgres")
        .Build();

    private WebApplicationFactory<Program>? _factory;
    private HttpClient? _client;
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    [Fact]
    public async Task Health_ReturnsOk_WhenDatabaseIsAvailable()
    {
        var response = await Client.GetAsync("/health");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task LoginAndMe_ReturnsAuthenticatedUser_WhenCredentialsAreValid()
    {
        var login = await Client.PostAsJsonAsync("/api/v1/auth/login", new
        {
            email = AdminEmail,
            password = AdminPassword
        });

        login.StatusCode.Should().Be(HttpStatusCode.OK);
        var auth = await login.Content.ReadFromJsonAsync<AuthResponseDto>(JsonOptions);
        auth.Should().NotBeNull();
        auth!.AccessToken.Should().NotBeNullOrWhiteSpace();

        Client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", auth.AccessToken);
        var me = await Client.GetAsync("/api/v1/auth/me");

        me.StatusCode.Should().Be(HttpStatusCode.OK);
        var user = await me.Content.ReadFromJsonAsync<UserDto>(JsonOptions);
        user.Should().NotBeNull();
        user!.Email.Should().Be(AdminEmail);
    }

    public async Task InitializeAsync()
    {
        await _postgres.StartAsync();
        SetEnvironment("ConnectionStrings__DefaultConnection", _postgres.GetConnectionString());
        SetEnvironment("Jwt__Issuer", "FinanceFlow.Tests");
        SetEnvironment("Jwt__Audience", "FinanceFlow.Tests");
        SetEnvironment("Jwt__SecretKey", "test-secret-key-with-more-than-32-bytes");
        SetEnvironment("Jwt__AccessTokenMinutes", "30");
        SetEnvironment("Seed__AdminEmail", AdminEmail);
        SetEnvironment("Seed__AdminPassword", AdminPassword);
        SetEnvironment("Database__ApplyMigrationsOnStartup", "true");

        _factory = new WebApplicationFactory<Program>()
            .WithWebHostBuilder(builder =>
            {
                builder.ConfigureAppConfiguration((_, configuration) =>
                {
                    configuration.AddInMemoryCollection(new Dictionary<string, string?>
                    {
                        ["ConnectionStrings:DefaultConnection"] = _postgres.GetConnectionString(),
                        ["Jwt:Issuer"] = "FinanceFlow.Tests",
                        ["Jwt:Audience"] = "FinanceFlow.Tests",
                        ["Jwt:SecretKey"] = "test-secret-key-with-more-than-32-bytes",
                        ["Jwt:AccessTokenMinutes"] = "30",
                        ["Seed:AdminEmail"] = AdminEmail,
                        ["Seed:AdminPassword"] = AdminPassword,
                        ["Database:ApplyMigrationsOnStartup"] = "true"
                    });
                });
            });

        _client = _factory.CreateClient();
    }

    public async Task DisposeAsync()
    {
        _client?.Dispose();
        if (_factory is not null)
        {
            await _factory.DisposeAsync();
        }

        await _postgres.DisposeAsync();
        ClearEnvironment("ConnectionStrings__DefaultConnection");
        ClearEnvironment("Jwt__Issuer");
        ClearEnvironment("Jwt__Audience");
        ClearEnvironment("Jwt__SecretKey");
        ClearEnvironment("Jwt__AccessTokenMinutes");
        ClearEnvironment("Seed__AdminEmail");
        ClearEnvironment("Seed__AdminPassword");
        ClearEnvironment("Database__ApplyMigrationsOnStartup");
    }

    private HttpClient Client => _client ?? throw new InvalidOperationException("Test client was not initialized.");

    private static void SetEnvironment(string key, string value) => Environment.SetEnvironmentVariable(key, value);

    private static void ClearEnvironment(string key) => Environment.SetEnvironmentVariable(key, null);
}

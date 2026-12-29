using System.Collections.Immutable;
using System.Net;
using System.Web;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;
using Shouldly;

namespace MoneySpot6.WebApp.Tests.Api;

/// <summary>The real HTTP pipeline with OIDC active; the identity provider itself is never contacted.</summary>
public class AuthApiTests
{
    private SqliteConnection _keeperConnection = null!;
    private WebApplicationFactory<Program> _factory = null!;
    private HttpClient _client = null!;

    [OneTimeSetUp]
    public async Task SetUp()
    {
        var connectionString = $"Data Source={Guid.NewGuid():N};Mode=Memory;Cache=Shared";
        _keeperConnection = new SqliteConnection(connectionString);
        await _keeperConnection.OpenAsync();

        _factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("Testing");
            builder.UseSetting("ConnectionStrings:db", connectionString);
            builder.UseSetting("Auth:Type", "oidc");
            builder.UseSetting("Auth:Authority", "https://idp.invalid");
            builder.UseSetting("Auth:ClientId", "test");
            builder.UseSetting("Auth:ClientSecret", "test");
            builder.ConfigureTestServices(services =>
            {
                // The app's background workers fetch data from the internet and hold up the shutdown.
                foreach (var worker in services.Where(IsOwnBackgroundWorker).ToImmutableArray())
                    services.Remove(worker);

                services.Configure<OpenIdConnectOptions>("oidc", options =>
                    options.Configuration = new OpenIdConnectConfiguration
                    {
                        Issuer = "https://idp.invalid",
                        AuthorizationEndpoint = "https://idp.invalid/authorize",
                        EndSessionEndpoint = "https://idp.invalid/logout"
                    });
            });
        });
        _client = _factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false,
            BaseAddress = new Uri("https://localhost")
        });
    }

    [OneTimeTearDown]
    public async Task TearDown()
    {
        _client.Dispose();
        await _factory.DisposeAsync();
        await _keeperConnection.DisposeAsync();
    }

    [Test]
    public async Task ApiCall_NotLoggedIn_Returns401InsteadOfRedirect()
    {
        var response = await _client.GetAsync("/api/AppState/Get");

        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        response.Headers.Location.ShouldBeNull();
    }

    [Test]
    public async Task UserDetails_NotLoggedIn_IsEmptyAndNeverCached()
    {
        var response = await _client.GetAsync("/api/Auth/UserDetails");

        response.StatusCode.ShouldBe(HttpStatusCode.NoContent);
        response.Headers.CacheControl.ShouldNotBeNull().NoStore.ShouldBeTrue();
    }

    [Test]
    public async Task Login_RedirectsToIdentityProvider_AndKeepsTheLogin()
    {
        var response = await _client.GetAsync("/api/Auth/Login");

        response.StatusCode.ShouldBe(HttpStatusCode.Redirect);
        var location = response.Headers.Location.ShouldNotBeNull();
        location.Host.ShouldBe("idp.invalid");

        var options = _factory.Services.GetRequiredService<IOptionsMonitor<OpenIdConnectOptions>>().Get("oidc");
        var properties = options.StateDataFormat.Unprotect(HttpUtility.ParseQueryString(location.Query)["state"]);
        properties.ShouldNotBeNull().IsPersistent.ShouldBeTrue();
    }

    [Test]
    public async Task Logout_NotLoggedIn_StillLogsOutAtTheIdentityProvider()
    {
        var response = await _client.GetAsync("/api/Auth/Logout");

        response.StatusCode.ShouldBe(HttpStatusCode.Redirect);
        response.Headers.Location.ShouldNotBeNull().Host.ShouldBe("idp.invalid");
    }

    private static bool IsOwnBackgroundWorker(ServiceDescriptor service) =>
        service.ServiceType == typeof(IHostedService) && service.ImplementationType?.Assembly == typeof(Program).Assembly;
}

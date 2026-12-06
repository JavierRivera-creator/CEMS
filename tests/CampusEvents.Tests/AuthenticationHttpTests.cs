
using CampusEvents.Data;
using CampusEvents.Models;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Time.Testing;
using System.Net;
using System.Text.RegularExpressions;

namespace CampusEvents.Tests;

public sealed class AuthenticationHttpTests : IAsyncLifetime
{
    private IsolatedSqlServerDatabase? _database;
    private AuthenticationHttpApplicationFactory? _factory;
    private HttpClient _client = null!;

    public async Task InitializeAsync()
    {
        _database = await IsolatedSqlServerDatabase.CreateAsync();

        var fakeTime = new FakeTimeProvider(
            new DateTimeOffset(2026, 12, 1, 12, 0, 0, TimeSpan.Zero));

        _factory = new AuthenticationHttpApplicationFactory(
            fakeTime,
            _database.ConnectionString);

        _client = _factory.CreateClient(
            new WebApplicationFactoryClientOptions
            {
                BaseAddress = new Uri("https://localhost"),
                AllowAutoRedirect = false
            });
    }

    public async Task DisposeAsync()
    {
        _client?.Dispose();
        _factory?.Dispose();

        if (_database is not null)
        {
            await _database.DisposeAsync();
        }
    }

    [Fact]
    public async Task OrganizerEndpoint_RedirectsAnonymousUserToLogin()
    {
        var response = await _client.GetAsync(
            "/test/authorization/organizer");

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Contains("/Account/Login", response.Headers.Location!.ToString());
    }

    [Fact]
    public async Task Register_CreatesAccountAndSignsInUser()
    {
        var token = await GetAntiforgeryTokenAsync("/Account/Register");

        var response = await _client.PostAsync(
            "/Account/Register",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["__RequestVerificationToken"] = token,
                ["DisplayName"] = "Test Participant",
                ["Email"] = "participant@example.com",
                ["Password"] = "TestPassword123!",
                ["ConfirmPassword"] = "TestPassword123!"
            }));

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Equal("/Events", response.Headers.Location?.OriginalString);

        var accountResponse = await _client.GetAsync("/Account/Login");

        Assert.Equal(HttpStatusCode.OK, accountResponse.StatusCode);

        using var scope = _factory!.Services.CreateScope();

        var userManager = scope.ServiceProvider
            .GetRequiredService<UserManager<ApplicationUser>>();

        var user = await userManager.FindByEmailAsync(
            "participant@example.com");

        Assert.NotNull(user);
        Assert.Equal("Test Participant", user.DisplayName);
    }

    [Fact]
    public async Task Register_RejectsDuplicateEmail()
    {
        var firstToken = await GetAntiforgeryTokenAsync(
            "/Account/Register");

        var firstResponse = await RegisterAsync(
            firstToken,
            "duplicate@example.com",
            "Duplicate Participant");

        Assert.Equal(HttpStatusCode.Redirect, firstResponse.StatusCode);

        var secondToken = await GetAntiforgeryTokenAsync(
            "/Account/Register");

        var secondResponse = await RegisterAsync(
            secondToken,
            "duplicate@example.com",
            "Another Participant");

        var content = await secondResponse.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, secondResponse.StatusCode);
        Assert.Contains(
            "An account with this email already exists.",
            content);
    }

    [Fact]
    public async Task Login_UsesGenericErrorForInvalidCredentials()
    {
        await CreateUserAsync(
            "login@example.com",
            "Login Test User",
            "TestPassword123!");

        var token = await GetAntiforgeryTokenAsync("/Account/Login");

        var response = await _client.PostAsync(
            "/Account/Login",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["__RequestVerificationToken"] = token,
                ["Email"] = "login@example.com",
                ["Password"] = "WrongPassword123!",
                ["RememberMe"] = "false"
            }));

        var content = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("Invalid login attempt.", content);
        Assert.DoesNotContain("User not found", content);
        Assert.DoesNotContain("Incorrect password", content);
    }

    [Fact]
    public async Task Register_RejectsExternalReturnUrl()
    {
        const string externalUrl = "https://evil.example";

        var token = await GetAntiforgeryTokenAsync(
            $"/Account/Register?returnUrl={Uri.EscapeDataString(externalUrl)}");

        var response = await _client.PostAsync(
            $"/Account/Register?returnUrl={Uri.EscapeDataString(externalUrl)}",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["__RequestVerificationToken"] = token,
                ["DisplayName"] = "Safe Redirect User",
                ["Email"] = "redirect@example.com",
                ["Password"] = "TestPassword123!",
                ["ConfirmPassword"] = "TestPassword123!"
            }));

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Equal("/Events", response.Headers.Location?.OriginalString);
    }

    [Fact]
    public async Task OrganizerEndpoint_AllowsUserWithOrganizerRole()
    {
        await CreateUserAsync(
            "organizer@example.com",
            "Organizer Test User",
            "TestPassword123!",
            "Organizer");

        await LoginAsync(
            "organizer@example.com",
            "TestPassword123!");

        var response = await _client.GetAsync(
            "/test/authorization/organizer");

        var content = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("Organizer access granted.", content);
    }

    [Fact]
    public async Task ParticipantEndpoint_RejectsUserWithoutParticipantRole()
    {
        await CreateUserAsync(
            "no-role@example.com",
            "User Without Role",
            "TestPassword123!");

        await LoginAsync(
            "no-role@example.com",
            "TestPassword123!");

        var response = await _client.GetAsync(
            "/test/authorization/participant");

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Contains(
            "/Account/AccessDenied",
            response.Headers.Location!.ToString());
    }

    [Fact]
    public async Task Logout_RejectsRequestWithoutAntiforgeryToken()
    {
        await CreateUserAsync(
            "logout@example.com",
            "Logout Test User",
            "TestPassword123!");

        await LoginAsync(
            "logout@example.com",
            "TestPassword123!");

        var response = await _client.PostAsync(
            "/Account/Logout",
            new FormUrlEncodedContent(
                new Dictionary<string, string>()));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    private async Task<string> GetAntiforgeryTokenAsync(string path)
    {
        var response = await _client.GetAsync(path);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var content = await response.Content.ReadAsStringAsync();

        var inputMatch = Regex.Match(
            content,
            @"<input\b[^>]*name=""__RequestVerificationToken""[^>]*>",
            RegexOptions.IgnoreCase);

        Assert.True(
            inputMatch.Success,
            "The antiforgery token input was not found.");

        var valueMatch = Regex.Match(
            inputMatch.Value,
            @"value=""([^""]+)""",
            RegexOptions.IgnoreCase);

        Assert.True(
            valueMatch.Success,
            "The antiforgery token value was not found.");

        return WebUtility.HtmlDecode(valueMatch.Groups[1].Value);
    }

    private async Task<HttpResponseMessage> RegisterAsync(
        string token,
        string email,
        string displayName)
    {
        return await _client.PostAsync(
            "/Account/Register",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["__RequestVerificationToken"] = token,
                ["DisplayName"] = displayName,
                ["Email"] = email,
                ["Password"] = "TestPassword123!",
                ["ConfirmPassword"] = "TestPassword123!"
            }));
    }

    private async Task LoginAsync(string email, string password)
    {
        var token = await GetAntiforgeryTokenAsync("/Account/Login");

        var response = await _client.PostAsync(
            "/Account/Login",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["__RequestVerificationToken"] = token,
                ["Email"] = email,
                ["Password"] = password,
                ["RememberMe"] = "false"
            }));

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
    }

    private async Task CreateUserAsync(
        string email,
        string displayName,
        string password,
        string? role = null)
    {
        using var scope = _factory!.Services.CreateScope();

        var userManager = scope.ServiceProvider
            .GetRequiredService<UserManager<ApplicationUser>>();

        var user = new ApplicationUser
        {
            UserName = email,
            Email = email,
            DisplayName = displayName,
            EmailConfirmed = true
        };

        var result = await userManager.CreateAsync(user, password);

        Assert.True(
            result.Succeeded,
            string.Join("; ", result.Errors.Select(error => error.Description)));

        if (role is not null)
        {
            var roleManager = scope.ServiceProvider
                .GetRequiredService<RoleManager<IdentityRole>>();

            if (!await roleManager.RoleExistsAsync(role))
            {
                var roleResult = await roleManager.CreateAsync(
                    new IdentityRole(role));

                Assert.True(
                    roleResult.Succeeded,
                    string.Join(
                        "; ",
                        roleResult.Errors.Select(error => error.Description)));
            }

            var assignment = await userManager.AddToRoleAsync(user, role);

            Assert.True(
                assignment.Succeeded,
                string.Join(
                    "; ",
                    assignment.Errors.Select(error => error.Description)));
        }
    }
}

internal sealed class AuthenticationHttpApplicationFactory
    : WebApplicationFactory<Program>
{
    private readonly FakeTimeProvider _fakeTime;
    private readonly string _connectionString;

    public AuthenticationHttpApplicationFactory(
        FakeTimeProvider fakeTime,
        string connectionString)
    {
        _fakeTime = fakeTime;
        _connectionString = connectionString;
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");

        builder.ConfigureAppConfiguration((context, configuration) =>
        {
            configuration.AddInMemoryCollection(
                new Dictionary<string, string?>
                {
                    ["ConnectionStrings:DefaultConnection"] = _connectionString
                });
        });

        builder.ConfigureServices(services =>
        {
            services.AddControllersWithViews()
                .AddApplicationPart(
                    typeof(TestOnlyAuthorizationController).Assembly);

            services.RemoveAll<ApplicationDbContext>();
            services.RemoveAll<DbContextOptions<ApplicationDbContext>>();
            services.RemoveAll<TimeProvider>();

            services.AddDbContext<ApplicationDbContext>(options =>
                options.UseSqlServer(_connectionString));

            services.AddSingleton<TimeProvider>(_fakeTime);
        });
    }
}

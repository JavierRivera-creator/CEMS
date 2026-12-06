
using CampusEvents.Data;
using CampusEvents.Models;
using CampusEvents.Security;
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

public sealed class OrganizerEventHttpTests : IAsyncLifetime
{
    private const string Password = "TestPassword123!";

    private IsolatedSqlServerDatabase? _database;
    private OrganizerEventApplicationFactory? _factory;
    private HttpClient _client = null!;

    private string _ownerId = null!;
    private string _otherOrganizerId = null!;
    private int _academicCategoryId;
    private int _draftEventId;
    private int _foreignDraftEventId;
    private int _publishedEventId;
    private int _cancelledEventId;

    public async Task InitializeAsync()
    {
        _database = await IsolatedSqlServerDatabase.CreateAsync();

        var fakeTime = new FakeTimeProvider(
            new DateTimeOffset(2026, 12, 1, 12, 0, 0, TimeSpan.Zero));

        _factory = new OrganizerEventApplicationFactory(
            fakeTime,
            _database.ConnectionString);

        await SeedAsync();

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
    public async Task Manage_RestrictsAccessAndShowsOnlyOwnedEvents()
    {
        var anonymousResponse = await _client.GetAsync("/Events/Manage");

        Assert.Equal(HttpStatusCode.Redirect, anonymousResponse.StatusCode);
        Assert.Contains(
            "/Account/Login",
            anonymousResponse.Headers.Location!.ToString());

        await LoginAsync("participant@example.com");

        var participantResponse = await _client.GetAsync("/Events/Manage");

        Assert.Equal(HttpStatusCode.Redirect, participantResponse.StatusCode);
        Assert.Contains(
            "/Account/AccessDenied",
            participantResponse.Headers.Location!.ToString());

        await LogoutAsync();
        await LoginAsync("owner@example.com");

        var organizerResponse = await _client.GetAsync("/Events/Manage");
        var content = await organizerResponse.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, organizerResponse.StatusCode);
        Assert.Contains("Owner Draft Event", content);
        Assert.DoesNotContain("Other Organizer Draft Event", content);
        Assert.Contains("Owner Published Event", content);
        Assert.Contains("Owner Cancelled Event", content);
    }

    [Fact]
    public async Task Create_IgnoresForgedProtectedFieldsAndUsesServerValues()
    {
        await LoginAsync("owner@example.com");

        var token = await GetAntiforgeryTokenAsync("/Events/Create");

        var form = ValidForm(token);
        form["OrganizerId"] = _otherOrganizerId;
        form["Status"] = "Published";
        form["CreatedAt"] = "2000-01-01T00:00:00";

        var response = await _client.PostAsync(
            "/Events/Create",
            new FormUrlEncodedContent(form));

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Equal(
            "/Events/Manage",
            response.Headers.Location?.OriginalString);

        using var scope = _factory!.Services.CreateScope();

        var context = scope.ServiceProvider
            .GetRequiredService<ApplicationDbContext>();

        var created = await context.Events
            .SingleAsync(item => item.Title == "New HTTP Created Event");

        Assert.Equal(_ownerId, created.OrganizerId);
        Assert.Equal(EventStatus.Draft, created.Status);
        Assert.Equal(
            new DateTime(2026, 12, 1, 12, 0, 0),
            created.CreatedAt);
    }

    [Theory]
    [InlineData("Title", "   ", "Title is required.")]
    [InlineData("Description", "", "Description is required.")]
    [InlineData("Capacity", "0", "Capacity must be greater than zero.")]
    [InlineData("CategoryId", "9999", "Select an existing Category.")]
    [InlineData(
        "EndDateTime",
        "2027-01-10T10:00",
        "End date and time must be after the start date and time.")]
    public async Task Create_InvalidInputReturnsErrorsAndDoesNotInsert(
        string field,
        string value,
        string expectedError)
    {
        await LoginAsync("owner@example.com");

        var token = await GetAntiforgeryTokenAsync("/Events/Create");
        var form = ValidForm(token);
        form[field] = value;

        var beforeCount = await GetEventCountAsync();

        var response = await _client.PostAsync(
            "/Events/Create",
            new FormUrlEncodedContent(form));

        var content = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains(expectedError, content);
        Assert.Contains("Academic", content);
        Assert.Equal(beforeCount, await GetEventCountAsync());

        if (field == "Title" || field == "Description")
        {
            Assert.Contains(value.Trim(), content);
        }
    }

    [Fact]
    public async Task Create_RejectsPostWithoutAntiforgeryToken()
    {
        await LoginAsync("owner@example.com");

        var beforeCount = await GetEventCountAsync();

        var form = ValidForm(string.Empty);
        form.Remove("__RequestVerificationToken");

        var response = await _client.PostAsync(
            "/Events/Create",
            new FormUrlEncodedContent(form));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(beforeCount, await GetEventCountAsync());
    }

    [Fact]
    public async Task Edit_RejectsForeignAndNonDraftEventsForGetAndPost()
    {
        await LoginAsync("owner@example.com");

        var token = await GetAntiforgeryTokenAsync("/Events/Create");

        var protectedIds = new[]
        {
            _foreignDraftEventId,
            _publishedEventId,
            _cancelledEventId
        };

        foreach (var id in protectedIds)
        {
            var getResponse = await _client.GetAsync($"/Events/Edit/{id}");

            Assert.Equal(HttpStatusCode.NotFound, getResponse.StatusCode);

            var postForm = ValidForm(token);
            postForm["Title"] = "Tampered Event";

            var postResponse = await _client.PostAsync(
                $"/Events/Edit/{id}",
                new FormUrlEncodedContent(postForm));

            Assert.Equal(HttpStatusCode.NotFound, postResponse.StatusCode);
        }

        using var scope = _factory!.Services.CreateScope();

        var context = scope.ServiceProvider
            .GetRequiredService<ApplicationDbContext>();

        var foreignDraft = await context.Events
            .SingleAsync(item => item.Id == _foreignDraftEventId);

        var published = await context.Events
            .SingleAsync(item => item.Id == _publishedEventId);

        var cancelled = await context.Events
            .SingleAsync(item => item.Id == _cancelledEventId);

        Assert.Equal("Other Organizer Draft Event", foreignDraft.Title);
        Assert.Equal(EventStatus.Draft, foreignDraft.Status);
        Assert.Equal("Owner Published Event", published.Title);
        Assert.Equal(EventStatus.Published, published.Status);
        Assert.Equal("Owner Cancelled Event", cancelled.Title);
        Assert.Equal(EventStatus.Cancelled, cancelled.Status);
    }

    [Fact]
    public async Task Edit_UpdatesAllowedFieldsAndPreservesProtectedFields()
    {
        await LoginAsync("owner@example.com");

        var token = await GetAntiforgeryTokenAsync(
            $"/Events/Edit/{_draftEventId}");

        var form = ValidForm(token);
        form["Title"] = "Updated Owner Draft Event";
        form["Location"] = "Updated Science Hall";
        form["Capacity"] = "75";

        var response = await _client.PostAsync(
            $"/Events/Edit/{_draftEventId}",
            new FormUrlEncodedContent(form));

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Equal(
            "/Events/Manage",
            response.Headers.Location?.OriginalString);

        using var scope = _factory!.Services.CreateScope();

        var context = scope.ServiceProvider
            .GetRequiredService<ApplicationDbContext>();

        var updated = await context.Events
            .SingleAsync(item => item.Id == _draftEventId);

        Assert.Equal("Updated Owner Draft Event", updated.Title);
        Assert.Equal("Updated Science Hall", updated.Location);
        Assert.Equal(75, updated.Capacity);

        Assert.Equal(_ownerId, updated.OrganizerId);
        Assert.Equal(EventStatus.Draft, updated.Status);
        Assert.Equal(
            new DateTime(2026, 12, 1, 12, 0, 0),
            updated.CreatedAt);
    }

    [Fact]
    public async Task Edit_InvalidInputDoesNotChangeStoredEvent()
    {
        await LoginAsync("owner@example.com");

        var token = await GetAntiforgeryTokenAsync(
            $"/Events/Edit/{_draftEventId}");

        var before = await GetEventSnapshotAsync(_draftEventId);

        var form = ValidForm(token);
        form["Title"] = "Attempted Invalid Edit";
        form["EndDateTime"] = "2027-01-10T10:00";

        var response = await _client.PostAsync(
            $"/Events/Edit/{_draftEventId}",
            new FormUrlEncodedContent(form));

        var content = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains(
            "End date and time must be after the start date and time.",
            content);
        Assert.Contains("Academic", content);

        var after = await GetEventSnapshotAsync(_draftEventId);

        Assert.Equal(before, after);
    }

    private async Task SeedAsync()
    {
        using var scope = _factory!.Services.CreateScope();

        var services = scope.ServiceProvider;

        var roleManager = services.GetRequiredService<RoleManager<IdentityRole>>();
        var userManager = services.GetRequiredService<UserManager<ApplicationUser>>();

        var roleResult = await roleManager.CreateAsync(
            new IdentityRole(RoleNames.Organizer));

        Assert.True(
            roleResult.Succeeded,
            string.Join("; ", roleResult.Errors.Select(error => error.Description)));

        var owner = await CreateUserAsync(
            userManager,
            "owner@example.com",
            "Owner Organizer",
            RoleNames.Organizer);

        var other = await CreateUserAsync(
            userManager,
            "other@example.com",
            "Other Organizer",
            RoleNames.Organizer);

        await CreateUserAsync(
            userManager,
            "participant@example.com",
            "HTTP Participant",
            null);

        _ownerId = owner.Id;
        _otherOrganizerId = other.Id;

        var context = services.GetRequiredService<ApplicationDbContext>();

        var category = new Category { Name = "Academic" };
        context.Categories.Add(category);
        await context.SaveChangesAsync();

        _academicCategoryId = category.Id;

        var now = new DateTime(2026, 12, 1, 12, 0, 0);

        var ownerDraft = NewEvent(
            "Owner Draft Event",
            owner.Id,
            category.Id,
            EventStatus.Draft,
            now);

        var otherDraft = NewEvent(
            "Other Organizer Draft Event",
            other.Id,
            category.Id,
            EventStatus.Draft,
            now);

        var published = NewEvent(
            "Owner Published Event",
            owner.Id,
            category.Id,
            EventStatus.Published,
            now);

        var cancelled = NewEvent(
            "Owner Cancelled Event",
            owner.Id,
            category.Id,
            EventStatus.Cancelled,
            now);

        context.Events.AddRange(ownerDraft, otherDraft, published, cancelled);
        await context.SaveChangesAsync();

        _draftEventId = ownerDraft.Id;
        _foreignDraftEventId = otherDraft.Id;
        _publishedEventId = published.Id;
        _cancelledEventId = cancelled.Id;
    }

    private static Event NewEvent(
        string title,
        string organizerId,
        int categoryId,
        EventStatus status,
        DateTime createdAt)
    {
        return new Event
        {
            Title = title,
            Description = "HTTP integration test description.",
            Location = "Science Hall",
            StartDateTime = new DateTime(2027, 1, 10, 10, 0, 0),
            EndDateTime = new DateTime(2027, 1, 10, 12, 0, 0),
            Capacity = 30,
            Status = status,
            CreatedAt = createdAt,
            CategoryId = categoryId,
            OrganizerId = organizerId
        };
    }

    private static async Task<ApplicationUser> CreateUserAsync(
        UserManager<ApplicationUser> userManager,
        string email,
        string displayName,
        string? role)
    {
        var user = new ApplicationUser
        {
            UserName = email,
            Email = email,
            DisplayName = displayName,
            EmailConfirmed = true
        };

        var result = await userManager.CreateAsync(user, Password);

        Assert.True(
            result.Succeeded,
            string.Join("; ", result.Errors.Select(error => error.Description)));

        if (role is not null)
        {
            var assignment = await userManager.AddToRoleAsync(user, role);

            Assert.True(
                assignment.Succeeded,
                string.Join("; ", assignment.Errors.Select(error => error.Description)));
        }

        return user;
    }

    private async Task LoginAsync(string email)
    {
        var token = await GetAntiforgeryTokenAsync("/Account/Login");

        var response = await _client.PostAsync(
            "/Account/Login",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["__RequestVerificationToken"] = token,
                ["Email"] = email,
                ["Password"] = Password,
                ["RememberMe"] = "false"
            }));

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
    }

    private async Task LogoutAsync()
    {
        var token = await GetAntiforgeryTokenAsync("/Events");

        var response = await _client.PostAsync(
            "/Account/Logout",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["__RequestVerificationToken"] = token
            }));

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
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
            $"Antiforgery token input was not found on {path}.");

        var valueMatch = Regex.Match(
            inputMatch.Value,
            @"value=""([^""]+)""",
            RegexOptions.IgnoreCase);

        Assert.True(valueMatch.Success, "Antiforgery token value was not found.");

        return WebUtility.HtmlDecode(valueMatch.Groups[1].Value);
    }

    private Dictionary<string, string> ValidForm(string token)
    {
        return new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = token,
            ["Title"] = "New HTTP Created Event",
            ["Description"] = "A valid event created by an HTTP test.",
            ["CategoryId"] = _academicCategoryId.ToString(),
            ["Location"] = "Science Hall",
            ["StartDateTime"] = "2027-01-10T10:00",
            ["EndDateTime"] = "2027-01-10T12:00",
            ["Capacity"] = "40"
        };
    }

    private async Task<int> GetEventCountAsync()
    {
        using var scope = _factory!.Services.CreateScope();

        var context = scope.ServiceProvider
            .GetRequiredService<ApplicationDbContext>();

        return await context.Events.CountAsync();
    }

    private async Task<string> GetEventSnapshotAsync(int id)
    {
        using var scope = _factory!.Services.CreateScope();

        var context = scope.ServiceProvider
            .GetRequiredService<ApplicationDbContext>();

        var item = await context.Events
            .AsNoTracking()
            .SingleAsync(eventItem => eventItem.Id == id);

        return string.Join(
            "|",
            item.Title,
            item.Description,
            item.CategoryId,
            item.Location,
            item.StartDateTime,
            item.EndDateTime,
            item.Capacity,
            item.OrganizerId,
            item.Status,
            item.CreatedAt);
    }
}

internal sealed class OrganizerEventApplicationFactory
    : WebApplicationFactory<Program>
{
    private readonly FakeTimeProvider _fakeTime;
    private readonly string _connectionString;

    public OrganizerEventApplicationFactory(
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
            services.RemoveAll<ApplicationDbContext>();
            services.RemoveAll<DbContextOptions<ApplicationDbContext>>();
            services.RemoveAll<TimeProvider>();

            services.AddDbContext<ApplicationDbContext>(options =>
                options.UseSqlServer(_connectionString));

            services.AddSingleton<TimeProvider>(_fakeTime);
        });
    }
}

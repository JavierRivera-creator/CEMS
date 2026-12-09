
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

    private static readonly DateTime FixedNow =
            new(2026, 12, 1, 12, 0, 0);

    private static readonly DateTime FutureStart =
            new(2027, 1, 10, 10, 0, 0);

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
                new DateTimeOffset(FixedNow, TimeSpan.Zero));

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
        Assert.Contains("Publish", content);
        Assert.Contains("Cancel Event", content);
        Assert.Contains("Delete Draft", content);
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
        Assert.Equal(FixedNow, created.CreatedAt);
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
    public async Task Edit_RejectsForeignAndCancelledEventsForGetAndPost()
    {
        await LoginAsync("owner@example.com");

        var token = await GetAntiforgeryTokenAsync("/Events/Create");

        var protectedIds = new[]
        {
                        _foreignDraftEventId,
                        _cancelledEventId
                };

        foreach (var id in protectedIds)
        {
            var before = await GetEventSnapshotAsync(id);

            var getResponse = await _client.GetAsync($"/Events/Edit/{id}");

            Assert.Equal(HttpStatusCode.NotFound, getResponse.StatusCode);

            var postForm = ValidForm(token);
            postForm["Title"] = "Tampered Event";

            var postResponse = await _client.PostAsync(
                    $"/Events/Edit/{id}",
                    new FormUrlEncodedContent(postForm));

            Assert.Equal(HttpStatusCode.NotFound, postResponse.StatusCode);

            var after = await GetEventSnapshotAsync(id);
            Assert.Equal(before, after);
        }
    }

    [Fact]
    public async Task Edit_UpdatesDraftAndPreservesProtectedFields()
    {
        await LoginAsync("owner@example.com");

        var token = await GetAntiforgeryTokenAsync(
                $"/Events/Edit/{_draftEventId}");

        var form = ValidForm(token);
        form["Title"] = "Updated Owner Draft Event";
        form["Location"] = "Updated Science Hall";
        form["Capacity"] = "75";
        form["OrganizerId"] = _otherOrganizerId;
        form["Status"] = "Cancelled";
        form["CreatedAt"] = "2000-01-01T00:00:00";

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
        Assert.Equal(FixedNow, updated.CreatedAt);
    }

    [Fact]
    public async Task Edit_UpdatesPublishedEventAndPreservesProtectedFields()
    {
        await LoginAsync("owner@example.com");

        var token = await GetAntiforgeryTokenAsync(
                $"/Events/Edit/{_publishedEventId}");

        var form = ValidForm(token);
        form["Title"] = "Updated Published Event";
        form["Location"] = "Updated Published Hall";
        form["Capacity"] = "85";
        form["OrganizerId"] = _otherOrganizerId;
        form["Status"] = "Draft";
        form["CreatedAt"] = "2000-01-01T00:00:00";

        var response = await _client.PostAsync(
                $"/Events/Edit/{_publishedEventId}",
                new FormUrlEncodedContent(form));

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);

        using var scope = _factory!.Services.CreateScope();

        var context = scope.ServiceProvider
                .GetRequiredService<ApplicationDbContext>();

        var updated = await context.Events
                .SingleAsync(item => item.Id == _publishedEventId);

        Assert.Equal("Updated Published Event", updated.Title);
        Assert.Equal("Updated Published Hall", updated.Location);
        Assert.Equal(85, updated.Capacity);
        Assert.Equal(_ownerId, updated.OrganizerId);
        Assert.Equal(EventStatus.Published, updated.Status);
        Assert.Equal(FixedNow, updated.CreatedAt);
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

    [Fact]
    public async Task Edit_InvalidCategoryDoesNotChangePublishedEvent()
    {
        await LoginAsync("owner@example.com");

        var token = await GetAntiforgeryTokenAsync(
                $"/Events/Edit/{_publishedEventId}");

        var before = await GetEventSnapshotAsync(_publishedEventId);

        var form = ValidForm(token);
        form["CategoryId"] = "9999";

        var response = await _client.PostAsync(
                $"/Events/Edit/{_publishedEventId}",
                new FormUrlEncodedContent(form));

        var content = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("Select an existing Category.", content);
        Assert.Contains("Academic", content);

        var after = await GetEventSnapshotAsync(_publishedEventId);

        Assert.Equal(before, after);
    }

    [Fact]
    public async Task Publish_OwnedFutureDraftChangesStatusAndAppearsInCatalog()
    {
        await LoginAsync("owner@example.com");

        var response = await CommandAsync(
                $"/Events/Publish/{_draftEventId}");

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Equal(
                "/Events/Manage",
                response.Headers.Location?.OriginalString);

        using (var scope = _factory!.Services.CreateScope())
        {
            var context = scope.ServiceProvider
                    .GetRequiredService<ApplicationDbContext>();

            var updated = await context.Events
                    .AsNoTracking()
                    .SingleAsync(item => item.Id == _draftEventId);

            Assert.Equal(EventStatus.Published, updated.Status);
        }

        var catalogResponse = await _client.GetAsync("/Events");
        var catalogContent = await catalogResponse.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, catalogResponse.StatusCode);
        Assert.Contains("Owner Draft Event", catalogContent);
    }

    [Theory]
    [InlineData(EventStatus.Published)]
    [InlineData(EventStatus.Cancelled)]
    public async Task Publish_RejectsEventsThatAreNotDraft(EventStatus status)
    {
        var id = status == EventStatus.Published
                ? _publishedEventId
                : _cancelledEventId;

        await LoginAsync("owner@example.com");

        var before = await GetEventSnapshotAsync(id);

        var response = await CommandAsync($"/Events/Publish/{id}");

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);

        var after = await GetEventSnapshotAsync(id);
        Assert.Equal(before, after);
    }

    [Fact]
    public async Task Publish_RejectsEventStartingAtExactCurrentTime()
    {
        await SetStartAsync(_draftEventId, FixedNow);

        await LoginAsync("owner@example.com");

        var before = await GetEventSnapshotAsync(_draftEventId);

        var response = await CommandAsync(
                $"/Events/Publish/{_draftEventId}");

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);

        var after = await GetEventSnapshotAsync(_draftEventId);
        Assert.Equal(before, after);
    }

    [Fact]
    public async Task Publish_RejectsPastStartTime()
    {
        await SetStartAsync(
                _draftEventId,
                FixedNow.AddSeconds(-1));

        await LoginAsync("owner@example.com");

        var before = await GetEventSnapshotAsync(_draftEventId);

        var response = await CommandAsync(
                $"/Events/Publish/{_draftEventId}");

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);

        var after = await GetEventSnapshotAsync(_draftEventId);
        Assert.Equal(before, after);
    }

    [Fact]
    public async Task Cancel_OwnedFuturePublishedEventPreservesRowAndDetails()
    {
        await LoginAsync("owner@example.com");

        var before = await GetEventSnapshotAsync(_publishedEventId);

        var response = await CommandAsync(
                $"/Events/Cancel/{_publishedEventId}");

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);

        using (var scope = _factory!.Services.CreateScope())
        {
            var context = scope.ServiceProvider
                    .GetRequiredService<ApplicationDbContext>();

            var updated = await context.Events
                    .AsNoTracking()
                    .SingleAsync(item => item.Id == _publishedEventId);

            Assert.Equal(EventStatus.Cancelled, updated.Status);
        }

        var after = await GetEventSnapshotAsync(_publishedEventId);

        Assert.NotEqual(before, after);
        Assert.Contains(
                "Owner Published Event",
                after);

        var detailsResponse = await _client.GetAsync(
                $"/Events/Details/{_publishedEventId}");

        var detailsContent =
                await detailsResponse.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, detailsResponse.StatusCode);
        Assert.Contains("Owner Published Event", detailsContent);
        Assert.Contains("cancelled", detailsContent,
                StringComparison.OrdinalIgnoreCase);

        var catalogResponse = await _client.GetAsync("/Events");
        var catalogContent =
                await catalogResponse.Content.ReadAsStringAsync();

        Assert.DoesNotContain("Owner Published Event", catalogContent);
    }

    [Theory]
    [InlineData(EventStatus.Draft)]
    [InlineData(EventStatus.Cancelled)]
    public async Task Cancel_RejectsEventsThatAreNotPublished(EventStatus status)
    {
        var id = status == EventStatus.Draft
                ? _draftEventId
                : _cancelledEventId;

        await LoginAsync("owner@example.com");

        var before = await GetEventSnapshotAsync(id);

        var response = await CommandAsync($"/Events/Cancel/{id}");

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);

        var after = await GetEventSnapshotAsync(id);
        Assert.Equal(before, after);
    }

    [Fact]
    public async Task Cancel_RejectsEventStartingAtExactCurrentTime()
    {
        await SetStartAsync(_publishedEventId, FixedNow);

        await LoginAsync("owner@example.com");

        var before = await GetEventSnapshotAsync(_publishedEventId);

        var response = await CommandAsync(
                $"/Events/Cancel/{_publishedEventId}");

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);

        var after = await GetEventSnapshotAsync(_publishedEventId);
        Assert.Equal(before, after);
    }

    [Fact]
    public async Task Cancel_RejectsPastStartTime()
    {
        await SetStartAsync(
                _publishedEventId,
                FixedNow.AddSeconds(-1));

        await LoginAsync("owner@example.com");

        var before = await GetEventSnapshotAsync(_publishedEventId);

        var response = await CommandAsync(
                $"/Events/Cancel/{_publishedEventId}");

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);

        var after = await GetEventSnapshotAsync(_publishedEventId);
        Assert.Equal(before, after);
    }

    [Fact]
    public async Task Delete_GetConfirmationDoesNotDeleteAndShowsKeepOption()
    {
        await LoginAsync("owner@example.com");

        var beforeCount = await GetEventCountAsync();
        var before = await GetEventSnapshotAsync(_draftEventId);

        var response = await _client.GetAsync(
                $"/Events/Delete/{_draftEventId}");

        var content = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("Owner Draft Event", content);
        Assert.Contains("Confirm Delete", content);
        Assert.Contains("Keep Event", content);

        Assert.Equal(beforeCount, await GetEventCountAsync());
        Assert.Equal(before, await GetEventSnapshotAsync(_draftEventId));
    }

    [Fact]
    public async Task DeleteConfirmed_DeletesOwnedDraftOnlyAfterPost()
    {
        await LoginAsync("owner@example.com");

        var beforeCount = await GetEventCountAsync();

        var response = await CommandAsync(
                $"/Events/DeleteConfirmed/{_draftEventId}");

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Equal(
                "/Events/Manage",
                response.Headers.Location?.OriginalString);

        Assert.Equal(beforeCount - 1, await GetEventCountAsync());

        using var scope = _factory!.Services.CreateScope();

        var context = scope.ServiceProvider
                .GetRequiredService<ApplicationDbContext>();

        Assert.False(await context.Events.AnyAsync(
                item => item.Id == _draftEventId));
    }

    [Theory]
    [InlineData("published")]
    [InlineData("cancelled")]
    [InlineData("foreign")]
    public async Task Delete_RejectsEventsThatAreNotOwnedDrafts(string kind)
    {
        var id = kind switch
        {
            "published" => _publishedEventId,
            "cancelled" => _cancelledEventId,
            "foreign" => _foreignDraftEventId,
            _ => throw new InvalidOperationException()
        };

        await LoginAsync("owner@example.com");

        var beforeCount = await GetEventCountAsync();
        var before = await GetEventSnapshotAsync(id);

        var getResponse = await _client.GetAsync(
                $"/Events/Delete/{id}");

        Assert.Equal(HttpStatusCode.NotFound, getResponse.StatusCode);

        var postResponse = await CommandAsync(
                $"/Events/DeleteConfirmed/{id}");

        Assert.Equal(HttpStatusCode.NotFound, postResponse.StatusCode);

        Assert.Equal(beforeCount, await GetEventCountAsync());
        Assert.Equal(before, await GetEventSnapshotAsync(id));
    }

    [Fact]
    public async Task Publish_RejectsForeignOrganizerEvent()
    {
        await LoginAsync("owner@example.com");

        var before = await GetEventSnapshotAsync(_foreignDraftEventId);

        var response = await CommandAsync(
                $"/Events/Publish/{_foreignDraftEventId}");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);

        var after = await GetEventSnapshotAsync(_foreignDraftEventId);
        Assert.Equal(before, after);
    }

    [Fact]
    public async Task Cancel_RejectsForeignOrganizerEvent()
    {
        await SetEventStatusAsync(
                _foreignDraftEventId,
                EventStatus.Published);

        await LoginAsync("owner@example.com");

        var before = await GetEventSnapshotAsync(_foreignDraftEventId);

        var response = await CommandAsync(
                $"/Events/Cancel/{_foreignDraftEventId}");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);

        var after = await GetEventSnapshotAsync(_foreignDraftEventId);
        Assert.Equal(before, after);
    }

    [Theory]
    [InlineData("/Events/Publish/")]
    [InlineData("/Events/Cancel/")]
    [InlineData("/Events/DeleteConfirmed/")]
    [InlineData("/Events/Edit/")]
    public async Task LifecyclePosts_RequireOrganizerRole(string endpointPrefix)
    {
        var id = endpointPrefix == "/Events/Publish/"
                ? _draftEventId
                : endpointPrefix == "/Events/Cancel/"
                        ? _publishedEventId
                        : endpointPrefix == "/Events/Edit/"
                                ? _draftEventId
                                : _draftEventId;

        var path = endpointPrefix + id;

        var anonymousResponse = await _client.PostAsync(
                path,
                new FormUrlEncodedContent(ValidForm(string.Empty)));

        Assert.Equal(HttpStatusCode.Redirect, anonymousResponse.StatusCode);
        Assert.Contains(
                "/Account/Login",
                anonymousResponse.Headers.Location!.ToString());

        await LoginAsync("participant@example.com");

        var participantResponse = await _client.PostAsync(
                path,
                new FormUrlEncodedContent(ValidForm(string.Empty)));

        Assert.Equal(HttpStatusCode.Redirect, participantResponse.StatusCode);
        Assert.Contains(
                "/Account/AccessDenied",
                participantResponse.Headers.Location!.ToString());

        await LogoutAsync();
        await LoginAsync("owner@example.com");

        var tokenlessForm = ValidForm(string.Empty);
        tokenlessForm.Remove("__RequestVerificationToken");

        var organizerResponse = await _client.PostAsync(
                path,
                new FormUrlEncodedContent(tokenlessForm));

        Assert.Equal(HttpStatusCode.BadRequest, organizerResponse.StatusCode);
    }

    private async Task<HttpResponseMessage> CommandAsync(string path)
    {
        var token = await GetAntiforgeryTokenAsync("/Events/Create");

        return await _client.PostAsync(
                path,
                new FormUrlEncodedContent(
                        new Dictionary<string, string>
                        {
                            ["__RequestVerificationToken"] = token
                        }));
    }

    private async Task SetStartAsync(int id, DateTime start)
    {
        using var scope = _factory!.Services.CreateScope();

        var context = scope.ServiceProvider
                .GetRequiredService<ApplicationDbContext>();

        var eventItem = await context.Events.SingleAsync(
                item => item.Id == id);

        eventItem.StartDateTime = start;
        eventItem.EndDateTime = start.AddHours(2);

        await context.SaveChangesAsync();
    }

    private async Task SetEventStatusAsync(int id, EventStatus status)
    {
        using var scope = _factory!.Services.CreateScope();

        var context = scope.ServiceProvider
                .GetRequiredService<ApplicationDbContext>();

        var eventItem = await context.Events.SingleAsync(
                item => item.Id == id);

        eventItem.Status = status;

        await context.SaveChangesAsync();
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

        var ownerDraft = NewEvent(
                "Owner Draft Event",
                owner.Id,
                category.Id,
                EventStatus.Draft);

        var otherDraft = NewEvent(
                "Other Organizer Draft Event",
                other.Id,
                category.Id,
                EventStatus.Draft);

        var published = NewEvent(
                "Owner Published Event",
                owner.Id,
                category.Id,
                EventStatus.Published);

        var cancelled = NewEvent(
                "Owner Cancelled Event",
                owner.Id,
                category.Id,
                EventStatus.Cancelled);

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
            EventStatus status)
    {
        return new Event
        {
            Title = title,
            Description = "HTTP integration test description.",
            Location = "Science Hall",
            StartDateTime = FutureStart,
            EndDateTime = FutureStart.AddHours(2),
            Capacity = 30,
            Status = status,
            CreatedAt = FixedNow,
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

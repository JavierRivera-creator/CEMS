
using CampusEvents.Data;
using CampusEvents.Models;
using CampusEvents.Security;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;
using System.Net;
using System.Text.RegularExpressions;

namespace CampusEvents.Tests;

public sealed class OrganizerRegistrationGuardHttpTests : IAsyncLifetime
{
	private const string Password = "TestPassword123!";

	private static readonly DateTime FixedNow =
					new(2026, 12, 1, 12, 0, 0);

	private static readonly DateTime FutureStart =
					new(2027, 1, 10, 10, 0, 0);

	private IsolatedSqlServerDatabase? _database;
	private OrganizerEventApplicationFactory? _factory;
	private HttpClient _client = null!;

	private int _draftEventId;
	private int _publishedEventId;
	private int _categoryId;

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
						new Microsoft.AspNetCore.Mvc.Testing.WebApplicationFactoryClientOptions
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
	public async Task DeleteConfirmed_RejectsDraftWithRegistrations()
	{
		await LoginAsync();

		var token = await GetAntiforgeryTokenAsync(
						$"/Events/Delete/{_draftEventId}");

		var response = await _client.PostAsync(
						$"/Events/DeleteConfirmed/{_draftEventId}",
						new FormUrlEncodedContent(new Dictionary<string, string>
						{
							["__RequestVerificationToken"] = token
						}));

		Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);

		using var scope = _factory!.Services.CreateScope();

		var context = scope.ServiceProvider
						.GetRequiredService<ApplicationDbContext>();

		var eventItem = await context.Events
						.AsNoTracking()
						.SingleOrDefaultAsync(item => item.Id == _draftEventId);

		Assert.NotNull(eventItem);
		Assert.Equal(EventStatus.Draft, eventItem.Status);

		Assert.Equal(
						1,
						await context.Registrations.CountAsync(
										registration => registration.EventId == _draftEventId));
	}

	[Fact]
	public async Task Edit_RejectsPublishedCapacityBelowCurrentRegistrations()
	{
		await LoginAsync();

		var token = await GetAntiforgeryTokenAsync(
						$"/Events/Edit/{_publishedEventId}");

		var response = await _client.PostAsync(
						$"/Events/Edit/{_publishedEventId}",
						new FormUrlEncodedContent(new Dictionary<string, string>
						{
							["__RequestVerificationToken"] = token,
							["Title"] = "Published Event",
							["Description"] = "HTTP integration test event.",
							["CategoryId"] = _categoryId.ToString(),
							["Location"] = "Science Hall",
							["StartDateTime"] = "2027-01-10T10:00",
							["EndDateTime"] = "2027-01-10T12:00",
							["Capacity"] = "1"
						}));

		Assert.Equal(HttpStatusCode.OK, response.StatusCode);

		using var scope = _factory!.Services.CreateScope();

		var context = scope.ServiceProvider
						.GetRequiredService<ApplicationDbContext>();

		var eventItem = await context.Events
						.AsNoTracking()
						.SingleAsync(item => item.Id == _publishedEventId);

		Assert.Equal(EventStatus.Published, eventItem.Status);
		Assert.Equal(30, eventItem.Capacity);

		Assert.Equal(
						2,
						await context.Registrations.CountAsync(
										registration => registration.EventId == _publishedEventId));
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
						"guard-owner@example.com",
						"Guard Test Organizer");

		var participant = await CreateUserAsync(
						userManager,
						"guard-participant@example.com",
						"Guard Test Participant");

		var assignment = await userManager.AddToRoleAsync(
						owner,
						RoleNames.Organizer);

		Assert.True(
						assignment.Succeeded,
						string.Join("; ", assignment.Errors.Select(error => error.Description)));

		var context = services.GetRequiredService<ApplicationDbContext>();

		var category = new Category { Name = "Academic" };

		context.Categories.Add(category);
		await context.SaveChangesAsync();

		_categoryId = category.Id;

		var draft = NewEvent(
						"Draft With Registration",
						owner.Id,
						category.Id,
						EventStatus.Draft);

		var published = NewEvent(
						"Published Event",
						owner.Id,
						category.Id,
						EventStatus.Published);

		context.Events.AddRange(draft, published);
		await context.SaveChangesAsync();

		_draftEventId = draft.Id;
		_publishedEventId = published.Id;

		context.Registrations.AddRange(
						new Registration
						{
							UserId = participant.Id,
							EventId = draft.Id,
							CreatedAt = FixedNow
						},
						new Registration
						{
							UserId = participant.Id,
							EventId = published.Id,
							CreatedAt = FixedNow
						},
						new Registration
						{
							UserId = owner.Id,
							EventId = published.Id,
							CreatedAt = FixedNow
						});

		await context.SaveChangesAsync();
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
			Description = "HTTP integration test event.",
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
					string displayName)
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

		return user;
	}

	private async Task LoginAsync()
	{
		var token = await GetAntiforgeryTokenAsync("/Account/Login");

		var response = await _client.PostAsync(
						"/Account/Login",
						new FormUrlEncodedContent(new Dictionary<string, string>
						{
							["__RequestVerificationToken"] = token,
							["Email"] = "guard-owner@example.com",
							["Password"] = Password,
							["RememberMe"] = "false"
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
}

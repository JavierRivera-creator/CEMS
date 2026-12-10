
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

public sealed class RegistrationHttpTests : IAsyncLifetime
{
	private const string Password = "TestPassword123!";

	private static readonly DateTime FixedNow =
			new(2026, 12, 9, 12, 0, 0);

	private static readonly DateTime FutureStart =
			new(2027, 1, 10, 10, 0, 0);

	private IsolatedSqlServerDatabase? _database;
	private RegistrationApplicationFactory? _factory;
	private HttpClient _client = null!;

	private string _participantId = null!;
	private string _otherParticipantId = null!;
	private string _organizerId = null!;

	private int _publishedEventId;
	private int _draftEventId;
	private int _cancelledEventId;
	private int _otherPublishedEventId;

	public async Task InitializeAsync()
	{
		_database = await IsolatedSqlServerDatabase.CreateAsync();

		var fakeTime = new FakeTimeProvider(
				new DateTimeOffset(FixedNow, TimeSpan.Zero));

		_factory = new RegistrationApplicationFactory(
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
	public async Task Register_ValidParticipantPersistsRegistration()
	{
		await LoginAsync("participant@example.com");

		var token = await GetAntiforgeryTokenAsync();

		var response = await PostRegistrationAsync(
				_publishedEventId,
				token);

		Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
		Assert.Contains(
				$"/Events/Details/{_publishedEventId}",
				response.Headers.Location!.ToString());

		using var scope = _factory!.Services.CreateScope();

		var context = scope.ServiceProvider
				.GetRequiredService<ApplicationDbContext>();

		var registration = await context.Registrations
				.SingleAsync(item =>
						item.UserId == _participantId &&
						item.EventId == _publishedEventId);

		Assert.Equal(_participantId, registration.UserId);
		Assert.Equal(_publishedEventId, registration.EventId);
		Assert.Equal(FixedNow, registration.CreatedAt);
	}

	[Fact]
	public async Task Register_RejectsDuplicateRegistration()
	{
		await LoginAsync("participant@example.com");

		var token = await GetAntiforgeryTokenAsync();

		var firstResponse = await PostRegistrationAsync(
				_publishedEventId,
				token);

		var secondResponse = await PostRegistrationAsync(
				_publishedEventId,
				token);

		Assert.Equal(HttpStatusCode.Redirect, firstResponse.StatusCode);
		Assert.Equal(HttpStatusCode.Redirect, secondResponse.StatusCode);

		using var scope = _factory!.Services.CreateScope();

		var context = scope.ServiceProvider
				.GetRequiredService<ApplicationDbContext>();

		var count = await context.Registrations.CountAsync(item =>
				item.UserId == _participantId &&
				item.EventId == _publishedEventId);

		Assert.Equal(1, count);
	}

	[Fact]
	public async Task Register_RejectsDraftEventAndDraftDetailsReturnsNotFound()
	{
		await LoginAsync("participant@example.com");

		var detailsResponse = await _client.GetAsync(
				$"/Events/Details/{_draftEventId}");

		Assert.Equal(HttpStatusCode.NotFound, detailsResponse.StatusCode);

		var token = await GetAntiforgeryTokenAsync();

		var response = await PostRegistrationAsync(
				_draftEventId,
				token);

		Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);

		using var scope = _factory!.Services.CreateScope();

		var context = scope.ServiceProvider
				.GetRequiredService<ApplicationDbContext>();

		Assert.False(await context.Registrations.AnyAsync(item =>
				item.UserId == _participantId &&
				item.EventId == _draftEventId));
	}

	[Fact]
	public async Task Register_RejectsCancelledEvent()
	{
		await LoginAsync("participant@example.com");

		var token = await GetAntiforgeryTokenAsync();

		var response = await PostRegistrationAsync(
				_cancelledEventId,
				token);

		Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);

		using var scope = _factory!.Services.CreateScope();

		var context = scope.ServiceProvider
				.GetRequiredService<ApplicationDbContext>();

		Assert.False(await context.Registrations.AnyAsync(item =>
				item.UserId == _participantId &&
				item.EventId == _cancelledEventId));
	}

	[Fact]
	public async Task Register_RejectsEventAtExactStartTime()
	{
		await SetEventStartAsync(_publishedEventId, FixedNow);

		await LoginAsync("participant@example.com");

		var token = await GetAntiforgeryTokenAsync();

		var response = await PostRegistrationAsync(
				_publishedEventId,
				token);

		Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);

		using var scope = _factory!.Services.CreateScope();

		var context = scope.ServiceProvider
				.GetRequiredService<ApplicationDbContext>();

		Assert.False(await context.Registrations.AnyAsync(item =>
				item.UserId == _participantId &&
				item.EventId == _publishedEventId));
	}

	[Fact]
	public async Task Register_RequiresParticipantRole()
	{
		var anonymousResponse = await _client.PostAsync(
				"/Registrations/Register",
				new FormUrlEncodedContent(new Dictionary<string, string>
				{
					["eventId"] = _publishedEventId.ToString()
				}));

		Assert.Equal(HttpStatusCode.Redirect, anonymousResponse.StatusCode);
		Assert.Contains(
				"/Account/Login",
				anonymousResponse.Headers.Location!.ToString());

		await LoginAsync("organizer@example.com");

		var organizerResponse = await _client.GetAsync(
				"/Registrations/Mine");

		Assert.Equal(HttpStatusCode.Redirect, organizerResponse.StatusCode);
		Assert.Contains(
				"/Account/AccessDenied",
				organizerResponse.Headers.Location!.ToString());
	}

	[Fact]
	public async Task Register_RejectsPostWithoutAntiforgeryToken()
	{
		await LoginAsync("participant@example.com");

		var response = await _client.PostAsync(
				"/Registrations/Register",
				new FormUrlEncodedContent(new Dictionary<string, string>
				{
					["eventId"] = _publishedEventId.ToString()
				}));

		Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

		using var scope = _factory!.Services.CreateScope();

		var context = scope.ServiceProvider
				.GetRequiredService<ApplicationDbContext>();

		Assert.False(await context.Registrations.AnyAsync(item =>
				item.UserId == _participantId &&
				item.EventId == _publishedEventId));
	}

	[Fact]
	public async Task Mine_ShowsOnlyCurrentParticipantsRegistrations()
	{
		await CreateRegistrationAsync(
				_participantId,
				_publishedEventId);

		await CreateRegistrationAsync(
				_otherParticipantId,
				_otherPublishedEventId);

		await LoginAsync("participant@example.com");

		var response = await _client.GetAsync("/Registrations/Mine");
		var content = await response.Content.ReadAsStringAsync();

		Assert.Equal(HttpStatusCode.OK, response.StatusCode);
		Assert.Contains("Owner Participant Event", content);
		Assert.DoesNotContain("Other Participant Event", content);
	}

	[Fact]
	public async Task Cancel_OwnRegistrationRemovesIt()
	{
		var registrationId = await CreateRegistrationAsync(
				_participantId,
				_publishedEventId);

		await LoginAsync("participant@example.com");

		var token = await GetAntiforgeryTokenAsync();

		var response = await _client.PostAsync(
				$"/Registrations/Cancel/{registrationId}",
				new FormUrlEncodedContent(new Dictionary<string, string>
				{
					["__RequestVerificationToken"] = token
				}));

		Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
		Assert.Contains(
				"/Registrations/Mine",
				response.Headers.Location!.ToString());

		using var scope = _factory!.Services.CreateScope();

		var context = scope.ServiceProvider
				.GetRequiredService<ApplicationDbContext>();

		Assert.False(await context.Registrations.AnyAsync(
				item => item.Id == registrationId));
	}

	[Fact]
	public async Task Cancel_CannotCancelAnotherParticipantsRegistration()
	{
		var registrationId = await CreateRegistrationAsync(
				_otherParticipantId,
				_otherPublishedEventId);

		await LoginAsync("participant@example.com");

		var token = await GetAntiforgeryTokenAsync();

		var response = await _client.PostAsync(
				$"/Registrations/Cancel/{registrationId}",
				new FormUrlEncodedContent(new Dictionary<string, string>
				{
					["__RequestVerificationToken"] = token
				}));

		Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);

		using var scope = _factory!.Services.CreateScope();

		var context = scope.ServiceProvider
				.GetRequiredService<ApplicationDbContext>();

		Assert.True(await context.Registrations.AnyAsync(
				item => item.Id == registrationId));
	}

	[Fact]
	public async Task Cancel_RejectsRegistrationAtExactStartTime()
	{
		var registrationId = await CreateRegistrationAsync(
				_participantId,
				_publishedEventId);

		await SetEventStartAsync(_publishedEventId, FixedNow);

		await LoginAsync("participant@example.com");

		var token = await GetAntiforgeryTokenAsync();

		var response = await _client.PostAsync(
				$"/Registrations/Cancel/{registrationId}",
				new FormUrlEncodedContent(new Dictionary<string, string>
				{
					["__RequestVerificationToken"] = token
				}));

		Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);

		using var scope = _factory!.Services.CreateScope();

		var context = scope.ServiceProvider
				.GetRequiredService<ApplicationDbContext>();

		Assert.True(await context.Registrations.AnyAsync(
				item => item.Id == registrationId));
	}

	[Fact]
	public async Task Cancel_RejectsPostWithoutAntiforgeryToken()
	{
		var registrationId = await CreateRegistrationAsync(
				_participantId,
				_publishedEventId);

		await LoginAsync("participant@example.com");

		var response = await _client.PostAsync(
				$"/Registrations/Cancel/{registrationId}",
				new FormUrlEncodedContent(new Dictionary<string, string>()));

		Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

		using var scope = _factory!.Services.CreateScope();

		var context = scope.ServiceProvider
				.GetRequiredService<ApplicationDbContext>();

		Assert.True(await context.Registrations.AnyAsync(
				item => item.Id == registrationId));
	}

	private async Task<HttpResponseMessage> PostRegistrationAsync(
			int eventId,
			string token)
	{
		return await _client.PostAsync(
				"/Registrations/Register",
				new FormUrlEncodedContent(new Dictionary<string, string>
				{
					["__RequestVerificationToken"] = token,
					["eventId"] = eventId.ToString()
				}));
	}

	private async Task SeedAsync()
	{
		using var scope = _factory!.Services.CreateScope();

		var services = scope.ServiceProvider;

		var roleManager =
				services.GetRequiredService<RoleManager<IdentityRole>>();

		var userManager =
				services.GetRequiredService<UserManager<ApplicationUser>>();

		foreach (var role in new[]
		{
						RoleNames.Participant,
						RoleNames.Organizer
				})
		{
			var result = await roleManager.CreateAsync(
					new IdentityRole(role));

			Assert.True(
					result.Succeeded,
					string.Join(
							"; ",
							result.Errors.Select(error => error.Description)));
		}

		var participant = await CreateUserAsync(
				userManager,
				"participant@example.com",
				"Owner Participant",
				RoleNames.Participant);

		var otherParticipant = await CreateUserAsync(
				userManager,
				"otherparticipant@example.com",
				"Other Participant",
				RoleNames.Participant);

		var organizer = await CreateUserAsync(
				userManager,
				"organizer@example.com",
				"Test Organizer",
				RoleNames.Organizer);

		_participantId = participant.Id;
		_otherParticipantId = otherParticipant.Id;
		_organizerId = organizer.Id;

		var context =
				services.GetRequiredService<ApplicationDbContext>();

		var category = new Category
		{
			Name = "Academic"
		};

		context.Categories.Add(category);
		await context.SaveChangesAsync();

		var published = NewEvent(
				"Owner Participant Event",
				category.Id,
				EventStatus.Published,
				_organizerId);

		var otherPublished = NewEvent(
				"Other Participant Event",
				category.Id,
				EventStatus.Published,
				_organizerId);

		var draft = NewEvent(
				"Draft Registration Event",
				category.Id,
				EventStatus.Draft,
				_organizerId);

		var cancelled = NewEvent(
				"Cancelled Registration Event",
				category.Id,
				EventStatus.Cancelled,
				_organizerId);

		context.Events.AddRange(
				published,
				otherPublished,
				draft,
				cancelled);

		await context.SaveChangesAsync();

		_publishedEventId = published.Id;
		_otherPublishedEventId = otherPublished.Id;
		_draftEventId = draft.Id;
		_cancelledEventId = cancelled.Id;
	}

	private static Event NewEvent(
			string title,
			int categoryId,
			EventStatus status,
			string organizerId)
	{
		return new Event
		{
			Title = title,
			Description = "Registration HTTP integration test.",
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

	private async Task<ApplicationUser> CreateUserAsync(
			UserManager<ApplicationUser> userManager,
			string email,
			string displayName,
			string role)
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
				string.Join(
						"; ",
						result.Errors.Select(error => error.Description)));

		var assignment = await userManager.AddToRoleAsync(user, role);

		Assert.True(
				assignment.Succeeded,
				string.Join(
						"; ",
						assignment.Errors.Select(error => error.Description)));

		return user;
	}

	private async Task<int> CreateRegistrationAsync(
			string userId,
			int eventId)
	{
		using var scope = _factory!.Services.CreateScope();

		var context = scope.ServiceProvider
				.GetRequiredService<ApplicationDbContext>();

		var registration = new Registration
		{
			UserId = userId,
			EventId = eventId,
			CreatedAt = FixedNow
		};

		context.Registrations.Add(registration);
		await context.SaveChangesAsync();

		return registration.Id;
	}

	private async Task SetEventStartAsync(int eventId, DateTime start)
	{
		using var scope = _factory!.Services.CreateScope();

		var context = scope.ServiceProvider
				.GetRequiredService<ApplicationDbContext>();

		var eventItem = await context.Events.SingleAsync(
				item => item.Id == eventId);

		eventItem.StartDateTime = start;
		eventItem.EndDateTime = start.AddHours(2);

		await context.SaveChangesAsync();
	}

	private async Task LoginAsync(string email)
	{
		var token = await GetAntiforgeryTokenAsync();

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

	private async Task<string> GetAntiforgeryTokenAsync()
	{
		var response = await _client.GetAsync("/Account/Login");

		Assert.Equal(HttpStatusCode.OK, response.StatusCode);

		var content = await response.Content.ReadAsStringAsync();

		var inputMatch = Regex.Match(
				content,
				@"<input\b[^>]*name=""__RequestVerificationToken""[^>]*>",
				RegexOptions.IgnoreCase);

		Assert.True(
				inputMatch.Success,
				"Antiforgery token input was not found.");

		var valueMatch = Regex.Match(
				inputMatch.Value,
				@"value=""([^""]+)""",
				RegexOptions.IgnoreCase);

		Assert.True(
				valueMatch.Success,
				"Antiforgery token value was not found.");

		return WebUtility.HtmlDecode(valueMatch.Groups[1].Value);
	}
}

internal sealed class RegistrationApplicationFactory
		: WebApplicationFactory<Program>
{
	private readonly FakeTimeProvider _fakeTime;
	private readonly string _connectionString;

	public RegistrationApplicationFactory(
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
							["ConnectionStrings:DefaultConnection"] =
											_connectionString
						});
		});

		builder.ConfigureServices(services =>
		{
			services.RemoveAll<ApplicationDbContext>();
			services.RemoveAll<DbContextOptions<ApplicationDbContext>>();
			services.RemoveAll<TimeProvider>();

			services.AddDbContext<ApplicationDbContext>(
							options => options.UseSqlServer(_connectionString));

			services.AddSingleton<TimeProvider>(_fakeTime);
		});
	}
}

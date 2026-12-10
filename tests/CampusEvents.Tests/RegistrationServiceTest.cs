
using CampusEvents.Data;
using CampusEvents.Models;
using CampusEvents.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Time.Testing;

namespace CampusEvents.Tests;

public sealed class RegistrationServiceTests
{
	private static readonly DateTimeOffset FixedTime =
			new(2026, 12, 9, 12, 0, 0, TimeSpan.Zero);

	[Fact]
	public async Task RegisterAsync_ReturnsUnavailableForDraftEvent()
	{
		await using var database =
				await IsolatedSqlServerDatabase.CreateAsync();

		var fakeTime = new FakeTimeProvider(FixedTime);

		var eventId = await SeedEventAsync(
				database,
				fakeTime,
				EventStatus.Draft,
				capacity: 10);

		await using var context = database.CreateContext();

		var service = new RegistrationService(context, fakeTime);

		var result = await service.RegisterAsync(
				eventId,
				"participant-001");

		Assert.Equal(RegistrationResult.Unavailable, result);

		Assert.Equal(
				0,
				await context.Registrations.CountAsync());
	}

	[Fact]
	public async Task RegisterAsync_PreventsDuplicateRegistration()
	{
		await using var database =
				await IsolatedSqlServerDatabase.CreateAsync();

		var fakeTime = new FakeTimeProvider(FixedTime);

		var eventId = await SeedEventAsync(
				database,
				fakeTime,
				EventStatus.Published,
				capacity: 10);

		await using var context = database.CreateContext();

		var service = new RegistrationService(context, fakeTime);

		var firstResult = await service.RegisterAsync(
				eventId,
				"participant-001");

		var secondResult = await service.RegisterAsync(
				eventId,
				"participant-001");

		Assert.Equal(RegistrationResult.Success, firstResult);
		Assert.Equal(RegistrationResult.Duplicate, secondResult);

		Assert.Equal(
				1,
				await context.Registrations.CountAsync());
	}

	[Fact]
	public async Task RegisterAsync_AllowsOnlyOneParticipantToClaimLastSeat()
	{
		await using var database =
				await IsolatedSqlServerDatabase.CreateAsync();

		var fakeTime = new FakeTimeProvider(FixedTime);

		var eventId = await SeedEventAsync(
				database,
				fakeTime,
				EventStatus.Published,
				capacity: 1);

		await using var firstContext = database.CreateContext();
		await using var secondContext = database.CreateContext();

		var firstService = new RegistrationService(
				firstContext,
				fakeTime);

		var secondService = new RegistrationService(
				secondContext,
				fakeTime);

		var results = await Task.WhenAll(
				firstService.RegisterAsync(
						eventId,
						"participant-001"),
				secondService.RegisterAsync(
						eventId,
						"participant-002"));

		Assert.Equal(
				1,
				results.Count(result =>
						result == RegistrationResult.Success));

		Assert.Equal(
				1,
				results.Count(result =>
						result == RegistrationResult.Full));

		await using var verificationContext =
				database.CreateContext();

		var registrations = await verificationContext.Registrations
				.Where(registration => registration.EventId == eventId)
				.ToListAsync();

		Assert.Single(registrations);
	}

	private static async Task<int> SeedEventAsync(
			IsolatedSqlServerDatabase database,
			FakeTimeProvider fakeTime,
			EventStatus status,
			int capacity)
	{
		await using var context = database.CreateContext();

		var now = fakeTime.GetLocalNow().DateTime;

		var organizer = new ApplicationUser
		{
			Id = "registration-test-organizer",
			UserName = "registration-test-organizer",
			DisplayName = "Registration Test Organizer"
		};

		var participantOne = new ApplicationUser
		{
			Id = "participant-001",
			UserName = "participant-001",
			DisplayName = "Participant One"
		};

		var participantTwo = new ApplicationUser
		{
			Id = "participant-002",
			UserName = "participant-002",
			DisplayName = "Participant Two"
		};

		var category = new Category
		{
			Name = "Registration Test Category"
		};

		context.Users.AddRange(
				organizer,
				participantOne,
				participantTwo);

		context.Categories.Add(category);

		await context.SaveChangesAsync();

		var eventItem = new Event
		{
			Title = "Registration Test Event",
			Description = "Event used by registration service tests.",
			Location = "Test Location",
			StartDateTime = now.AddDays(2),
			EndDateTime = now.AddDays(2).AddHours(2),
			Capacity = capacity,
			Status = status,
			CreatedAt = now,
			CategoryId = category.Id,
			OrganizerId = organizer.Id
		};

		context.Events.Add(eventItem);

		await context.SaveChangesAsync();

		return eventItem.Id;
	}
}

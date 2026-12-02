
using CampusEvents.Controllers;
using CampusEvents.Data;
using CampusEvents.Models;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;

namespace CampusEvents.Tests;

public class EventsControllerTests
{
	private static readonly DateTimeOffset FixedInstant =
			new(2026, 12, 1, 12, 0, 0, TimeSpan.Zero);

	[Fact]
	public async Task Index_ReturnsOnlyPublishedUpcomingEventsInDateOrder()
	{
		await using var database = await IsolatedSqlServerDatabase.CreateAsync();
		await using var context = database.CreateContext();

		var timeProvider = new FakeTimeProvider(FixedInstant);
		var now = timeProvider.GetLocalNow().DateTime;

		await SeedTestDataAsync(context, now);

		var controller = CreateController(context, timeProvider);

		var result = await controller.Index();

		var view = Assert.IsType<ViewResult>(result);
		var events = Assert.IsAssignableFrom<IEnumerable<Event>>(view.Model)
				.ToList();

		Assert.Equal(2, events.Count);
		Assert.Equal("Published Future First", events[0].Title);
		Assert.Equal("Published Future Second", events[1].Title);

		Assert.All(events, item =>
		{
			Assert.Equal(EventStatus.Published, item.Status);
			Assert.True(item.StartDateTime > now);
		});
	}

	[Fact]
	public async Task Details_ReturnsPublishedEventWithCategoryAndOrganizer()
	{
		await using var database = await IsolatedSqlServerDatabase.CreateAsync();
		await using var context = database.CreateContext();

		var timeProvider = new FakeTimeProvider(FixedInstant);
		var now = timeProvider.GetLocalNow().DateTime;

		var testData = await SeedTestDataAsync(context, now);

		var controller = CreateController(context, timeProvider);

		var result = await controller.Details(testData.PublishedFutureId);

		var view = Assert.IsType<ViewResult>(result);
		var eventItem = Assert.IsType<Event>(view.Model);

		Assert.Equal("Published Future First", eventItem.Title);
		Assert.Equal("Academic", eventItem.Category.Name);
		Assert.Equal("Test Organizer", eventItem.Organizer.DisplayName);
	}

	[Theory]
	[InlineData("Draft")]
	[InlineData("Cancelled")]
	[InlineData("Missing")]
	public async Task Details_Returns404ForUnavailableEvents(string eventType)
	{
		await using var database = await IsolatedSqlServerDatabase.CreateAsync();
		await using var context = database.CreateContext();

		var timeProvider = new FakeTimeProvider(FixedInstant);
		var now = timeProvider.GetLocalNow().DateTime;

		var testData = await SeedTestDataAsync(context, now);

		var id = eventType switch
		{
			"Draft" => testData.DraftId,
			"Cancelled" => testData.CancelledId,
			_ => 999999
		};

		var controller = CreateController(context, timeProvider);

		var result = await controller.Details(id);

		var view = Assert.IsType<ViewResult>(result);

		Assert.Equal("EventNotFound", view.ViewName);
		Assert.Equal(StatusCodes.Status404NotFound,
				controller.Response.StatusCode);
	}

	private static EventsController CreateController(
			ApplicationDbContext context,
			TimeProvider timeProvider)
	{
		var controller = new EventsController(
				NullLogger<EventsController>.Instance,
				context,
				timeProvider);

		controller.ControllerContext = new ControllerContext
		{
			HttpContext = new DefaultHttpContext()
		};

		return controller;
	}

	private static async Task<TestEventIds> SeedTestDataAsync(
			ApplicationDbContext context,
			DateTime now)
	{
		var category = new Category
		{
			Name = "Academic"
		};

		var organizer = new ApplicationUser
		{
			Id = "test-organizer-001",
			DisplayName = "Test Organizer"
		};

		context.Categories.Add(category);
		context.Users.Add(organizer);

		await context.SaveChangesAsync();

		var events = new[]
		{
						new Event
						{
								Title = "Published Future First",
								Description = "First published future test event.",
								Location = "Test Room 101",
								StartDateTime = now.AddDays(2),
								EndDateTime = now.AddDays(2).AddHours(2),
								Capacity = 30,
								Status = EventStatus.Published,
								CreatedAt = now,
								CategoryId = category.Id,
								OrganizerId = organizer.Id
						},
						new Event
						{
								Title = "Published Future Second",
								Description = "Second published future test event.",
								Location = "Test Room 102",
								StartDateTime = now.AddDays(5),
								EndDateTime = now.AddDays(5).AddHours(2),
								Capacity = 40,
								Status = EventStatus.Published,
								CreatedAt = now,
								CategoryId = category.Id,
								OrganizerId = organizer.Id
						},
						new Event
						{
								Title = "Draft Test Event",
								Description = "This event must not be public.",
								Location = "Test Room 103",
								StartDateTime = now.AddDays(3),
								EndDateTime = now.AddDays(3).AddHours(2),
								Capacity = 20,
								Status = EventStatus.Draft,
								CreatedAt = now,
								CategoryId = category.Id,
								OrganizerId = organizer.Id
						},
						new Event
						{
								Title = "Cancelled Test Event",
								Description = "This event must not be public.",
								Location = "Test Room 104",
								StartDateTime = now.AddDays(4),
								EndDateTime = now.AddDays(4).AddHours(2),
								Capacity = 20,
								Status = EventStatus.Cancelled,
								CreatedAt = now,
								CategoryId = category.Id,
								OrganizerId = organizer.Id
						},
						new Event
						{
								Title = "Past Published Test Event",
								Description = "This event must not be public.",
								Location = "Test Room 105",
								StartDateTime = now.AddDays(-2),
								EndDateTime = now.AddDays(-2).AddHours(2),
								Capacity = 20,
								Status = EventStatus.Published,
								CreatedAt = now,
								CategoryId = category.Id,
								OrganizerId = organizer.Id
						}
				};

		context.Events.AddRange(events);

		await context.SaveChangesAsync();

		return new TestEventIds(
				PublishedFutureId: events[0].Id,
				DraftId: events[2].Id,
				CancelledId: events[3].Id);
	}

	private sealed record TestEventIds(
			int PublishedFutureId,
			int DraftId,
			int CancelledId);
}

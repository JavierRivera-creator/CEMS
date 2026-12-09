
using CampusEvents.Controllers;
using CampusEvents.Data;
using CampusEvents.Models;
using CampusEvents.ViewModels;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Routing;
using Microsoft.EntityFrameworkCore;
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

        var result = await controller.Index(
                search: null,
                categoryId: null);

        var view = Assert.IsType<ViewResult>(result);
        var viewModel = Assert.IsType<EventSearchViewModel>(view.Model);
        var events = viewModel.Events;

        Assert.Equal(2, events.Count);
        Assert.Equal("Published Future First", events[0].Title);
        Assert.Equal("Published Future Second", events[1].Title);

        Assert.All(events, item =>
        {
            Assert.Equal(EventStatus.Published, item.Status);
            Assert.True(item.StartDateTime > now);
        });
    }

    [Theory]
    [InlineData(10)]
    [InlineData(25)]
    [InlineData(50)]
    public async Task Index_ReturnsRequestedPageSize(int pageSize)
    {
        await using var database = await IsolatedSqlServerDatabase.CreateAsync();
        await using var context = database.CreateContext();

        var timeProvider = new FakeTimeProvider(FixedInstant);
        var now = timeProvider.GetLocalNow().DateTime;

        await SeedTestDataAsync(context, now);
        await SeedPaginationEventsAsync(context, now);

        var controller = CreateController(context, timeProvider);

        var result = await controller.Index(
                search: null,
                categoryId: null,
                page: 1,
                pageSize: pageSize);

        var view = Assert.IsType<ViewResult>(result);
        var viewModel = Assert.IsType<EventSearchViewModel>(view.Model);

        Assert.Equal(pageSize, viewModel.PageSize);
        Assert.Equal(54, viewModel.TotalCount);
        Assert.Equal(pageSize, viewModel.Events.Count);
        Assert.Equal(1, viewModel.CurrentPage);
        Assert.Equal(pageSize, viewModel.LastResult);
    }

    [Theory]
    [InlineData(null, 1)]
    [InlineData(0, 1)]
    [InlineData(-3, 1)]
    [InlineData(999, 6)]
    public async Task Index_NormalizesInvalidPageNumbers(
            int? requestedPage,
            int expectedPage)
    {
        await using var database = await IsolatedSqlServerDatabase.CreateAsync();
        await using var context = database.CreateContext();

        var timeProvider = new FakeTimeProvider(FixedInstant);
        var now = timeProvider.GetLocalNow().DateTime;

        await SeedTestDataAsync(context, now);
        await SeedPaginationEventsAsync(context, now);

        var controller = CreateController(context, timeProvider);

        var result = await controller.Index(
                search: null,
                categoryId: null,
                page: requestedPage,
                pageSize: null);

        var view = Assert.IsType<ViewResult>(result);
        var viewModel = Assert.IsType<EventSearchViewModel>(view.Model);

        Assert.Equal(54, viewModel.TotalCount);
        Assert.Equal(6, viewModel.TotalPages);
        Assert.Equal(expectedPage, viewModel.CurrentPage);

        if (expectedPage == 6)
        {
            Assert.Equal(4, viewModel.Events.Count);
            Assert.Equal(51, viewModel.FirstResult);
            Assert.Equal(54, viewModel.LastResult);
        }
        else
        {
            Assert.Equal(10, viewModel.Events.Count);
            Assert.Equal(1, viewModel.FirstResult);
            Assert.Equal(10, viewModel.LastResult);
        }
    }

    [Theory]
    [InlineData(5, "?pageSize=5")]
    [InlineData(100, "?pageSize=100")]
    [InlineData(null, "?pageSize=abc")]
    public async Task Index_ReturnsBadRequestForInvalidPageSize(
            int? requestedPageSize,
            string queryString)
    {
        await using var database = await IsolatedSqlServerDatabase.CreateAsync();
        await using var context = database.CreateContext();

        var timeProvider = new FakeTimeProvider(FixedInstant);

        var controller = CreateController(
                context,
                timeProvider,
                queryString);

        var result = await controller.Index(
                search: null,
                categoryId: null,
                page: null,
                pageSize: requestedPageSize);

        var view = Assert.IsType<ViewResult>(result);
        var viewModel = Assert.IsType<ErrorPageViewModel>(view.Model);

        Assert.Equal("BadRequest", view.ViewName);
        Assert.Equal(StatusCodes.Status400BadRequest,
                controller.Response.StatusCode);
        Assert.Equal("Invalid Page Size", viewModel.Title);
        Assert.Equal("Return to Events", viewModel.ReturnLabel);
        Assert.Equal("/Events", viewModel.ReturnUrl);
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

    [Fact]
    public async Task Details_ReturnsCancelledEventWithCategoryAndOrganizer()
    {
        await using var database = await IsolatedSqlServerDatabase.CreateAsync();
        await using var context = database.CreateContext();

        var timeProvider = new FakeTimeProvider(FixedInstant);
        var now = timeProvider.GetLocalNow().DateTime;

        var testData = await SeedTestDataAsync(context, now);

        var controller = CreateController(context, timeProvider);

        var result = await controller.Details(testData.CancelledId);

        var view = Assert.IsType<ViewResult>(result);
        var eventItem = Assert.IsType<Event>(view.Model);

        Assert.Equal("Cancelled Test Event", eventItem.Title);
        Assert.Equal(EventStatus.Cancelled, eventItem.Status);
        Assert.Equal("Academic", eventItem.Category.Name);
        Assert.Equal("Test Organizer", eventItem.Organizer.DisplayName);
    }

    [Theory]
    [InlineData("Draft")]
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
            _ => 999999
        };

        var controller = CreateController(context, timeProvider);

        var result = await controller.Details(id);

        var view = Assert.IsType<ViewResult>(result);

        Assert.Equal("EventNotFound", view.ViewName);
        Assert.Equal(
                StatusCodes.Status404NotFound,
                controller.Response.StatusCode);
    }

    private static EventsController CreateController(
            ApplicationDbContext context,
            TimeProvider timeProvider,
            string? queryString = null)
    {
        var httpContext = new DefaultHttpContext();

        httpContext.Request.QueryString =
                new QueryString(queryString ?? string.Empty);

        var controller = new EventsController(
                NullLogger<EventsController>.Instance,
                context,
                timeProvider,
                null!);

        controller.ControllerContext = new ControllerContext
        {
            HttpContext = httpContext
        };

        controller.Url = new TestUrlHelper(
                new ActionContext(
                        httpContext,
                        new Microsoft.AspNetCore.Routing.RouteData(),
                        new Microsoft.AspNetCore.Mvc.Abstractions.ActionDescriptor()));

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

        var careerCategory = new Category
        {
            Name = "Career"
        };

        var organizer = new ApplicationUser
        {
            Id = "test-organizer-001",
            DisplayName = "Test Organizer"
        };

        context.Categories.AddRange(category, careerCategory);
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
                                CategoryId = careerCategory.Id,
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

    private static async Task SeedPaginationEventsAsync(
            ApplicationDbContext context,
            DateTime now)
    {
        var category = await context.Categories
                .SingleAsync(category => category.Name == "Academic");

        var organizer = await context.Users
                .SingleAsync(user => user.Id == "test-organizer-001");

        var events = Enumerable.Range(1, 52)
                .Select(number => new Event
                {
                    Title = $"Pagination Event {number:D3}",
                    Description = "Event created for pagination testing.",
                    Location = $"Pagination Hall {number:D3}",
                    StartDateTime = now.AddDays(10).AddMinutes(number),
                    EndDateTime = now.AddDays(10).AddMinutes(number + 60),
                    Capacity = 30,
                    Status = EventStatus.Published,
                    CreatedAt = now,
                    CategoryId = category.Id,
                    OrganizerId = organizer.Id
                });

        context.Events.AddRange(events);
        await context.SaveChangesAsync();
    }

    private sealed class TestUrlHelper : IUrlHelper
    {
        public TestUrlHelper(ActionContext actionContext)
        {
            ActionContext = actionContext;
        }

        public ActionContext ActionContext { get; }

        public string? Action(UrlActionContext actionContext)
                => "/Events";

        public string? Content(string? contentPath)
                => contentPath;

        public bool IsLocalUrl(string? url)
                => !string.IsNullOrEmpty(url) && url.StartsWith("/");

        public string? Link(string? routeName, object? values)
                => "/Events";

        public string? RouteUrl(UrlRouteContext routeContext)
                => "/Events";
    }

    private sealed record TestEventIds(
            int PublishedFutureId,
            int DraftId,
            int CancelledId);
}

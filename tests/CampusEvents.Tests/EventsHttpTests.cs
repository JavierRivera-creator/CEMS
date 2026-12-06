
using CampusEvents.Data;
using CampusEvents.Models;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Time.Testing;
using System.Net;

namespace CampusEvents.Tests;

public sealed class EventsHttpTests : IClassFixture<EventsHttpFixture>
{
    private readonly EventsHttpFixture _fixture;

    public EventsHttpTests(EventsHttpFixture fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    public async Task Index_ReturnsPublishedUpcomingEvents()
    {
        var response = await _fixture.Client.GetAsync("/Events");
        var content = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("Campus Workshop 01", content);
        Assert.Contains("Campus Workshop 10", content);
        Assert.DoesNotContain("Career Networking Night", content);
        Assert.DoesNotContain("Draft Preview Event", content);
        Assert.DoesNotContain("Past Campus Event", content);
    }

    [Fact]
    public async Task Index_SearchesByTitle()
    {
        var response = await _fixture.Client.GetAsync(
            "/Events?search=Networking");

        var content = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("Career Networking Night", content);
        Assert.DoesNotContain("Campus Workshop 01", content);
    }

    [Fact]
    public async Task Index_SearchesByLocation()
    {
        var response = await _fixture.Client.GetAsync(
            "/Events?search=Science%20Hall");

        var content = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("Campus Workshop 01", content);
        Assert.DoesNotContain("Career Networking Night", content);
    }

    [Fact]
    public async Task Index_FiltersByCategory()
    {
        var response = await _fixture.Client.GetAsync(
            $"/Events?categoryId={_fixture.CareerCategoryId}");

        var content = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("Career Networking Night", content);
        Assert.DoesNotContain("Campus Workshop 01", content);
    }

    [Fact]
    public async Task Index_ReturnsSecondPageAndRetainsSearchFilter()
    {
        var response = await _fixture.Client.GetAsync(
            "/Events?search=Workshop&pageSize=10&page=2");

        var content = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("Page 2 of 2", content);
        Assert.Contains("search=Workshop", content);
    }

    [Fact]
    public async Task Index_ReturnsBadRequestForInvalidPageSize()
    {
        var response = await _fixture.Client.GetAsync(
            "/Events?pageSize=5");

        var content = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains("Invalid Page Size", content);
    }

    [Fact]
    public async Task Details_ReturnsPublishedEvent()
    {
        var response = await _fixture.Client.GetAsync(
            $"/Events/Details/{_fixture.PublishedEventId}");

        var content = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("Campus Workshop 01", content);
    }

    [Fact]
    public async Task Index_DisplaysMessageWhenNoEventsMatch()
    {
        var response = await _fixture.Client.GetAsync(
            "/Events?search=NoMatchingEventExists");

        var content = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains(
            "No published upcoming events match your search criteria.",
            content);
    }
}

public sealed class EventsHttpFixture : IAsyncLifetime
{
    private const string ConnectionEnvironmentVariable =
        "ConnectionStrings__DefaultConnection";

    private IsolatedSqlServerDatabase? _database;
    private EventsHttpApplicationFactory? _factory;
    private string? _previousConnectionEnvironmentValue;

    public HttpClient Client { get; private set; } = null!;

    public int CareerCategoryId { get; private set; }

    public int PublishedEventId { get; private set; }

    public async Task InitializeAsync()
    {
        _database = await IsolatedSqlServerDatabase.CreateAsync();

        var fakeTime = new FakeTimeProvider(
            new DateTimeOffset(2026, 12, 1, 12, 0, 0, TimeSpan.Zero));

        _previousConnectionEnvironmentValue =
            Environment.GetEnvironmentVariable(
                ConnectionEnvironmentVariable);

        Environment.SetEnvironmentVariable(
            ConnectionEnvironmentVariable,
            _database.ConnectionString);

        try
        {
            _factory = new EventsHttpApplicationFactory(fakeTime);

            using (var scope = _factory.Services.CreateScope())
            {
                var context = scope.ServiceProvider
                    .GetRequiredService<ApplicationDbContext>();

                await SeedAsync(context, fakeTime);
            }

            Client = _factory.CreateClient(
                new WebApplicationFactoryClientOptions
                {
                    BaseAddress = new Uri("https://localhost"),
                    AllowAutoRedirect = false
                });
        }
        finally
        {
            Environment.SetEnvironmentVariable(
                ConnectionEnvironmentVariable,
                _previousConnectionEnvironmentValue);
        }
    }

    public async Task DisposeAsync()
    {
        Client?.Dispose();

        _factory?.Dispose();

        if (_database is not null)
        {
            await _database.DisposeAsync();
        }

        Environment.SetEnvironmentVariable(
            ConnectionEnvironmentVariable,
            _previousConnectionEnvironmentValue);
    }

    private async Task SeedAsync(
        ApplicationDbContext context,
        FakeTimeProvider fakeTime)
    {
        var now = fakeTime.GetLocalNow().DateTime;

        var academic = new Category
        {
            Name = "Academic"
        };

        var career = new Category
        {
            Name = "Career"
        };

        var organizer = new ApplicationUser
        {
            Id = "http-test-organizer-001",
            DisplayName = "HTTP Test Organizer"
        };

        context.Categories.AddRange(academic, career);
        context.Users.Add(organizer);

        await context.SaveChangesAsync();

        CareerCategoryId = career.Id;

        var events = new List<Event>();

        for (var index = 1; index <= 12; index++)
        {
            events.Add(new Event
            {
                Title = $"Campus Workshop {index:00}",
                Description = "HTTP integration test event.",
                Location = "Science Hall",
                StartDateTime = now.AddDays(index),
                EndDateTime = now.AddDays(index).AddHours(2),
                Capacity = 30,
                Status = EventStatus.Published,
                CreatedAt = now,
                CategoryId = academic.Id,
                OrganizerId = organizer.Id
            });
        }

        var networkingEvent = new Event
        {
            Title = "Career Networking Night",
            Description = "Career integration test event.",
            Location = "Career Center",
            StartDateTime = now.AddDays(20),
            EndDateTime = now.AddDays(20).AddHours(2),
            Capacity = 40,
            Status = EventStatus.Published,
            CreatedAt = now,
            CategoryId = career.Id,
            OrganizerId = organizer.Id
        };

        var draftEvent = new Event
        {
            Title = "Draft Preview Event",
            Description = "This event must not appear publicly.",
            Location = "Science Hall",
            StartDateTime = now.AddDays(2),
            EndDateTime = now.AddDays(2).AddHours(2),
            Capacity = 20,
            Status = EventStatus.Draft,
            CreatedAt = now,
            CategoryId = academic.Id,
            OrganizerId = organizer.Id
        };

        var pastEvent = new Event
        {
            Title = "Past Campus Event",
            Description = "This event is in the past.",
            Location = "Science Hall",
            StartDateTime = now.AddDays(-5),
            EndDateTime = now.AddDays(-5).AddHours(2),
            Capacity = 20,
            Status = EventStatus.Published,
            CreatedAt = now.AddDays(-10),
            CategoryId = academic.Id,
            OrganizerId = organizer.Id
        };

        events.Add(networkingEvent);
        events.Add(draftEvent);
        events.Add(pastEvent);

        context.Events.AddRange(events);

        await context.SaveChangesAsync();

        PublishedEventId = events[0].Id;
    }
}

internal sealed class EventsHttpApplicationFactory
    : WebApplicationFactory<Program>
{
    private readonly FakeTimeProvider _fakeTime;

    public EventsHttpApplicationFactory(FakeTimeProvider fakeTime)
    {
        _fakeTime = fakeTime;
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.UseContentRoot(FindWebProjectRoot());

        builder.ConfigureServices(services =>
        {
            services.AddControllersWithViews()
                .AddApplicationPart(
                    typeof(TestOnlyAuthorizationController).Assembly);

            services.RemoveAll<ApplicationDbContext>();
            services.RemoveAll<DbContextOptions<ApplicationDbContext>>();
            services.RemoveAll<TimeProvider>();

            var connectionString =
                Environment.GetEnvironmentVariable(
                    "ConnectionStrings__DefaultConnection")
                ?? throw new InvalidOperationException(
                    "The HTTP test connection string was not configured.");

            services.AddDbContext<ApplicationDbContext>(options =>
                options.UseSqlServer(connectionString));

            services.AddSingleton<TimeProvider>(_fakeTime);
        });
    }

    private static string FindWebProjectRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);

        while (directory is not null)
        {
            var projectPath = Path.Combine(
                directory.FullName,
                "src",
                "CampusEvents",
                "CampusEvents.csproj");

            if (File.Exists(projectPath))
            {
                return Path.Combine(
                    directory.FullName,
                    "src",
                    "CampusEvents");
            }

            directory = directory.Parent;
        }

        throw new DirectoryNotFoundException(
            "Could not locate the CampusEvents web project.");
    }
}


using CampusEvents.Data;
using CampusEvents.Models;
using CampusEvents.ViewModels;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CampusEvents.Controllers;

public class EventsController : Controller
{
    private const int DefaultPageSize = 10;

private static readonly int[] AllowedPageSizes = { 10, 25, 50 };

    private readonly ILogger<EventsController> _logger;
    private readonly ApplicationDbContext _context;
    private readonly TimeProvider _timeProvider;

    public EventsController(
        ILogger<EventsController> logger,
        ApplicationDbContext context,
        TimeProvider timeProvider)
    {
        _logger = logger;
        _context = context;
        _timeProvider = timeProvider;
    }

public async Task<IActionResult> Index(
    string? search,
    int? categoryId,
    int? page = null,
    int? pageSize = null)
{
    _logger.LogInformation("Loading Published upcoming CEMS events.");

    // Reject explicitly supplied invalid page sizes.
    if (Request.Query.ContainsKey(nameof(pageSize)) &&
        (!pageSize.HasValue || !AllowedPageSizes.Contains(pageSize.Value)))
    {
        Response.StatusCode = StatusCodes.Status400BadRequest;

        return View("BadRequest", new ErrorPageViewModel
        {
            Title = "Invalid Page Size",
            Message = "Choose a page size of 10, 25, or 50.",
            ReturnUrl = Url.Action(nameof(Index)),
            ReturnLabel = "Return to Events"
        });
    }

    var selectedPageSize = pageSize ?? DefaultPageSize;

    var now = _timeProvider.GetLocalNow().DateTime;

    var query = _context.Events
        .AsNoTracking()
        .Include(eventItem => eventItem.Category)
        .Where(eventItem =>
            eventItem.Status == EventStatus.Published &&
            eventItem.StartDateTime > now);

    if (!string.IsNullOrWhiteSpace(search))
    {
        var searchTerm = search.Trim();

        query = query.Where(eventItem =>
            eventItem.Title.Contains(searchTerm) ||
            eventItem.Location.Contains(searchTerm));
    }

    if (categoryId.HasValue)
    {
        query = query.Where(eventItem =>
            eventItem.CategoryId == categoryId.Value);
    }

    // Count all matching records before pagination.
    var totalCount = await query.CountAsync();

    var totalPages = (int)Math.Ceiling(
        totalCount / (double)selectedPageSize);

    // Normalize invalid or out-of-range page numbers.
    var currentPage = page.GetValueOrDefault(1);

    if (currentPage < 1)
    {
        currentPage = 1;
    }

    if (totalPages > 0 && currentPage > totalPages)
    {
        currentPage = totalPages;
    }

    if (totalPages == 0)
    {
        currentPage = 1;
    }

    var events = await query
        .OrderBy(eventItem => eventItem.StartDateTime)
        .ThenBy(eventItem => eventItem.Id)
        .Skip((currentPage - 1) * selectedPageSize)
        .Take(selectedPageSize)
        .ToListAsync();

    var categories = await _context.Categories
        .AsNoTracking()
        .OrderBy(category => category.Name)
        .ToListAsync();

    // Calculate the visible result range.
    var firstResult = totalCount == 0
        ? 0
        : ((currentPage - 1) * selectedPageSize) + 1;

    var lastResult = totalCount == 0
        ? 0
        : firstResult + events.Count - 1;

    var viewModel = new EventSearchViewModel
    {
        Events = events,
        Categories = categories,
        Search = search,
        CategoryId = categoryId,
        CurrentPage = currentPage,
        PageSize = selectedPageSize,
        PageSizeOptions = AllowedPageSizes,
        TotalCount = totalCount,
        TotalPages = totalPages,
        FirstResult = firstResult,
        LastResult = lastResult
    };

    return View(viewModel);
}

    public async Task<IActionResult> Details(int id)
    {
        var query = _context.Events
            .AsNoTracking()
            .Include(item => item.Category)
            .Include(item => item.Organizer)
            .Where(item =>
                item.Id == id &&
                item.Status == EventStatus.Published);

        var eventItem = await query.SingleOrDefaultAsync();

        if (eventItem is null)
        {
            return EventNotFound();
        }

        return View(eventItem);
    }

    private ViewResult EventNotFound()
    {
        Response.StatusCode = StatusCodes.Status404NotFound;

        return View("EventNotFound");
    }
}

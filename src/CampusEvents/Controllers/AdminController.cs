
using CampusEvents.Data;
using CampusEvents.Models;
using CampusEvents.Security;
using CampusEvents.Services;
using CampusEvents.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CampusEvents.Controllers;

[Authorize(Roles = RoleNames.Administrator)]
public class AdminController : Controller
{
	private const int DefaultPageSize = 10;

	private static readonly int[] AllowedPageSizes = { 10, 25, 50 };

	private readonly ApplicationDbContext _context;
	private readonly TimeProvider _timeProvider;

	public AdminController(
			ApplicationDbContext context,
			TimeProvider timeProvider)
	{
		_context = context;
		_timeProvider = timeProvider;
	}

	[HttpGet]
	public IActionResult Index()
	{
		return View();
	}

	[HttpGet]
	public async Task<IActionResult> Events(
			int? page = null,
			int? pageSize = null)
	{
		if (Request.Query.ContainsKey(nameof(pageSize)) &&
				(!pageSize.HasValue ||
				 !AllowedPageSizes.Contains(pageSize.Value)))
		{
			return InvalidPageSize();
		}

		var selectedPageSize = pageSize ?? DefaultPageSize;

		var query = _context.Events
				.AsNoTracking()
				.Include(eventItem => eventItem.Category)
				.Include(eventItem => eventItem.Organizer)
				.AsQueryable();

		var totalCount = await query.CountAsync();

		var totalPages = (int)Math.Ceiling(
				totalCount / (double)selectedPageSize);

		var currentPage = Math.Max(1, page.GetValueOrDefault(1));

		if (totalPages == 0)
		{
			currentPage = 1;
		}
		else if (currentPage > totalPages)
		{
			currentPage = totalPages;
		}

		var offset = ((long)currentPage - 1) * selectedPageSize;

		if (offset > int.MaxValue)
		{
			return PageRangeUnavailable();
		}

		var events = await query
				.OrderBy(eventItem => eventItem.StartDateTime)
				.ThenBy(eventItem => eventItem.Id)
				.Skip((int)offset)
				.Take(selectedPageSize)
				.ToListAsync();

		var viewModel = new AdminEventsViewModel
		{
			Events = events,
			TotalCount = totalCount,
			CurrentPage = currentPage,
			PageSize = selectedPageSize,
			TotalPages = totalPages
		};

		return View(viewModel);
	}

	[HttpPost]
	[ValidateAntiForgeryToken]
	public async Task<IActionResult> CancelEvent(
			int id,
			int? page = null,
			int? pageSize = null)
	{
		var selectedPageSize =
				pageSize.HasValue &&
				AllowedPageSizes.Contains(pageSize.Value)
						? pageSize.Value
						: DefaultPageSize;

		var selectedPage = Math.Max(1, page.GetValueOrDefault(1));

		var returnRoute = new
		{
			page = selectedPage,
			pageSize = selectedPageSize
		};

		await using var transaction =
				await _context.Database.BeginTransactionAsync();

		var eventItem = await EventWriteLock.LoadAsync(_context, id);

		if (eventItem is null)
		{
			await transaction.RollbackAsync();
			return NotFound();
		}

		if (eventItem.Status != EventStatus.Published)
		{
			await transaction.RollbackAsync();

			TempData["ErrorMessage"] =
					"Only a Published Event can be cancelled.";

			return RedirectToAction(nameof(Events), returnRoute);
		}

		if (eventItem.StartDateTime <=
				_timeProvider.GetLocalNow().DateTime)
		{
			await transaction.RollbackAsync();

			TempData["ErrorMessage"] =
					"A Published Event can be cancelled only before it starts.";

			return RedirectToAction(nameof(Events), returnRoute);
		}

		eventItem.Status = EventStatus.Cancelled;

		await _context.SaveChangesAsync();
		await transaction.CommitAsync();

		TempData["SuccessMessage"] =
				"The Event was cancelled. Its Organizer ownership was preserved.";

		return RedirectToAction(nameof(Events), returnRoute);
	}

	private IActionResult InvalidPageSize()
	{
		Response.StatusCode = StatusCodes.Status400BadRequest;

		return View("BadRequest", new ErrorPageViewModel
		{
			Title = "Invalid Page Size",
			Message = "Choose a page size of 10, 25, or 50.",
			ReturnUrl = Url.Action(nameof(Events)),
			ReturnLabel = "Return to Event Oversight"
		});
	}

	private IActionResult PageRangeUnavailable()
	{
		Response.StatusCode = StatusCodes.Status400BadRequest;

		return View("BadRequest", new ErrorPageViewModel
		{
			Title = "Page Range Unavailable",
			Message = "The requested page range is too large.",
			ReturnUrl = Url.Action(nameof(Events)),
			ReturnLabel = "Return to Event Oversight"
		});
	}
}

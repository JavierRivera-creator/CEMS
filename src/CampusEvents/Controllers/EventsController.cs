
using CampusEvents.Data;
using CampusEvents.Models;
using CampusEvents.Security;
using CampusEvents.Services;
using CampusEvents.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace CampusEvents.Controllers;

public class EventsController : Controller
{
	private const int DefaultPageSize = 10;

	private static readonly int[] AllowedPageSizes = { 10, 25, 50 };

	private readonly ILogger<EventsController> _logger;
	private readonly ApplicationDbContext _context;
	private readonly TimeProvider _timeProvider;
	private readonly UserManager<ApplicationUser> _userManager;

	public EventsController(
			ILogger<EventsController> logger,
			ApplicationDbContext context,
			TimeProvider timeProvider,
			UserManager<ApplicationUser> userManager)
	{
		_logger = logger;
		_context = context;
		_timeProvider = timeProvider;
		_userManager = userManager;
	}

	public async Task<IActionResult> Index(
			string? search,
			int? categoryId,
			int? page = null,
			int? pageSize = null)
	{
		_logger.LogInformation("Loading Published upcoming CEMS events.");

		if (Request.Query.ContainsKey(nameof(pageSize)) &&
				(!pageSize.HasValue ||
				 !AllowedPageSizes.Contains(pageSize.Value)))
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

		var totalCount = await query.CountAsync();

		var totalPages = (int)Math.Ceiling(
				totalCount / (double)selectedPageSize);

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
		var eventItem = await _context.Events
				.AsNoTracking()
				.Include(item => item.Category)
				.Include(item => item.Organizer)
				.SingleOrDefaultAsync(item =>
						item.Id == id &&
						(item.Status == EventStatus.Published ||
						 item.Status == EventStatus.Cancelled));

		if (eventItem is null)
		{
			return EventNotFound();
		}

		var currentRegistrationCount = await _context.Registrations
				.CountAsync(registration => registration.EventId == id);

		var currentUser = await _userManager.GetUserAsync(User);

		var isCurrentUserRegistered = currentUser is not null &&
				await _context.Registrations.AnyAsync(registration =>
						registration.EventId == id &&
						registration.UserId == currentUser.Id);

		var viewModel = new EventDetailsViewModel
		{
			EventItem = eventItem,
			CurrentRegistrationCount = currentRegistrationCount,
			RemainingCapacity = Math.Max(
						0,
						eventItem.Capacity - currentRegistrationCount),
			IsCurrentUserRegistered = isCurrentUserRegistered
		};

		return View(viewModel);
	}

	[Authorize(Roles = RoleNames.Organizer)]
	public async Task<IActionResult> Manage()
	{
		var organizer = await _userManager.GetUserAsync(User);

		if (organizer is null)
		{
			return Challenge();
		}

		var events = await _context.Events
				.AsNoTracking()
				.Include(eventItem => eventItem.Category)
				.Where(eventItem => eventItem.OrganizerId == organizer.Id)
				.OrderBy(eventItem => eventItem.StartDateTime)
				.ThenBy(eventItem => eventItem.Id)
				.ToListAsync();

		return View(events);
	}

	[Authorize(Roles = RoleNames.Organizer)]
	public async Task<IActionResult> Registrations(int id)
	{
		var organizer = await _userManager.GetUserAsync(User);

		if (organizer is null)
		{
			return Challenge();
		}

		var hasAdministratorAccess =
				User.IsInRole(RoleNames.Administrator);

		var eventInfo = await _context.Events
				.AsNoTracking()
				.Where(eventItem =>
						eventItem.Id == id &&
						(eventItem.OrganizerId == organizer.Id ||
						 hasAdministratorAccess))
				.Select(eventItem => new
				{
					eventItem.Id,
					eventItem.Title,
					eventItem.Capacity
				})
				.SingleOrDefaultAsync();

		if (eventInfo is null)
		{
			return EventNotFound();
		}

		var participants = await _context.Registrations
				.AsNoTracking()
				.Where(registration => registration.EventId == eventInfo.Id)
				.OrderBy(registration => registration.CreatedAt)
				.ThenBy(registration => registration.Id)
				.Select(registration =>
						new OrganizerRegistrationParticipantViewModel
						{
							DisplayName = registration.User.DisplayName,
							Email = registration.User.Email ?? string.Empty,
							RegisteredAt = registration.CreatedAt
						})
				.ToListAsync();

		var count = participants.Count;

		var viewModel = new OrganizerRegistrationViewModel
		{
			EventId = eventInfo.Id,
			EventTitle = eventInfo.Title,
			Capacity = eventInfo.Capacity,
			CurrentRegistrationCount = count,
			RemainingCapacity = Math.Max(0, eventInfo.Capacity - count),
			Participants = participants
		};

		return View(viewModel);
	}

	[Authorize(Roles = RoleNames.Organizer)]
	public async Task<IActionResult> Create()
	{
		var model = new EventInputModel();

		await PopulateCategoryOptionsAsync(model);

		return View(model);
	}

	[HttpPost]
	[Authorize(Roles = RoleNames.Organizer)]
	[ValidateAntiForgeryToken]
	public async Task<IActionResult> Create(EventInputModel model)
	{
		await ValidateCategoryAsync(model);

		if (!ModelState.IsValid)
		{
			await PopulateCategoryOptionsAsync(model);
			return View(model);
		}

		var organizer = await _userManager.GetUserAsync(User);

		if (organizer is null)
		{
			return Challenge();
		}

		var eventItem = new Event
		{
			Title = model.Title.Trim(),
			Description = model.Description.Trim(),
			CategoryId = model.CategoryId!.Value,
			Location = model.Location.Trim(),
			StartDateTime = model.StartDateTime!.Value,
			EndDateTime = model.EndDateTime!.Value,
			Capacity = model.Capacity!.Value,
			OrganizerId = organizer.Id,
			Status = EventStatus.Draft,
			CreatedAt = _timeProvider.GetLocalNow().DateTime
		};

		_context.Events.Add(eventItem);
		await _context.SaveChangesAsync();

		TempData["SuccessMessage"] =
				"Your event was created as a Draft.";

		return RedirectToAction(nameof(Manage));
	}

	[HttpPost]
	[Authorize(Roles = RoleNames.Organizer)]
	[ValidateAntiForgeryToken]
	public async Task<IActionResult> Publish(int id)
	{
		var organizer = await _userManager.GetUserAsync(User);

		if (organizer is null)
		{
			return Challenge();
		}

		await using var transaction =
				await _context.Database.BeginTransactionAsync();

		var eventItem = await EventWriteLock.LoadAsync(_context, id);

		if (eventItem is null ||
				eventItem.OrganizerId != organizer.Id)
		{
			await transaction.RollbackAsync();
			return EventNotFound();
		}

		if (eventItem.Status != EventStatus.Draft)
		{
			await transaction.RollbackAsync();

			TempData["ErrorMessage"] =
					"Only Draft events can be published.";

			return RedirectToAction(nameof(Manage));
		}

		if (eventItem.StartDateTime <=
				_timeProvider.GetLocalNow().DateTime)
		{
			await transaction.RollbackAsync();

			TempData["ErrorMessage"] =
					"An event can only be published before its start date and time.";

			return RedirectToAction(nameof(Manage));
		}

		eventItem.Status = EventStatus.Published;

		await _context.SaveChangesAsync();
		await transaction.CommitAsync();

		TempData["SuccessMessage"] =
				"Your event was published successfully.";

		return RedirectToAction(nameof(Manage));
	}

	[HttpPost]
	[Authorize(Roles = RoleNames.Organizer)]
	[ValidateAntiForgeryToken]
	public async Task<IActionResult> Cancel(int id)
	{
		var organizer = await _userManager.GetUserAsync(User);

		if (organizer is null)
		{
			return Challenge();
		}

		await using var transaction =
				await _context.Database.BeginTransactionAsync();

		var eventItem = await EventWriteLock.LoadAsync(_context, id);

		if (eventItem is null ||
				eventItem.OrganizerId != organizer.Id)
		{
			await transaction.RollbackAsync();
			return EventNotFound();
		}

		if (eventItem.Status != EventStatus.Published)
		{
			await transaction.RollbackAsync();

			TempData["ErrorMessage"] =
					"Only Published events can be cancelled.";

			return RedirectToAction(nameof(Manage));
		}

		if (eventItem.StartDateTime <=
				_timeProvider.GetLocalNow().DateTime)
		{
			await transaction.RollbackAsync();

			TempData["ErrorMessage"] =
					"An event cannot be cancelled at or after its start date and time.";

			return RedirectToAction(nameof(Manage));
		}

		eventItem.Status = EventStatus.Cancelled;

		await _context.SaveChangesAsync();
		await transaction.CommitAsync();

		TempData["SuccessMessage"] =
				"Your event was cancelled. Its details remain available.";

		return RedirectToAction(nameof(Manage));
	}

	[Authorize(Roles = RoleNames.Organizer)]
	public async Task<IActionResult> Edit(int id)
	{
		var organizer = await _userManager.GetUserAsync(User);

		if (organizer is null)
		{
			return Challenge();
		}

		var eventItem = await _context.Events
				.AsNoTracking()
				.SingleOrDefaultAsync(item =>
						item.Id == id &&
						item.OrganizerId == organizer.Id &&
						(item.Status == EventStatus.Draft ||
						 item.Status == EventStatus.Published));

		if (eventItem is null)
		{
			return EventNotFound();
		}

		var model = new EventInputModel
		{
			Title = eventItem.Title,
			Description = eventItem.Description,
			CategoryId = eventItem.CategoryId,
			Location = eventItem.Location,
			StartDateTime = eventItem.StartDateTime,
			EndDateTime = eventItem.EndDateTime,
			Capacity = eventItem.Capacity
		};

		await PopulateCategoryOptionsAsync(model);

		return View(model);
	}

	[HttpPost]
	[Authorize(Roles = RoleNames.Organizer)]
	[ValidateAntiForgeryToken]
	public async Task<IActionResult> Edit(int id, EventInputModel model)
	{
		var organizer = await _userManager.GetUserAsync(User);

		if (organizer is null)
		{
			return Challenge();
		}

		await using var transaction =
				await _context.Database.BeginTransactionAsync();

		var eventItem = await LoadOwnedEventForUpdateAsync(
				id,
				organizer.Id);

		if (eventItem is null ||
				(eventItem.Status != EventStatus.Draft &&
				 eventItem.Status != EventStatus.Published))
		{
			await transaction.RollbackAsync();
			return EventNotFound();
		}

		await ValidateCategoryAsync(model);

		if (ModelState.IsValid &&
				eventItem.Status == EventStatus.Published)
		{
			var currentRegistrationCount =
					await _context.Registrations.CountAsync(
							registration => registration.EventId == id);

			if (model.Capacity!.Value < currentRegistrationCount)
			{
				ModelState.AddModelError(
						nameof(model.Capacity),
						$"Capacity cannot be reduced below the {currentRegistrationCount} current registrations.");
			}
		}

		if (!ModelState.IsValid)
		{
			await transaction.RollbackAsync();
			await PopulateCategoryOptionsAsync(model);
			return View(model);
		}

		eventItem.Title = model.Title.Trim();
		eventItem.Description = model.Description.Trim();
		eventItem.CategoryId = model.CategoryId!.Value;
		eventItem.Location = model.Location.Trim();
		eventItem.StartDateTime = model.StartDateTime!.Value;
		eventItem.EndDateTime = model.EndDateTime!.Value;
		eventItem.Capacity = model.Capacity!.Value;

		await _context.SaveChangesAsync();
		await transaction.CommitAsync();

		TempData["SuccessMessage"] =
				"Your event was updated successfully.";

		return RedirectToAction(nameof(Manage));
	}

	[Authorize(Roles = RoleNames.Organizer)]
	public async Task<IActionResult> Delete(int id)
	{
		var organizer = await _userManager.GetUserAsync(User);

		if (organizer is null)
		{
			return Challenge();
		}

		var eventItem = await _context.Events
				.AsNoTracking()
				.Include(item => item.Category)
				.SingleOrDefaultAsync(item =>
						item.Id == id &&
						item.OrganizerId == organizer.Id &&
						item.Status == EventStatus.Draft);

		if (eventItem is null)
		{
			return EventNotFound();
		}

		return View(eventItem);
	}

	[HttpPost]
	[Authorize(Roles = RoleNames.Organizer)]
	[ValidateAntiForgeryToken]
	public async Task<IActionResult> DeleteConfirmed(int id)
	{
		var organizer = await _userManager.GetUserAsync(User);

		if (organizer is null)
		{
			return Challenge();
		}

		await using var transaction =
				await _context.Database.BeginTransactionAsync();

		var eventItem = await LoadOwnedEventForUpdateAsync(
				id,
				organizer.Id);

		if (eventItem is null ||
				eventItem.Status != EventStatus.Draft)
		{
			await transaction.RollbackAsync();
			return EventNotFound();
		}

		var hasRegistrations = await _context.Registrations
				.AnyAsync(registration => registration.EventId == id);

		if (hasRegistrations)
		{
			await transaction.RollbackAsync();

			TempData["ErrorMessage"] =
					"This Draft event cannot be deleted because it has registrations.";

			return RedirectToAction(nameof(Manage));
		}

		_context.Events.Remove(eventItem);

		await _context.SaveChangesAsync();
		await transaction.CommitAsync();

		TempData["SuccessMessage"] =
				"Your Draft event was deleted.";

		return RedirectToAction(nameof(Manage));
	}

	private async Task<Event?> LoadOwnedEventForUpdateAsync(
			int id,
			string organizerId)
	{
		var eventItem = await EventWriteLock.LoadAsync(_context, id);

		return eventItem?.OrganizerId == organizerId
				? eventItem
				: null;
	}

	private async Task PopulateCategoryOptionsAsync(
			EventInputModel model)
	{
		var categories = await _context.Categories
				.AsNoTracking()
				.OrderBy(category => category.Name)
				.ToListAsync();

		model.CategoryOptions = categories
				.Select(category => new SelectListItem(
						category.Name,
						category.Id.ToString()))
				.ToList();
	}

	private async Task ValidateCategoryAsync(EventInputModel model)
	{
		if (!model.CategoryId.HasValue ||
				model.CategoryId.Value <= 0)
		{
			return;
		}

		var categoryExists = await _context.Categories
				.AnyAsync(category =>
						category.Id == model.CategoryId.Value);

		if (!categoryExists)
		{
			ModelState.AddModelError(
					nameof(model.CategoryId),
					"Select an existing Category.");
		}
	}

	private ViewResult EventNotFound()
	{
		Response.StatusCode = StatusCodes.Status404NotFound;
		return View("EventNotFound");
	}
}

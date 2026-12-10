
using CampusEvents.Data;
using CampusEvents.Models;
using CampusEvents.Security;
using CampusEvents.Services;
using CampusEvents.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CampusEvents.Controllers;

[Authorize(Roles = RoleNames.Participant)]
public class RegistrationsController : Controller
{
	private readonly ApplicationDbContext _context;
	private readonly RegistrationService _registrationService;
	private readonly TimeProvider _timeProvider;

	public RegistrationsController(
					ApplicationDbContext context,
					RegistrationService registrationService,
					TimeProvider timeProvider)
	{
		_context = context;
		_registrationService = registrationService;
		_timeProvider = timeProvider;
	}

	[HttpPost]
	[ValidateAntiForgeryToken]
	public async Task<IActionResult> Register(int eventId)
	{
		var userId = User.FindFirst(
						System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;

		if (string.IsNullOrWhiteSpace(userId))
		{
			return Challenge();
		}

		var result = await _registrationService.RegisterAsync(
						eventId,
						userId);

		switch (result)
		{
			case RegistrationResult.Success:
				TempData["SuccessMessage"] =
								"Your registration was completed successfully.";
				break;

			case RegistrationResult.Duplicate:
				TempData["ErrorMessage"] =
								"You are already registered for this event.";
				break;

			case RegistrationResult.Full:
				TempData["ErrorMessage"] =
								"This event has reached its capacity.";
				break;

			case RegistrationResult.Unavailable:
				TempData["ErrorMessage"] =
								"This event is not available for registration.";
				break;

			case RegistrationResult.EventNotFound:
				return NotFound();
		}

		return RedirectToAction("Details", "Events", new { id = eventId });
	}

	[HttpGet]
	public async Task<IActionResult> Mine()
	{
		var userId = User.FindFirst(
						System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;

		if (string.IsNullOrWhiteSpace(userId))
		{
			return Challenge();
		}

		var registrations = await _context.Registrations
						.AsNoTracking()
						.Include(registration => registration.Event)
										.ThenInclude(eventItem => eventItem.Category)
						.Where(registration => registration.UserId == userId)
						.OrderBy(registration => registration.Event.StartDateTime)
						.ThenBy(registration => registration.Id)
						.ToListAsync();

		return View(new RegistrationListViewModel
		{
			Registrations = registrations
		});
	}

	[HttpPost]
	[ValidateAntiForgeryToken]
	public async Task<IActionResult> Cancel(int id)
	{
		var userId = User.FindFirst(
						System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;

		if (string.IsNullOrWhiteSpace(userId))
		{
			return Challenge();
		}

		// Preliminary lookup: identifies the Event but does not authorize deletion.
		var target = await _context.Registrations
						.AsNoTracking()
						.Where(item =>
										item.Id == id &&
										item.UserId == userId)
						.Select(item => new { item.EventId })
						.SingleOrDefaultAsync();

		if (target is null)
		{
			return NotFound();
		}

		await using var transaction =
						await _context.Database.BeginTransactionAsync();

		var eventItem = await EventWriteLock.LoadAsync(
						_context,
						target.EventId);

		if (eventItem is null)
		{
			await transaction.RollbackAsync();
			return NotFound();
		}

		// Revalidate ownership and relationship after acquiring the Event lock.
		var registration = await _context.Registrations
						.SingleOrDefaultAsync(item =>
										item.Id == id &&
										item.UserId == userId &&
										item.EventId == eventItem.Id);

		if (registration is null)
		{
			await transaction.RollbackAsync();
			return NotFound();
		}

		if (eventItem.StartDateTime <=
						_timeProvider.GetLocalNow().DateTime)
		{
			await transaction.RollbackAsync();

			TempData["ErrorMessage"] =
							"A registration cannot be cancelled at or after the event start time.";

			return RedirectToAction(nameof(Mine));
		}

		_context.Registrations.Remove(registration);

		await _context.SaveChangesAsync();
		await transaction.CommitAsync();

		TempData["SuccessMessage"] =
						"Your registration was cancelled successfully.";

		return RedirectToAction(nameof(Mine));
	}
}

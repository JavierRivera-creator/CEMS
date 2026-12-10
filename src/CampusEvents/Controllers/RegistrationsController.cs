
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

		var registration = await _context.Registrations
				.Include(item => item.Event)
				.SingleOrDefaultAsync(item =>
						item.Id == id &&
						item.UserId == userId);

		if (registration is null)
		{
			return NotFound();
		}

		var now = _timeProvider.GetLocalNow().DateTime;

		if (registration.Event.StartDateTime <= now)
		{
			TempData["ErrorMessage"] =
					"A registration cannot be cancelled at or after the event start time.";

			return RedirectToAction(nameof(Mine));
		}

		_context.Registrations.Remove(registration);
		await _context.SaveChangesAsync();

		TempData["SuccessMessage"] =
				"Your registration was cancelled successfully.";

		return RedirectToAction(nameof(Mine));
	}
}

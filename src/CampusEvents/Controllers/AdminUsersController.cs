
using CampusEvents.Models;
using CampusEvents.Security;
using CampusEvents.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CampusEvents.Controllers;

[Authorize(Roles = RoleNames.Administrator)]
public class AdminUsersController : Controller
{
	private readonly UserManager<ApplicationUser> _userManager;

	public AdminUsersController(
			UserManager<ApplicationUser> userManager)
	{
		_userManager = userManager;
	}

	[HttpGet]
	public async Task<IActionResult> Index()
	{
		var users = await _userManager.Users
				.AsNoTracking()
				.OrderBy(user => user.Email)
				.ToListAsync();

		var organizers = await _userManager
				.GetUsersInRoleAsync(RoleNames.Organizer);

		var organizerIds = organizers
				.Select(user => user.Id)
				.ToHashSet();

		var viewModels = users
				.Select(user => new AdminUserViewModel
				{
					Id = user.Id,
					DisplayName = user.DisplayName,
					Email = user.Email ?? string.Empty,
					IsOrganizer = organizerIds.Contains(user.Id)
				})
				.ToList();

		return View(viewModels);
	}

	[HttpPost]
	[ValidateAntiForgeryToken]
	public async Task<IActionResult> GrantOrganizer(string id)
	{
		if (string.IsNullOrWhiteSpace(id))
		{
			return NotFound();
		}

		var user = await _userManager.FindByIdAsync(id);

		if (user is null)
		{
			return NotFound();
		}

		if (await _userManager.IsInRoleAsync(user, RoleNames.Organizer))
		{
			TempData["ErrorMessage"] =
					"This account already has the Organizer role.";

			return RedirectToAction(nameof(Index));
		}

		var result = await _userManager.AddToRoleAsync(
				user,
				RoleNames.Organizer);

		if (!result.Succeeded)
		{
			TempData["ErrorMessage"] =
					"The Organizer role could not be granted.";

			return RedirectToAction(nameof(Index));
		}

		TempData["SuccessMessage"] =
				"The Organizer role was granted. The affected user must sign out and sign in again to refresh their access.";

		return RedirectToAction(nameof(Index));
	}

	[HttpPost]
	[ValidateAntiForgeryToken]
	public async Task<IActionResult> RemoveOrganizer(string id)
	{
		if (string.IsNullOrWhiteSpace(id))
		{
			return NotFound();
		}

		var user = await _userManager.FindByIdAsync(id);

		if (user is null)
		{
			return NotFound();
		}

		if (!await _userManager.IsInRoleAsync(user, RoleNames.Organizer))
		{
			TempData["ErrorMessage"] =
					"This account does not have the Organizer role.";

			return RedirectToAction(nameof(Index));
		}

		var result = await _userManager.RemoveFromRoleAsync(
				user,
				RoleNames.Organizer);

		if (!result.Succeeded)
		{
			TempData["ErrorMessage"] =
					"The Organizer role could not be removed.";

			return RedirectToAction(nameof(Index));
		}

		TempData["SuccessMessage"] =
				"The Organizer role was removed. The affected user must sign out and sign in again to refresh their access.";

		return RedirectToAction(nameof(Index));
	}
}

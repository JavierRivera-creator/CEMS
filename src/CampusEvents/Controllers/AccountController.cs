
using CampusEvents.Models;
using CampusEvents.Security;
using CampusEvents.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace CampusEvents.Controllers;

public class AccountController : Controller
{
	private readonly UserManager<ApplicationUser> _userManager;
	private readonly SignInManager<ApplicationUser> _signInManager;

	public AccountController(
			UserManager<ApplicationUser> userManager,
			SignInManager<ApplicationUser> signInManager)
	{
		_userManager = userManager;
		_signInManager = signInManager;
	}

	[AllowAnonymous]
	[HttpGet]
	public IActionResult Register(string? returnUrl = null)
	{
		ViewData["ReturnUrl"] = GetSafeReturnUrl(returnUrl);
		return View();
	}

	[AllowAnonymous]
	[HttpPost]
	[ValidateAntiForgeryToken]
	public async Task<IActionResult> Register(
			RegisterViewModel model,
			string? returnUrl = null)
	{
		ViewData["ReturnUrl"] = GetSafeReturnUrl(returnUrl);

		if (!ModelState.IsValid)
			return View(model);

		var user = new ApplicationUser
		{
			UserName = model.Email.Trim(),
			Email = model.Email.Trim(),
			DisplayName = model.DisplayName.Trim()
		};

		var result = await _userManager.CreateAsync(user, model.Password);

		if (result.Succeeded)
		{
			var roleResult = await _userManager.AddToRoleAsync(
					user,
					RoleNames.Participant);

			if (!roleResult.Succeeded)
			{
				await _userManager.DeleteAsync(user);

				ModelState.AddModelError(
						string.Empty,
						"The account could not be assigned the Participant role. Please try again.");

				return View(model);
			}

			await _signInManager.SignInAsync(user, isPersistent: false);

			return LocalRedirect(GetSafeReturnUrl(returnUrl));
		}

		foreach (var error in result.Errors)
		{
			ModelState.AddModelError(
					string.Empty,
					error.Code == "DuplicateUserName" ||
					error.Code == "DuplicateEmail"
							? "An account with this email already exists."
							: error.Description);
		}

		return View(model);
	}

	[AllowAnonymous]
	[HttpGet]
	public IActionResult Login(string? returnUrl = null)
	{
		ViewData["ReturnUrl"] = GetSafeReturnUrl(returnUrl);
		return View();
	}

	[AllowAnonymous]
	[HttpPost]
	[ValidateAntiForgeryToken]
	public async Task<IActionResult> Login(
			LoginViewModel model,
			string? returnUrl = null)
	{
		ViewData["ReturnUrl"] = GetSafeReturnUrl(returnUrl);

		if (!ModelState.IsValid)
			return View(model);

		var user = await _userManager.FindByEmailAsync(model.Email.Trim());

		if (user is null || string.IsNullOrWhiteSpace(user.UserName))
		{
			ModelState.AddModelError(
					string.Empty,
					"Invalid login attempt.");

			return View(model);
		}

		var result = await _signInManager.PasswordSignInAsync(
				user.UserName,
				model.Password,
				model.RememberMe,
				lockoutOnFailure: true);

		if (result.Succeeded)
			return LocalRedirect(GetSafeReturnUrl(returnUrl));

		if (result.IsLockedOut)
		{
			ModelState.AddModelError(
					string.Empty,
					"This account is temporarily locked. Please try again later.");

			return View(model);
		}

		ModelState.AddModelError(
				string.Empty,
				"Invalid login attempt.");

		return View(model);
	}

	[Authorize]
	[HttpPost]
	[ValidateAntiForgeryToken]
	public async Task<IActionResult> Logout()
	{
		await _signInManager.SignOutAsync();
		return RedirectToAction("Index", "Events");
	}

	[AllowAnonymous]
	[HttpGet]
	public IActionResult AccessDenied()
	{
		return View();
	}

	private string GetSafeReturnUrl(string? returnUrl)
	{
		return !string.IsNullOrWhiteSpace(returnUrl) &&
					 Url.IsLocalUrl(returnUrl)
				? returnUrl
				: Url.Content("~/Events");
	}
}

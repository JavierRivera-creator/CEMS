
using CampusEvents.Models;
using CampusEvents.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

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

	[HttpGet]
	[AllowAnonymous]
	public IActionResult Register()
	{
		return View();
	}

	[HttpPost]
	[AllowAnonymous]
	[EnableRateLimiting("account-post")]
	[ValidateAntiForgeryToken]
	public async Task<IActionResult> Register(RegisterViewModel model)
	{
		if (!ModelState.IsValid)
		{
			return View(model);
		}

		var existingUser =
				await _userManager.FindByEmailAsync(model.Email);

		if (existingUser is not null)
		{
			ModelState.AddModelError(
					string.Empty,
					"An account with this email already exists.");

			return View(model);
		}

		var user = new ApplicationUser
		{
			UserName = model.Email,
			Email = model.Email,
			DisplayName = model.DisplayName
		};

		var result = await _userManager.CreateAsync(
				user,
				model.Password);

		if (result.Succeeded)
		{
			var roleResult = await _userManager.AddToRoleAsync(
					user,
					"Participant");

			if (!roleResult.Succeeded)
			{
				foreach (var error in roleResult.Errors)
				{
					ModelState.AddModelError(
							string.Empty,
							error.Description);
				}

				await _userManager.DeleteAsync(user);

				return View(model);
			}

			await _signInManager.SignInAsync(
					user,
					isPersistent: false);

			return RedirectToAction("Index", "Events");
		}

		foreach (var error in result.Errors)
		{
			ModelState.AddModelError(
					string.Empty,
					error.Description);
		}

		return View(model);
	}

	[HttpGet]
	[AllowAnonymous]
	public IActionResult Login()
	{
		return View();
	}

	[HttpPost]
	[AllowAnonymous]
	[EnableRateLimiting("account-post")]
	[ValidateAntiForgeryToken]
	public async Task<IActionResult> Login(LoginViewModel model)
	{
		if (!ModelState.IsValid)
		{
			return View(model);
		}

		var result = await _signInManager.PasswordSignInAsync(
				model.Email,
				model.Password,
				isPersistent: false,
				lockoutOnFailure: true);

		if (result.Succeeded)
		{
			return RedirectToAction("Index", "Events");
		}

		ModelState.AddModelError(
				string.Empty,
				"Invalid login attempt.");

		return View(model);
	}

	[HttpPost]
	[Authorize]
	[ValidateAntiForgeryToken]
	public async Task<IActionResult> Logout()
	{
		await _signInManager.SignOutAsync();

		return RedirectToAction("Index", "Events");
	}

	[HttpGet]
	[AllowAnonymous]
	public IActionResult AccessDenied()
	{
		return View();
	}
}

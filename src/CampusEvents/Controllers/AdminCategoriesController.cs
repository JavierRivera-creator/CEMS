
using CampusEvents.Data;
using CampusEvents.Models;
using CampusEvents.Security;
using CampusEvents.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace CampusEvents.Controllers;

[Authorize(Roles = RoleNames.Administrator)]
public class AdminCategoriesController : Controller
{
	private const string CategoryNameIndex = "IX_Categories_Name";
	private const string EventCategoryForeignKey =
			"FK_Events_Categories_CategoryId";

	private readonly ApplicationDbContext _context;

	public AdminCategoriesController(ApplicationDbContext context)
	{
		_context = context;
	}

	[HttpGet]
	public async Task<IActionResult> Index()
	{
		var categories = await _context.Categories
				.AsNoTracking()
				.OrderBy(category => category.Name)
				.ToListAsync();

		return View(categories);
	}

	[HttpGet]
	public IActionResult Create()
	{
		return View(new CategoryInputModel());
	}

	[HttpPost]
	[ValidateAntiForgeryToken]
	public async Task<IActionResult> Create(CategoryInputModel model)
	{
		model.Name = model.Name?.Trim() ?? string.Empty;

		await ValidateUniqueNameAsync(model.Name);

		if (!ModelState.IsValid)
		{
			return View(model);
		}

		var category = new Category
		{
			Name = model.Name
		};

		_context.Categories.Add(category);

		try
		{
			await _context.SaveChangesAsync();
		}
		catch (DbUpdateException exception)
				when (IsUniqueCategoryNameViolation(exception))
		{
			_context.Entry(category).State = EntityState.Detached;

			ModelState.AddModelError(
					nameof(model.Name),
					"A Category with this name already exists.");

			return View(model);
		}

		TempData["SuccessMessage"] =
				"The Category was created successfully.";

		return RedirectToAction(nameof(Index));
	}

	[HttpGet]
	public async Task<IActionResult> Edit(int id)
	{
		var category = await _context.Categories
				.AsNoTracking()
				.SingleOrDefaultAsync(item => item.Id == id);

		if (category is null)
		{
			return NotFound();
		}

		return View(new CategoryInputModel
		{
			Name = category.Name
		});
	}

	[HttpPost]
	[ValidateAntiForgeryToken]
	public async Task<IActionResult> Edit(
			int id,
			CategoryInputModel model)
	{
		var category = await _context.Categories
				.SingleOrDefaultAsync(item => item.Id == id);

		if (category is null)
		{
			return NotFound();
		}

		model.Name = model.Name?.Trim() ?? string.Empty;

		await ValidateUniqueNameAsync(model.Name, id);

		if (!ModelState.IsValid)
		{
			return View(model);
		}

		category.Name = model.Name;

		try
		{
			await _context.SaveChangesAsync();
		}
		catch (DbUpdateException exception)
				when (IsUniqueCategoryNameViolation(exception))
		{
			_context.Entry(category).State = EntityState.Detached;

			ModelState.AddModelError(
					nameof(model.Name),
					"A Category with this name already exists.");

			return View(model);
		}

		TempData["SuccessMessage"] =
				"The Category was updated successfully.";

		return RedirectToAction(nameof(Index));
	}

	[HttpGet]
	public async Task<IActionResult> Delete(int id)
	{
		var model = await _context.Categories
				.AsNoTracking()
				.Where(category => category.Id == id)
				.Select(category => new CategoryDeleteViewModel
				{
					Id = category.Id,
					Name = category.Name,
					IsInUse = category.Events.Any()
				})
				.SingleOrDefaultAsync();

		if (model is null)
		{
			return NotFound();
		}

		return View(model);
	}

	[HttpPost]
	[ValidateAntiForgeryToken]
	public async Task<IActionResult> DeleteConfirmed(int id)
	{
		var category = await _context.Categories
				.SingleOrDefaultAsync(item => item.Id == id);

		if (category is null)
		{
			return NotFound();
		}

		var isInUse = await _context.Events
				.AnyAsync(eventItem => eventItem.CategoryId == id);

		if (isInUse)
		{
			TempData["ErrorMessage"] =
					"This Category is in use and cannot be deleted.";

			return RedirectToAction(nameof(Index));
		}

		_context.Categories.Remove(category);

		try
		{
			await _context.SaveChangesAsync();
		}
		catch (DbUpdateException exception)
				when (IsEventCategoryReferenceViolation(exception))
		{
			_context.Entry(category).State = EntityState.Detached;

			TempData["ErrorMessage"] =
					"This Category is in use and cannot be deleted.";

			return RedirectToAction(nameof(Index));
		}

		TempData["SuccessMessage"] =
				"The Category was deleted successfully.";

		return RedirectToAction(nameof(Index));
	}

	private async Task ValidateUniqueNameAsync(
			string candidateName,
			int? excludedCategoryId = null)
	{
		if (string.IsNullOrWhiteSpace(candidateName))
		{
			return;
		}

		var query = _context.Categories
				.AsNoTracking()
				.Where(category =>
						EF.Functions.Collate(
								category.Name,
								ApplicationDbContext.CategoryNameCollation) ==
						candidateName);

		if (excludedCategoryId.HasValue)
		{
			query = query.Where(category =>
					category.Id != excludedCategoryId.Value);
		}

		if (await query.AnyAsync())
		{
			ModelState.AddModelError(
					nameof(CategoryInputModel.Name),
					"A Category with this name already exists.");
		}
	}

	private static bool IsUniqueCategoryNameViolation(
			DbUpdateException exception)
	{
		return exception.InnerException is SqlException sqlException &&
				(sqlException.Number == 2601 ||
				 sqlException.Number == 2627) &&
				sqlException.Message.Contains(
						CategoryNameIndex,
						StringComparison.OrdinalIgnoreCase);
	}

	private static bool IsEventCategoryReferenceViolation(
			DbUpdateException exception)
	{
		return exception.InnerException is SqlException sqlException &&
				sqlException.Number == 547 &&
				sqlException.Message.Contains(
						EventCategoryForeignKey,
						StringComparison.OrdinalIgnoreCase);
	}
}

using System.ComponentModel.DataAnnotations;

namespace CampusEvents.ViewModels;

public class CategoryInputModel
{
	[Required(ErrorMessage = "Category name is required.")]
	[StringLength(
			100,
			ErrorMessage = "Category name cannot exceed 100 characters.")]
	[Display(Name = "Category name")]
	public string Name { get; set; } = string.Empty;
}
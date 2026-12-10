namespace CampusEvents.ViewModels;

public class CategoryDeleteViewModel
{
	public int Id { get; init; }

	public string Name { get; init; } = string.Empty;

	public bool IsInUse { get; init; }
}
namespace CampusEvents.ViewModels;

public class AdminUserViewModel
{
	public string Id { get; init; } = string.Empty;

	public string DisplayName { get; init; } = string.Empty;

	public string Email { get; init; } = string.Empty;

	public bool IsOrganizer { get; init; }
}
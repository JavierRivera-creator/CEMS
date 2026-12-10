using CampusEvents.Models;

namespace CampusEvents.ViewModels;

public class AdminEventsViewModel
{
	public IReadOnlyList<Event> Events { get; init; } =
			Array.Empty<Event>();

	public int TotalCount { get; init; }

	public int CurrentPage { get; init; } = 1;

	public int PageSize { get; init; } = 10;

	public int TotalPages { get; init; }

	public IReadOnlyList<int> PageSizeOptions { get; init; } =
			new[] { 10, 25, 50 };
}
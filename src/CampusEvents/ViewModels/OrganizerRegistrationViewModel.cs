namespace CampusEvents.ViewModels;

public class OrganizerRegistrationViewModel
{
	public int EventId { get; init; }

	public string EventTitle { get; init; } = string.Empty;

	public int Capacity { get; init; }

	public int CurrentRegistrationCount { get; init; }

	public int RemainingCapacity { get; init; }

	public IReadOnlyList<OrganizerRegistrationParticipantViewModel>
			Participants
	{ get; init; } =
					Array.Empty<OrganizerRegistrationParticipantViewModel>();
}

public class OrganizerRegistrationParticipantViewModel
{
	public string DisplayName { get; init; } = string.Empty;

	public string Email { get; init; } = string.Empty;

	public DateTime RegisteredAt { get; init; }
}
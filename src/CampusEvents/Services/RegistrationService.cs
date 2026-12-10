
using CampusEvents.Data;
using CampusEvents.Models;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace CampusEvents.Services;

public class RegistrationService
{
	private readonly ApplicationDbContext _context;
	private readonly TimeProvider _timeProvider;

	public RegistrationService(
			ApplicationDbContext context,
			TimeProvider timeProvider)
	{
		_context = context;
		_timeProvider = timeProvider;
	}

	public async Task<RegistrationResult> RegisterAsync(
			int eventId,
			string userId)
	{
		await using var transaction =
				await _context.Database.BeginTransactionAsync();

		var eventItem = await _context.Events
				.FromSqlInterpolated(
						$"SELECT * FROM [Events] WITH (UPDLOCK, HOLDLOCK) WHERE [Id] = {eventId}")
				.SingleOrDefaultAsync();

		if (eventItem is null)
		{
			await transaction.RollbackAsync();
			return RegistrationResult.EventNotFound;
		}

		var now = _timeProvider.GetLocalNow().DateTime;

		if (eventItem.Status != EventStatus.Published ||
				eventItem.StartDateTime <= now)
		{
			await transaction.RollbackAsync();
			return RegistrationResult.Unavailable;
		}

		var alreadyRegistered = await _context.Registrations
				.AnyAsync(registration =>
						registration.EventId == eventId &&
						registration.UserId == userId);

		if (alreadyRegistered)
		{
			await transaction.RollbackAsync();
			return RegistrationResult.Duplicate;
		}

		var currentRegistrationCount = await _context.Registrations
				.CountAsync(registration =>
						registration.EventId == eventId);

		if (currentRegistrationCount >= eventItem.Capacity)
		{
			await transaction.RollbackAsync();
			return RegistrationResult.Full;
		}

		_context.Registrations.Add(new Registration
		{
			EventId = eventId,
			UserId = userId,
			CreatedAt = now
		});

		try
		{
			await _context.SaveChangesAsync();
		}
		catch (DbUpdateException exception)
				when (IsUniqueConstraintViolation(exception))
		{
			await transaction.RollbackAsync();
			return RegistrationResult.Duplicate;
		}

		await transaction.CommitAsync();

		return RegistrationResult.Success;
	}

	private static bool IsUniqueConstraintViolation(
			DbUpdateException exception)
	{
		var sqlException = exception.InnerException as SqlException;

		return sqlException is not null &&
				(sqlException.Number == 2601 ||
				 sqlException.Number == 2627);
	}
}

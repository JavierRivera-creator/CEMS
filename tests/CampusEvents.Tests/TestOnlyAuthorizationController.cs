
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CampusEvents.Tests;

[Route("test/authorization")]
public sealed class TestOnlyAuthorizationController : Controller
{
	[HttpGet("organizer")]
	[Authorize(Roles = "Organizer")]
	public IActionResult Organizer()
	{
		return Ok("Organizer access granted.");
	}

	[HttpGet("participant")]
	[Authorize(Roles = "Participant")]
	public IActionResult Participant()
	{
		return Ok("Participant access granted.");
	}
}

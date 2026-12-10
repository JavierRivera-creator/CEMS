
using CampusEvents.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CampusEvents.Controllers;

[Authorize(Roles = RoleNames.Participant)]
public class ParticipantController : Controller
{
	public IActionResult Index()
	{
		return View();
	}
}

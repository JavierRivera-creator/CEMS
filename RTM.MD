# Requirements Traceability Matrix (RTM)

**Project:** Campus Events Management System (CEMS)  
**SRS Version:** 1.4.0  
**Lesson:** 01 — SRS to MVC: First Vertical Slice  
**Status:** In Progress

## Traceability Matrix

| SRS Reference | Requirement / Description | Implementation Evidence | Status |
|---|---|---|---|
| SRS §3.1 | Public access to the application | Home page and shared MVC layout | PARTIAL |
| SRS §3.2 | Events browsing functionality | EventsController and Events/Index.cshtml with temporary event preview | PARTIAL |
| SRS §9.2 | MVC application structure and navigation | ASP.NET Core MVC, Razor Views, shared layout and navigation | IMPLEMENTED — UNVERIFIED |
| SRS §9.2 | Automated testing | EventsControllerTests.cs | IMPLEMENTED — VERIFIED |

## Lesson 01 Verification

| Verification | Expected Result | Actual Result | Status |
|---|---|---|---|
| `dotnet build` | Successful build | Build succeeded | PASS |
| `dotnet test` | All tests pass | 1 passed, 0 failed | PASS |
| Home page | Home page loads | Manually verified | PASS |
| Events page | Events page displays temporary event title | Manually verified | PASS |
| Privacy page | Privacy page loads | Manually verified | PASS |
| Shared navigation | Links navigate between pages | Manually verified | PASS |

## Notes

- The Events page currently uses temporary data.
- Database persistence and real event management have not been implemented.
- Requirements marked PARTIAL will be addressed in subsequent lessons.
- Verification results reflect the local development environment.

**Last Updated:** December 1, 2026
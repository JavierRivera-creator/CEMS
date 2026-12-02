# Requirements Traceability Matrix (RTM)

**Project:** Campus Events Management System (CEMS)  
**SRS Version:** 1.4.0  
**Lessons:** 01 and 02 — MVC Foundation and Public Event Catalog
**Status:** In Progress
**Last Updated:** December 1, 2026

## Traceability Matrix

| SRS Reference | Requirement / Description | Implementation Evidence | Status |
|---|---|---|---|
| SRS §3.1 | Public access to the application | Home page and shared MVC layout | IMPLEMENTED — VERIFIED |
| SRS §3.2 | Public event browsing | EventsController queries SQL Server through EF Core; Events/Index.cshtml displays published upcoming events | PARTIAL |
| SRS §3.2 | Public event details | EventsController Details action and Events/Details.cshtml | IMPLEMENTED — VERIFIED |
| SRS §3.2 | Public search, filtering and pagination | Not implemented yet | NOT IMPLEMENTED |
| SRS §9.2 | MVC application structure and navigation | ASP.NET Core MVC, Razor Views, shared layout and navigation | IMPLEMENTED — VERIFIED |
| SRS §9.2 | Relational database and persistence | ApplicationDbContext, SQL Server LocalDB and InitialCemsCatalog migration | IMPLEMENTED — VERIFIED |
| SRS §9.2 | Development sample data | DbInitializer with three categories, five events and one organizer | IMPLEMENTED — VERIFIED |
| SRS §9.2 | Automated testing | Initial temporary controller test removed; new database-backed tests pending | PARTIAL |
| SRS §9.2 | Database migrations | InitialCemsCatalog migration successfully applied | IMPLEMENTED — VERIFIED |

## Lesson 01 Verification

| Verification | Expected Result | Actual Result | Status |
|---|---|---|---|
| `dotnet build` | Successful build | Build succeeded | PASS |
| `dotnet test` | Initial controller test passes | 1 passed, 0 failed | PASS |
| Home page | Home page loads | Manually verified | PASS |
| Events page | Temporary event preview displays | Manually verified during Lesson 01 | PASS |
| Privacy page | Privacy page loads | Manually verified | PASS |
| Shared navigation | Links navigate between pages | Manually verified | PASS |

## Lesson 02 Verification

| Verification | Expected Result | Actual Result | Status |
|---|---|---|---|
| `dotnet build` | Successful build | Build succeeded after database and catalog implementation | PASS |
| Database migration | Tables created successfully | AspNetUsers, Categories and Events created | PASS |
| Development seeding | Three categories, five events and one organizer | All expected records found in SQL Server | PASS |
| Seed idempotency | Restarting the application does not duplicate records | Counts remained at 5 events, 3 categories and 1 user | PASS |
| Public event catalog | Only published upcoming events appear | Library Research Night and Career Networking Lunch displayed | PASS |
| Draft event visibility | Draft events excluded from public catalog | Welcome Mixer Planning Draft not displayed | PASS |
| Cancelled event visibility | Cancelled events excluded from public catalog | Outdoor Movie Night not displayed | PASS |
| Past event visibility | Past events excluded from public catalog | Alumni Panel Archive not displayed | PASS |
| Published event details | Published event details load | `/Events/Details/1` displayed event details | PASS |
| Draft event details | Non-published event returns HTTP 404 | `/Events/Details/3` displayed Event Not Found | PASS |
| Cancelled event details | Non-published event returns HTTP 404 | `/Events/Details/4` displayed Event Not Found | PASS |
| Invalid event details | Nonexistent event returns HTTP 404 | `/Events/Details/999` displayed Event Not Found | PASS |

## Outstanding Work

- Implement database-backed automated tests for the public catalog and event details.
- Implement public search, filtering and pagination.
- Complete remaining registration, authentication, organizer and administrator functionality.
- Verify authorization, validation, accessibility and security requirements.
- Complete deployment and final acceptance testing.

## Notes

- The current public catalog displays only events with Published status and a future StartDateTime.
- Event details are available only for Published events.
- The development seed data is idempotent and runs only in the Development environment.
- Event capacity currently represents configured capacity, not available seats.
- The public catalog query is not yet paginated; performance requirements related to bounded results remain incomplete.
- Automated testing for Lesson 02 remains pending. Manual verification results do not replace automated tests.
- Verification results reflect the local development environment.

**Last Updated:** December 1, 2026
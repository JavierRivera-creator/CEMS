# Requirements Traceability Matrix (RTM)

**Project:** Campus Events Management System (CEMS)
**SRS Version:** 1.4.0
**Lessons:** 01, 02, and 03
**Status:** In Progress
**Last Updated:** December 6, 2026

## Traceability Matrix

| SRS Reference | Requirement / Description | Implementation Evidence | Status |
|---|---|---|---|
| SRS 3.1 | Public access to the application | Home page and shared MVC layout | IMPLEMENTED - VERIFIED |
| SRS 3.2 | Public event browsing | EventsController queries SQL Server through EF Core; Events/Index.cshtml displays published upcoming events | IMPLEMENTED - VERIFIED |
| SRS 3.2 | Public event details | EventsController Details action and Events/Details.cshtml | IMPLEMENTED - VERIFIED |
| SRS 3.2 | Public search by title and location | Search query in EventsController.Index | IMPLEMENTED - VERIFIED |
| SRS 3.2 | Public category filtering | CategoryId filter in EventsController.Index | IMPLEMENTED - VERIFIED |
| SRS 3.2 | Public event pagination | EventSearchViewModel and deterministic Count, OrderBy, Skip, and Take operations | IMPLEMENTED - VERIFIED |
| SRS 3.2 | No-match feedback | Empty-results message in Events/Index.cshtml | IMPLEMENTED - VERIFIED |
| SRS 3.2 | Invalid page-size handling | HTTP 400 response and shared BadRequest view | IMPLEMENTED - VERIFIED |
| SRS 9.2 | MVC application structure and navigation | ASP.NET Core MVC, Razor Views, shared layout and navigation | IMPLEMENTED - VERIFIED |
| SRS 9.2 | Relational database and persistence | ApplicationDbContext, SQL Server LocalDB and InitialCemsCatalog migration | IMPLEMENTED - VERIFIED |
| SRS 9.2 | Development sample data | DbInitializer with three categories, five events and one organizer | IMPLEMENTED - VERIFIED |
| SRS 9.2 | Automated testing | xUnit controller tests and HTTP integration tests using WebApplicationFactory | IMPLEMENTED - VERIFIED |
| SRS 9.2 | Database migrations | InitialCemsCatalog migration successfully applied | IMPLEMENTED - VERIFIED |
| FR-ADM-003 / UC-008 | Administrator event pagination | Deferred to the Administrator workflow | NOT IMPLEMENTED |

## Lesson 01 - MVC Foundation

| Verification | Expected Result | Actual Result | Status |
|---|---|---|---|
| dotnet build | Successful build | Build succeeded | PASS |
| dotnet test | Initial controller test passes | 1 passed, 0 failed | PASS |
| Home page | Home page loads | Manually verified | PASS |
| Events page | Temporary event preview displays | Manually verified during Lesson 01 | PASS |
| Privacy page | Privacy page loads | Manually verified | PASS |
| Shared navigation | Links navigate between pages | Manually verified | PASS |

## Lesson 02 - Public Event Catalog

| Verification | Expected Result | Actual Result | Status |
|---|---|---|---|
| dotnet build | Successful build | Build succeeded | PASS |
| Database migration | Tables created successfully | AspNetUsers, Categories and Events created | PASS |
| Development seeding | Three categories, five events and one organizer | Expected records found in SQL Server | PASS |
| Seed idempotency | Restarting the application does not duplicate records | Counts remained at 5 events, 3 categories and 1 user | PASS |
| Public event catalog | Only published upcoming events appear | Library Research Night and Career Networking Lunch displayed | PASS |
| Draft event visibility | Draft events excluded from public catalog | Welcome Mixer Planning Draft not displayed | PASS |
| Cancelled event visibility | Cancelled events excluded from public catalog | Outdoor Movie Night not displayed | PASS |
| Past event visibility | Past events excluded from public catalog | Alumni Panel Archive not displayed | PASS |
| Published event details | Published event details load | Event details displayed | PASS |
| Draft event details | Non-published event returns HTTP 404 | Event Not Found displayed | PASS |
| Cancelled event details | Non-published event returns HTTP 404 | Event Not Found displayed | PASS |
| Invalid event details | Nonexistent event returns HTTP 404 | Event Not Found displayed | PASS |

## Lesson 03 - Search, Filtering, Pagination, and View-Specific Models

| Verification | Expected Result | Actual Result | Status |
|---|---|---|---|
| dotnet build | Successful build | Build succeeded | PASS |
| Automated test suite | All tests pass | 23 passed, 0 failed | PASS |
| Search by title | Matching events returned | Library search returned Library Research Night | PASS |
| Search by location | Matching events returned | Student Center search returned Career Networking Lunch | PASS |
| Category filtering | Only selected category events returned | Academic returned Library Research Night | PASS |
| Clear filters | Search and category filters reset | Both events displayed again | PASS |
| Published event details | Event information displayed | Title, status, category, location, dates, organizer and capacity displayed | PASS |
| Missing event | HTTP 404 and Event Not Found | Verified in browser | PASS |
| Non-published event details | HTTP 404 and Event Not Found | Verified in browser | PASS |
| Pagination page sizes | Only 10, 25 and 50 accepted | Covered by automated controller tests | PASS |
| Page normalization | Missing, invalid and out-of-range pages normalized | Covered by automated controller tests | PASS |
| Invalid page size | HTTP 400 returned | Covered by automated controller and HTTP tests | PASS |
| HTTP integration tests | Requests execute against isolated SQL Server database | WebApplicationFactory tests passed | PASS |
| No-match feedback | Clear message displayed when no events match | Covered by HTTP integration test | PASS |

## Outstanding Work

- Implement participant registration and cancellation workflows.
- Implement authentication and role-based authorization.
- Implement Organizer event management and registration visibility.
- Implement Administrator category, Organizer access, and event management workflows.
- Implement Administrator event pagination under FR-ADM-003 / UC-008.
- Verify remaining validation, accessibility, concurrency, and security requirements.
- Complete deployment and final acceptance testing.
- Resolve the FR-SRH-008 clarification concerning direct Details access to previously Published Cancelled Events.

## Notes

- The public catalog displays only events with Published status and a future StartDateTime.
- Event details are currently available only for Published events.
- FR-SRH-008 requires direct Details access to previously Published Cancelled Events. Historical publication-state support and clarification are needed before changing the current behavior.
- The development seed data is idempotent and runs only in the Development environment.
- Event capacity currently represents configured capacity, not available seats.
- Public pagination uses a default page size of 10 and supports 10, 25, and 50.
- Public catalog ordering is deterministic by StartDateTime and then Id.
- Automated integration tests use an isolated SQL Server test database.
- Verification results reflect the local development environment.

**Last Updated:** December 6, 2026

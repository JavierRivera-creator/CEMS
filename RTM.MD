# Requirements Traceability Matrix (RTM)

**Project:** Campus Events Management System (CEMS)
**SRS Version:** 1.4.0
**Lessons:** 01, 02, 03, 04, and 05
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
| FR-ACC-001 / FR-ACC-002 | User registration and authentication | ASP.NET Core Identity registration and login workflows | IMPLEMENTED - VERIFIED |
| FR-ACC-003 / FR-ACC-004 | Role-based authorization | Identity roles and authorization policies | IMPLEMENTED - VERIFIED |
| FR-ACC-005 / FR-ACC-006 | Protected Organizer access | Organizer role authorization and authenticated user checks | IMPLEMENTED - VERIFIED |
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

## Lesson 04 - Authentication, Identity, and Authorization

| Verification | Expected Result | Actual Result | Status |
|---|---|---|---|
| dotnet build | Successful build | Build succeeded | PASS |
| Automated test suite | All tests pass | 31 passed, 0 failed | PASS |
| Identity migration | Authentication tables and schema applied | AddIdentityAuthentication migration applied to the main development database | PASS |
| User registration | New account created and signed in | Verified through HTTP integration tests | PASS |
| Duplicate registration | Duplicate email rejected | Verified through HTTP integration tests | PASS |
| Login validation | Invalid credentials produce a generic error | Verified through HTTP integration tests | PASS |
| Safe return URL | External return URLs rejected | Verified through HTTP integration tests | PASS |
| Role authorization | Organizer access requires the Organizer role | Verified through HTTP integration tests | PASS |
| Participant authorization | Users without elevated roles cannot access Organizer-only endpoints | Verified through HTTP integration tests | PASS |
| Logout antiforgery | Logout POST requires a valid antiforgery token | Verified through HTTP integration tests | PASS |
| Manual browser verification | Authentication and authorization flows work in the browser | Four manual browser checks passed | PASS |

## Lesson 05 - Organizer Event Forms, Validation, and Ownership

| Verification | Expected Result | Actual Result | Status |
|---|---|---|---|
| dotnet build | Successful build | Build succeeded | PASS |
| Automated test suite | All tests pass | 42 passed, 0 failed | PASS |
| Organizer navigation | Organizer Events link appears only for Organizer users | Implemented; manual browser verification pending | IMPLEMENTED - UNVERIFIED |
| Organizer event management | Organizer sees only owned events across all statuses | Covered by HTTP integration tests | PASS |
| Create event authorization | Anonymous and non-Organizer users cannot access Organizer management | Covered by authorization and HTTP integration tests | PASS |
| Create event validation | Required fields, positive capacity, valid category and chronological dates enforced | Covered by automated HTTP integration tests | PASS |
| Create event ownership | Server assigns OrganizerId, Draft status and CreatedAt | Forged protected fields ignored in HTTP integration test | PASS |
| Invalid Create submission | Validation errors returned and no event inserted | Covered by automated HTTP integration tests | PASS |
| Antiforgery protection | Create POST rejects requests without a valid antiforgery token | Covered by automated HTTP integration tests | PASS |
| Edit eligibility | Only owned Draft events can be edited | Foreign-owned, Published and Cancelled events rejected by HTTP integration tests | PASS |
| Edit ownership protection | Changing the event identifier does not grant access to another Organizer's event | Covered by automated HTTP integration tests | PASS |
| Edit field allowlist | Only permitted fields change; owner, status and CreatedAt remain unchanged | Covered by automated HTTP integration tests | PASS |
| Invalid Edit submission | Invalid input does not modify the stored event | Covered by automated HTTP integration tests | PASS |
| Public catalog regression | Draft events remain excluded from the public catalog | Existing catalog HTTP tests pass in the complete suite | PASS |
| Manual form verification | Create, Edit, ownership, validation and browser behavior verified manually | Pending | NOT YET VERIFIED |
| Accessibility and responsive verification | Labels, validation feedback, keyboard navigation and narrow viewport behavior verified | Pending | NOT YET VERIFIED |

## Lesson 05 - Traceability Addendum

| SRS Reference | Requirement / Description | Implementation Evidence | Status |
|---|---|---|---|
| UC-005 / FR-EVT-001 | Organizer creates an event | Create GET/POST actions and EventInputModel | IMPLEMENTED - VERIFIED BY AUTOMATED TESTS |
| FR-EVT-002 / FR-EVT-003 | Required event fields and Draft creation | Data annotations, cross-field validation and server-assigned Draft status | IMPLEMENTED - VERIFIED BY AUTOMATED TESTS |
| FR-EVT-004 / BR-EVT-001 / BR-EVT-003 / BR-EVT-004 | Event input and relational validation | EventInputModel, category database validation and chronology checks | IMPLEMENTED - VERIFIED BY AUTOMATED TESTS |
| FR-EVT-005 / BR-AUT-002 | Organizer sees only their own events | Manage action filters by authenticated Organizer ID | IMPLEMENTED - VERIFIED BY AUTOMATED TESTS |
| FR-EVT-006 / BR-AUT-004 | Organizer edits only owned Draft events | Edit GET/POST reloads and checks persisted owner and status | IMPLEMENTED - VERIFIED BY AUTOMATED TESTS |
| NFR-SEC-001 / NFR-SEC-002 / NFR-SEC-003 | Role authorization, ownership enforcement and antiforgery | Authorize attributes, owner-scoped queries and antiforgery-protected POST actions | IMPLEMENTED - VERIFIED BY AUTOMATED TESTS |
| NFR-REL-001 / NFR-REL-002 | Rejected mutations do not persist partial changes | Invalid Create and Edit HTTP integration tests | IMPLEMENTED - VERIFIED BY AUTOMATED TESTS |
| NFR-USA-002 / NFR-ACC-001 / NFR-ACC-002 / NFR-ACC-003 / NFR-COM-002 | Usable and accessible Organizer forms | Razor labels, validation summaries, field messages and responsive CSS | IMPLEMENTED - MANUAL VERIFICATION PENDING |

## Updated Outstanding Work

- Implement participant event registration and cancellation workflows.
- Implement Organizer registration visibility.
- Implement Administrator category, Organizer access and event management workflows.
- Implement Administrator event pagination under FR-ADM-003 / UC-008.
- Complete manual verification of Lesson 05 Organizer forms, ownership, validation and accessibility.
- Verify remaining concurrency, security and acceptance requirements.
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
- Automated integration tests use isolated SQL Server test databases.
- Verification results reflect the local development environment.
- Lesson 05 automated tests have passed; manual browser and accessibility verification remains pending.
- The main development database was preserved during Lesson 05 implementation and testing.

**Last Updated:** December 6, 2026
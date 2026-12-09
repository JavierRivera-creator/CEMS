# Requirements Traceability Matrix (RTM)

**Project:** Campus Events Management System (CEMS)
**SRS Version:** 1.4.0
**Lessons:** 01, 02, 03, 04, 05, and 06
**Status:** In Progress
**Last Updated:** December 9, 2026

## Traceability Matrix

| SRS Reference | Requirement / Description | Implementation Evidence | Status |
|---|---|---|---|
| SRS 3.1 | Public access to the application | Home page and shared MVC layout | IMPLEMENTED - VERIFIED |
| SRS 3.2 | Public event browsing | EventsController queries SQL Server through EF Core; Events/Index.cshtml displays published upcoming events | IMPLEMENTED - VERIFIED |
| SRS 3.2 | Public event details | EventsController Details action and Events/Details.cshtml; Published and Cancelled events are accessible | IMPLEMENTED - VERIFIED |
| SRS 3.2 | Public search by title and location | Search query in EventsController.Index | IMPLEMENTED - VERIFIED |
| SRS 3.2 | Public category filtering | CategoryId filter in EventsController.Index | IMPLEMENTED - VERIFIED |
| SRS 3.2 | Public event pagination | EventSearchViewModel and deterministic Count, OrderBy, Skip, and Take operations | IMPLEMENTED - VERIFIED |
| SRS 3.2 | No-match feedback | Empty-results message in Events/Index.cshtml | IMPLEMENTED - VERIFIED |
| SRS 3.2 | Invalid page-size handling | HTTP 400 response and shared BadRequest view | IMPLEMENTED - VERIFIED |
| SRS 9.2 | MVC application structure and navigation | ASP.NET Core MVC, Razor Views, shared layout and navigation | IMPLEMENTED - VERIFIED |
| SRS 9.2 | Relational database and persistence | ApplicationDbContext, SQL Server LocalDB and migrations | IMPLEMENTED - VERIFIED |
| SRS 9.2 | Development sample data | DbInitializer with three categories, five events and one Organizer | IMPLEMENTED - VERIFIED |
| SRS 9.2 | Automated testing | xUnit controller tests and HTTP integration tests using WebApplicationFactory | IMPLEMENTED - VERIFIED |
| SRS 9.2 | Database migrations | InitialCemsCatalog and AddIdentityAuthentication migrations | IMPLEMENTED - VERIFIED |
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
| Development seeding | Three categories, five events and one Organizer | Expected records found in SQL Server | PASS |
| Seed idempotency | Restarting the application does not duplicate records | Counts remained at 5 events, 3 categories and 1 user | PASS |
| Public event catalog | Only Published upcoming events appear | Library Research Night and Career Networking Lunch displayed | PASS |
| Draft event visibility | Draft events excluded from public catalog | Welcome Mixer Planning Draft not displayed | PASS |
| Cancelled event visibility | Cancelled events excluded from public catalog | Outdoor Movie Night not displayed | PASS |
| Past event visibility | Past events excluded from public catalog | Alumni Panel Archive not displayed | PASS |
| Published event details | Published event details load | Event details displayed | PASS |
| Draft event details | Non-published event returns HTTP 404 | Event Not Found displayed | PASS |
| Cancelled event details | Non-published event returned HTTP 404 at this lesson stage | Historical Lesson 02 behavior; superseded by Lesson 06 | PASS - HISTORICAL |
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
| Non-published event details | HTTP 404 and Event Not Found | Verified at this lesson stage | PASS - HISTORICAL |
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
| Identity migration | Authentication tables and schema applied | AddIdentityAuthentication migration applied | PASS |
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
| Organizer navigation | Organizer Events link appears only for Organizer users | Implemented; manual browser verification pending at Lesson 05 completion | IMPLEMENTED - UNVERIFIED |
| Organizer event management | Organizer sees only owned events across all statuses | Covered by HTTP integration tests | PASS |
| Create event authorization | Anonymous and non-Organizer users cannot access Organizer management | Covered by authorization and HTTP integration tests | PASS |
| Create event validation | Required fields, positive capacity, valid category and chronological dates enforced | Covered by automated HTTP integration tests | PASS |
| Create event ownership | Server assigns OrganizerId, Draft status and CreatedAt | Forged protected fields ignored in HTTP integration test | PASS |
| Invalid Create submission | Validation errors returned and no event inserted | Covered by automated HTTP integration tests | PASS |
| Antiforgery protection | Create POST rejects requests without a valid antiforgery token | Covered by automated HTTP integration tests | PASS |
| Edit eligibility at Lesson 05 | Only owned Draft events could be edited | Verified by Lesson 05 automated tests; expanded in Lesson 06 | PASS - HISTORICAL |
| Edit ownership protection | Changing the event identifier does not grant access to another Organizer's event | Covered by automated HTTP integration tests | PASS |
| Edit field allowlist | Only permitted fields change; owner, status and CreatedAt remain unchanged | Covered by automated HTTP integration tests | PASS |
| Invalid Edit submission | Invalid input does not modify the stored event | Covered by automated HTTP integration tests | PASS |
| Public catalog regression | Draft events remain excluded from the public catalog | Existing catalog HTTP tests pass in the complete suite | PASS |
| Manual form verification | Create, Edit, ownership, validation and browser behavior verified manually | Full Lesson 05 manual verification remains pending | NOT YET VERIFIED |
| Accessibility and responsive verification | Labels, validation feedback, keyboard navigation and narrow viewport behavior verified | Pending | NOT YET VERIFIED |

## Lesson 05 - Traceability Addendum

| SRS Reference | Requirement / Description | Implementation Evidence | Status |
|---|---|---|---|
| UC-005 / FR-EVT-001 | Organizer creates an event | Create GET/POST actions and EventInputModel | IMPLEMENTED - VERIFIED BY AUTOMATED TESTS |
| FR-EVT-002 / FR-EVT-003 | Required event fields and Draft creation | Data annotations, cross-field validation and server-assigned Draft status | IMPLEMENTED - VERIFIED BY AUTOMATED TESTS |
| FR-EVT-004 / BR-EVT-001 / BR-EVT-003 / BR-EVT-004 | Event input and relational validation | EventInputModel, category database validation and chronology checks | IMPLEMENTED - VERIFIED BY AUTOMATED TESTS |
| FR-EVT-005 / BR-AUT-002 | Organizer sees only their own events | Manage action filters by authenticated Organizer ID | IMPLEMENTED - VERIFIED BY AUTOMATED TESTS |
| FR-EVT-006 / BR-AUT-004 | Organizer edits only owned Draft events | Lesson 05 Edit GET/POST checks persisted owner and status; Lesson 06 expands eligibility | IMPLEMENTED - VERIFIED BY AUTOMATED TESTS |
| NFR-SEC-001 / NFR-SEC-002 / NFR-SEC-003 | Role authorization, ownership enforcement and antiforgery | Authorize attributes, owner-scoped queries and antiforgery-protected POST actions | IMPLEMENTED - VERIFIED BY AUTOMATED TESTS |
| NFR-REL-001 / NFR-REL-002 | Rejected mutations do not persist partial changes | Invalid Create and Edit HTTP integration tests | IMPLEMENTED - VERIFIED BY AUTOMATED TESTS |
| NFR-USA-002 / NFR-ACC-001 / NFR-ACC-002 / NFR-ACC-003 / NFR-COM-002 | Usable and accessible Organizer forms | Razor labels, validation summaries, field messages and responsive CSS | IMPLEMENTED - MANUAL VERIFICATION PENDING |

## Lesson 06 - Event Lifecycle, Business Rules, and Protected Mutations

| Verification | Expected Result | Actual Result | Status |
|---|---|---|---|
| dotnet build | Successful solution build | Build succeeded after Lesson 06 implementation | PASS |
| Automated test suite | All tests pass | 65 passed, 0 failed, 0 skipped | PASS |
| Organizer Manage | Organizer sees owned events and their lifecycle states | Verified in browser | PASS |
| Publish Draft | Owned Draft with a future start time changes to Published | Verified in browser; success feedback displayed and state changed | PASS |
| Public discovery after Publish | Newly Published upcoming event appears in public catalog | Verified in browser | PASS |
| Published event Details | Published event details remain accessible | Verified in browser | PASS |
| Cancel Published | Owned Published event before its start changes to Cancelled | Verified in browser; success feedback displayed and state changed | PASS |
| Cancelled public visibility | Cancelled event is excluded from public catalog | Verified in browser | PASS |
| Cancelled event Details | Cancelled event remains accessible directly through Details | Verified in browser | PASS |
| Draft Edit | Owned Draft event can be edited | Verified in browser; updated title displayed | PASS |
| Published Edit | Owned Published event can be edited and retains Published status | Verified in browser; updated title displayed and status retained | PASS |
| Cancelled Edit | Cancelled event cannot be edited | Verified in browser; only Details was available | PASS |
| Delete confirmation GET | Opening Delete displays confirmation without deleting the event | Verified in browser | PASS |
| Delete Draft POST | Confirming deletion removes the owned Draft event | Verified in browser; event disappeared from Manage | PASS |
| Delete eligibility | Only owned Draft events can be deleted | Covered by automated HTTP integration tests | PASS |
| Publish and Cancel authorization | Organizer role, ownership and antiforgery enforced | Covered by automated HTTP integration tests | PASS |
| Delete authorization | Organizer role and antiforgery enforced | Covered by automated HTTP integration tests | PASS |
| Edit authorization | Organizer role, ownership and antiforgery enforced | Covered by automated HTTP integration tests | PASS |
| Rejected lifecycle operations | Ineligible, foreign-owned or invalid-state operations do not mutate stored events | Covered by automated HTTP integration tests | PASS |
| Cancelled Details regression | Cancelled event Details returns the event and its related display data | Covered by controller tests and manual browser verification | PASS |
| Delete registration restriction | Deletion must be prevented when current registrations exist | Registration entity and relationship are not implemented; cannot verify registration count | PARTIAL |
| Published capacity restriction | Published capacity must not be reduced below current registrations | Registration entity and relationship are not implemented; cannot verify current registration count | PARTIAL |

## Updated Outstanding Work

- Implement participant event registration and cancellation workflows.
- Introduce the Registration entity, database relationship and persistence workflow.
- Complete registration-aware deletion checks for Draft events.
- Complete registration-aware capacity validation when editing Published events.
- Implement Organizer registration visibility.
- Implement Administrator category, Organizer access and event management workflows.
- Implement Administrator event pagination under FR-ADM-003 / UC-008.
- Complete remaining manual verification of Lesson 05 Organizer forms, validation, ownership and accessibility.
- Complete accessibility and responsive verification, including keyboard navigation and narrow viewport behavior.
- Verify remaining concurrency, security and acceptance requirements.
- Complete deployment and final acceptance testing.

## Notes

- The public catalog displays only events with Published status and a future StartDateTime.
- Event details are available for Published and Cancelled events. Draft and missing events return HTTP 404.
- Cancelled events are retained in the database and excluded from the public catalog.
- The lifecycle workflow allows an owned Draft event to be published only when its start time is strictly in the future.
- The lifecycle workflow allows an owned Published event to be cancelled only before its start time. Cancelled events cannot be republished or edited.
- Draft and Published events can be edited by their owning Organizer. Cancelled events cannot be edited.
- Delete confirmation GET does not mutate data. Delete POST is restricted to an owned Draft event.
- Registration-aware deletion and Published capacity restrictions remain PARTIAL because the current data model has no Registration entity, DbSet or relationship.
- The development seed data is idempotent and runs only in the Development environment.
- The seeded Organizer account uses a development-only password configured through User Secrets. No password is hardcoded in source code.
- Event capacity currently represents configured capacity, not available seats.
- Public pagination uses a default page size of 10 and supports 10, 25, and 50.
- Public catalog ordering is deterministic by StartDateTime and then Id.
- Automated integration tests use isolated SQL Server test databases.
- Verification results reflect the local development environment.
- The main development database was preserved during Lesson 06 implementation and testing.
- No Lesson 06 database migration was required.
- Manual verification recorded in Lesson 06 covers Organizer management, Publish, public discovery, Details, Cancel, Cancelled visibility, Draft and Published editing, Cancelled edit restrictions, Delete confirmation and Draft deletion.
- Accessibility, responsive behavior and remaining acceptance checks still require verification.

**Last Updated:** December 9, 2026

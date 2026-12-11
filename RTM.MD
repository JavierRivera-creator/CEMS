# Requirements Traceability Matrix (RTM)

**Project:** Campus Events Management System (CEMS)
**SRS Version:** 1.4.0
**Lessons:** 01, 02, 03, 04, 05, 06, 07, 08, 09, and 10
**Status:** In Progress
**Last Updated:** December 11, 2026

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
| SRS 9.2 | Database migrations | InitialCemsCatalog, AddIdentityAuthentication, AddParticipantRegistrations and EnforceCategoryNameUniqueness migrations | IMPLEMENTED - VERIFIED |
| FR-ACC-001 / FR-ACC-002 | User registration and authentication | ASP.NET Core Identity registration and login workflows | IMPLEMENTED - VERIFIED |
| FR-ACC-003 / FR-ACC-004 | Role-based authorization | Identity roles and authorization policies | IMPLEMENTED - VERIFIED |
| FR-ACC-005 / FR-ACC-006 | Protected Organizer access | Organizer role authorization and authenticated user checks | IMPLEMENTED - VERIFIED |
| FR-ADM-001 / UC-006 | Organizer registration oversight | EventsController Registrations action and Registrations.cshtml | IMPLEMENTED - MANUALLY VERIFIED |
| FR-ADM-002 / UC-007 | Administrator Organizer role management | AdminUsersController and Organizer Access view | IMPLEMENTED - MANUALLY VERIFIED |
| FR-ADM-003 / UC-008 | Administrator event pagination | AdminController Events action, AdminEventsViewModel and paginated Razor view | IMPLEMENTED - MANUALLY VERIFIED |
| FR-ADM-004 / FR-EVT-010 | Administrator event cancellation | AdminController CancelEvent action with ownership preservation and time validation | IMPLEMENTED - MANUALLY VERIFIED |
| FR-ADM-005 / FR-ADM-006 | Administrator category management | AdminCategoriesController, category views and case-insensitive unique database index | IMPLEMENTED - MANUALLY VERIFIED |
| FR-ADM-007 / BR-CAT-002 | Prevent deletion of categories in use | Category usage checks and restrictive database relationship | IMPLEMENTED - MANUALLY VERIFIED |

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
| Organizer navigation | Organizer Events link appears only for Organizer users | Implemented; manual browser verification pending | IMPLEMENTED - UNVERIFIED |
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
| Delete registration restriction | Deletion must be prevented when current registrations exist | Implemented through registration-aware checks and covered by Lesson 07 HTTP tests | IMPLEMENTED - VERIFIED BY AUTOMATED TESTS |
| Published capacity restriction | Published capacity must not be reduced below current registrations | Implemented through registration-aware validation and covered by Lesson 07 HTTP tests | IMPLEMENTED - VERIFIED BY AUTOMATED TESTS |

## Lesson 07 - Participant Registration, Capacity, and Reliability

| Verification | Expected Result | Actual Result | Status |
|---|---|---|---|
| Solution build | All application and test projects compile | Build succeeded with the complete test suite | PASS |
| Automated test suite | All tests pass | 82 passed, 0 failed, 0 skipped | PASS |
| Registration migration | Registration table, foreign keys and indexes are defined | AddParticipantRegistrations migration generated and reviewed; isolated test databases use migrations | PASS |
| Registration persistence | Participant registration is stored with a durable ID and creation timestamp | Covered by RegistrationService and HTTP integration tests | PASS |
| Duplicate registration | A participant cannot register twice for the same event | Unique composite database index and automated tests | PASS |
| Registration eligibility | Draft, Cancelled and started events cannot be registered for | RegistrationService and HTTP integration tests | PASS |
| Capacity enforcement | Registration is rejected when the event is full | RegistrationService and competing-registration test | PASS |
| Concurrent last-seat registration | Concurrent requests cannot exceed event capacity | SQL Server locking and competing-registration test | PASS |
| Participant authorization | Registration workflows require the Participant role | RegistrationsController authorization and HTTP integration tests | PASS |
| Registration antiforgery | Registration POST requires a valid antiforgery token | Covered by HTTP integration tests | PASS |
| Participant registrations | Participant sees only their own registrations | Mine action and HTTP integration tests | PASS |
| Registration cancellation | Participant can cancel their own eligible registration | Covered by HTTP integration tests | PASS |
| Cancellation ownership | Participant cannot cancel another user's registration | Owner-scoped lookup and HTTP integration tests | PASS |
| Cancellation eligibility | Cancellation is rejected at or after the event start | Covered by HTTP integration tests | PASS |
| Registration capacity display | Event Details displays current registration count and remaining capacity | EventDetailsViewModel and Razor view implementation | IMPLEMENTED - MANUAL VERIFICATION PENDING |
| Draft deletion with registrations | Draft event deletion is rejected when registrations exist | Event row locking and registration guard; OrganizerRegistrationGuardHttpTests | PASS |
| Published capacity reduction | Capacity cannot be reduced below current registration count | Event row locking, registration count validation and HTTP integration test | PASS |
| Registration and capacity consistency | Registration and Published capacity edits coordinate through the Event row lock | SQL Server UPDLOCK and HOLDLOCK in registration and event mutation workflows | IMPLEMENTED - AUTOMATED GUARD TESTS |
| Rejected registration mutations | Rejected operations do not persist unintended registration changes | Covered by service and HTTP integration tests | PASS |
| Manual Participant workflow | Registration, duplicate rejection, cancellation and feedback verified in browser | Pending | NOT YET VERIFIED |
| Manual capacity verification | Full event, remaining capacity and registration count verified in browser | Pending | NOT YET VERIFIED |
| Organizer registration visibility | Organizer can view registrations for owned events | Implemented and manually verified in Lesson 08 | PASS |

## Lesson 08 - Administrator Management, Oversight, and Category Administration

| Verification | Expected Result | Actual Result | Status |
|---|---|---|---|
| Solution build | Application and test projects compile | Build succeeded | PASS |
| Automated regression suite | All existing automated tests pass | 82 passed, 0 failed, 0 skipped | PASS |
| Administrator navigation | Administration, All Events, Organizer Access and Categories links appear for Administrator | All four pages opened successfully | PASS |
| Administrator authorization | Administrative pages require Administrator role | Verified through authenticated Administrator session | PASS |
| Event oversight | Administrator can view events across Organizers and lifecycle statuses | Verified in All Events | PASS |
| Administrator pagination | Event listing supports page navigation and page sizes 10, 25 and 50 | Manually verified | PASS |
| Administrator cancellation | Eligible future Published events can be cancelled | Verified in browser | PASS |
| Cancellation ownership | Event retains its original Organizer after administrative cancellation | Verified in browser | PASS |
| Organizer role grant | Administrator can grant Organizer role to another account | Verified in browser | PASS |
| Organizer role removal | Administrator can remove Organizer role | Verified in browser | PASS |
| Category creation | Administrator can create a category | Verified in browser | PASS |
| Category editing | Administrator can edit a category | Verified in browser | PASS |
| Category uniqueness | Case-insensitive duplicate category names are rejected | Verified in browser | PASS |
| Category deletion protection | Categories referenced by events cannot be deleted | Verified in browser | PASS |
| Unused category deletion | Categories without associated events can be deleted | Verified in browser | PASS |
| Organizer registration oversight | Organizer can view registrations for owned events | Verified in browser | PASS |
| Foreign event registration access | Organizer cannot view another Organizer's registrations without the required additional role | Verified in browser | PASS |
| Administrator-only registration access | Administrator without Organizer role cannot access the registration-detail endpoint | Verified in browser | PASS |
| Dual-role registration access | User with both Administrator and Organizer roles can view registrations for another Organizer's event | Verified in browser | PASS |

## Lesson 08 - Traceability Addendum

| SRS Reference | Requirement / Description | Implementation Evidence | Status |
|---|---|---|---|
| UC-006 / FR-REG-009 / FR-REG-010 | Organizer registration oversight | OrganizerRegistrationViewModel, EventsController Registrations action and Registrations.cshtml | IMPLEMENTED - MANUALLY VERIFIED |
| FR-ADM-001 / BR-AUT-003 / BR-AUT-004 | Administrator access to management workflows | Administrator role authorization and administrative navigation | IMPLEMENTED - MANUALLY VERIFIED |
| FR-ADM-002 / UC-007 | Grant and revoke Organizer access | AdminUsersController role-management actions | IMPLEMENTED - MANUALLY VERIFIED |
| FR-ADM-003 / UC-008 | Administrator event oversight and pagination | AdminController Events action, AdminEventsViewModel and Events view | IMPLEMENTED - MANUALLY VERIFIED |
| FR-ADM-004 / FR-EVT-010 | Administrator cancellation of eligible events | CancelEvent action, TimeProvider validation and preserved Organizer ownership | IMPLEMENTED - MANUALLY VERIFIED |
| FR-ADM-005 / FR-ADM-006 / BR-CAT-001 | Category creation, editing and uniqueness | AdminCategoriesController, CategoryInputModel and unique case-insensitive database index | IMPLEMENTED - MANUALLY VERIFIED |
| FR-ADM-007 / BR-CAT-002 | Prevent deletion of categories referenced by events | Category usage validation and restrictive foreign key | IMPLEMENTED - MANUALLY VERIFIED |
| FR-ACC-006 / AC-006 / AC-007 | Role-based and owner-scoped registration access | Organizer and dual-role authorization checks | IMPLEMENTED - MANUALLY VERIFIED |
| AC-005 / AC-009 / AC-010 | Build, automated regression and administrative workflow verification | Successful build, 82 passing automated tests and manual browser checks | IMPLEMENTED - VERIFIED |

## Updated Outstanding Work

- Complete remaining manual verification of Lesson 05 Organizer forms, validation, ownership and accessibility.
- Complete manual browser verification of Lesson 07 Participant registration, cancellation and capacity display.
- Complete accessibility and responsive verification, including keyboard navigation and narrow viewport behavior.
- Complete remaining concurrency, security and acceptance requirements.
- Complete Lesson 09 application hardening, security review and CI workflows.
- Complete Lesson 10 deployment, production verification and final acceptance testing.

## Notes

- The public catalog displays only events with Published status and a future StartDateTime.
- Event details are available for Published and Cancelled events. Draft and missing events return HTTP 404.
- Cancelled events are retained in the database and excluded from the public catalog.
- The lifecycle workflow allows an owned Draft event to be published only when its start time is strictly in the future.
- The lifecycle workflow allows an owned Published event to be cancelled only before its start time. Cancelled events cannot be republished or edited.
- Draft and Published events can be edited by their owning Organizer. Cancelled events cannot be edited.
- Delete confirmation GET does not mutate data. Delete POST is restricted to an owned Draft event.
- Draft deletion is rejected when registrations exist.
- Published event capacity cannot be reduced below the current registration count.
- Registration capacity is derived from persisted Registration records; no separate stored registration counter is used.
- Registration creation uses SQL Server locking to protect capacity against competing requests.
- Participant registration and cancellation operations use server-side authorization and antiforgery protection.
- The development seed data is idempotent and runs only in the Development environment.
- The seeded Organizer account uses a development-only password configured through User Secrets. No password is hardcoded in source code.
- Event capacity represents configured capacity; available seats are calculated from current registrations.
- Public pagination uses a default page size of 10 and supports 10, 25, and 50.
- Public catalog ordering is deterministic by StartDateTime and then Id.
- Automated integration tests use isolated SQL Server test databases.
- Verification results reflect the local development environment.
- The main development database was preserved during Lesson 06 and Lesson 07 automated testing. The Administrator role was assigned to the designated test account during Lesson 08 verification.
- The EnforceCategoryNameUniqueness migration was generated and reviewed. Its application to the main development database must be confirmed separately.
- Manual verification recorded in Lesson 06 covers Organizer management, Publish, public discovery, Details, Cancel, Cancelled visibility, Draft and Published editing, Cancelled edit restrictions, Delete confirmation and Draft deletion.
- Lesson 08 manual verification covers administrative navigation, event oversight, pagination, cancellation, Organizer role management, category management and registration access rules.
- Accessibility, responsive behavior and remaining acceptance checks still require verification.

## Lesson 09 - Hardening, Regression Testing, and Release Engineering

| Verification | Expected Result | Actual Result | Status |
|---|---|---|---|
| Solution build | Application and test projects compile | Build succeeded | PASS |
| Automated regression suite | All existing automated tests pass | 82 passed, 0 failed, 0 skipped | PASS |
| Generic error handling | Production errors display a generic error page without exposing exception details | HomeController.Error and shared Error view implemented | IMPLEMENTED - AUTOMATED VERIFICATION PENDING |
| HTTP Strict Transport Security | HSTS enabled outside Development | Configured in Program.cs | IMPLEMENTED |
| Account POST rate limiting | Login and Register POST requests limited to 5 requests per minute per path and remote IP | Named fixed-window policy account-post configured; queue disabled and HTTP 429 response configured | IMPLEMENTED - AUTOMATED VERIFICATION PENDING |
| Identity lockout | Five failed login attempts trigger a 15-minute lockout | Existing Identity lockout configuration preserved; lockoutOnFailure enabled | IMPLEMENTED |
| HTTP logging | Only method, path, status code and duration are logged | HttpLogging allowlist configured; headers, query strings, cookies and bodies excluded | IMPLEMENTED |
| Logging operations policy | Production sink, access permissions and retention period documented with assigned owners | Decisions remain pending | NOT VERIFIED |
| Authorization and ownership | Existing role and Organizer ownership rules remain enforced | Existing authorization rules retained; regression suite passed | PASS - REGRESSION |
| Antiforgery protection | State-changing forms require antiforgery validation | Existing protected POST workflows retained | PASS - REGRESSION |
| Event write coordination | Concurrent event and registration mutations coordinate through SQL Server row locks | EventWriteLock uses UPDLOCK and HOLDLOCK; registration and lifecycle mutation workflows use transactions | IMPLEMENTED - DEDICATED STRESS TEST PENDING |
| Production readiness documentation | Production configuration, database principals, secrets and Data Protection custody documented | Production-Readiness.md created; deployment-specific decisions remain pending | DOCUMENTED - NOT APPROVED |
| Operations procedure | Release, database changes, rollback and handoff procedures documented | Operations-SOP.md created | DOCUMENTED |
| Incident response | Recovery and security incident procedures documented | Recovery-and-Incident-Response.md created | DOCUMENTED |
| Dependency and secret review | Dependencies and tracked files reviewed for vulnerabilities and exposed secrets | Final audit evidence pending | NOT VERIFIED |
| Accessibility and responsive verification | Keyboard navigation, accessibility and narrow viewport behavior verified | Manual verification pending | NOT VERIFIED |
| Browser compatibility | Application verified in at least two major desktop browsers | Manual verification pending | NOT VERIFIED |
| Performance verification | Representative workload tested with up to 500 Events and 2,000 current Registrations | Performance measurements pending | NOT VERIFIED |
| CI and Release artifact | CI checks, Release build artifact and checksum produced | Release pipeline and artifact evidence pending | NOT VERIFIED |
| Production deployment | Production deployment and live acceptance completed | Deferred to Lesson 10 | NOT APPLICABLE - DEFERRED |

## Lesson 09 - Traceability Addendum

| SRS Reference | Requirement / Description | Implementation Evidence | Status |
|---|---|---|---|
| NFR-SEC | Generic error handling and protection of internal exception details | HomeController.Error and shared Error view | IMPLEMENTED |
| NFR-SEC | Bounded protection against repeated account POST requests | Named account-post fixed-window rate limiter and AccountController attributes | IMPLEMENTED |
| NFR-SEC | Authentication lockout | ASP.NET Core Identity lockout configuration and lockoutOnFailure | IMPLEMENTED |
| NFR-SEC | Restricted HTTP request logging | HttpLoggingOptions allowlist and combined request logging | IMPLEMENTED |
| NFR-SEC | Authorization, ownership and antiforgery regression | Existing authorization policies, owner-scoped mutations and protected POST actions | VERIFIED BY REGRESSION SUITE |
| NFR-REL | Coordination of concurrent event and registration mutations | EventWriteLock, SQL Server UPDLOCK/HOLDLOCK and transactional mutation workflows | IMPLEMENTED - STRESS TEST PENDING |
| NFR-OPS | Production readiness and operational procedures | Production-Readiness.md and Operations-SOP.md | DOCUMENTED - DECISIONS PENDING |
| NFR-OPS | Recovery and incident response | Recovery-and-Incident-Response.md | DOCUMENTED |
| AC-012 | Production deployment and live acceptance | Deferred to Lesson 10 | NOT VERIFIED |

## Updated Outstanding Work

- Complete dedicated SQL Server concurrent-writer stress verification.
- Verify production error handling, account rate limiting and restricted logging behavior with controlled tests.
- Complete dependency, secret and tracked-file security audit.
- Decide production logging sink, access permissions and retention ownership.
- Define production database runtime and migration principals, secrets management and Data Protection key custody.
- Complete accessibility, responsive and two-browser manual verification.
- Measure representative performance with up to 500 Events and 2,000 current Registrations.
- Complete CI verification and generate the Release artifact and checksum.
- Confirm whether the EnforceCategoryNameUniqueness migration has been applied to the main development database.
- Complete Lesson 10 deployment, production verification and final acceptance testing.

## Lesson 09 Notes

- The application remains on .NET 10, consistent with the existing solution and installed SDK.
- The automated regression suite completed with 82 passed and 0 failed.
- Event write coordination was added to registration creation, registration cancellation, Organizer lifecycle mutations and Administrator cancellation.
- The new EventWriteLock helper uses parameterized SQL through EF Core and must execute inside an active transaction.
- The regression suite passing does not establish that dedicated concurrent-writer stress testing has been completed.
- HTTP logging is configured to exclude headers, query strings, cookies and request bodies.
- Production logging storage, access and retention decisions have not been approved.
- Production database principals, hosting configuration, secrets management, Data Protection custody and deployment timezone remain unresolved.
- The production-readiness documents describe required procedures and outstanding decisions; they do not establish production approval.
- The main development database was not intentionally migrated as part of Lesson 09.
- The EnforceCategoryNameUniqueness migration was generated and reviewed previously; its application to the main development database remains to be confirmed.
- Production deployment and live acceptance are deferred to Lesson 10.
- All verification results reflect the local development environment.

## Lesson 10 - Cloud Deployment, DevOps, and Midterm Delivery

| Verification | Expected Result | Actual Result | Status |
|---|---|---|---|
| Solution Release build | Application and test projects compile in Release configuration | Local Release build completed successfully | PASS |
| Release regression suite | All automated tests pass in Release configuration | 82 passed, 0 failed, 0 skipped; duration approximately 184.4 seconds | PASS |
| Release publish | Application is published using the actual CEMS project path and .NET 10 target | `dotnet publish src\CampusEvents\CampusEvents.csproj -c Release` completed successfully | PASS |
| GitHub repository | Lesson 10 source and workflow are available in the remote repository | Repository configured; `main` and `lesson-10` branches pushed | PASS |
| GitHub Actions CI workflow | CI runs on the Windows runner with .NET 10 and SQL Server LocalDB | `.github/workflows/cems-ci.yml` created and successfully executed | PASS |
| CI relational and HTTP tests | Full relational and HTTP integration test suite runs without skipping database tests | GitHub Actions run reported 82 passing tests | PASS |
| CI execution | Workflow completes successfully | Green GitHub Actions result; approximately 5 minutes and 42 seconds | PASS |
| CI test evidence | Test results are retained as a workflow artifact | Test-results artifact uploaded by the workflow | PASS |
| CI Release artifact | Tested Release output is packaged and uploaded | `cems-release` artifact uploaded by the workflow | PASS |
| Release checksum generation | SHA-256 checksum is generated for the CI Release ZIP | `cems-release.sha256` included with the Release artifact | PASS |
| Downloaded artifact integrity | Downloaded ZIP matches the accompanying SHA-256 file | Local `certutil` hash matched the checksum file | PASS |
| Release artifact checksum | Exact SHA-256 value recorded | `BB47C7D50D2852DB46287C30118D81807B97448160854054AAA6EEA04F2D548F` | VERIFIED |
| Project traceability documentation | Lesson 10 evidence and acceptance status are documented | `docs/Project1-Traceability.md` created | DOCUMENTED |
| Deployment architecture | Deployment approaches, trust boundaries and target architecture are documented | `docs/Deployment-Architecture.md` created | DOCUMENTED |
| Demo and architectural defense | Demonstration sequence, defense topics and outstanding evidence are documented | `docs/Lesson-10-Demo-and-Defense.md` created | DOCUMENTED |
| Deployment strategy comparison | Manual, hybrid CI/CD, automated infrastructure and AI-assisted approaches are evaluated | Comparison documented in Deployment-Architecture.md | DOCUMENTED |
| Infrastructure as Code | Reproducible infrastructure definition is implemented and validated | No executable Bicep deployment has been created or validated | NOT IMPLEMENTED |
| GitHub deployment workflow | Deployment workflow reuses CI, verifies the artifact and deploys through OIDC | `.github/workflows/cems-deploy-azure.yml` has not been created or executed | BLOCKED |
| Azure subscription | Authorized Azure subscription is available | Azure for Students subscription is Active; student credit remains subject to offer limits | VERIFIED |
| Azure resource group | Dedicated project resource group exists | `rg-cems-student` created | PASS |
| Azure SQL resource | SQL logical server and database are provisioned in an authorized region | Creation attempts blocked by subscription region and capacity restrictions; no Azure SQL database created | BLOCKED |
| Azure App Service | Application hosting resource is provisioned | No App Service created | NOT IMPLEMENTED |
| Production connection string | Production connection string is securely configured in the hosting environment | No production database or hosting environment exists | NOT VERIFIED |
| Database migration identity | Separate, limited migration authority is configured and tested | No production migration identity configured | NOT VERIFIED |
| Database runtime identity | Application uses a restricted SQL runtime principal | No production SQL runtime principal configured | NOT VERIFIED |
| GitHub OIDC | GitHub Actions authenticates to Azure without a stored publish profile or client secret | No Azure federated credential or deployment identity configured | NOT IMPLEMENTED |
| Production Administrator bootstrap | A safe production Administrator provisioning procedure is implemented and verified | No production environment or bootstrap procedure executed | NOT VERIFIED |
| HTTPS and public endpoint | Deployed application is accessible through a public HTTPS URL | No public deployment URL exists | NOT VERIFIED |
| Production migration | Reviewed migrations are applied to the production database through the approved migration process | No production database exists; no production migration executed | NOT APPLICABLE - BLOCKED |
| Cloud persistence | Application data persists across deployed application requests and restarts | Cannot be tested without a deployed application and cloud database | NOT VERIFIED |
| Live acceptance | Required workflows are demonstrated on the deployed application | No live deployment exists | NOT VERIFIED |
| Recovery rehearsal | Backup and recovery procedures are exercised against an authorized deployment | No production or cloud database recovery rehearsal completed | NOT VERIFIED |
| Cost and resource review | Actual cloud resources and recurring costs are reviewed before deployment | Resource creation remains blocked; no production resources or recurring hosting costs established | PENDING |

## Lesson 10 - Traceability Addendum

| SRS Reference | Requirement / Description | Implementation Evidence | Status |
|---|---|---|---|
| AC-009 / AC-010 | Automated build and regression quality gate | GitHub Actions CI workflow; Release build and 82 passing tests | VERIFIED |
| AC-010 | Repeatable CI execution and retained test evidence | Successful GitHub Actions run and uploaded test-results artifact | VERIFIED |
| AC-010 | Release artifact integrity | CI-generated ZIP and SHA-256 checksum; downloaded checksum independently verified | VERIFIED |
| AC-012 | Cloud deployment and live application acceptance | No Azure SQL database, App Service, deployment workflow, or public URL exists | NOT VERIFIED - BLOCKED |
| AC-012 | Production persistence and live workflow verification | Requires an operational cloud deployment and database | NOT VERIFIED |
| AC-013 | Production readiness and operational documentation | Production-Readiness.md, Operations-SOP.md, Recovery-and-Incident-Response.md, Deployment-Architecture.md and Lesson-10-Demo-and-Defense.md | DOCUMENTED - IMPLEMENTATION AND ACCEPTANCE PENDING |
| NFR-OPS | Deployment architecture and operational authority boundaries | Deployment-Architecture.md documents intended identities, responsibilities and deployment controls | DOCUMENTED |
| NFR-SEC | Secure deployment credentials and federated deployment identity | OIDC design documented; Azure identity and federation not configured | NOT IMPLEMENTED |
| NFR-REL | Release artifact integrity and reproducibility | GitHub Actions Release artifact and verified SHA-256 checksum | VERIFIED FOR CI ARTIFACT |
| NFR-REL | Production database backup and recovery | Recovery procedures documented; cloud recovery rehearsal not performed | DOCUMENTED - NOT VERIFIED |
| NFR-OPS | Production hosting, logging, secrets and database operations | Operational documents describe required decisions; production resources and owners remain unresolved | DOCUMENTED - NOT APPROVED |

## Lesson 10 Notes

- The application remains on .NET 10. Lesson 10 sample references to .NET 11 and alternative project paths were adapted to the actual CEMS solution structure.
- The actual solution is `CEMS.slnx`; the application project is `src\CampusEvents\CampusEvents.csproj`; the test project is `tests\CampusEvents.Tests\CampusEvents.Tests.csproj`.
- The Release regression suite completed with 82 passed, 0 failed and 0 skipped.
- GitHub Actions CI uses a Windows runner and SQL Server LocalDB so relational and HTTP integration tests are executed rather than skipped.
- The successful GitHub Actions run completed in approximately 5 minutes and 42 seconds and uploaded test evidence and the Release artifact.
- The downloaded CI Release ZIP was checked with `certutil -hashfile cems-release.zip SHA256`. Its resulting hash matched the value in `cems-release.sha256`.
- The verified downloaded artifact checksum is `BB47C7D50D2852DB46287C30118D81807B97448160854054AAA6EEA04F2D548F`.
- The checksum verifies the integrity of the downloaded artifact against its accompanying checksum file. It does not prove that the artifact has been deployed or accepted in a production environment.
- The local Release ZIP created before the GitHub Actions run is a separate artifact. The CI-generated ZIP is the artifact used as the Lesson 10 CI evidence.
- The GitHub repository contains the CI workflow `.github/workflows/cems-ci.yml`. A successful CI run does not establish that a deployment workflow exists.
- The Azure for Students subscription is Active. Student subscription credits and free-service offers remain subject to subscription-specific regional, capacity and quota restrictions.
- The resource group `rg-cems-student` was created. Attempts to create Azure SQL resources were blocked by subscription deployment-region and service-capacity restrictions.
- The Azure policy displayed the allowed deployment locations `spaincentral`, `westus2`, `switzerlandnorth`, `northcentralus` and `francecentral`. Attempts in other regions were rejected by the subscription policy. Additional SQL service-capacity restrictions were also displayed.
- The Azure SQL creation attempt did not produce a database or logical server. No Azure App Service has been created.
- A quota increase request was not available under the current student subscription. Upgrading to Pay-As-You-Go was not approved because it could introduce billing obligations.
- The Azure SQL free-offer configuration displayed no overage billing before the failed deployment attempt. This does not establish that a production database was created or that future cloud services would be free.
- The current cloud deployment is blocked. No Azure production connection string, SQL runtime identity, migration identity, GitHub OIDC identity, federated credential, deployment workflow or live URL has been configured.
- No production database migration has been applied. The main development database remains separate from the proposed cloud deployment.
- No production Administrator account has been bootstrapped. Development seed accounts and development-only credentials must not be exposed or reused as public production credentials.
- No live cloud persistence, production workflow, HTTPS endpoint, backup restoration or recovery rehearsal has been verified.
- The documents created for Lesson 10 describe the planned architecture, evidence and outstanding work. Documentation does not substitute for an executed deployment or live acceptance test.
- Infrastructure as Code remains a documented future implementation approach. No executable Bicep template or automated provisioning workflow has been deployed or validated.
- The selected deployment direction is a hybrid CI/CD approach: GitHub Actions performs the quality gate and creates a tested Release artifact; a separately authorized deployment stage will be added only after the cloud resources, identities, database and operational controls are available.
- Azure provisioning and deployment remain deferred until the subscription restrictions can be resolved without accepting unapproved billing risk.
- AC-012 remains NOT VERIFIED until a real cloud deployment is available and the required live acceptance workflows have been demonstrated.
- All Lesson 10 verification results currently reflect the local development environment or the successful GitHub Actions CI environment, not a production Azure environment.

## Lesson 10 Supporting Documentation

| Document | Purpose | Status |
|---|---|---|
| `docs/Project1-Traceability.md` | Consolidated Project 1 evidence, acceptance status and outstanding requirements | CREATED |
| `docs/Deployment-Architecture.md` | Deployment approach comparison, target architecture, identity boundaries and cloud deployment decisions | CREATED |
| `docs/Lesson-10-Demo-and-Defense.md` | Midterm demonstration sequence, architectural defense topics and remaining verification | CREATED |
| `docs/Production-Readiness.md` | Production configuration, security and hosting readiness requirements | CREATED IN LESSON 09 |
| `docs/Operations-SOP.md` | Release, database change, rollback and operational handoff procedures | CREATED IN LESSON 09 |
| `docs/Recovery-and-Incident-Response.md` | Recovery, backup and security incident procedures | CREATED IN LESSON 09 |

## Updated Outstanding Work

- Complete dedicated SQL Server concurrent-writer stress verification.
- Verify production error handling, account rate limiting and restricted logging behavior with controlled tests.
- Complete dependency, secret and tracked-file security audit.
- Decide production logging sink, access permissions and retention ownership.
- Define production database runtime and migration principals, secrets management and Data Protection key custody.
- Complete accessibility, responsive and two-browser manual verification.
- Measure representative performance with up to 500 Events and 2,000 current Registrations.
- Complete remaining manual verification of Lesson 05 Organizer forms, validation, ownership and accessibility.
- Complete manual browser verification of Lesson 07 Participant registration, cancellation and capacity display.
- Confirm whether the EnforceCategoryNameUniqueness migration has been applied to the main development database.
- Complete any remaining Lesson 10 documentation and final repository verification.
- Reassess Azure SQL availability in the subscription's permitted regions without upgrading to Pay-As-You-Go or enabling unapproved billing.
- Provision Azure SQL and App Service only if an eligible, authorized deployment path is available.
- Configure separate production SQL migration and runtime identities.
- Configure GitHub OIDC and the deployment workflow only after Azure resources and trust boundaries are ready.
- Review and apply production migrations only after explicit approval and migration review.
- Configure production Administrator bootstrap without exposing development seed credentials.
- Deploy the exact tested CI artifact and verify its checksum before deployment.
- Verify the public HTTPS URL, authentication, authorization, event workflows and cloud persistence.
- Complete production backup and recovery rehearsal.
- Complete live acceptance testing and update AC-012 only when supported by deployment evidence.
- Prepare and record the required Lesson 10 demonstration and architectural defense.

## Final Lesson 10 Acceptance Status

| Acceptance Area | Current Result |
|---|---|
| Local Release build and regression tests | VERIFIED |
| GitHub Actions CI quality gate | VERIFIED |
| CI test-results artifact | VERIFIED |
| CI Release ZIP and checksum | VERIFIED |
| Downloaded Release artifact integrity | VERIFIED |
| Lesson 10 architecture and traceability documentation | CREATED |
| Azure resource group | CREATED |
| Azure SQL database | BLOCKED |
| Azure App Service | NOT CREATED |
| GitHub OIDC deployment identity | NOT CONFIGURED |
| Azure deployment workflow | NOT CREATED |
| Public production URL | NOT AVAILABLE |
| Production database migration | NOT EXECUTED |
| Live production acceptance | NOT VERIFIED |
| AC-012 | NOT VERIFIED - BLOCKED |

**Final decision:** The local Release and GitHub Actions CI portions of Lesson 10 have been completed and evidenced. The cloud deployment and live acceptance portions remain blocked by Azure for Students subscription restrictions. The project must not be represented as production-deployed until the Azure resources, deployment identity, database migration, public application endpoint and live acceptance checks have actually been completed.

**Last Updated:** December 11, 2026

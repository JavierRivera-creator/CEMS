# Lesson 03 - Search, Filtering, Pagination, and View-Specific Models

## Project
Campus Events Management System (CEMS)

## Course
COMP2053 - Full-Stack Development

## Baseline
Software Requirements Specification (SRS) v1.4.0

## Lesson Objective
Implement and verify public event catalog search, category filtering, deterministic pagination, and view-specific models while preserving the public visibility rules established in previous lessons.

## Requirements Traceability

| Requirement / Use Case | Implementation | Verification |
|---|---|---|
| UC-001 - Browse public events | EventsController.Index | HTTP catalog tests and browser verification |
| FR-SRH-001 - Search by title | Search query in EventsController.Index | Search by title test |
| FR-SRH-002 - Search by location | Search query in EventsController.Index | Search by location test |
| FR-SRH-003 - Filter by category | CategoryId filter | Category filter test |
| FR-SRH-004 - Preserve public visibility | Published status and future start-date conditions | Catalog and HTTP tests |
| FR-SRH-005 - Display matching results | EventSearchViewModel and Index.cshtml | Browser verification |
| FR-SRH-006 - Display no-match feedback | Empty-results message in Index.cshtml | HTTP no-match test |
| FR-SRH-007 - Paginate results | Count, Skip, and Take in EventsController.Index | Controller pagination tests |
| FR-SRH-008 - Preserve applicable event detail access | Existing public Details action remains restricted to Published events | Published, Draft, Cancelled, and missing-event tests; clarification remains open |
| FR-ADM-003 - Administrator event pagination | Deferred to the Administrator workflow | Not implemented in this lesson |

## Pagination Rules

- Default page size: 10.
- Supported page sizes: 10, 25, and 50.
- Total result count is calculated before pagination.
- Results are ordered by StartDateTime and then by Id.
- Missing, invalid, or out-of-range page numbers are normalized.
- Explicit unsupported page sizes return HTTP 400.
- Search and category filters are preserved when navigating between pages.

## View-Specific Model

EventSearchViewModel provides the catalog view with:

- Event results.
- Available categories.
- Search and category filter values.
- Current page and page size.
- Supported page-size options.
- Total result count and page count.
- First and last displayed result numbers.

## Error Handling

Invalid page-size requests return HTTP 400 and use the shared BadRequest view with an ErrorPageViewModel.

Missing events and events that do not satisfy the existing public Details visibility rule return the Event Not Found view.

## Automated Verification

The automated test suite completed successfully:

- Total tests: 23
- Passed: 23
- Failed: 0
- Skipped: 0

Controller tests cover pagination, supported page sizes, invalid page sizes, and public event details.

HTTP integration tests use WebApplicationFactory<Program>, an isolated SQL Server test database, and a fixed test clock.

## Manual Browser Verification

The following scenarios were manually verified:

1. Public event catalog displays published upcoming events.
2. Search by event title returns the expected event.
3. Search by location returns the expected event.
4. Category filtering returns the expected event.
5. Clear resets the search and category filters.
6. Published event details display the expected information.
7. A nonexistent event identifier displays Event Not Found.
8. A non-published event is not accessible through the public Details action.

## Scope and Deferred Work

This lesson implements public catalog search, filtering, pagination, and view-specific models.

Administrator event pagination under FR-ADM-003 and UC-008 is deferred to the Administrator workflow.

## Open SRS Clarification

FR-SRH-008 requires direct Details access to previously Published Cancelled Events to remain possible.

The current implementation and tests verify that Cancelled events are not publicly accessible through the Details action.

The distinction between previously Published Cancelled Events and other non-published events requires clarification and historical publication-state support before changing the implementation. No historical state or behavior is assumed in this lesson.

## Lesson Result

Lesson 03 implementation, automated tests, and the listed manual browser checks completed successfully.

Final Git commit and repository status are pending.
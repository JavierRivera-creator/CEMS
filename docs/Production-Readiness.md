
# CEMS Production Readiness

**Project:** Campus Events Management System (CEMS)
**SRS baseline:** 1.4.0
**Review:** Lesson 09 — Hardening, Regression Testing, and Release Engineering
**Status:** Local hardening implemented; production readiness not approved.

## 1. Readiness Summary

CEMS has completed the local implementation and regression checkpoint for Lesson 09.

| Area | Current evidence | Status |
|---|---|---|
| Application build | `dotnet build` completed successfully | VERIFIED |
| Automated regression suite | 82 passed, 0 failed | VERIFIED |
| Unexpected error handling | Production exception handler and shared error view implemented | IMPLEMENTED; production behavior not independently verified |
| Account POST rate limiting | Named fixed-window policy applied to Login and Register POST actions | IMPLEMENTED; operational load behavior not independently verified |
| HTTP logging | Allowlisted method, path, status code, and duration configured | IMPLEMENTED; log redaction and sink not independently verified |
| Event write coordination | Shared SQL Server Event-row locking helper used by relevant write flows | IMPLEMENTED; dedicated concurrency stress evidence pending |
| Authorization and anti-forgery | Existing role restrictions and POST anti-forgery protections retained during changes | Regression suite passed; full security audit pending |
| Production database | No production database or host configured | BLOCKED — HOST NOT SPECIFIED |
| Backup and restore | No production restore rehearsal performed | NOT VERIFIED |
| Deployment | Deferred to Lesson 10 | NOT APPLICABLE for this lesson |

A successful local build and test run does not constitute production approval.

## 2. Application Security Controls

### 2.1 Unexpected errors

The application uses the production exception handler at `/Home/Error` outside the Development environment. The shared error page presents a generic message rather than exception details.

Production verification must confirm that:
- Unexpected GET and POST failures return a controlled HTTP 500 response.
- The response does not disclose stack traces, SQL statements, connection strings, filesystem paths, or internal exception messages.
- A trace or request identifier remains available for authorized diagnosis.
- Existing 404, access-denied, validation, and capacity responses retain their intended behavior.

**Evidence:** `Program.cs`, `HomeController.cs`, and `Views/Shared/Error.cshtml`.
**Production verification:** NOT VERIFIED.

### 2.2 Account POST rate limiting

The application defines the named `account-post` fixed-window policy:
- Maximum: 5 requests per one-minute window.
- Queue: 0.
- Partition: request path and remote IP address.
- Rejection status: HTTP 429.
- Rejection response: generic message and `Retry-After` when supplied by the limiter.

The policy is applied to Login and Register POST actions only. Participant Event registration is intentionally outside this exercise's account POST policy.

**Evidence:** `Program.cs` and `AccountController.cs`.
**Automated regression:** included in the current suite where covered by existing tests.
**Dedicated production abuse/load verification:** NOT VERIFIED.

### 2.3 Authentication and lockout

The existing Identity lockout policy is preserved:
- Five failed attempts.
- Fifteen-minute lockout duration.
- Login uses `lockoutOnFailure: true`.

The policy must be reviewed by the application/security owner before production. Do not change it without an approved account-security decision.

### 2.4 Authorization and anti-forgery

The application uses role-based authorization for Participant, Organizer, and Administrator workflows.

The following rules remain important:
- Organizer Event mutations remain restricted to the Event owner.
- Administrator Event cancellation does not transfer Organizer ownership.
- Organizer registration-roster access remains subject to the established dual-role authorization rule.
- State-changing MVC forms must use POST and anti-forgery validation.
- Direct URL access must enforce the same authorization as navigation links.

**Evidence:** controller authorization attributes, POST action validation attributes, and the existing authenticated HTTP regression tests.
**Full manual route-by-route security audit:** NOT VERIFIED.

## 3. HTTP Logging and Sensitive Information

The configured HTTP logging allowlist contains only:

- Request method.
- Request path.
- Response status code.
- Request duration.

Headers, query strings, cookies, request bodies, form values, and passwords must not be added to the logging allowlist without an explicit security review.

`HttpLoggingOptions.CombineLogs` is enabled.

**Evidence:** `Program.cs`.

The following operational decisions remain open:

| Decision | Current state | Required owner |
|---|---|---|
| Approved log sink and storage location | Pending | Operations / host owner |
| Log access restrictions | Pending | Security / operations owner |
| Log retention period | Pending | Data/privacy owner |
| Log export and monitoring | Pending | Security / operations owner |
| Tamper resistance and incident access | Pending | Security / operations owner |
| Verification that sensitive values are absent from actual sink output | Not verified | Application maintainer / security reviewer |

Do not log passwords, authentication cookies, connection strings, participant rosters, or raw request bodies.

## 4. Data Inventory and Exposure

| Data or association | Purpose | Ordinary authorized audience | Storage and exposure considerations | Retention decision |
|---|---|---|---|---|
| `ApplicationUser.DisplayName` and `Email` | Account identity and display | Account holder; permitted Organizer roster; authorized Administrator workflows | Identity database, authorized pages, backups, test data | Pending institutional policy |
| Identity roles and login state | Authentication and authorization | Application services and authorized role administrators | Identity database and restricted operational diagnostics | Pending |
| `Event.OrganizerId` | Event ownership and access control | Application authorization and permitted management views | SQL database and restricted diagnostics | Pending |
| Registration user/Event association | Registration, capacity, and participant history | Participant for own records; authorized Organizer oversight | SQL database, backups, authorized roster views | Pending |
| Administrator role-management actions | Privilege governance | Authorized Administrators and approved incident reviewers | Restricted operational evidence | Pending |
| Backups and exported diagnostics | Recovery and troubleshooting | Designated operators | Protected storage; copies must be controlled and disposed of securely | Pending |

The current Registration model represents current registrations. It must not be treated as an immutable historical attendance or registration archive unless a separate approved requirement is implemented.

No retention period, privacy rule, or disclosure deadline is assumed by this document.

## 5. Security Event Requirements

Privileged security events should use bounded structured metadata:

`occurred_at_utc | actor_user_id | action | target_type | target_id | outcome | request_or_trace_id`

Candidate events include:
- Organizer role grant or removal.
- Administrator Event cancellation.
- Foreign-Event roster access decisions.
- Suspicious failed sign-in activity.

The event must not contain passwords, cookies, authentication tokens, participant rosters, or raw submitted form values.

**Implementation status:** A complete centralized security-event audit trail and its restricted storage have not been verified.
**Owner:** Security / operations owner.
**Decision:** Pending.

## 6. Production Configuration and Database Privileges

The production environment has not been specified.

Before deployment, the responsible operator must document:

| Item | Required decision |
|---|---|
| Production host and environment | Host/provider and environment owner |
| SQL Server instance and database | Approved production database target |
| Runtime database principal | Least-privilege account for normal application operations |
| Migration principal | Separate account authorized to apply reviewed schema changes |
| Connection strings and secrets | Approved secret store and rotation owner |
| Data Protection key ring | Persistent storage, encryption, access, backup, and recovery owner |
| HTTPS and reverse proxy | TLS termination, trusted forwarded headers, and proxy configuration |
| Application time zone | Approved campus/application time-zone identifier and daylight-saving policy |
| Database backup policy | Backup schedule, storage, encryption, and restore owner |

The runtime application principal must not receive migration or database-owner privileges merely because the application uses EF Core.

No production host, database principal, secret store, or key-ring location is assumed here.

**Status:** BLOCKED — HOST NOT SPECIFIED / POLICY DECISIONS PENDING.

## 7. Time Policy

CEMS currently uses `TimeProvider.GetLocalNow().DateTime`, HTML `datetime-local` inputs, and SQL Server `datetime2` values without an offset or time-zone identifier.

This represents a wall-clock schedule under an assumed shared application-local time zone.

A fixed UTC-04 test clock is a test convention. It does not establish the institution's approved deployment time zone.

Before production:
1. Obtain the approved application time-zone identifier.
2. Define daylight-saving handling for ambiguous and invalid local times.
3. Use the same approved policy for Event eligibility and display.
4. Keep operational security-event timestamps in UTC.
5. Add tests for times immediately before and after an Event start and for the selected daylight-saving policy.

**Status:** BLOCKED — POLICY UNDECIDED.

## 8. Concurrency and Capacity

The shared `EventWriteLock` helper coordinates relevant SQL Server write operations through the Event row using `UPDLOCK` and `HOLDLOCK` inside an active transaction.

The intended coordination point is shared by:
- Participant registration.
- Participant registration cancellation.
- Organizer Event editing and deletion.
- Organizer publishing and cancellation.
- Administrator Event cancellation.

The lock is SQL Server-specific. In-memory providers and SQLite do not prove SQL Server locking behavior.

**Implementation evidence:** `src/CampusEvents/Services/EventWriteLock.cs` and the affected controller/service write paths.
**Regression evidence:** 82 automated tests passed, 0 failed.
**Dedicated concurrent-writer stress test:** NOT VERIFIED.

Deadlocks and lock timeouts remain operational failures and must be investigated rather than translated into ordinary business-rule refusals.

## 9. Recovery, Incident Response, and Operations

Operational procedures are documented in:

- `docs/Operations-SOP.md`
- `docs/Recovery-and-Incident-Response.md`

Production owners must still be assigned for:
- Database backups and restore execution.
- Recovery point objective (RPO).
- Recovery time objective (RTO).
- Security incident escalation.
- Privacy review and notification decisions.
- Application and database credential rotation.
- Data Protection key recovery.

No production backup or restore rehearsal has been performed.

## 10. Accessibility, Compatibility, and Performance

The following acceptance checks remain outstanding unless separately evidenced:

| Check | Required evidence | Status |
|---|---|---|
| Keyboard navigation | Manual review of major workflows | NOT VERIFIED |
| Narrow viewport layout | Representative mobile/narrow-width checks | NOT VERIFIED |
| Desktop browser compatibility | At least two major browsers | NOT VERIFIED |
| Accessibility review | Labels, focus, validation, contrast, and semantic structure | NOT VERIFIED |
| Performance | Representative workload up to 500 Events and 2,000 current Registrations | NOT VERIFIED |
| Response-time target | Measurements against an approximate two-second target | NOT VERIFIED |

Do not report performance or accessibility acceptance based only on successful automated tests.

## 11. Dependency and Repository Review

Before release:
- Run the applicable NuGet vulnerability/audit review.
- Review direct and transitive dependencies.
- Check tracked files for credentials, secrets, database backups, roster exports, and diagnostic dumps.
- Confirm that user secrets and local environment files are not committed.
- Preserve only sanitized test evidence.

**Status:** NOT VERIFIED for the complete Lesson 09 release review.

## 12. Release Handoff

Lesson 09 is a local hardening and release-engineering checkpoint. Production deployment and live-host verification are deferred to Lesson 10.

Before a release is approved, the release owner must retain:
- Reviewed source commit.
- Successful Release build output.
- Automated test results.
- SQL Server integration test evidence.
- Release artifact and SHA-256 checksum.
- Migration review and deployment approval.
- Smoke-test results and rollback decision.
- Named operations and incident owners.

No production deployment or live URL smoke test is claimed by this document.

## 13. Final Readiness Decision

| Control | Responsible owner | Evidence | Decision |
|---|---|---|---|
| Account abuse control | Application maintainer / security reviewer | `Program.cs`, `AccountController.cs`, tests | Implemented; production verification pending |
| Application and SQL privileges | Deployment operator / DBA | Production configuration and privilege matrix | Pending |
| Authentication and key ring | Host security owner | Identity and Data Protection configuration | Pending |
| Participant information | Data/privacy owner | Data inventory and retention approval | Pending |
| Database recovery | DBA / backup operator | Restore evidence or tabletop | Pending |
| Incident response | Security / operations owner | Incident playbook and escalation contacts | Pending |
| Time-zone policy | Institutional application owner | Approved time-zone and daylight-saving decision | Pending |
| Accessibility and performance | Application maintainer / reviewer | Manual and workload test evidence | Pending |

**Overall decision: NOT APPROVED FOR PRODUCTION.**

The local Lesson 09 implementation and regression checkpoint are complete, but production approval requires the outstanding host, privacy, security, recovery, time-zone, accessibility, and operational decisions.

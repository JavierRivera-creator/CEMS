# CEMS Operations Standard Operating Procedure

**Project:** Campus Events Management System (CEMS)
**Purpose:** Define the controlled process for preparing, approving, promoting, and verifying a CEMS release.

## 1\. Scope

This procedure applies to an approved release of CEMS to a designated environment.

It does not authorize deployment to an unspecified host or database. The responsible institution and deployment operator must approve the target environment and change window before execution.

## 2\. Roles and Responsibilities

|Role|Responsibility|
|-|-|
|Application maintainer|Prepare source changes, tests, build, and release notes|
|Reviewer|Review source changes, migrations, security impact, and acceptance evidence|
|Deployment operator|Execute the approved release procedure|
|Database administrator (DBA)|Approve database access, backup, migration, and recovery operations|
|Security / privacy owner|Review security, data exposure, retention, and incident implications|
|Change owner|Approve the release window and final promotion decision|

Actual names and contact details must be assigned by the institution before production use.

## 3\. Release Approval

Before any production change:

1. Identify the change owner and reviewer.
2. Identify the exact target environment.
3. Record the release commit identifier.
4. Review the change list and migration scripts.
5. Confirm the release artifact and its SHA-256 checksum.
6. Approve the deployment window.
7. Confirm the rollback or recovery decision and responsible operator.

Required handoff:

* Approval reference.
* Release commit.
* Artifact name and SHA-256 checksum.
* Target environment.
* Change window.
* Named application and database owners.

## 4\. Preflight Checks

The deployment operator and DBA must confirm:

* The target host and SQL Server instance are correct.
* The database name and environment are correct.
* The latest approved recovery point is available.
* The runtime database principal has only the required application permissions.
* The migration principal is separate and has the permissions needed for approved schema changes.
* Connection strings and secrets are supplied through the approved secret-management mechanism.
* Data Protection keys have approved persistent storage and recovery.
* HTTPS and trusted reverse-proxy configuration are correct.
* The approved application time-zone policy is configured.
* The application artifact matches the reviewed release commit.

Do not run a migration against a database until the DBA confirms the target identity and approval.

## 5\. Database Change

1. Review the migration source and generated SQL.
2. Identify destructive or data-loss operations.
3. Confirm backup/recovery approval.
4. Use the designated migration principal.
5. Apply only the approved migration set.
6. Record the resulting schema/migration state.
7. Preserve the execution result in the change record.

The normal application runtime identity must not be used as a substitute for the migration principal.

## 6\. Application Promotion

1. Promote the approved Release artifact.
2. Apply only the approved environment configuration.
3. Start the application using the designated service identity.
4. Confirm startup and health behavior.
5. Verify the application is using the intended database.
6. Confirm that no development-only seed behavior or diagnostics are enabled in production.

## 7\. Post-Deployment Verification

The application maintainer and deployment operator must verify:

* Public Event catalog loads.
* Event details display correctly.
* Participant registration and cancellation follow capacity and time rules.
* Organizer access is owner-scoped.
* Administrator access follows the approved role rules.
* Category and Event management workflows work as intended.
* Unauthorized direct URLs are denied.
* State-changing forms enforce anti-forgery validation.
* Error responses do not expose internal exception details.
* Account rate limiting returns the expected rejection response.
* Logs contain only approved metadata.
* Persisted records and migration history are consistent.

Record each check as VERIFIED, NOT VERIFIED, INCONCLUSIVE, or BLOCKED with the responsible person and evidence location.

## 8\. Rollback and Failed Promotion

If a release fails:

1. Stop further promotion steps.
2. Preserve the release identifier, error information, and request/trace identifiers.
3. Determine whether the failure is application-only, configuration-related, or database-related.
4. The change owner and DBA decide whether to roll back the application artifact, restore a database, apply a corrective release, or escalate.
5. Do not assume that rolling back application binaries reverses database changes.
6. Do not run destructive reverse migrations without explicit review and approval.
7. Record the decision, operator, timestamp, and outcome.

A binary rollback does not restore rows removed by a destructive migration.

## 9\. Handoff Record

Every release record must contain:

|Field|Value|
|-|-|
|Change approval|Pending assignment|
|Change owner|Pending assignment|
|Reviewer|Pending assignment|
|Deployment operator|Pending assignment|
|DBA|Pending assignment|
|Target environment|Not specified|
|Release commit|To be recorded|
|Artifact and checksum|To be recorded|
|Migration result|To be recorded|
|Smoke-test evidence|To be recorded|
|Rollback/recovery decision|To be recorded|

## 10\. Current CEMS Lesson 09 Status

No production deployment is performed as part of Lesson 09.

The local implementation has a successful build and a reported regression result of 82 passed and 0 failed. Production deployment, host-specific verification, database migration execution, and release artifact promotion remain deferred to the approved Lesson 10 process.

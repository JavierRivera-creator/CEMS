
# CEMS Recovery and Incident Response

**Project:** Campus Events Management System (CEMS)
**Purpose:** Provide initial diagnostic, recovery, and security incident procedures for an authorized operator.

## 1. Operating Principles

- Use the least privileged account necessary.
- Begin with non-destructive diagnostics.
- Confirm the target environment and database before any action.
- Preserve relevant timestamps, release identifiers, and request/trace identifiers.
- Do not copy passwords, cookies, participant rosters, or connection strings into incident notes.
- Treat restored databases and exported diagnostics as sensitive information.
- Database restoration and production credential changes require authorization from the designated owner.

Production owners and escalation contacts must be assigned before this document is used operationally.

## 2. Initial Diagnosis: HTTP 500

When CEMS returns an unexpected HTTP 500:

1. Record the approximate occurrence time and request/trace identifier.
2. Identify the current application release and host.
3. Check application availability and service status.
4. Inspect restricted application logs for the matching request.
5. Confirm whether the failure is isolated or affects multiple workflows.
6. Check database connectivity using an approved, non-destructive health check.
7. Review recent configuration and release changes.
8. Escalate to the application maintainer if the failure is application-related.
9. Escalate to the DBA or host operator if database or infrastructure failure is suspected.

Do not expose stack traces, SQL details, or connection strings in a user-facing response.

## 3. Database Connection Failure

For a lost or unavailable SQL connection:

1. Confirm the configured database target without copying its credentials.
2. Check SQL Server service and network availability.
3. Confirm that the application runtime principal is enabled and has the required permissions.
4. Check whether a recent secret rotation or configuration change occurred.
5. Review restricted database and application diagnostics.
6. Do not grant database-owner permissions as a quick workaround.
7. Escalate to the DBA or host operator.

Do not change the database target or apply migrations during diagnosis without approval.

## 4. Migration Mismatch

If the application schema does not match the deployed source:

1. Identify the running application release.
2. Identify the intended database.
3. Inspect EF Core migration history using an authorized read-only procedure.
4. Compare the recorded migrations with the reviewed release migration set.
5. Determine whether the release was partially applied.
6. Preserve the evidence and stop further schema changes.
7. Ask the DBA and change owner to approve a recovery or corrective migration plan.

Do not delete migration history or manually alter schema objects to make the application start.

## 5. Event Catalog Unavailable

If the public Event catalog is unavailable:

1. Confirm application health and current release.
2. Check the database connection.
3. Confirm that the intended database is being used.
4. Review restricted logs for the request/trace identifier.
5. Check whether a recent migration or configuration change affected Event or Category data.
6. Verify the relevant data using approved read-only database access.
7. Escalate to the application maintainer or DBA based on the findings.

Do not modify Event or Registration records as a diagnostic shortcut.

## 6. Database Restore Procedure

A database restore must be approved and performed by the DBA or designated backup operator.

1. Identify the correct source backup and its recovery point.
2. Verify the backup integrity using the approved database procedure.
3. Confirm the destination is a separate recovery database or an explicitly approved replacement target.
4. Do not overwrite the active production database without explicit authorization.
5. Restore using the approved SQL Server procedure.
6. Verify the restored database identity and schema.
7. Check representative records:
   - Events.
   - Categories and Event relationships.
   - Current Registrations.
   - Identity accounts and role memberships.
   - `__EFMigrationsHistory`.
8. Confirm that restored records match the selected recovery point.
9. Record the operator, source backup, destination, recovery point, validation results, and outstanding differences.
10. Obtain approval before reconnecting an application to the restored database.

Restored data contains personal and operational information and must remain access-controlled.

## 7. Recovery Objectives

The institution must approve the following values:

| Objective | Meaning | Current decision |
|---|---|---|
| Recovery Point Objective (RPO) | Maximum acceptable loss of recent data | Pending DBA / service owner |
| Recovery Time Objective (RTO) | Target time to restore usable service | Pending DBA / service owner |
| Backup schedule | Frequency and retention of backups | Pending |
| Backup encryption and storage | Protection and location of backup copies | Pending |
| Restore rehearsal frequency | How often recovery is tested | Pending |

No RPO, RTO, backup frequency, or retention period is invented by this document.

## 8. Security Incident Scenario

### Scenario

An Administrator account unexpectedly grants itself Organizer membership and then accesses a foreign Event registration roster.

### 8.1 Detection

- Record the time and request/trace identifiers.
- Preserve the relevant restricted authentication and application metadata.
- Identify the affected account and privileged actions.
- Avoid copying the roster or participant details into general incident notes.

### 8.2 Containment

The authorized security or identity owner decides whether to:
- Disable or restrict the affected account.
- Revoke active sessions.
- Remove unauthorized role membership.
- Rotate credentials or other affected secrets.
- Restrict access to the affected application or operational logs.

Do not perform account or role changes without the required authorization.

### 8.3 Investigation

The assigned reviewer determines:
- Whether the role grant was authorized.
- Whether the account was compromised.
- Which privileged actions occurred.
- Whether a foreign roster was accessed or exported.
- Whether other accounts or Events were affected.
- Whether logs or backups contain exposed information.

Preserve limited audit metadata and protect the investigation record.

### 8.4 Privacy and Escalation

Escalate to the institution's security and data/privacy owners.

The institution determines applicable notification, disclosure, and retention requirements. This document does not invent recipients, deadlines, or legal conclusions.

### 8.5 Recovery

After containment and approval:
- Restore correct account and role state.
- Rotate affected credentials or keys as directed.
- Verify authorization boundaries.
- Confirm that legitimate Organizer and Administrator workflows remain available.
- Monitor for repeated suspicious activity.

### 8.6 Post-Incident Review

Record:
- Root cause, if established.
- Timeline and affected systems.
- Actions taken and responsible owners.
- Data exposure determination.
- Recovery outcome.
- Corrective actions and due dates.
- Policy or monitoring improvements.

## 9. Tabletop Rehearsal Record

No production restore or incident rehearsal is claimed as completed.

Use this record when an authorized tabletop or isolated rehearsal is performed:

| Field | Record |
|---|---|
| Scenario | To be selected |
| Environment | Isolated test environment / tabletop |
| Date and time | To be recorded |
| Participants and roles | To be recorded |
| Initial evidence | To be recorded |
| Diagnostic steps | To be recorded |
| Recovery or containment decision | To be recorded |
| Result | VERIFIED / INCONCLUSIVE / BLOCKED |
| Follow-up actions | To be recorded |
| Responsible owner | To be assigned |

## 10. Ownership and Escalation

| Responsibility | Required owner |
|---|---|
| Application diagnosis | Application maintainer |
| SQL Server and database restore | DBA / backup operator |
| Host and network availability | Host operator |
| Identity and session containment | Security / identity owner |
| Participant data and notification decisions | Data/privacy owner |
| Release rollback and change approval | Change owner |
| Incident coordination | Security / operations owner |

All owners and contact procedures must be assigned by the institution before production operations begin.

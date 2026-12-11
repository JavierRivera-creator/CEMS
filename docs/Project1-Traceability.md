# Project 1 — CEMS Traceability and Acceptance Evidence

**Project:** Campus Events Management System (CEMS)
**SRS baseline:** v1.4.0, including CR-005
**Lessons:** 01–10
**Last updated:** December 11, 2026
**Current delivery branch:** `main`
**Current source commit:** `2cc52cb` — `Lesson 10: Add GitHub Actions CI workflow`

## 1. Purpose and evidence policy

This document records the implementation and acceptance evidence for Project 1. It supplements the root `RTM.MD` and preserves the distinction between application implementation, automated verification, cloud deployment, and live acceptance.

A requirement is not considered verified merely because code or a workflow exists. Statuses reflect observed results and identify any remaining host-dependent checks.

## 2. Status legend

- **VERIFIED:** The required behavior was executed and the expected result was observed in the stated environment.
- **VERIFIED FOR LESSON SLICE:** A bounded portion of the requirement was successfully tested.
- **IMPLEMENTED — UNVERIFIED:** The implementation exists, but the relevant verification has not been completed.
- **PARTIAL:** Some required work or evidence exists, but the full acceptance condition remains incomplete.
- **BLOCKED:** Work cannot safely proceed because an external dependency, permission, or approved environment is unavailable.
- **NOT STARTED:** No implementation or execution evidence is available.

## 3. Lesson 10 delivery evidence

### 3.1 Source control

| Item | Observed evidence |
|---|---|
| Repository | `https://github.com/JavierRivera-creator/CEMS` |
| Active branch | `main` |
| Source commit | `2cc52cb` |
| Commit message | `Lesson 10: Add GitHub Actions CI workflow` |
| Branch synchronization | `main`, `lesson-10`, and `origin/main` point to the same commit |
| Working tree | Clean at the recorded inspection |
| CI workflow | `.github/workflows/cems-ci.yml` |

### 3.2 Automated CI verification

| Check | Observed result |
|---|---|
| GitHub Actions workflow | `CEMS CI` completed successfully |
| Workflow duration | Approximately 5 minutes, 42 seconds |
| Automated test count | 82 passed, as reported from the successful run |
| Build | Successful |
| Test evidence | TRX artifact uploaded |
| Release evidence | Release ZIP and checksum artifacts uploaded |
| Relational tests | Executed by the Windows CI workflow using SQL Server LocalDB |
| Azure deployment | Not executed |

The workflow runs restore, Release build, relational and HTTP integration tests, publication, ZIP packaging, and SHA-256 calculation. Test results are retained even if a test step fails.

### 3.3 Release artifact integrity

The Release ZIP downloaded from the successful GitHub Actions run was verified locally.

**File:** `cems-release.zip`

**Verification command:**

```cmd
certutil -hashfile cems-release.zip SHA256
```

**Calculated SHA-256:**

```text
BB47C7D50D2852DB46287C30118D81807B97448160854054AAA6EEA04F2D548F
```

**Recorded SHA-256 in `cems-release.sha256`:**

```text
BB47C7D50D2852DB46287C30118D81807B97448160854054AAA6EEA04F2D548F
```

**Result:** VERIFIED — calculated digest matches the checksum file.

This evidence establishes the integrity of the downloaded CI artifact relative to its accompanying checksum. It does not establish that the application has been deployed.

## 4. SRS acceptance evidence

The root `RTM.MD` remains the cumulative requirements matrix. The following records summarize the Lesson 10 delivery state without replacing the inherited requirement history.

| SRS reference | Acceptance scope | Lesson 10 evidence | Status |
|---|---|---|---|
| UC-001–UC-008; AC-001–AC-007 | Public, Participant, Organizer, and Administrator workflows | Inherited application implementation and regression suite; live-host verification remains outstanding | IMPLEMENTED — HOST VERIFICATION PENDING |
| NFR-REL-001–NFR-REL-003; AC-008 | Persistence, atomicity, and capacity protection | Inherited relational and integration-test evidence; deployed database persistence not demonstrated | PARTIAL |
| NFR-SEC-001–NFR-SEC-005; AC-009 | Authorization, protected writes, secrets, and safe errors | Inherited Lesson 9 implementation and evidence; production-host configuration not verified | PARTIAL |
| AC-010 | Critical automated test execution | Successful GitHub Actions CI run; 82 tests reported passing | VERIFIED FOR CI RUN |
| AC-011 | Security, usability, accessibility, reliability, and compatibility | Existing Lesson 9 evidence; host-dependent browser, accessibility, and performance checks remain outstanding | PARTIAL |
| AC-012 | Approved deployment and end-to-end demonstration | No live application URL, deployed workflow, or cloud acceptance evidence | BLOCKED |
| AC-013 | Reproducible setup and execution documentation | README, Operations SOP, recovery documentation, CI workflow, and Release evidence exist; final delivery review remains | IMPLEMENTED — UNVERIFIED |

## 5. Deployment approach assessment

| Approach | Work completed | Remaining work | Status |
|---|---|---|---|
| Manual deployment | Tested Release artifact downloaded and checksum verified | Approved cloud host, database, configuration, deployment, and live checks | BLOCKED |
| Hybrid deployment | Reusable GitHub Actions CI workflow implemented and executed successfully | Azure deployment workflow, OIDC trust, App Service, SQL configuration, and live verification | PARTIAL |
| Automated provisioning | Architecture and IaC requirements reviewed | Reviewed Bicep, safe provisioning workflow, database identity/network configuration, and idempotency evidence | NOT STARTED |
| AI agent-assisted deployment | Agent-assisted workflow and accountability requirements reviewed | Approved repository task, reviewed changes, authorized workflow execution, and observed evidence | NOT STARTED |

### 5.1 CI security boundary

The current CI workflow does not require Azure credentials. Pull-request testing and Release packaging remain separate from cloud deployment.

No Azure deployment workflow has been activated. No long-lived Azure client secret or publish profile has been introduced.

Database migrations remain a separately reviewed and authorized operation. The application runtime identity must not receive schema-administration authority.

## 6. Azure provisioning record

**Subscription:** Azure for Students
**Resource group:** `rg-cems-student`

The resource group was created successfully. Azure SQL provisioning was attempted but rejected by subscription deployment-region policy and SQL server availability restrictions.

The subscription's allowed deployment regions were identified as:

- Spain Central
- West US 2
- Switzerland North
- North Central US
- France Central

The SQL creation attempts did not produce a usable SQL logical server or database. A quota-increase request was also rejected because the subscription is not eligible for that increase without upgrading to Pay-As-You-Go.

**Safety decision:** Do not upgrade the student subscription or enable overage billing merely to bypass these restrictions. Reassess the approved hosting option before provisioning additional resources.

| Cloud component | Observed state |
|---|---|
| Resource group | Created |
| Azure SQL logical server | Not created |
| Azure SQL database | Not created |
| App Service | Not created |
| Production connection string | Not configured |
| SQL runtime identity | Not created |
| SQL migration identity | Not created |
| GitHub OIDC federation | Not configured |
| Public deployment URL | Not available |
| Live acceptance tests | Not executed |

No production database migration has been applied through Azure.

## 7. Required evidence still outstanding

| Evidence | Required result | Current state |
|---|---|---|
| Approved hosting decision | Compatible host and approved cost | BLOCKED |
| SQL database | Accessible, persistent database | BLOCKED |
| Production configuration | Protected connection string and appropriate key storage | NOT STARTED |
| Database privilege separation | Runtime, migration, and administrator authorities verified separately | NOT STARTED |
| Application deployment | Exact tested Release artifact deployed | NOT STARTED |
| OIDC deployment | GitHub identity restricted to the approved repository and branch | NOT STARTED |
| HTTPS smoke test | Public catalog responds successfully | NOT STARTED |
| Live workflow acceptance | Visitor, Participant, Organizer, and Administrator workflows | NOT STARTED |
| Persistence after redeployment | Existing records survive a normal redeployment or restart | NOT STARTED |
| Recovery rehearsal | Approved isolated restore or documented unexecuted procedure | NOT STARTED |
| Final midterm demonstration | Repository, workflow, architecture, and acceptance evidence | NOT STARTED |

## 8. Operational documentation

The following documents are maintained in `docs/`:

- `Operations-SOP.md` — operational procedures and release handling.
- `Production-Readiness.md` — production controls, ownership, and unresolved decisions.
- `Recovery-and-Incident-Response.md` — recovery and incident response procedures.
- `lesson-03-traceability.md` — earlier lesson-specific traceability evidence.

The root `RTM.MD` remains the cumulative requirements traceability matrix.

## 9. Final delivery decision

The CEMS application has a successful automated CI run and a Release artifact whose SHA-256 checksum has been independently verified.

The hybrid CI quality gate is implemented. Cloud provisioning and application deployment remain blocked by Azure for Students subscription restrictions and the absence of an approved database and hosting environment.

**Current decision:** Release artifact and CI evidence are ready for review. Production deployment and AC-012 are not verified. Do not represent the local application or CI run as a live cloud deployment.

Reassess the hosting option, complete the approved deployment path, and update this record with actual workflow URLs, deployed commit, live URL, database schema history, resource inventory, and observed acceptance results before claiming final deployment acceptance.

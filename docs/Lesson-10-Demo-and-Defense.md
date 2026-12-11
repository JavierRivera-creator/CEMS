# Lesson 10 — Midterm Demonstration and Architectural Defense

**Project:** Campus Events Management System (CEMS)
**Lesson:** 10 — Cloud Deployment, DevOps, and Midterm Delivery
**Date:** December 11, 2026
**Source revision:** `2cc52cb` — Lesson 10 CI workflow
**Current repository branch:** `main`

## 1. Demonstration readiness

The demonstration is prepared, but the complete cloud acceptance demonstration is not yet executable.

| Evidence | Current result | Status |
|---|---|---|
| Repository and source history | GitHub repository and lesson branches pushed | VERIFIED |
| Release build and automated tests | GitHub Actions CI completed; 82 tests passed | VERIFIED |
| Release artifact | CI ZIP downloaded and SHA-256 independently checked against its checksum file | VERIFIED |
| Deployment workflow | Azure deployment workflow not configured | BLOCKED |
| Azure SQL database | Creation rejected by subscription region policy | BLOCKED |
| Public HTTPS application URL | Not available | NOT DEPLOYED |
| UC-001–UC-008 on deployed application | Must be demonstrated after deployment | PENDING |
| Persistence after cloud restart/redeployment | No cloud database or host available | PENDING |
| Recovery rehearsal against isolated cloud database | No authorized cloud database available | NOT EXECUTED |

**Important:** A successful local test or CI run is not evidence of a successful cloud deployment. Do not mark AC-012 verified until the approved deployed workflows have actually been demonstrated.

## 2. Demonstration sequence

Use this sequence when the cloud environment becomes available. Use fictional accounts and disposable event data. Do not expose passwords, connection strings, participant information, or private configuration.

| Order | Demonstration | Expected evidence |
|---|---|---|
| 1 | Repository and build | Clone, restore, build, and test commands complete successfully |
| 2 | Continuous Integration | GitHub Actions CI run is successful; show the 82-test result |
| 3 | Release provenance | Show the tested commit, downloaded ZIP, and matching SHA-256 |
| 4 | Deployment | Show the approved deployment workflow and successful remote release |
| 5 | UC-001 | Browse, search, filter, paginate, and open Event Details |
| 6 | UC-002 | Register a new account, log in, access protected functionality, and log out |
| 7 | UC-003 | Register as a Participant and verify the resulting availability |
| 8 | UC-004 | View registrations, cancel a registration, and verify released capacity |
| 9 | UC-005 | Manage owned Events; create a Draft, publish, edit, cancel, and delete an eligible Draft |
| 10 | UC-006 | Show an Organizer's registrations, registration count, and remaining capacity |
| 11 | UC-007 | Demonstrate Administrator Organizer-role and Category management |
| 12 | UC-008 | Show the cross-owner Administrator Event list, pagination, and eligible cancellation |
| 13 | Persistence | Refresh or perform an approved restart/redeployment and verify records remain |
| 14 | Security and operations | Show authorization refusal, controlled error behavior, and redacted operational evidence |

**Current limitation:** Items 1–3 have CI/release evidence. Items 4–14 require the deployed application and must remain pending until observed.

## 3. Request-to-database architecture explanation

The application uses ASP.NET Core MVC with Razor Views, ASP.NET Core Identity, Entity Framework Core, and SQL Server.

The request path is:

1. A browser sends an HTTP request to the ASP.NET Core application.
2. Middleware handles HTTPS, routing, authentication, authorization, and applicable request controls.
3. MVC routes the request to the appropriate controller action.
4. The controller validates the request and applies role, ownership, and business-rule checks.
5. Entity Framework Core performs the required database operations.
6. SQL Server persists or retrieves the data.
7. The controller returns a Razor View or an appropriate HTTP response.
8. The browser renders the response.

### Important architectural boundaries

- **Application authorization:** Identity roles and controller authorization determine which application operations an actor may perform.
- **Ownership:** Organizer operations are scoped to the authenticated Organizer's own Events, subject to the documented UC-006 read exception.
- **Database authority:** The application runtime should use a restricted SQL identity, not the SQL administrator or migration identity.
- **Schema changes:** Migrations must be reviewed and executed through a separately authorized process.
- **Deployment identity:** GitHub Actions should authenticate to Azure through OIDC rather than a stored Azure client secret or publish profile.
- **Release integrity:** The deployed ZIP must correspond to the tested commit and verified artifact checksum.

## 4. Architectural defense questions

### Why use ASP.NET Core MVC and Razor?

The project uses server-rendered MVC pages, which provide a clear separation between controllers, domain models, data access, and views. This follows the project requirements without introducing an unnecessary client-side framework.

### Why use SQL Server and Entity Framework Core?

CEMS requires relational persistence, relationships, constraints, and transactional operations. EF Core provides the application data-access layer while SQL Server enforces relational integrity.

### Why use isolated relational integration tests?

The tests need to exercise real SQL Server behavior, including transactions, constraints, and persistence. An in-memory substitute would not provide equivalent evidence for those behaviors.

### Why separate CI and deployment?

CI verifies that a particular source revision restores, builds, passes tests, and produces a release artifact. Deployment should only proceed after the required CI job succeeds and the artifact is verified.

### Why use an exact release artifact?

Deploying the exact artifact produced by the successful CI run preserves provenance. Rebuilding independently during deployment could produce a different package from the one that passed verification.

### Why use OIDC?

OIDC allows GitHub Actions to obtain authorized Azure access without storing a long-lived Azure client secret or publishing profile in the repository.

### Why separate SQL identities?

The SQL administrator provisions the server and database. A migration identity applies approved schema changes. The runtime identity performs only the data operations required by the application. These authorities should not be combined.

### Why not run migrations automatically at every application startup?

Unconditional startup migrations give the runtime process schema-changing authority and can create unsafe deployment behavior. Schema changes should be reviewed, authorized, and coordinated with the application release.

### Why does a ZIP rollback not necessarily restore the database?

The application package and database schema are separate release components. Replacing an older ZIP does not reverse a migration or restore deleted database records. Recovery must consider application compatibility, migration history, and a valid database backup.

### What is the current deployment limitation?

The Azure for Students subscription applies a region policy that prevents creation of the required SQL resources in the regions tested so far. The project has not been upgraded to Pay-As-You-Go, and no paid overage has been authorized. Cloud deployment therefore remains blocked rather than falsely reported as successful.

## 5. Exercise — Compare deployment approaches

| Approach | Provisioning, migration, deployment, and verification | Advantage | Limitation |
|---|---|---|---|
| Manual | An operator performs each operation in the appropriate portal or command-line tool | Direct control and visible decisions | More manual steps and greater risk of inconsistent repetition |
| Hybrid | Infrastructure is approved and provisioned manually; CI builds and tests; a gated workflow deploys the verified artifact | Balances human approval with repeatable automation | Requires correct identity, configuration, and deployment workflow setup |
| Automated | Infrastructure, configuration, schema preparation, deployment, and verification are orchestrated through authorized automation | Repeatable and auditable end-to-end process | Requires tested scripts, secure identities, dependency ordering, and reliable recovery |
| AI agent-assisted | An agent proposes or edits infrastructure and workflow changes; humans review them and authorized automation executes approved changes | Can accelerate analysis and implementation | Generated changes may be unsafe or incorrect; an agent does not automatically possess Azure authorization |

**Selected approach:** Hybrid deployment is the intended first delivery path. The CI portion is implemented and verified. The Azure deployment portion remains blocked.

Typing an Azure CLI command manually is not the same as an automated pipeline. A pipeline requires an authorized workflow to execute the command under a controlled identity, with defined inputs, dependencies, failure gates, and recorded evidence.

## 6. Exercise — Diagnose a blocked release

A deployment must depend on successful CI.

Expected failure behavior:

1. A test fails in the CI job.
2. The CI job reports failure.
3. The deployment job cannot proceed because its CI prerequisite did not succeed.
4. The failure is investigated; the test or implementation is corrected for a valid reason.
5. CI is executed again.
6. Deployment becomes eligible only after the required checks pass.

**CEMS evidence:** The successful GitHub Actions run completed with 82 passing tests and produced the release artifact. An intentionally failed test run and subsequent corrected run have not been recorded as exercise evidence.

Do not introduce a failure into the production application or alter a test's expected result merely to make the pipeline green.

For a migration failure, the same principle applies: the deployment must remain blocked. Investigate schema compatibility and migration execution in an authorized isolated database rather than damaging a live database.

## 7. Exercise — Review an AI-generated infrastructure change

Any proposed Bicep, workflow, or deployment script must be reviewed before execution.

Review at least these three areas:

| Review area | Unsafe example | Required correction |
|---|---|---|
| Cost | A paid App Service plan or SQL overage is enabled without approval | Verify the actual SKU and estimated cost; stop if the selection exceeds authorization |
| Permissions | A deployment identity receives broad subscription-level Owner permissions | Restrict its role and scope to the required deployment resources |
| Secrets | A password, connection string, or client secret is committed to source control | Use an approved secret store or protected workflow configuration; never commit secret values |

Additional checks:

- Confirm resource names, region, runtime, and subscription.
- Confirm that the proposed infrastructure is compatible with the actual project and .NET 10 target.
- Confirm that network access is restricted.
- Confirm that SQL runtime and migration identities are separate.
- Confirm that the workflow does not disable tests or bypass CI.
- Confirm that no destructive database operation is introduced.
- Validate templates and workflow syntax before requesting resource creation.

**Current evidence:** The infrastructure contract and security boundaries are documented in `docs/Deployment-Architecture.md`. No Bicep deployment or AI-generated infrastructure change has been executed or validated against Azure.

## 8. Exercise — Rehearse recovery

Recovery must consider both the application artifact and database state.

### Recovery checklist

- [ ] Identify the last known-good application ZIP.
- [ ] Verify its SHA-256 checksum.
- [ ] Identify the source commit and successful CI run.
- [ ] Identify the current database schema and migration history.
- [ ] Identify the latest approved database backup and its recovery point.
- [ ] Confirm that the selected application version is compatible with the database schema.
- [ ] Restore the database only into an authorized isolated recovery environment.
- [ ] Restore or deploy the selected application artifact.
- [ ] Verify authentication, public catalog, protected workflows, and persistence.
- [ ] Record the observed outcome and any remaining limitations.

**Current evidence:** The downloaded CI release ZIP has a verified checksum. There is no deployed Azure database or cloud backup available for an actual cloud restore rehearsal.

**Recovery rehearsal status:** NOT EXECUTED — blocked by the absence of an authorized cloud database and backup.

Replacing the application ZIP alone does not undo database migrations. If the schema has changed, recovery requires a compatible application/database combination or an approved database restoration procedure.

## 9. Final readiness checklist

| Item | Status |
|---|---|
| CI workflow implemented and executed | VERIFIED |
| 82 automated tests passed in CI | VERIFIED |
| Release ZIP and SHA-256 downloaded and matched | VERIFIED |
| Deployment architecture documented | COMPLETE |
| Deployment strategy comparison documented | COMPLETE |
| Infrastructure and identity boundaries documented | COMPLETE |
| Demonstration and defense prepared | COMPLETE — REHEARSAL DOCUMENT |
| Intentional CI failure exercise captured | NOT EXECUTED |
| AI-generated infrastructure change reviewed | NOT EXECUTED |
| Azure SQL and App Service provisioned | BLOCKED |
| Deployment workflow and OIDC configured | PENDING |
| Live UC-001–UC-008 demonstration | PENDING |
| Cloud persistence and recovery evidence | PENDING |
| AC-012 cloud acceptance | NOT VERIFIED |

## 10. Final decision

The CEMS source repository, CI workflow, automated regression evidence, and Release artifact are available. The deployment architecture, operational boundaries, and midterm defense are documented.

The Azure subscription restriction prevents the required SQL provisioning in the tested regions. The project will not bypass that restriction by upgrading the subscription or enabling unapproved billing.

Cloud deployment, live acceptance, and recovery verification remain outstanding. They must be completed only after an approved and available Azure environment is established.

**No live deployment is claimed by this document.**

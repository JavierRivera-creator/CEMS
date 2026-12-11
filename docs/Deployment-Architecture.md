# CEMS — Deployment Architecture and DevOps Decisions

**Project:** Campus Events Management System
**Lesson:** 10 — Cloud Deployment, DevOps, and Midterm Delivery
**Last updated:** December 11, 2026
**Application framework:** ASP.NET Core MVC / Razor, .NET 10
**Database:** SQL Server with Entity Framework Core

## 1. Purpose

This document records the deployment architecture, DevOps strategy, Infrastructure as Code boundaries, and automation decisions for CEMS.

The intended hosting architecture separates the web application from its persistent relational database. Deployment of application files must not destroy or recreate application data.

The approved application architecture remains unchanged.

## 2. Deployment architecture

The intended production architecture is:

```text
Developer
   |
   v
GitHub repository
   |
   v
GitHub Actions CI
   |
   +--> Restore
   +--> Release build
   +--> SQL Server relational tests
   +--> HTTP integration tests
   +--> Publish
   +--> Release ZIP + SHA-256
   |
   v
Approved deployment gate
   |
   +--> Reviewed database schema preparation
   |
   +--> Deploy exact tested Release artifact
   |
   v
ASP.NET Core CEMS Web App
   |
   v
SQL Server database
```

The database is persistent application state. The Release ZIP contains application files and must not be treated as a database backup.

## 3. Deployment strategy comparison

| Strategy | Infrastructure responsibility | Application delivery | Advantages | Limitations |
|---|---|---|---|---|
| Manual | Operator provisions resources through the cloud portal | Operator uploads the tested ZIP | Clear human control and easy initial inspection | More manual steps and greater risk of configuration drift |
| Hybrid | Operator provisions and configures resources | GitHub Actions builds, tests, and deploys | Automated quality gate with human-controlled infrastructure | Provisioning and database preparation remain operational responsibilities |
| Automated | Infrastructure as Code and approved scripts provision resources | GitHub Actions executes gated provisioning and deployment | Repeatability, reviewable configuration, and reduced manual work | Requires tested scripts, protected identities, cost controls, and recovery procedures |
| AI agent-assisted | Human-approved IaC and infrastructure changes proposed by an agent | Authorized GitHub Actions workflows execute approved changes | Faster development and review of automation | Agent output must be reviewed; it does not automatically possess cloud authorization |

### Current CEMS decision

The hybrid approach is the selected implementation direction.

The GitHub Actions CI quality gate is implemented and has completed successfully. Release packaging and checksum verification have also been completed.

The Azure deployment stage remains blocked because the Azure for Students subscription has not allowed creation of the required SQL server and database.

No live deployment is claimed.

## 4. Infrastructure as Code contract

Infrastructure as Code (IaC) describes the desired infrastructure in version-controlled files.

For Azure, Bicep is the proposed declarative infrastructure language.

A future CEMS infrastructure implementation should describe the following resources and settings:

| Resource or setting | Intended configuration | Required review |
|---|---|---|
| Resource group | Existing approved `rg-cems-student` | Confirm ownership and allowed region |
| App Service plan | Windows Free F1, if eligible and supported | Confirm availability and cost before deployment |
| Web App | ASP.NET Core application using a compatible .NET 10 runtime | Verify runtime support and startup |
| SQL logical server | Approved Azure SQL server | Verify subscription access and region |
| SQL database | Approved SQL database offer | Verify free limits, capacity, and billing behavior |
| HTTPS | Required for public application access | Verify TLS and HTTPS-only configuration |
| SQL networking | Restricted access from the approved application environment | No broad firewall access |
| Application settings | Nonsecret settings and protected connection configuration | No credentials committed to source control |

### 4.1 Required parameters

A future Bicep template should receive its environment-specific values as parameters:

- Azure region.
- Web App name.
- SQL logical server name.
- Database name.
- Supported Windows runtime identifier.
- SQL administrator username.
- SQL administrator password through a protected deployment mechanism.

Passwords and connection strings must never be stored as ordinary template values, committed parameter files, or workflow output.

### 4.2 Idempotency

Infrastructure provisioning must be repeatable.

A second deployment of the same approved template should converge on the intended resources instead of creating duplicate resources or destroying persistent application data.

Idempotency must be verified in an authorized environment. It is not assumed merely because a Bicep template exists.

### 4.3 Current IaC status

No executable infrastructure template has been deployed or validated against the student subscription.

The example resource configuration in Lesson 10 is a candidate, not proof that its API versions, free-tier settings, region, or runtime are supported by this subscription.

**Status:** PARTIAL — infrastructure contract documented; executable provisioning deferred until an approved environment is available.

## 5. Identity and authority boundaries

CEMS must maintain distinct identities and responsibilities.

| Identity | Responsibility | Must not receive |
|---|---|---|
| Azure provisioning identity | Create or update approved cloud resources | Unrestricted application-data access by default |
| GitHub deployment identity | Deploy the approved application artifact | SQL administrator privileges |
| SQL migration identity | Apply explicitly approved schema changes | General cloud resource ownership |
| SQL runtime identity | Read and write application records | Schema administration or server ownership |
| CEMS Administrator | Manage authorized application features | Azure subscription or infrastructure privileges |

The application runtime must not execute schema migrations using its ordinary runtime identity.

Database migration is a separately reviewed and authorized operation.

The deployment pipeline must deploy the exact Release artifact produced by the successful CI run.

## 6. GitHub Actions security model

The current CI workflow is:

`.github/workflows/cems-ci.yml`

It performs:

1. Repository checkout.
2. .NET 10 SDK installation.
3. SQL Server LocalDB startup.
4. Solution restore.
5. Release build.
6. Relational and HTTP integration tests.
7. TRX evidence upload.
8. Release publication.
9. ZIP packaging and SHA-256 calculation.
10. Release artifact upload.

### Required future deployment protections

Before enabling cloud deployment:

- Restrict deployment to the approved repository and branch.
- Use GitHub-to-Azure OIDC federation instead of a stored publish profile or long-lived client secret.
- Give only the deployment job the required OIDC token permission.
- Require successful CI before deployment.
- Verify the artifact digest and source commit.
- Serialize deployments where necessary.
- Keep migration execution separate from ordinary application deployment.
- Run an HTTPS smoke test after deployment.
- Record the workflow run, deployed commit, URL, and observed result.

Pull-request CI must not receive Azure deployment credentials.

## 7. AI-assisted deployment governance

An AI coding agent may inspect the repository and propose infrastructure templates, scripts, documentation, or workflow changes.

It does not automatically inherit Azure Portal authentication or authorization.

Any AI-generated change must be reviewed before merging.

The review must verify:

- No unapproved paid resources.
- No changes to the accepted application architecture.
- No disabled tests or bypassed CI gates.
- No exposed passwords, tokens, or connection strings.
- No unrestricted SQL firewall rules.
- No use of the application runtime identity for migrations.
- No destructive database or resource-group operations.
- No claims of successful deployment without observed workflow evidence.

A generated pull request is not proof of deployment. A manually initiated workflow must be recorded as operator-initiated, not agent-executed.

## 8. Current Azure provisioning decision

The Azure for Students subscription has an active student offer, but SQL resource creation has been rejected by subscription region and service-access restrictions.

The resource group `rg-cems-student` exists. A usable SQL logical server, database, and App Service have not been provisioned.

The subscription was not upgraded to Pay-As-You-Go.

Overage billing was not enabled.

**Decision:** Keep the student subscription within its current cost and authorization boundaries. Reassess the approved hosting option before provisioning more resources.

## 9. Completion checklist

| Activity | Status |
|---|---|
| GitHub repository and lesson branches | COMPLETED |
| Reusable CI workflow | COMPLETED |
| Successful CI execution | COMPLETED |
| Release ZIP artifact | COMPLETED |
| SHA-256 verification | COMPLETED |
| Deployment architecture documented | COMPLETED |
| IaC infrastructure contract documented | COMPLETED |
| Executable Bicep provisioning | DEFERRED |
| Azure OIDC federation | BLOCKED |
| Azure SQL database | BLOCKED |
| App Service provisioning | NOT STARTED |
| Automated database migration | NOT STARTED |
| Cloud application deployment | BLOCKED |
| Live HTTPS acceptance | NOT STARTED |

## 10. Final decision

CEMS has a working automated CI quality gate and a verified Release artifact.

The next deployment milestone requires an approved cloud environment, a compatible persistent SQL database, protected deployment identity, separate database migration authority, and successful live acceptance testing.

Until those conditions are satisfied, the hybrid deployment path remains partially implemented and production deployment acceptance remains pending.

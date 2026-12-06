# GoodVote — Political Accountability & Candidate Platform

## System Architecture and Technical Design Report

**Prepared by:** Kevin Kluka  
**Date:** December 2026

---

## Table of Contents

1. [Introduction](#1-introduction)
   - [1.1 Context and Background](#11-context-and-background)
   - [1.2 Problem Statement and Project Objectives](#12-problem-statement-and-project-objectives)
2. [Technology Stack and Architectural Rationale](#2-technology-stack-and-architectural-rationale)
   - [2.1 Presentation Tier: Angular 22 & TypeScript 6](#21-presentation-tier-angular-22--typescript-6)
   - [2.2 Application Tier: ASP.NET Core (.NET 10) & EF Core](#22-application-tier-aspnet-core-net-10--ef-core)
   - [2.3 Data and Identity Tier: PostgreSQL & Supabase Auth](#23-data-and-identity-tier-postgresql--supabase-auth)
   - [2.4 SOLID Design Principles & Repository Governance](#24-solid-design-principles--repository-governance)
3. [Deployment Architecture](#3-deployment-architecture)
   - [3.1 Selected Production Stack (Vercel + Railway + Supabase)](#31-selected-production-stack-vercel--railway--supabase)
   - [3.2 Layer Responsibilities](#32-layer-responsibilities)
   - [3.3 Rationale for the Selected Topology](#33-rationale-for-the-selected-topology)
4. [Deployment Strategy and CI/CD](#4-deployment-strategy-and-cicd)
   - [4.1 Atomic Production Deploy Pipeline (GitHub Actions)](#41-atomic-production-deploy-pipeline-github-actions)
   - [4.2 Data Tier Schema Management via EF Core Migrations](#42-data-tier-schema-management-via-ef-core-migrations)
5. [Security and Access Control](#5-security-and-access-control)
   - [5.1 Application-Level Authorization and Ownership Enforcement](#51-application-level-authorization-and-ownership-enforcement)
   - [5.2 Data-Level Integrity and Cross-Origin Protection (Defense in Depth)](#52-data-level-integrity-and-cross-origin-protection-defense-in-depth)
   - [5.3 Transport Layer Security and Cryptographic Controls](#53-transport-layer-security-and-cryptographic-controls)
   - [5.4 Compliance, Transparency, and Risk Mitigation](#54-compliance-transparency-and-risk-mitigation)
6. [System Architecture Topology](#6-system-architecture-topology)
7. [Frontend Architecture and Navigation](#7-frontend-architecture-and-navigation)
   - [7.1 Unauthenticated Routes (Access Flow – No Navbar)](#71-unauthenticated-routes-access-flow--no-navbar)
   - [7.2 Authenticated Routes (Guarded Workspace Context – With Navbar)](#72-authenticated-routes-guarded-workspace-context--with-navbar)
8. [Implementation and Project Structure](#8-implementation-and-project-structure)
   - [8.1 Local Development Environment](#81-local-development-environment)
   - [8.2 Repository & Application Directory Structure](#82-repository--application-directory-structure)
   - [8.3 Database Schema and Entity Relationships](#83-database-schema-and-entity-relationships)
9. [Implementation: Decoupled Authentication Architecture](#9-implementation-decoupled-authentication-architecture)
   - [9.1 Identity Provider: Supabase Auth](#91-identity-provider-supabase-auth)
   - [9.2 Frontend Security: Angular 22](#92-frontend-security-angular-22)
   - [9.3 Backend Security: ASP.NET Core API (.NET 10)](#93-backend-security-aspnet-core-api-net-10)
   - [9.4 Data Tier: PostgreSQL & Entity Framework Core](#94-data-tier-postgresql--entity-framework-core)
10. [Testing Strategy and Code Coverage](#10-testing-strategy-and-code-coverage)
    - [10.1 Cross-Stack Testing Principles](#101-cross-stack-testing-principles)
    - [10.2 Frontend Testing & V8 Coverage (Vitest + Playwright)](#102-frontend-testing--v8-coverage-vitest--playwright)
    - [10.3 Backend Testing & Coverlet Coverage (xUnit + Moq + SQLite)](#103-backend-testing--coverlet-coverage-xunit--moq--sqlite)
    - [10.4 Unified Local Runner & CI Coverage Artifacts](#104-unified-local-runner--ci-coverage-artifacts)
11. [User Stories, Election Governance & Product Roadmap](#11-user-stories-election-governance--product-roadmap)
    - [11.1 Election Authority Governance Model](#111-election-authority-governance-model)
    - [11.2 Flexible Multi-Level Election & Position Format](#112-flexible-multi-level-election--position-format)
    - [11.3 Multi-Facet Voter Discovery & Belief Filtering](#113-multi-facet-voter-discovery--belief-filtering)
    - [11.4 Agenda & Promise Tracking Ledger](#114-agenda--promise-tracking-ledger)
    - [11.5 Future Vision: Identity Verification & Safe Digital Voting](#115-future-vision-identity-verification--safe-digital-voting)

---

## 1. Introduction

A democracy breaks down when voters are uninformed. Meaningful democratic choice depends on citizens being able to clearly see who candidates are, what concrete policies they stand for, and whether elected representatives follow through on their commitments. Yet in the modern political landscape, citizens face major obstacles in identifying and tracking the true agendas of political candidates. Voting campaigns are largely driven by simplified marketing that highlights party slogans rather than concrete plans, while media channels frequently amplify polarized highlights instead of neutral, in-depth policy presentations—leaving voters with a fragmented view of their potential representatives.

This information deficit is worsened by the outsized role of campaign finance, political advertising, and online influencer persuasion. The high cost of political ads creates an uneven playing field that heavily favors wealthy candidates or those backed by major investors, while social-media influencers and partisan commentary increasingly push ready-made political opinions onto audiences instead of letting citizens evaluate the facts for themselves. GoodVote's long-term vision is to help eliminate the need for paid political advertising, excessive campaign spending, and one-sided online political influencing: every citizen should form their own independent political opinion directly from neutral facts, stated agendas, and verified actions—while still encouraging genuine, respectful public conversation about politics. Consequently, replacing ad-driven persuasion with structured transparency allows voters both to compare candidates fairly before election day and to hold politicians accountable to their original promises once they take office.

To address both the informed-voter gap and the financial imbalance of modern campaigning, there is a critical need for a neutral, accessible medium that bypasses traditional campaign financing. This report documents the architecture, security model, deployment pipeline, and automated testing strategy of **GoodVote**, a centralized political accountability platform designed to keep voters informed and level the political playing field.

The core objectives of the platform are:

- **Equitable Candidate Presentation:** Provide a standardized, neutral space where all candidates can create a verified candidacy profile, present their biography, policy agenda, and core topic keywords equally, and link professional networks such as LinkedIn without the unfair advantage of high-budget advertising.
- **Agenda Tracking & Accountability:** Establish a clear, public baseline of candidates' stated goals and commitments—and enable transparent party affiliations and structured election visibility—so citizens can compare promises against real actions and make informed voting decisions.

### 1.1 Context and Background

To ensure data integrity, public accessibility, and clean separation of concerns, GoodVote follows a 3-tier architecture dividing the system into three logical and physical layers:

- **Presentation tier:** An Angular 22 Single-Page Application (SPA) hosted on Vercel (`goodvote.vercel.app`), providing the candidate directory dashboard, candidacy profile management, political party creation, election scheduling, internationalization (i18n), and reactive light/dark theming.
- **Application tier:** A containerized ASP.NET Core (.NET 10) RESTful Web API deployed on Railway (`goodvote.up.railway.app`), enforcing domain business rules, asymmetric JWT validation, candidacy verification, and an N-tier Controller–Service–Repository architecture.
- **Data and Identity tier:** Hosted on Supabase (`klxqudikgnngioanwfyf.supabase.co`) across development and production, combining a managed PostgreSQL database (accessed via Entity Framework Core Code-First migrations) with Supabase Auth for decoupled identity and session management.

### 1.2 Problem Statement and Project Objectives

Building a reliable civic platform requires decoupled authentication, strict access control distinguishing general authenticated users from registered candidates (for example, restricting political party creation exclusively to verified candidates), deterministic automated verification across both tiers, and low-friction continuous deployment.

The objective of this document is to present the chosen technology stack, production deployment architecture, security controls, database model, and automated test and coverage framework implemented in the GoodVote repository.

---

## 2. Technology Stack and Architectural Rationale

GoodVote uses a strongly typed, composable full-stack architecture selected for maintainability, strict contract safety between frontend and backend, and low operational overhead.

| Tier | Selected Technology | Primary Role |
| :--- | :--- | :--- |
| **Presentation** | Angular 22, TypeScript 6, SCSS, `@ngx-translate/core`, `@supabase/supabase-js` | SPA routing, reactive forms, Signals state/theming, i18n, Supabase Auth client |
| **Application** | ASP.NET Core (.NET 10), Entity Framework Core 10, `Npgsql`, `JwtBearer` | Stateless REST API, domain services, N-tier repositories, OIDC/JWKS validation |
| **Data & Identity** | Supabase PostgreSQL & Supabase Auth | Relational storage (UUIDs, `text[]`, unique indexes, cascade FKs) & identity provider |
| **Quality & Testing** | Vitest 4 + Playwright + V8 Coverage; xUnit + Moq + SQLite EF Core + Coverlet | Fast isolated unit tests, relational integration tests, HTML/Cobertura/LCOV reports |

### 2.1 Presentation Tier: Angular 22 & TypeScript 6

For a platform centered around structured forms, guarded workflows, and a candidate directory, Angular 22 provides an opinionated, batteries-included framework without stitching together fragmented third-party libraries:

- **Built-in Dependency Injection (`inject()`):** Encapsulates authentication, API communication, and UI state into modular singleton services (`AuthService`, `CandidateService`, `PartyService`, `ElectionService`, and `ThemeService`).
- **Typed Reactive Forms & Custom Validators:** `ReactiveFormsModule` and `FormBuilder.nonNullable` cleanly manage complex states—such as toggling between creating, editing, and deleting a candidacy profile or enforcing cross-field date range validation (`dateRangeValidator`) when scheduling elections.
- **Modern Reactive Primitives & Localization:** Uses Standalone Components, Angular Signals (`signal`, `effect`) for UI and theme state, lazy-loaded routes (`loadComponent`), functional route guards (`CanActivateFn`), functional HTTP interceptors (`HttpInterceptorFn`), and preloaded i18n via `@ngx-translate/core` and `provideAppInitializer`.

### 2.2 Application Tier: ASP.NET Core (.NET 10) & EF Core

ASP.NET Core on .NET 10 provides enterprise-grade performance, native security middleware, and clean relational persistence:

- **Clean N-Tier Separation & Built-in Middleware:** Native Dependency Injection, strict CORS configuration, OpenAPI metadata, and asymmetric OIDC/JWKS JWT Bearer validation are built directly into the framework.
- **Relational Mapping & LINQ:** Entity Framework Core cleanly handles GoodVote's relational constraints—enforcing a unique 1-to-1 user-to-candidate relationship alongside the many-to-many join table (`CandidateProfilePoliticalParty`) using change tracking and `AttachRange`, while LINQ projects entities cleanly into `CandidateDto` contracts.
- **Shared Static Typing & Runtime Efficiency:** Strong typing and `async`/`await` align closely with TypeScript DTOs on the frontend, and .NET 10 delivers a compact memory footprint inside multi-stage Linux Docker containers on Railway.

### 2.3 Data and Identity Tier: PostgreSQL & Supabase Auth

Supabase provides both managed PostgreSQL persistence and decoupled user authentication on a single platform:

- **PostgreSQL Relational Strengths:** Natively supports UUID primary keys, primitive array columns (`text[]` for candidate `KeyWords`), strict unique indexes (`CandidateProfiles.UserId`), and cascade-delete foreign keys on join tables via `Npgsql.EntityFrameworkCore.PostgreSQL`.
- **Decoupled Identity (Supabase Auth):** Offloads user registration, password hashing, email verification, and password recovery directly to Supabase's isolated `auth.users` schema, issuing asymmetrically signed JWTs verified by ASP.NET Core via OIDC public keys.

### 2.4 SOLID Design Principles & Repository Governance

To keep both tiers modular, testable, and consistent across human and AI-assisted contributions, the repository codifies cross-stack and tier-specific SOLID rules in dedicated agent guides (`AGENTS.md`, `Frontend/AGENTS.md`, and `Backend/AGENTS.md`):

- **Single Responsibility (SRP):** Controllers only handle HTTP/JWT claim extraction and status mapping; services own domain rules; repositories own EF Core queries; Angular feature components orchestrate UI while services own HTTP/state.
- **Open/Closed (OCP):** Cross-cutting behavior is composed through Angular functional guards/interceptors, pure form validators, and ASP.NET Core DI services/middleware rather than branching monoliths.
- **Liskov Substitution (LSP):** Repository and service contracts enforce consistent nullability and domain exception semantics (`InvalidOperationException` → `409`, `KeyNotFoundException` → `404`, `UnauthorizedAccessException` → `403`, `ArgumentException` → `400`).
- **Interface Segregation (ISP):** Interfaces are scoped per domain aggregate (`ICandidateRepository`, `IPartyRepository`, `IElectionRepository`) with operation-specific DTOs (`CreateCandidateDto` vs. `CandidateDto`).
- **Dependency Inversion (DIP):** Controllers depend on `I*Service`, services depend on `I*Repository` (bound solely in `Program.cs`), and Angular components depend on injected services (`inject(...)`), making every layer cleanly mockable in unit tests.

---

## 3. Deployment Architecture

### 3.1 Selected Production Stack (Vercel + Railway + Supabase)

GoodVote is deployed on a composable cloud stack tailored to an Angular SPA, a Dockerized .NET 10 API, and managed PostgreSQL with OIDC authentication:

| Layer | Provider | Production Endpoint / Resource | Estimated Cost |
| :--- | :--- | :--- | :--- |
| **Presentation (SPA)** | Vercel | `https://goodvote.vercel.app` | $0–$20/mo |
| **Application (API)** | Railway | `https://goodvote.up.railway.app` (Docker `:8080`) | ~$5–$20/mo |
| **Data & Identity** | Supabase | `https://klxqudikgnngioanwfyf.supabase.co` | $0–$25/mo |
| **Total** | | Free/Hobby for MVP; Pro tiers at scale | **~$0–$65/mo** |

### 3.2 Layer Responsibilities

- **Presentation Layer — Vercel:** Serves the compiled Angular 22 production bundle, lazy-loaded route chunks, i18n JSON bundles (`assets/i18n/`), and custom SVG icons over a global CDN with automated SSL and instant cache invalidation.
- **Application Processing Layer — Railway:** Builds and runs the multi-stage `Backend/Dockerfile`. Stage 1 compiles and publishes the C# project in `Release` mode using `mcr.microsoft.com/dotnet/sdk:10.0`; Stage 2 runs the published output in `mcr.microsoft.com/dotnet/aspnet:10.0` exposing port `8080` (`ASPNETCORE_HTTP_PORTS=8080`). Because `Backend.Tests/` lives as a sibling project outside `Backend/`, the Docker build context remains minimal and clean.
- **Data Persistence & Identity Layer — Supabase:** Hosts both Supabase Auth (user identity, password resets, asymmetric JWT signing keys) and the PostgreSQL database (`CandidateProfiles`, `PoliticalParties`, `Elections`, and `CandidateProfilePoliticalParty`) with automated backups and TLS encryption.

### 3.3 Rationale for the Selected Topology

This stack was chosen over heavier cloud providers (such as raw AWS/Azure VPC setups) and edge-isolate platforms for four practical reasons:

1. **Native .NET 10 Docker Support:** Railway natively builds and hosts standard multi-stage ASP.NET Core containers without forcing a rewrite to JavaScript edge runtimes.
2. **Minimal DevOps Overhead:** Eliminates manual VPC networking, IAM boilerplate, NAT gateways, and separate identity-provider wiring—Supabase supplies managed PostgreSQL and OIDC/JWT Auth out of the box.
3. **Predictable Low Cost:** Supports a near-zero baseline during MVP development and scales cleanly with usage-based container billing.
4. **Unified CLI Deployment:** Both Railway (`@railway/cli`) and Vercel (`vercel`) integrate directly into a single atomic GitHub Actions workflow.

---

## 4. Deployment Strategy and CI/CD

### 4.1 Atomic Production Deploy Pipeline (GitHub Actions)

To keep the Angular frontend and ASP.NET Core backend strictly synchronized—preventing runtime breakages from mismatched DTO contracts—pushes to `main` trigger a centralized **Atomic Production Deploy** workflow (`.github/workflows/deploy.yml`). Both tiers must compile and pass automated tests with coverage in parallel before any deployment occurs.

#### 1. Frontend CI Validation (`build-frontend`)
Runs on `ubuntu-latest` with Node.js 22 (`actions/setup-node@v5`) inside `./Frontend`:
- Performs a clean install via `npm ci`.
- Runs `npm run build` to verify TypeScript 6 compilation, strict Angular templates, and bundle size budgets.
- Runs `npm run test:ci` (`ng test --watch=false --browsers=chromium --no-progress --coverage`), executing all unit/component tests in headless Chromium with enforced coverage thresholds.
- Uploads `Frontend/coverage/goodvote-frontend/` as the `frontend-coverage-report` workflow artifact.

#### 2. Backend CI Validation (`build-backend`)
Runs concurrently on `ubuntu-latest` with .NET 10 (`actions/setup-dotnet@v5`, `dotnet-version: "10.0.x"`):
- Restores and compiles the full solution (`dotnet restore GoodVote.sln` and `dotnet build GoodVote.sln --no-restore --configuration Release`).
- Executes `Backend.Tests` with Coverlet code coverage (`dotnet test Backend.Tests/Backend.Tests.csproj --no-build --configuration Release --collect:"XPlat Code Coverage" --settings Backend.Tests/coverlet.runsettings --results-directory Backend.Tests/TestResults`).
- Generates an HTML and text/Markdown summary coverage report via `dotnet-reportgenerator-globaltool` (`Backend.Tests/CoverageReport/`) and uploads it as the `backend-coverage-report` artifact.

#### 3. Synchronized Production Promotion (`deploy-everything`)
Declares `needs: [build-frontend, build-backend]`, blocking deployment if either tier fails compilation, tests, or coverage thresholds:
- **Sequential Backend Deployment (Railway CLI):** Installs `@railway/cli` and runs `railway up --service goodvote` authenticated via `RAILWAY_TOKEN`, waiting until Railway builds `Backend/Dockerfile` and starts the container healthily. If backend deployment fails, frontend promotion is aborted immediately.
- **Frontend Promotion (Vercel CLI):** Runs `npx vercel --prod --token ${{ secrets.VERCEL_TOKEN }} --yes` (using `VERCEL_ORG_ID` and `VERCEL_PROJECT_ID`) to atomically publish the new Angular build.

### 4.2 Data Tier Schema Management via EF Core Migrations

Database schema evolution on the Supabase PostgreSQL instance is managed through Entity Framework Core Code-First migrations stored in `Backend/Migrations/`:

- Changes to C# domain models (`CandidateProfile`, `PoliticalParty`, `Election`) and fluent configurations in `AppDbContext.cs` are captured as versioned migrations (e.g., `20260826062709_InitialCreate.cs`).
- Applying migrations keeps tables, primary keys, unique indexes (`IX_CandidateProfiles_UserId`), and cascade foreign keys strictly synchronized with the C# models.

---

## 5. Security and Access Control

GoodVote enforces defense-in-depth security combining decoupled Supabase authentication, stateless asymmetric JWT validation, service-layer authorization, and database-level constraints.

### 5.1 Application-Level Authorization and Ownership Enforcement

All controllers (`CandidateController`, `PartyController`, `ElectionController`, and `UserController`) are decorated with `[Authorize]` by default:

- **Public vs. Protected Endpoints:** Only the candidate directory listing (`GET /api/candidate/all`) is decorated with `[AllowAnonymous]` for public discovery. All other endpoints require a valid Bearer JWT.
- **Zero-Trust Identity-Scoped Ownership:** Profile creation (`POST /api/candidate`), updates (`PUT /api/candidate`), and deletions (`DELETE /api/candidate`) never accept a target `userId` from the request body. Controllers extract the caller's UUID strictly from the validated JWT `sub` claim (`ClaimTypes.NameIdentifier`), ensuring users can only mutate their own profile.
- **Candidacy Gatekeeping for Political Parties:** Founding a party (`POST /api/party`) requires an existing candidate profile. `PartyService.CreatePartyAsync` looks up the caller via `ICandidateRepository.GetByUserIdAsync(userId)`; if absent, it throws `UnauthorizedAccessException`, which `PartyController` maps to `403 Forbidden`.

### 5.2 Data-Level Integrity and Cross-Origin Protection (Defense in Depth)

- **Unique 1-to-1 Candidacy Constraint:** Beyond the service-level check in `CandidateService.CreateProfileAsync` (`409 Conflict`), `AppDbContext` enforces a PostgreSQL unique index on `CandidateProfiles.UserId` (`.HasIndex(c => c.UserId).IsUnique()`), preventing race-condition duplicate profiles.
- **Strict CORS Policy:** `Program.cs` configures the `AllowAngularDev` CORS policy from `Urls:FrontendUrl` (`https://goodvote.vercel.app` in production, `http://localhost:4200` locally), rejecting unauthorized cross-origin browser requests.

### 5.3 Transport Layer Security and Cryptographic Controls

- **Data in Transit (HTTPS/TLS):** All traffic between the browser, Supabase Auth, the Railway API (`app.UseHttpsRedirection()` in non-development environments), and Supabase PostgreSQL is encrypted over HTTPS/TLS.
- **Decoupled Password Hashing:** Raw passwords never reach the ASP.NET Core backend; `AuthService` communicates directly with Supabase Auth, which hashes and salts credentials inside `auth.users`.
- **Asymmetric JWT Verification (OIDC/JWKS):** `Program.cs` configures `AddJwtBearer` with `options.Authority` (`https://klxqudikgnngioanwfyf.supabase.co/auth/v1`). ASP.NET Core fetches Supabase's public signing keys automatically to verify signature, issuer (`ValidIssuer`), and audience (`ValidAudience = "authenticated"`) without storing a shared JWT secret on the backend.
- **Secret Isolation:** `ConnectionStrings:DefaultConnection` is omitted from `appsettings.json`. Local development uses the .NET Secret Manager (`UserSecretsId` in `Backend.csproj`); production injects secrets via Railway environment variables.

### 5.4 Compliance, Transparency, and Risk Mitigation

- **Immutable Provenance Metadata:** `PoliticalParty` records `FounderCandidateId` and UTC `CreatedAt`; `Election` records `CreatedByUserId` and UTC `CreatedAt`.
- **Principle of Least Privilege:** Unauthenticated users can only view public candidate listings; authenticated non-candidates can browse or create their own candidacy; only verified candidates can found parties or modify their candidacy.
- **Operational Resilience & Portability:** Authentication remains available independently of the API container via Supabase Auth; the standard multi-stage `Dockerfile` preserves full portability across container platforms; read-only EF Core queries use `.AsNoTracking()`, and cascade deletes prevent orphaned join-table rows.

---

## 6. System Architecture Topology

Figure 1 illustrates the end-to-end request and authentication flow across Vercel, Railway, and Supabase.

```mermaid
flowchart LR
    User["Citizen / Candidate Browser"]

    subgraph Vercel["Presentation Tier (Vercel)"]
        FE["Angular 22 SPA<br/>goodvote.vercel.app"]
    end

    subgraph Railway["Application Tier (Railway)"]
        API["ASP.NET Core (.NET 10) API<br/>Docker Container :8080<br/>goodvote.up.railway.app"]
    end

    subgraph Supabase["Data & Identity Tier (Supabase)"]
        Auth["Supabase Auth<br/>(auth.users & OIDC/JWKS)"]
        DB[("PostgreSQL Database<br/>CandidateProfiles, PoliticalParties,<br/>Elections, Join Table")]
    end

    User -->|"HTTPS"| FE
    FE -->|"1. Sign-Up / Sign-In<br/>(Returns Signed JWT)"| Auth
    FE -->|"2. REST Requests<br/>(Authorization: Bearer JWT)"| API
    API -->|"3. Fetch Public Keys<br/>(OIDC / JWKS Verification)"| Auth
    API -->|"4. EF Core (Npgsql)<br/>Scoped by JWT sub (userId)"| DB
```

*Figure 1: High-level GoodVote system architecture detailing the Vercel Angular client, Railway ASP.NET Core API, and Supabase Auth and PostgreSQL data tier.*

---

## 7. Frontend Architecture and Navigation

The Angular 22 router (`Frontend/src/app/app.routes.ts`) separates unauthenticated access flows (no navbar) from authenticated workspace views wrapped in `MainLayoutComponent` with `NavbarComponent`. Feature routes (`login`, `dashboard`, `create-profile`, `create-party`, `create-election`) are lazy-loaded via `loadComponent`.

Before rendering, `app.config.ts` preloads English translations (`./assets/i18n/en.json`) via `provideAppInitializer` and `@ngx-translate/core`. `ThemeService` (injected at root in `App`) manages light/dark mode reactively with Angular Signals and `localStorage`.

### 7.1 Unauthenticated Routes (Access Flow – No Navbar)

- **Public Intro & Mission Page** (`/` and `/intro` – `IntroComponent`, lazy-loaded): Plain-language overview explaining why democracy breaks down when voters are uninformed, how GoodVote levels the playing field and tracks accountability, and direct calls to action to `/login` (or `/dashboard` when already signed in), with theme toggling.
- **Login & Registration Portal** (`/login` – `LoginComponent`, lazy-loaded): Unified sign-in (`signInWithPassword`) and sign-up (`signUp` with email, password, and full name) screen with localized Supabase error mapping and theme toggle.
- **Forgot Password Page** (`/forgot-password` – `ForgotPasswordComponent`): Triggers password reset emails (`resetPasswordForEmail`) redirecting to `/update-password`.
- **Update Password Page** (`/update-password` – `UpdatePasswordComponent`): Parses Supabase recovery URL fragments, surfaces expired-link errors, updates the user's password (`updateUser`), signs out, and redirects to `/login`.

### 7.2 Authenticated Routes (Guarded Workspace Context – With Navbar)

All workspace child routes are protected at the parent level by `authGuard` (`canActivate: [authGuard]`). Unauthenticated requests redirect to `/login`; unknown routes (`**`) redirect to `/dashboard`.

- **Main Dashboard & Candidate Directory** (`/dashboard` – `DashboardComponent` & `CandidateListComponent`): Checks candidacy status (`GET /api/candidate/isCandidate`) and renders all public candidate profiles (`GET /api/candidate/all`) with composable multi-facet filtering (search, election level, election, position, party, and beliefs/priority chips), navigating cleanly to `/candidates/:id` (`CandidateDetailComponent`).
- **Political News & Accountability Ledger** (`/news` – `NewsPageComponent`): Displays election announcements, political actions, and promise updates filtered by a changeable location bar (`Scope`, `Country`, `Region`, `City`, persisted in `localStorage`), alongside a live Candidate & Party Accountability Scoreboard and transparent point-impact composer.
- **Candidacy Profile Management** (`/create-profile` – `CandidacyProfileComponent`): Dual-purpose reactive form querying `GET /api/candidate` on load:
  - Returns `204 No Content` → initializes an empty form (`firstName`, `lastName`, `bio`, `linkedInUrl`, `agenda`, `keyWords`, `partyIds`) and submits via `POST /api/candidate`.
  - Returns an existing profile → patches values (`candidacyExists = true`), detects dirty changes (`noChangesMade()`), and enables in-place updates (`PUT /api/candidate`) or deletion (`DELETE /api/candidate`).
- **Create Political Party (Candidate-Restricted)** (`/create-party` – `CreatePartyComponent`): Guarded by both `authGuard` and `candidateGuard` (redirects non-candidates to `/create-profile`, or `/dashboard` on network failure). Verified candidates submit a party name (3–100 chars) and description (20–500 chars) to `POST /api/party` and automatically join as founding member.
- **Create Election** (`/create-election` – `CreateElectionComponent`): Reactive form scheduling elections via `POST /api/election`, enforcing `endDate > startDate` client-side via `dateRangeValidator` alongside backend UTC validation.

---

## 8. Implementation and Project Structure

### 8.1 Local Development Environment

- **Editor & Formatting:** VS Code / Antigravity workspace tasks (`.vscode/tasks.json`, `launch.json`) launch the Angular dev server and ASP.NET Core API in parallel, with Prettier (`.prettierrc`: 100-char width, single quotes) formatting TypeScript and Angular templates.
- **Cloud-Connected Supabase & User Secrets:** Local development runs Angular at `http://localhost:4200` (`environment.development.ts`) against the local ASP.NET Core API at `http://localhost:5030`, both connected to Supabase (`klxqudikgnngioanwfyf.supabase.co`). The local PostgreSQL connection string is stored outside Git in the .NET Secret Manager (`UserSecretsId: e44996bc-f66a-4be1-9f9a-cc0cc86f70fe`).
- **Automated Coverage Script:** `./scripts/test-coverage.sh [all|frontend|backend]` runs local tests and builds HTML coverage reports for both tiers.

### 8.2 Repository & Application Directory Structure

```text
GoodVote/
├── AGENTS.md                          # Repo-wide architecture, SOLID, security & testing rules
├── GoodVote.sln                       # .NET solution referencing Backend and Backend.Tests
├── scripts/
│   └── test-coverage.sh               # Unified Frontend & Backend test + coverage runner
├── .github/workflows/
│   └── deploy.yml                     # Atomic CI/CD pipeline with coverage artifact uploads
├── Frontend/
│   ├── AGENTS.md                      # Angular 22 & Vitest conventions
│   ├── public/assets/                 # i18n/en.json, icons/*.svg, images/
│   └── src/
│       ├── test-setup.ts              # Global Vitest stubs (localStorage, matchMedia, ResizeObserver)
│       ├── environments/              # Local (localhost:5030) vs. Prod (goodvote.up.railway.app)
│       └── app/
│           ├── core/                  # auth/, guards/, services/ (candidate, party, election, theme)
│           ├── shared/                # Reusable components/ & TypeScript dtos/
│           ├── features/              # intro/, access/, dashboard/, candidate/, party/, election/
│           ├── auth-interceptor.ts    # Functional Bearer JWT interceptor
│           ├── app.routes.ts          # Lazy-loaded routes & guard bindings
│           └── app.config.ts          # HttpClient, Router, & preloaded i18n config
├── Backend/
│   ├── AGENTS.md                      # ASP.NET Core N-tier, SOLID, & xUnit guidelines
│   ├── Controllers/                   # Candidate, Party, Election, User controllers
│   ├── Core/                          # Models/, DTOs/, Interfaces/, Services/
│   ├── Infrastructure/                # Databases/AppDbContext.cs & Repositories/
│   ├── Migrations/                    # Code-First PostgreSQL migrations
│   ├── Dockerfile                     # Multi-stage .NET 10 container build for Railway
│   ├── appsettings.json               # Supabase JWT Authority & GoodVote CORS URLs
│   └── Program.cs                     # DI bindings, JWT Bearer setup, & middleware pipeline
└── Backend.Tests/
    ├── Backend.Tests.csproj           # xUnit, Moq, EF Core SQLite, Coverlet Collector
    ├── coverlet.runsettings           # Cobertura/LCOV/JSON config excluding Migrations & Program.cs
    ├── Services/                      # Unit tests for Candidate, Party, Election services
    ├── Controllers/                   # Unit tests for all 4 controllers + ClaimsPrincipal helper
    └── Repositories/                  # EF Core SQLite in-memory integration tests
```

### 8.3 Database Schema and Entity Relationships

The Supabase PostgreSQL database consists of the managed `auth.users` identity table and four EF Core application tables (`AppDbContext`), all using UUID (`uuid`) keys:

- **`auth.users` (Managed by Supabase Auth):**
  - `id` (UUID, PK – maps to JWT `sub` claim)
  - `email` (String, Unique)
  - `raw_user_meta_data` (JSONB – stores full `name`)

- **`CandidateProfiles` (1-to-1 with `auth.users` via unique index on `UserId`):**
  - `Id` (UUID, PK), `UserId` (UUID, Unique Index → `auth.users.id`)
  - `FirstName` (Text, Required), `LastName` (Text, Required)
  - `Bio` (Text, Nullable), `LinkedInUrl` (Text, Nullable)
  - `Agenda` (Text, Required), `KeyWords` (`text[]`, Nullable)
  - `CreatedAt` (`timestamp with time zone`, UTC)

- **`PoliticalParties`:**
  - `Id` (UUID, PK), `Name` (Text, Required), `Description` (Text, Required)
  - `FounderCandidateId` (UUID, Required → founding `CandidateProfiles.Id`)
  - `CreatedAt` (`timestamp with time zone`, UTC)

- **`CandidateProfilePoliticalParty` (Many-to-Many Join Table):**
  - `MembersId` (UUID, FK → `CandidateProfiles.Id`, OnDelete: Cascade)
  - `PartiesId` (UUID, FK → `PoliticalParties.Id`, OnDelete: Cascade)
  - *Composite Primary Key on `(MembersId, PartiesId)` and index on `PartiesId`.*

- **`Elections`:**
  - `Id` (UUID, PK), `Title` (Text, Required), `Description` (Text, Required)
  - `StartDate` (`timestamp with time zone`, Required, UTC)
  - `EndDate` (`timestamp with time zone`, Required, UTC)
  - `CreatedByUserId` (UUID, Required → `auth.users.id`)
  - `CreatedAt` (`timestamp with time zone`, UTC)

---

## 9. Implementation: Decoupled Authentication Architecture

Identity management is offloaded directly to **Supabase Auth**, while asymmetrically signed JWTs secure every call to the ASP.NET Core API on Railway. Raw passwords never pass through the C# backend.

### 9.1 Identity Provider: Supabase Auth

- **Direct Client Auth:** `AuthService` uses `@supabase/supabase-js` (`createClient`) directly against `https://klxqudikgnngioanwfyf.supabase.co` for `signUp`, `signInWithPassword`, `resetPasswordForEmail`, `updateUser`, and `signOut`.
- **Token Issuance:** On login, Supabase issues an asymmetric JWT carrying the user's UUID in `sub`, email claim, and `"authenticated"` audience.

### 9.2 Frontend Security: Angular 22

- **`authGuard` (`auth-guard.ts`):** Functional `CanActivateFn` protecting `MainLayoutComponent` and all workspace child routes; redirects to `/login` when `authService.getToken()` returns `null`.
- **`candidateGuard` (`candidate-guard.ts`):** Reactive `CanActivateFn` protecting `/create-party`; calls `candidateService.checkCandidacy()`, redirecting non-candidates to `/create-profile` and API failures to `/dashboard`.
- **`authInterceptor` (`auth-interceptor.ts`):** Functional `HttpInterceptorFn` registered in `app.config.ts`; wraps `authService.getToken()` with `from()` and `switchMap()`, attaching `Authorization: Bearer <token>` automatically when signed in and forwarding unauthenticated requests untouched.

### 9.3 Backend Security: ASP.NET Core API (.NET 10)

- **Stateless OIDC/JWKS Validation:** `AddJwtBearer` validates every token's signature, issuer, and audience against Supabase's public keys fetched from `options.Authority`.
- **Immutable Claims Extraction:** Valid requests resolve `Guid userId` strictly from `User.FindFirst(ClaimTypes.NameIdentifier)?.Value`; invalid or expired tokens return `401 Unauthorized`.
- **Zero-Trust Scoping:** `CandidateService` and `PartyService` scope every mutation strictly to the JWT-derived `userId`.

### 9.4 Data Tier: PostgreSQL & Entity Framework Core

- **Repository Encapsulation:** EF Core (`Npgsql`) sits behind `ICandidateRepository`, `IPartyRepository`, and `IElectionRepository` for clean testability and strict separation from business rules.
- **Connection Security & Isolation:** All Railway-to-Supabase database connections use SSL/TLS with secrets injected via environment variables in production and User Secrets locally.

---

## 10. Testing Strategy and Code Coverage

Automated testing and code coverage reporting are enforced as first-class quality gates across both tiers before any production deployment.

### 10.1 Cross-Stack Testing Principles

- **Arrange–Act–Assert (AAA):** Every test clearly separates setup, execution, and assertions.
- **Behavior-Driven & Deterministic:** Tests verify public behavior (HTTP contracts, status codes, domain exceptions, form validation, routing redirects, and database constraints) without depending on live Supabase, live PostgreSQL, or external networks.
- **Layered Coverage:** Fast isolated unit tests cover domain logic, guards, interceptors, and components, while targeted integration/slice tests validate Angular HTTP contracts and EF Core relational constraints.

### 10.2 Frontend Testing & V8 Coverage (Vitest + Playwright)

The Angular 22 test suite runs via `@angular/build:unit-test` backed by **Vitest 4** and `@vitest/coverage-v8`:

- **Execution Modes:**
  - `npm run test:coverage` runs fast locally in `jsdom` (using global stubs for `localStorage`, `matchMedia`, and `ResizeObserver` in `src/test-setup.ts`).
  - `npm run test:ci` runs in real headless Chromium via `@vitest/browser-playwright` inside GitHub Actions.
- **Co-Located Specs (`*.spec.ts`) by Layer:**
  - *HTTP Services (`core/services/**`):* Verified with `provideHttpClientTesting()` and `HttpTestingController` (strict `httpMock.verify()` in `afterEach()`), validating URLs, HTTP verbs, payloads, and DTO mapping.
  - *Functional Guards & Interceptor (`auth-guard.spec.ts`, `candidate-guard.spec.ts`, `auth-interceptor.spec.ts`):* Invoked inside `TestBed.runInInjectionContext(...)` to verify Bearer header injection, allow/redirect `UrlTree` outcomes, and network error fallbacks.
  - *Standalone Components (`features/**`, `shared/components/**`):* Tested with `TestBed`, `vi.fn()` service mocks, and `provideTranslateService()` across initial load (`204 No Content` vs. existing data), reactive form validation, create/update/delete flows, error mapping, and DOM events.
- **Reporters & Enforced Thresholds (`Frontend/angular.json`):** Generates `text`, `text-summary`, `html`, `lcov`, `cobertura`, and `json-summary` reports under `Frontend/coverage/goodvote-frontend/` (excluding `test-setup.ts`, `main.ts`, and `environments/**`), with CI-enforced minimum thresholds (`80%` statements, `75%` branches, `80%` lines).
- **Verified Baseline:** **25/25 test files (130/130 tests passing)** — **93.01% statements**, **87.44% branches**, **71.79% functions**, and **97.09% lines**.

### 10.3 Backend Testing & Coverlet Coverage (xUnit + Moq + SQLite)

The backend test suite lives in the sibling project `Backend.Tests/Backend.Tests.csproj` (wired into `GoodVote.sln`), mirroring `Backend/` across three focused layers:

1. **Service Unit Tests (`Backend.Tests/Services/`):**
   - `CandidateServiceTests`, `PartyServiceTests`, and `ElectionServiceTests` mock `I*Repository` interfaces via `Moq`.
   - Verify 1-to-1 duplicate candidacy rejection (`InvalidOperationException`), candidate-only party founding (`UnauthorizedAccessException`) and automatic founder membership, UTC timestamp conversion, past/invalid election date rejection (`ArgumentException`), and DTO projection.
2. **Controller Unit Tests (`Backend.Tests/Controllers/`):**
   - `CandidateControllerTests`, `PartyControllerTests`, `ElectionControllerTests`, and `UserControllerTests` mock `I*Service` interfaces and attach test `ClaimsPrincipal` identities via `ControllerTestHelper`.
   - Verify JWT `sub` (`ClaimTypes.NameIdentifier`) extraction, email claim fallback, and exact HTTP status mapping (`200 OK`, `201 Created`, `204 No Content`, `400 Bad Request`, `401 Unauthorized`, `403 Forbidden`, `404 Not Found`, `409 Conflict`).
3. **Repository Integration Tests (`Backend.Tests/Repositories/`):**
   - `CandidateRepositoryTests`, `PartyRepositoryTests`, and `ElectionRepositoryTests` run against an isolated in-memory relational SQLite database (`SqliteTestDatabase` with `EnsureCreated()`).
   - Verify real EF Core schema behavior: unique `CandidateProfiles.UserId` index enforcement (`DbUpdateException`), many-to-many `AttachRange` linking without duplicating `PoliticalParties`, tracked updates, cascade deletes, and `.AsNoTracking()` verification via `ChangeTracker.Entries()`.
- **Coverage Collection (`Backend.Tests/coverlet.runsettings`):** Collects `cobertura`, `lcov`, and `json` coverage via `coverlet.collector`, excluding generated `Migrations/`, `Program.cs`, and .NET 10 OpenAPI source-generated files, and converts Cobertura XML into browsable HTML and text/Markdown summaries via `ReportGenerator`.
- **Verified Baseline:** **46/46 tests passing** — **100.0% line coverage (322/322)** and **95.0% branch coverage (76/80)**.

### 10.4 Unified Local Runner & CI Coverage Artifacts

Developers can run either tier or the complete suite locally with a single command:

```bash
./scripts/test-coverage.sh           # Runs Frontend and Backend tests + coverage reports
./scripts/test-coverage.sh frontend  # Outputs Frontend/coverage/goodvote-frontend/index.html
./scripts/test-coverage.sh backend   # Outputs Backend.Tests/CoverageReport/index.html
```

In GitHub Actions (`.github/workflows/deploy.yml`), both `frontend-coverage-report` and `backend-coverage-report` are automatically archived as downloadable workflow artifacts on every run.

---

## 11. User Stories, Election Governance & Product Roadmap

Full Epics, personas, and acceptance criteria are tracked in [`USER_STORIES.md`](USER_STORIES.md). The roadmap evolves GoodVote from an equal-presentation candidate directory into a full civic accountability and election platform across four phases.

### 11.1 Election Authority Governance Model

Allowing arbitrary users to publish official elections introduces spam and duplicate records. Election creation therefore follows a staged authority model:

- **Phase 2 (Role-Gated + Proposal Queue):** Official elections are published only by verified **`Admin`** or **`ElectionAuthority`** accounts enforced via ASP.NET Core authorization policies (`[Authorize(Policy = "ElectionAuthority")]`). Regular citizens and candidates can submit election proposals (`PendingReview`) for moderator approval.
- **Mid-Term (Jurisdiction-Scoped Authorities):** Accredited municipal offices, civic commissions, and neutral observer bodies receive authority scoped strictly to their geographic level (e.g., city vs. national).
- **Future (Official Election Commissions):** State, municipal, and EU election commissions publish signed election configurations integrated with verified voting.

### 11.2 Flexible Multi-Level Election & Position Format

To support every democratic race—from small municipal councils to national parliaments and the European Parliament—the election schema is designed to be hierarchical and extensible:

- **Election Scope (`ElectionScope`):** `Municipal` (City), `Regional`, `National`, `Supranational` (e.g., European Parliament), and `Custom` (e.g., local referendums or institutional votes).
- **Location & Adjustable Metadata:** `CountryCode` (ISO-3166), `RegionName`, `CityName`, and flexible position definitions (`President`, `Prime Minister`, `Member of Parliament`, `MEP`, `Mayor`, `City Councilor`, or custom roles).
- **Candidate Enrollment (`CandidateElection`):** Links a `CandidateProfile` to a specific `Election` and contested `Position` (with party affiliation or independent status), enabling accurate ballot-level candidate browsing.

### 11.3 Multi-Facet Voter Discovery & Belief Filtering

To minimize voter cognitive load while maximizing relevance, candidate discovery expands beyond a flat list into composable, URL-shareable filtering (`GET /api/candidate/all`):

- **Filter by Beliefs & Policy Topics:** Multi-select filtering across structured values and policy tags (e.g., Healthcare, Education, Climate, Economy, Digital Rights) so voters quickly surface aligned candidates.
- **Filter by Election & Scope:** Narrow candidates to a specific upcoming election or jurisdiction level (City, Regional, National, EU).
- **Filter by Position & Party:** Compare only contenders running for the same office (e.g., Parliament vs. President vs. Prime Minister) or affiliated with a specific party, alongside free-text search and side-by-side comparison.
- **Unbiased Randomized Discovery Order (`US-5.6`):** Candidate lists are never sorted alphabetically, chronologically, or by campaign spend; both the API (`CandidateService.ShuffleUnbiased` using cryptographic `RandomNumberGenerator.GetInt32` Fisher–Yates) and the UI (`CandidateListComponent.shuffleUnbiased`) randomize discovery ordering on every load to eliminate ballot-position bias.

### 11.4 Political News, Accountability Point System & Promise Tracking

GoodVote connects civic news directly to measurable accountability through `/news` (`NewsController`, `NewsService`, `NewsRepository`, and `NewsPageComponent`):

- **Changeable Location Feed:** Voters filter announcements and political actions by `Scope` (`Municipal`, `Regional`, `National`, `Supranational`, `Custom`), `Country`, `Region`, and `City`, persisted locally in `localStorage` and changeable at any time.
- **Deterministic Action-Only Point System (`AccountabilityScoring`):**
  - *Election Announcements & General News* award **`0` points**, preventing media volume or ad-driven PR from inflating scores.
  - *Concrete Political Actions* linked to a candidate award **`±5` points** (`Positive` / `Negative`; `0` for `Neutral`).
  - *Laws & Reforms (`LawOrReform`):* Support attaching multiple politicians (`NewsItemPoliticianAttachment` with roles `Sponsored`, `VotedFor`, `VotedAgainst`, `Abstained`) whose individual roles and outcomes adjust their accountability points (`±8` for sponsors, `±5` for votes, `2×` when aligned with election promises).
  - *AI Law Summarization (`ILawSummaryService`):* Summarizes dense legislative or reform text into neutral, plain-language bullets (`POST /api/news/summarize-law`), using Gemini when configured via environment variables and a deterministic structured extractor as a safe offline fallback.
  - *Verified Candidate Peer Reactions (`NewsItemReaction`):* Verified candidates can `Support` (`+1 pt`) or `Dispute` (`-1 pt`) actions/laws they are not the subject of (preventing self-voting), clamped to `[-5, +5]` per item so peer verification informs scores without enabling clique farming.
  - *Promise-Relevant Weighting (`2×`):* Political actions tied directly to a candidate's stated election promises award **`±10` points**, and dedicated `PromiseUpdate` entries award **`±12` points** (`±6 × 2`).
- **Member-Derived Party Scores:** Political parties never accumulate arbitrary or advertising points. Each party's score (`GET /api/news/scores`) is calculated **strictly from its member candidates' scores**, reporting both `TotalPoints` and `AveragePointsPerMember` (preventing large parties from dominating purely by headcount).
- **Next Evolution (Dispute Moderation):** Future milestones add community dispute flagging with counter-evidence reviewed by verified moderators, complementing the implemented itemized `CandidatePromise` & append-only `PromiseStatusUpdate` accountability ledger (`PromiseController`, `PromiseService`, `PromiseRepository`).

### 11.5 Identity Verification Tiers & Anti-Bot Integrity

To protect the accountability point system from bots, sock-puppets, and paid astroturfing while keeping civic information completely open to everyone, GoodVote defines three distinct user tiers:

- **Normal Viewer (No ID Required — Read-Only):** Any citizen can browse the platform, filter candidates, read laws and AI summaries, and inspect scoreboards with zero friction, but **cannot** cast likes/dislikes (`Support`/`Dispute`) or influence any accountability score.
- **ID-Verified Voter (Government eID / Passport):** Citizens who verify their real-world identity (via privacy-preserving eID/KYC storing only verification status, jurisdiction, and a non-reversible salted hash—never raw ID scans) can contribute strictly one verified `Support`/`Dispute` signal per item (within bounded caps) and, in the future phase, cast secret, end-to-end verifiable (E2E-V) digital votes.
- **ID-Verified Candidate & Elected Official:** Running for office requires verified identity so voters know every profile belongs to a real person.

### 11.6 Ad-Free Sustainability: Minimum-Wage-Indexed Candidacy Micro-Fee

Because GoodVote strictly rejects political advertising, paid ranking boosts, and corporate/party sponsorships, platform maintenance (hosting, database, AI law summarization, and identity verification overhead) is designed around a neutral, equitable funding model:

- **Minimum-Wage-Indexed Candidacy Fee (`US-8.1`):** Active candidates pay a symbolic recurring micro-fee (benchmarked around ~€1/\$1 per month in high-income economies, scaled proportionally lower—down to cents—based on the election region's official minimum wage, with a moderator-approved hardship waiver) to keep their candidacy active while campaigning. This covers operating costs and deters spam candidacies without creating a wealth barrier.
- **Free & Permanent Accountability Once Elected (`US-8.2`):** The moment a candidate wins an election, billing stops automatically and the profile transitions to `ElectedOfficial` status—staying publicly visible and non-deletable throughout their term (and read-only archived afterward) so officials can never escape promise or law-voting accountability by cancelling a subscription.
- **Complementary Neutral Revenue (`US-8.3`):** Supplemented only by strictly capped voluntary citizen micro-donations, public civic/non-profit grants, and future municipal/election-commission licensing—published openly in a public transparency ledger with zero effect on visibility or scores.

### 11.7 ISO Compliance, Structured Audit Logging & Security Governance

Because GoodVote aspires to serve municipal, national, and European civic processes—and eventually verified digital elections—the roadmap embeds internationally recognized ISO standards directly into its engineering controls (`Epic 9`):

- **ISO/IEC 27001 (Information Security, Logging & Auditability — `US-9.1`, `US-9.3`):** Structured JSON request/application logging with `X-Correlation-ID` propagation, an append-only `AuditLogs` table recording every state-changing civic action (without ever logging JWTs, secrets, or raw PII), API rate limiting, strict HTTP security headers (`CSP`, `HSTS`, `X-Content-Type-Options`, `Referrer-Policy`), CI dependency/CVE checks, and verified encrypted backup/restore procedures.
- **ISO/IEC 27701 (Privacy Information Management / GDPR — `US-9.2`):** Data minimization (non-reversible salted hashes instead of raw ID scans), self-service JSON data export, defined log-retention schedules, and explicit separation between removable personal data and permanent public accountability records of elected officials.
- **ISO Data, Quality & Accessibility Standards (`US-9.4`):** Standardized **ISO 8601** UTC timestamps, **ISO 3166** country/region codes for location filters and minimum-wage fee tiers, **ISO 639-1** localization bundles, **ISO/IEC 25010** operational health/readiness probes (`/health`, `/ready`), and **ISO/IEC 40500 (WCAG 2.1 AA)** accessibility so every citizen can inspect candidates and laws without barriers.

### 11.8 Automated Civic Ingestion (3rd Service), Anti-Astroturf Governance & Consistency-Based Law Scoring

To keep `/news` immune to user-submitted spam, fake announcements, and corporate PR flooding—and to isolate outbound network polling from the live user-facing API—GoodVote separates civic ingestion into a **dedicated 3rd service (`IngestionWorker/`, scheduled nightly via cron)** while locking `/news` to read-only consumption for regular users (`Epic 10`):

- **Why a Separate 3rd Service (`IngestionWorker/`):** Running outbound polling outside the core ASP.NET Core API preserves user-facing uptime and latency (**ISO/IEC 25010**), eliminates outbound scraping/SSRF exposure inside the main API (**ISO/IEC 27001**), and runs as a low-cost nightly cron container pushing verified batches to `POST /api/ingestion/sync` over an `X-Ingestion-Key` service boundary.
- **Tier-1 Primary Official Feeds First (`US-10.1`):** Pluggable `ICivicChannelConnector` adapters ingest structured bills, sponsors, and roll-call votes directly from official open legislative APIs (e.g., Denmark's Folketinget OData `oda.ft.dk`, EU Parliament Open Data `data.europarl.europa.eu`, EUR-Lex, UK Parliament, Bundestag DIP, Congress.gov, Nordic parliaments, and municipal open-agenda portals) and generate plain-language neutral summaries via `ILawSummaryService`.
- **Tiered Source Trust & Canonical Event Deduplication (`US-10.2`, `US-10.3`):** Every ingested `NewsItem` persists `SourceTier` (`Tier1Official` / `Tier2AccreditedMedia`), `SourceName`, `SourceOwnership`, and a unique `(SourceName, ExternalSourceId)` deduplication key so repeated nightly syncs or multiple articles covering the same event never duplicate entries or multiply points. Direct user publishing on `/news` is disabled (`403 Forbidden` for regular users).
- **Fact-Only AI Extraction & Corroborated Review (`US-10.4`):** Secondary monitoring extracts verifiable structured facts (`actor`, `action`, `date`, `primaryDocumentUrl`) while ignoring opinion or sentiment, routing non-Tier-1 leads into a `PendingReview` moderation queue requiring either a Tier-1 primary document or ≥ 2 independent, differently-owned Tier-2 sources (all decisions logged in `AuditLogs`).
- **Consistency-Over-Ideology Law Scoring (`US-10.5`, `US-10.6`):** Every bill and roll-call vote is published neutrally for voters to evaluate against their own values, while accountability points on laws evaluate **promise integrity**—rewarding votes consistent with a candidate's timestamped promises, penalizing direct contradictions, and keeping unrelated votes as objective `0`-point factual records, aided by human-verified AI promise-match draft suggestions.

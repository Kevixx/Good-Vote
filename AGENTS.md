# GoodVote (BeSilent) — Repository Agent Guide

This file defines repository-wide architecture, SOLID design principles, security invariants, and testing standards for all coding agents working in this repository.

For tier-specific conventions, always read the nested guide before editing files in that directory:
- **Frontend (Angular 22):** [`Frontend/AGENTS.md`](Frontend/AGENTS.md)
- **Backend (ASP.NET Core .NET 10):** [`Backend/AGENTS.md`](Backend/AGENTS.md)

---

## 1. System Overview & Architecture

GoodVote (*BeSilent*) is a 3-tier political accountability and candidate platform:

| Tier | Technology | Hosting | Directory |
| :--- | :--- | :--- | :--- |
| **Presentation** | Angular 22 (Standalone Components, Signals, Reactive Forms, `@ngx-translate/core`) | Vercel | `Frontend/` |
| **Application** | ASP.NET Core (.NET 10) REST API (Controller → Service → Repository) | Railway (Docker `:8080`) | `Backend/` |
| **Data & Identity** | Supabase PostgreSQL (EF Core + Npgsql) & Supabase Auth (Asymmetric OIDC/JWKS JWT) | Supabase | Managed Cloud |

### Repository Layout

```text
GoodVote/
├── AGENTS.md                  # Repo-wide rules (this file)
├── Frontend/
│   ├── AGENTS.md              # Angular architecture, SOLID, & Vitest/Playwright testing
│   ├── public/assets/         # i18n JSON bundles, SVG icons, images
│   └── src/app/               # core/, shared/, features/
├── Backend/
│   ├── AGENTS.md              # ASP.NET Core N-tier architecture, SOLID, & testing
│   ├── Controllers/           # HTTP endpoints & JWT claim extraction
│   ├── Core/                  # Domain models, DTOs, interfaces, & services
│   ├── Infrastructure/        # EF Core AppDbContext & repositories
│   └── Migrations/            # Code-First PostgreSQL migrations
└── .github/workflows/
    └── deploy.yml             # Atomic CI/CD gate (Frontend + Backend must build & pass tests)
```

---

## 2. SOLID Principles (Cross-Stack Standard)

Every new feature, refactor, and bug fix across both `Frontend/` and `Backend/` must adhere to SOLID:

1. **Single Responsibility Principle (SRP)**
   - Each class, component, service, repository, and function must have **one clear reason to change**.
   - Keep HTTP/routing concerns separate from business logic, and business logic separate from persistence or DOM rendering.
   - Avoid "god components" or "fat controllers": extract reusable UI into `Frontend/src/app/shared/components/`, API calls into `Frontend/src/app/core/services/`, domain rules into `Backend/Core/Services/`, and data access into `Backend/Infrastructure/Repositories/`.

2. **Open/Closed Principle (OCP)**
   - Extend behavior by adding new components, validators, services, policies, or repository methods rather than branching heavily inside existing stable code.
   - Favor composition (Angular functional guards/interceptors, custom reactive form validators, C# DI services & extension methods) over conditional monoliths.

3. **Liskov Substitution Principle (LSP)**
   - Implementations must strictly honor the contracts of their interfaces (return types, nullability, exception semantics, and side-effect expectations).
   - A mocked `ICandidateRepository` or mocked `CandidateService` in tests must behave identically to the real contract without requiring callers to know the concrete implementation.

4. **Interface Segregation Principle (ISP)**
   - Keep interfaces small, cohesive, and domain-focused (e.g., `ICandidateRepository`, `IPartyRepository`, `IElectionRepository` rather than a single generic mega-repository).
   - Keep DTOs purpose-built per operation (e.g., `CreateCandidateDto` for creation vs. `CandidateDto` for read/update) so callers never depend on fields they do not use.

5. **Dependency Inversion Principle (DIP)**
   - High-level policy modules must depend on abstractions, never concrete infrastructure details.
   - **Backend:** Controllers depend on `I*Service`; Services depend on `I*Repository`; concrete bindings live solely in `Backend/Program.cs`.
   - **Frontend:** Components depend on injected services (`inject(...)`) and typed DTO interfaces—never direct `fetch`/Supabase calls scattered in templates or UI components.

---

## 3. Non-Negotiable Security & Contract Rules

- **Zero-Trust Ownership:** Never trust a `userId` sent in a request body or query parameter. Backend controllers must always derive `userId` from the validated JWT `sub` claim (`ClaimTypes.NameIdentifier`).
- **Default-Deny Authorization:** All backend controllers require `[Authorize]`. Use `[AllowAnonymous]` only for explicitly public read endpoints (e.g., `GET /api/candidate/all`).
- **No Secrets in Git:** Never commit database connection strings, service-role keys, or tokens. Backend local secrets use .NET User Secrets (`dotnet user-secrets`); production secrets are injected via Railway/Vercel/GitHub Actions environment variables.
- **DTO Contract Synchronization:** Whenever you add, rename, or change a property or route on the backend (`Backend/Core/DTOs/`, `Backend/Controllers/`), update the matching frontend DTO (`Frontend/src/app/shared/dtos/`), service (`Frontend/src/app/core/services/`), and tests in the same change. Remember that ASP.NET Core serializes C# `PascalCase` properties to JSON `camelCase` by default.
- **Responsive UI Standard:** All Frontend views and shared components must adapt cleanly across mobile (`<= 640px`), tablet (`641px–900px`), and desktop (`> 900px`) viewports without horizontal overflow or mismatched sibling control heights (see [`Frontend/AGENTS.md`](Frontend/AGENTS.md)).
- **UTC Timestamps & UUIDs (ISO 8601):** All entity IDs are UUIDs (`Guid` in C#, `string` in TypeScript). All persisted and logged timestamps must be ISO 8601 UTC (`DateTime.UtcNow`).
- **ISO/IEC 27001 Auditability & Hardening:** Every state-changing backend operation must record an immutable event via `IAuditService.RecordAsync(...)`. Never log or persist raw JWTs, passwords, secrets, or unredacted PII; preserve `X-Correlation-ID`, HTTP security headers, rate limiting, and `/health` + `/ready` probes (**ISO/IEC 25010**).
- **ISO/IEC 27701 Privacy & Data Minimization:** Never store raw government IDs or passport scans in application tables (only verification status, jurisdiction, and non-reversible salted hashes).
- **ISO Data & Accessibility Standards:** Normalize country/region metadata to **ISO 3166**, i18n bundles to **ISO 639-1**, and Angular UI semantics/contrast/keyboard navigation to **ISO/IEC 40500 (WCAG 2.1 AA)**.
- **Unbiased Candidate Discovery:** Candidate discovery lists must always be presented in an unbiased randomized order (never sorted alphabetically, chronologically, or by campaign spend).

---

## 4. Testing Structure & Quality Gate

CI (`.github/workflows/deploy.yml`) enforces an **Atomic Production Deploy**: both frontend and backend builds and test suites must succeed before anything deploys.

### Testing Principles (Both Tiers)

- **Arrange–Act–Assert (AAA):** Structure every test clearly into setup, execution, and assertions.
- **Test Behavior, Not Implementation Details:** Assert public outcomes (HTTP responses, emitted DTOs, thrown domain exceptions, form validity, rendered DOM state, navigation calls) rather than private helper internals.
- **Isolation & Determinism:** Unit tests must not hit live Supabase, live PostgreSQL, or external networks. Mock external dependencies at interface/HTTP boundaries (`HttpTestingController` / `vi.fn()` on Frontend; `I*Repository` / `I*Service` mocks on Backend).
- **Test Pyramid Expectations:**
  - **Unit Tests (fast, numerous):** Domain services, custom validators, guards, interceptors, pipes, and component logic.
  - **Integration / Slice Tests (targeted):** Controller HTTP status & auth-claim mapping, EF Core relational/unique-index constraints, and Angular HTTP service contract tests (`HttpTestingController`).
- **Regression Coverage:** Every bug fix must include a failing-before / passing-after regression test. Every new feature must include happy-path, validation-failure, and authorization/error-path tests.

---

## 5. Quick Verification Commands

Run the relevant checks before completing any task:

### Frontend (`./Frontend`)
```bash
npm run build
npm run test:coverage
```

### Backend (repo root via `GoodVote.sln`)
```bash
dotnet restore GoodVote.sln
dotnet build GoodVote.sln --no-restore --configuration Release
dotnet test Backend.Tests/Backend.Tests.csproj --no-build --configuration Release --collect:"XPlat Code Coverage" --settings Backend.Tests/coverlet.runsettings
```

Or run both with `./scripts/test-coverage.sh`.

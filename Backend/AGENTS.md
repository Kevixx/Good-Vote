# Backend Agent Guide (ASP.NET Core .NET 10)

Read the repository-wide [`../AGENTS.md`](../AGENTS.md) first. This guide covers N-tier architecture, SOLID principles, EF Core persistence, security rules, and testing structure for `Backend/`.

---

## 1. Tech Stack & Runtime

- **Framework:** ASP.NET Core Web API on `.NET 10` (`net10.0`, `<Nullable>enable</Nullable>`, `<ImplicitUsings>enable</ImplicitUsings>`)
- **ORM & Database:** Entity Framework Core 10 + `Npgsql.EntityFrameworkCore.PostgreSQL` (Supabase PostgreSQL)
- **Authentication:** `Microsoft.AspNetCore.Authentication.JwtBearer` using Supabase asymmetric OIDC/JWKS discovery (`options.Authority`) — no shared JWT secret stored on the server
- **API Docs:** `Microsoft.AspNetCore.OpenApi` + `Swashbuckle.AspNetCore` (development only)
- **Containerization:** Multi-stage `Backend/Dockerfile` (`dotnet/sdk:10.0` → `dotnet/aspnet:10.0`, port `8080`) deployed to Railway

---

## 2. N-Tier Directory Structure & Dependency Flow

```text
Backend/
├── Program.cs                           # DI composition root, CORS, JWT Bearer, middleware pipeline
├── Backend.csproj                       # Dependencies & UserSecretsId
├── Dockerfile                           # Multi-stage Release container build
├── appsettings.json                     # Non-secret config (Urls:FrontendUrl, Jwt:Authority/ValidIssuer)
├── Controllers/                         # HTTP Presentation Layer (thin, [Authorize] by default)
│   ├── AuditController.cs
│   ├── CandidateController.cs
│   ├── ElectionController.cs
│   ├── NewsController.cs
│   ├── PartyController.cs
│   ├── PromiseController.cs
│   └── UserController.cs
├── Core/                                # Domain & Application Layer (no EF Core / HTTP coupling)
│   ├── Models/                          # Domain entities (CandidateProfile, PoliticalParty, Election, NewsItem, CandidatePromise, AuditLog)
│   ├── DTOs/                            # Request/Response contracts (CandidateDto, Create*Dto, NewsDtos, PromiseDtos, AuditLogDto)
│   ├── Interfaces/
│   │   ├── Services/                    # IAuditService, ICandidateService, IPartyService, IElectionService, INewsService, ILawSummaryService, IPromiseService
│   │   └── Repositories/                # IAuditRepository, ICandidateRepository, IPartyRepository, IElectionRepository, INewsRepository, IPromiseRepository
│   └── Services/                        # Business logic & deterministic scoring/summarization
├── Infrastructure/                      # Persistence & HTTP Cross-Cutting Layer
│   ├── Databases/AppDbContext.cs        # DbSets, unique indexes, cascade rules, audit indexes
│   ├── Middleware/                      # SecurityHeadersMiddleware, CorrelationIdAndAuditLoggingMiddleware
│   └── Repositories/                    # EF Core implementations of I*Repository
└── Migrations/                          # Code-First PostgreSQL migrations
```

### Strict Layer Dependency Rule
`Controllers` → `Core.Interfaces.Services` ← `Core.Services` → `Core.Interfaces.Repositories` ← `Infrastructure.Repositories` → `AppDbContext`

- **Controllers** must NEVER inject `AppDbContext` or `I*Repository` directly.
- **Core.Services** must NEVER depend on `AppDbContext`, `HttpContext`, or `ControllerBase`.
- **Infrastructure.Repositories** must NEVER enforce business authorization rules or HTTP status codes.

---

## 3. SOLID Principles in ASP.NET Core

1. **Single Responsibility (SRP)**
   - **Controllers:** Parse route/body inputs, extract authenticated `Guid userId` from JWT claims, invoke a single `I*Service` method, map domain outcomes/exceptions to HTTP status codes, and return DTOs.
   - **Services:** Enforce business rules (e.g., one candidate profile per user, only registered candidates may found a party, election `EndDate > StartDate` in UTC), construct entities, and coordinate repositories.
   - **Repositories:** Encapsulate EF Core queries, includes, tracking mode, entity attachment, and `SaveChangesAsync()`.
   - **Mapping:** Keep entity-to-DTO mapping cohesive and consistent (avoid returning raw EF entities with navigation properties that risk circular JSON serialization or over-exposure).

2. **Open/Closed (OCP)**
   - Add new domain capabilities by creating new service/repository pairs and registering them in `Program.cs`, or adding new middleware/policies, rather than overloading existing controllers or services with unrelated responsibilities.

3. **Liskov Substitution (LSP)**
   - Every `I*Repository` and `I*Service` implementation must honor nullability (`Task<CandidateProfile?>` returns `null` when not found, never throws unexpectedly on a lookup) and documented exception contracts:
     - `InvalidOperationException` → duplicate/state conflict (`409 Conflict`)
     - `KeyNotFoundException` → missing target resource (`404 Not Found`)
     - `UnauthorizedAccessException` → failed domain permission check (`403 Forbidden`)
     - `ArgumentException` → invalid domain input (`400 Bad Request`)

4. **Interface Segregation (ISP)**
   - Keep repository and service interfaces scoped per aggregate (`ICandidateRepository`, `IPartyRepository`, `IElectionRepository`).
   - Separate write DTOs (`CreateCandidateDto`, `CreatePartyDto`, `CreateElectionDto`) from read/update DTOs (`CandidateDto`).

5. **Dependency Inversion (DIP)**
   - All controllers and services receive abstractions (`I*Service`, `I*Repository`) via constructor injection.
   - Register all interface-to-implementation bindings exclusively in `Program.cs` with `AddScoped<I..., ...>()`.

---

## 4. Security, Auth & EF Core Rules

### Authentication & Ownership
- Decorate controllers with `[Authorize]`, `[ApiController]`, and `[Route("api/[controller]")]`.
- Use `[AllowAnonymous]` only for intentionally public read endpoints (currently `GET /api/candidate/all`).
- Always extract the caller's identity from the JWT `sub` claim:
  ```csharp
  var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
  if (string.IsNullOrEmpty(userIdClaim) || !Guid.TryParse(userIdClaim, out var userId))
      return Unauthorized(new { message = "Invalid user token." });
  ```
- Never accept a caller's `userId` from a request body for ownership-scoped mutations.

### EF Core & PostgreSQL Best Practices
- **Read-Only Queries:** Always use `.AsNoTracking()` for read queries (`GetAllAsync`, `GetByUserIdAsync`, `GetProfileByIdAsync`, `GetCandidateIdByUserIdAsync`).
- **Tracked Updates:** Use explicit tracked repository methods (e.g., `GetTrackedByUserIdAsync`) only when mutating entities and navigation collections.
- **Many-to-Many Linking:** Attach existing related entities by ID via `_context.PoliticalParties.AttachRange(...)` before inserting so EF Core does not attempt duplicate inserts into `PoliticalParties`.
- **Database Integrity:** Enforce invariants in `AppDbContext.OnModelCreating` (e.g., `.HasIndex(c => c.UserId).IsUnique()` and cascade deletes on join tables) in addition to service-layer checks.
- **Migrations:** Whenever `Core/Models/` or `AppDbContext.cs` changes, generate a versioned migration (`dotnet ef migrations add <DescriptiveName>`) and inspect the generated SQL/migration file before committing.
- **Secrets:** Never put `ConnectionStrings:DefaultConnection` in `appsettings.json`. Use `dotnet user-secrets set "ConnectionStrings:DefaultConnection" "<value>"` locally and Railway environment variables in production.

### ISO/IEC 27001, 27701 & 25010 Engineering Controls
- **Immutable Audit Trail (`IAuditService`):** Every new state-changing service method must call `IAuditService.RecordAsync(...)` with `actorUserId`, `action`, `entityType`, `entityId`, and sanitized `details`. Never include raw JWTs, Bearer tokens, passwords, connection strings, or raw PII in logs or audit details (`AuditService.SanitizeDetails` strips control characters and redacts secrets).
- **Structured ISO 8601 Logging & Correlation:** Preserve JSON console logging (`TimestampFormat = "yyyy-MM-ddTHH:mm:ss.fffZ"`, `UseUtcTimestamp = true`) and `CorrelationIdAndAuditLoggingMiddleware` (`X-Correlation-ID` sanitization + automatic `401`/`403` security-denial audit recording).
- **Security Headers & Rate Limiting:** Preserve `SecurityHeadersMiddleware` (`CSP`, `X-Content-Type-Options`, `X-Frame-Options`, `Referrer-Policy`, `Permissions-Policy`, `Cache-Control: no-store` on authenticated `/api/*`) and ASP.NET Core rate limiting (`GlobalLimiter` + named policies such as `[EnableRateLimiting("ai-summarize")]` on costly/abuse-prone endpoints).
- **Health & Readiness Probes (ISO/IEC 25010):** Keep `GET /health` (liveness) and `GET /ready` (`CanConnectAsync()` DB readiness) operational and anonymous.
- **Unbiased Candidate Discovery:** Always randomize discovery output in `CandidateService.GetAllCandidatesAsync` via `CandidateService.ShuffleUnbiased` (`RandomNumberGenerator.GetInt32`); never return candidates sorted alphabetically or by registration time.

---

## 5. Testing Structure & Guidelines

When adding or expanding backend automated tests, organize them in a dedicated xUnit test project (`Backend.Tests/Backend.Tests.csproj`) referenced from a solution file (or discoverable by `dotnet test`), mirroring the `Backend/` folder structure:

```text
Backend.Tests/
├── Backend.Tests.csproj             # xUnit, Moq (or NSubstitute), Microsoft.EntityFrameworkCore.Sqlite
├── Services/                        # Pure unit tests for Core/Services (mock I*Repository)
│   ├── CandidateServiceTests.cs
│   ├── PartyServiceTests.cs
│   └── ElectionServiceTests.cs
├── Controllers/                     # Controller unit tests (mock I*Service + ClaimsPrincipal)
│   ├── CandidateControllerTests.cs
│   ├── PartyControllerTests.cs
│   └── ElectionControllerTests.cs
└── Repositories/                    # EF Core integration tests (SQLite in-memory / Testcontainers)
    ├── CandidateRepositoryTests.cs
    ├── PartyRepositoryTests.cs
    └── ElectionRepositoryTests.cs
```

### Naming & Structure Conventions
- **Test Class:** `<ClassUnderTest>Tests` (e.g., `CandidateServiceTests`).
- **Test Method:** `MethodName_Scenario_ExpectedResult` (e.g., `CreateProfileAsync_WhenProfileAlreadyExists_ThrowsInvalidOperationException`).
- **Pattern:** Explicit `// Arrange`, `// Act`, `// Assert` sections.

### What Each Test Layer Must Cover
1. **Service Unit Tests (highest priority — fast, isolated):**
   - Mock `I*Repository` interfaces; never touch a real database.
   - Verify business rules: duplicate candidacy rejection, candidate-only party founding (`UnauthorizedAccessException`), automatic founder party membership, UTC timestamps, valid/invalid election date ranges, and ownership scoping by `userId`.
2. **Controller Unit Tests:**
   - Mock `I*Service` and populate `ControllerContext.HttpContext.User` with a `ClaimsPrincipal` containing `ClaimTypes.NameIdentifier`.
   - Verify HTTP status codes: `200 OK`, `201 Created`, `204 No Content`, `400 Bad Request`, `401 Unauthorized` (missing/invalid `sub` claim), `403 Forbidden`, `404 Not Found`, and `409 Conflict`.
3. **Repository Integration Tests:**
   - Use an isolated in-memory relational provider (SQLite in-memory with `EnsureCreated()`) or Testcontainers PostgreSQL.
   - Verify EF Core `AppDbContext` constraints: unique `CandidateProfiles.UserId` index, many-to-many `CandidateProfilePoliticalParty` inserts/updates, cascade deletes, and `.AsNoTracking()` behavior.

### Note on CI Toolchain
Check `.github/workflows/deploy.yml` when updating `.NET` SDK versions: `Backend.csproj` targets `net10.0`, so ensure CI `dotnet-version` matches the project's `<TargetFramework>` whenever modifying backend build/test pipelines.

---

## 6. Commands

Run from repository root (or inside `./Backend` for `dotnet run` / `dotnet ef`):

```bash
# Restore & build solution (Backend + Backend.Tests)
dotnet restore GoodVote.sln
dotnet build GoodVote.sln --no-restore --configuration Release

# Run locally (inside ./Backend, http://localhost:5030)
dotnet run

# Run tests with Coverlet code coverage (Cobertura + LCOV + JSON)
dotnet test Backend.Tests/Backend.Tests.csproj --configuration Release --collect:"XPlat Code Coverage" --settings Backend.Tests/coverlet.runsettings --results-directory Backend.Tests/TestResults

# Generate HTML coverage report (requires dotnet-reportgenerator-globaltool)
./scripts/test-coverage.sh backend

# Create & apply an EF Core migration (inside ./Backend)
dotnet ef migrations add <MigrationName>
dotnet ef database update
```

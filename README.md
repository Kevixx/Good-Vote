# GoodVote

**A neutral political accountability and candidate platform designed to level the political playing field.**

- **Live App:** https://goodvote.vercel.app
- **API:** https://goodvote.up.railway.app

---

## Why GoodVote Exists

**Democracy breaks down when voters are uninformed.** Today, campaigns lean on slogans over real plans, news feeds amplify polarization, and expensive ads give wealthy or donor-backed candidates an unfair edge. Once someone takes office, promises fade and voters have no clear record to hold leaders accountable.

**GoodVote** keeps voters informed and levels the playing field around two core objectives:

- **Equitable Presentation:** A standardized, neutral space where every candidate presents their biography, concrete policy agenda, and topic keywords on equal footing—independent of campaign budgets.
- **Agenda Tracking:** A transparent, verifiable public baseline comparing candidates' stated goals against their actions and fulfilled commitments in office.

---

## Core Features

- **Public Mission & Intro Page (`/`):** Explains the civic problem, GoodVote's solution, and directs visitors to sign in or return to their dashboard.
- **Candidate Directory & Detail Views (`/dashboard`, `/candidates/:id`):** Browse and filter candidates by **beliefs**, **election**, **level** (City / Regional / National / EU), **position** (Parliament, President, Prime Minister, Mayor, etc.), **party**, and search.
- **Political News & Accountability Point System (`/news`):** Location-filtered feed (changeable anytime) for election announcements and concrete political actions. General announcements award `0` points, verified political actions award `±5` points (`2×` when tied to election promises), and party scores are derived strictly from their member candidates' scores.
- **Candidacy Profile Management (`/create-profile`):** Create, edit, or delete a verified candidate profile (strictly 1-to-1 per authenticated account).
- **Political Parties (`/create-party`):** Verified candidates can found political parties and manage transparent many-to-many party affiliations.
- **Election Scheduling (`/create-election`):** Create and view structured elections with client- and server-enforced UTC date range validation.
- **Decoupled Auth, i18n & Theming:** Direct Supabase authentication (sign-up, sign-in, password reset), `@ngx-translate/core` localization, and reactive light/dark mode.

---

## Architecture & Tech Stack

| Layer | Technology | Hosting |
| :--- | :--- | :--- |
| **Presentation** | Angular 22, TypeScript 6, Standalone Components, Signals, Reactive Forms, SCSS | Vercel |
| **Application** | ASP.NET Core (.NET 10), Entity Framework Core 10 (`Npgsql`), N-Tier (`Controller → Service → Repository`) | Railway (Docker `:8080`) |
| **Data & Identity** | PostgreSQL & Supabase Auth (Asymmetric OIDC/JWKS JWTs) | Supabase |
| **Testing & CI/CD** | Vitest 4 + Playwright + V8 Coverage · xUnit + Moq + SQLite EF Core + Coverlet | GitHub Actions (Atomic Deploy) |

```mermaid
flowchart LR
    User["Browser"] -->|"HTTPS"| FE["Angular 22 SPA<br/>(Vercel)"]
    FE -->|"Sign-Up / Sign-In (JWT)"| Auth["Supabase Auth<br/>(OIDC / JWKS)"]
    FE -->|"REST API (Bearer JWT)"| API["ASP.NET Core .NET 10 API<br/>(Railway Docker)"]
    API -->|"Verify Public Keys"| Auth
    API -->|"EF Core (Npgsql)"| DB[("PostgreSQL<br/>(Supabase)")]
```

---

## Repository Layout

```text
GoodVote/
├── Frontend/                  # Angular 22 SPA (core/, shared/, features/)
├── Backend/                   # ASP.NET Core .NET 10 Web API & Dockerfile
├── Backend.Tests/             # xUnit + Moq + SQLite EF Core tests & Coverlet config
├── GoodVote.sln               # .NET solution (Backend + Backend.Tests)
├── scripts/test-coverage.sh   # Local Frontend & Backend test + coverage runner
├── .github/workflows/deploy.yml # Atomic CI/CD pipeline (build, test, coverage, deploy)
├── AGENTS.md                  # Repo-wide architecture, SOLID, security & testing guide
└── Report.md                  # Full system architecture & technical design report
```

---

## Local Development

### Prerequisites
- **Node.js 22+** & `npm`
- **.NET 10 SDK**

### 1. Backend (`http://localhost:5030`)
Store your Supabase PostgreSQL connection string in local .NET User Secrets (never commit it to `appsettings.json`):

```bash
cd Backend
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "<your-postgres-connection-string>"
dotnet ef database update
dotnet run
```

### 2. Frontend (`http://localhost:4200`)
```bash
cd Frontend
npm ci
npm start
```

---

## Testing & Code Coverage

Run both Frontend and Backend test suites with coverage reports:

```bash
./scripts/test-coverage.sh           # Both tiers
./scripts/test-coverage.sh frontend  # Frontend only -> Frontend/coverage/goodvote-frontend/index.html
./scripts/test-coverage.sh backend   # Backend only  -> Backend.Tests/CoverageReport/index.html
```

Or run each tier directly:

```bash
# Frontend (Vitest + V8 coverage thresholds)
cd Frontend && npm run test:coverage

# Backend (xUnit + Coverlet)
dotnet test Backend.Tests/Backend.Tests.csproj --configuration Release \
  --collect:"XPlat Code Coverage" \
  --settings Backend.Tests/coverlet.runsettings
```

Pushes to `main` trigger `.github/workflows/deploy.yml`, which builds and tests both tiers in parallel, archives HTML coverage reports as workflow artifacts, and atomically deploys the backend to Railway followed by the frontend to Vercel.

---

## Documentation

- **[Technical Design Report](Report.md)** — Detailed architecture, security controls, database schema, CI/CD, and testing strategy.
- **[User Stories & Roadmap](USER_STORIES.md)** — Epics, acceptance criteria, Election Authority governance model, and Phase 2–4 roadmap.
- **[Agent & Contributor Guides](AGENTS.md)** — Cross-stack SOLID and security standards, plus tier-specific guides in [Frontend/AGENTS.md](Frontend/AGENTS.md) and [Backend/AGENTS.md](Backend/AGENTS.md).

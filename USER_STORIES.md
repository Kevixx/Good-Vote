# GoodVote — User Stories & Product Backlog

This document captures all user stories, authority rules, acceptance criteria, and phased delivery plans for **GoodVote**, grounded in two core principles:
1. **Democracy breaks down when voters are uninformed.**
2. **Every candidate deserves an equal playing field—ending paid political ads, campaign-spending dominance, and online influencer political persuasion so every citizen can form their own independent opinion while keeping open political conversation alive.**

---

## 1. Personas & Authority Model

| Persona | Who They Are | Key Permissions |
| :--- | :--- | :--- |
| **Normal Viewer (Unverified User)** | Any visitor or email-registered user without a registered government ID | Read-only access: browse intro mission, filter candidates, read laws & AI summaries, inspect scoreboards. **Cannot** like/dislike, react, or affect the accountability point system (prevents bot farms & astroturfing) |
| **ID-Verified Voter** | Citizen who registered & verified their government ID / eID on their profile | All Viewer permissions, plus eligible to cast verified Support/Dispute signals affecting bounded point adjustments (1 person = 1 reaction per item) and later cast official digital votes |
| **ID-Verified Candidate** | ID-verified user with a 1-to-1 `CandidateProfile` + active minimum-wage-indexed micro-fee (free once elected) | Create/edit profile, state beliefs & agenda, found/join parties, run in elections, publish itemized promises, and cast non-self peer verifications |
| **Elected Official** | Candidate confirmed as winner of an election | Profile remains permanently active and **free** throughout their term (cannot be deleted to hide accountability); tracks fulfilled/broken promises and legislative voting record |
| **Election Authority / Moderator** | Verified admin, civic commission, or accredited local/national/EU observer | Create, edit, and publish official elections; confirm election winners; approve proposals & hardship waivers; verify disputed evidence |
| **Platform Admin** | System administrator | Grant/revoke `ElectionAuthority` & `Moderator` roles, manage global position/belief catalogs & regional minimum-wage fee tiers, audit logs |

### Who Should Be Able to Create an Election?

Allowing any regular user to publish official elections directly invites spam and duplicate events. GoodVote solves this with a **staged authority model**:

1. **MVP / Now (Role-Gated + Proposal Queue):**
   - Only users with an **`Admin`** or **`ElectionAuthority`** role (enforced via JWT role claim / ASP.NET Core `[Authorize(Policy = "ElectionAuthority")]`) can publish **official elections** directly.
   - Regular users or candidates can submit an **Election Proposal** (`Status = PendingReview`) that becomes visible once approved by an `ElectionAuthority` / `Admin`.
2. **Mid-Term (Jurisdiction-Scoped Authorities):**
   - Accredited civic organizations, municipalities, universities, and NGOs receive scoped `ElectionAuthority` accounts limited to their jurisdiction (e.g., a city authority can create `Municipal` elections for Copenhagen, not `National` elections).
3. **Future (Official Election Commissions + Digital Voting):**
   - Official municipal, regional, national, and EU election commissions publish cryptographically signed election definitions connected to government eID / passport verification for safe digital voting.

---

## 2. Flexible Election & Position Model

Elections range from a small town council race to a national presidential vote or European Parliament election. To stay flexible and adjustable across every level without rigid schema rewrites, an `Election` supports:

- **Scope / Level (`ElectionScope`):** `Municipal` (City), `Regional` (State/Province), `National` (Country), `Supranational` (e.g., European Parliament), or `Custom` (e.g., local referendum, union, university).
- **Jurisdiction Metadata:** `CountryCode` (ISO-3166, optional for supranational), `RegionName`, `CityName`, plus optional `RulesJson` / custom metadata (e.g., voting system, seat count, eligibility notes).
- **Open Positions (`ElectionPosition`):** An election defines one or more contested **Positions** (e.g., `President`, `Prime Minister`, `Member of Parliament`, `Member of European Parliament (MEP)`, `Mayor`, `Regional Councilor`, `City Councilor`, or custom titles).
- **Candidate Registration (`CandidateElectionEntry`):** Candidates enroll in a specific `Election` + `Position` (optionally representing a `PoliticalParty` or running as `Independent`), enabling voters to filter candidates by **election**, **level**, and **position**.

---

## 3. Epics & User Stories

Status legend: **✅ Implemented** · **🟡 Partial** · **🔜 Phase 2 (Next)** · **📋 Phase 3** · **🔮 Phase 4 (Future)**

---

### Epic 1: Onboarding, Mission & Account Access

| ID | Status | User Story | Acceptance Criteria |
| :--- | :---: | :--- | :--- |
| **US-1.1** | ✅ | **As a visitor**, I want a clear, plain-language intro page so I immediately understand why uninformed voting hurts democracy and how GoodVote solves it. | Public `/` page explains the problem, Equal Space, and Promise Tracking in simple language; links to `/login` (or `/dashboard` when signed in); supports light/dark mode. |
| **US-1.2** | ✅ | **As a citizen**, I want to register, sign in, reset my password, and log out securely so my account is protected without exposing passwords to the API server. | Supabase Auth handles sign-up, email verification, sign-in, and password reset; protected routes redirect to `/login`; Bearer JWT is attached automatically. |

---

### Epic 2: Candidate Registration & Equal Presentation

| ID | Status | User Story | Acceptance Criteria |
| :--- | :---: | :--- | :--- |
| **US-2.1** | ✅ | **As a candidate**, I want to register my candidate profile once (bio, agenda, LinkedIn, keywords, party affiliations) so voters can evaluate me on equal footing. | Enforces 1-to-1 `UserId` constraint (`409 Conflict` + DB unique index); supports create (`POST`), update (`PUT`), and delete (`DELETE`) scoped strictly to JWT `sub`. |
| **US-2.2** | ✅ | **As a candidate**, I want to select from a **shared common pool of beliefs** or add my own custom beliefs (which automatically join the common pool for all candidates and voters) so voters with matching beliefs can find me accurately. | `GET /api/candidate/beliefs` serves defaults + all candidate-contributed beliefs deduplicated & sorted; candidates can add custom beliefs on `/create-profile`. |
| **US-2.3** | ✅ | **As a candidate**, I want to register my candidacy for a specific **election** and **position** (e.g., Parliament, President, Mayor, MEP) so voters know which race I am running in. | Candidate can enroll in an active/upcoming election for a valid `Position` (and withdraw before deadline); prevents duplicate registration for the same election & position. |
| **US-2.4** | ✅ | **As a voter**, I want to open a dedicated **candidate detail page** (`/candidates/:id`) so I can read their full biography, policy agenda, party links, contested elections, and promise record in one place. | Clicking a candidate card navigates via Angular Router to `/candidates/:id` displaying full structured info (replacing raw `window.location.href`). |

---

### Epic 3: Political Parties & Affiliations

| ID | Status | User Story | Acceptance Criteria |
| :--- | :---: | :--- | :--- |
| **US-3.1** | ✅ | **As a registered candidate**, I want to register/found a political party so like-minded candidates can organize transparently. | Protected by `candidateGuard` on Frontend and `UnauthorizedAccessException` → `403 Forbidden` on Backend; records `FounderCandidateId` and auto-joins founder. |
| **US-3.2** | ✅ | **As a candidate**, I want to browse existing political parties and join or leave a party from my profile so voters see my current affiliations accurately. | `GET /api/party` returns all parties; candidacy form loads real party list for multi-select; many-to-many join table updates cleanly. |
| **US-3.3** | 🔜 | **As a voter**, I want to view a political party's page (mission, founder, member candidates) so I can see who belongs to which party. | Public party listing & detail view showing description, founding candidate, and linked member profiles. |

---

### Epic 4: Flexible Multi-Level Elections

| ID | Status | User Story | Acceptance Criteria |
| :--- | :---: | :--- | :--- |
| **US-4.1** | ✅ | **As an Election Authority / Admin**, I want to register an election of any size (city, regional, national, EU Parliament, or custom) with start/end UTC dates and contested positions so the platform works for every democratic level. | `Election` stores `Scope`, `Country`, `Region`, `City`, `Positions[]`, `StartDate`, `EndDate`; MVP currently allows any authenticated user (`[Authorize]`), ready for role-gating later. |
| **US-4.2** | 🔜 | **As an Election Authority / Admin**, I want to adjust an election's metadata, positions, or schedule before voting opens so local/national nuances can be handled flexibly. | Authorized roles can `PUT /api/election/{id}` to add/edit positions, descriptions, or dates with audit timestamps (`UpdatedAt`). |
| **US-4.3** | 🔜 | **As a citizen or candidate**, I want to propose a missing local or regional election for moderator review so smaller elections are not overlooked. | Authenticated users can submit a `PendingReview` election proposal; authorities approve (`Published`) or reject with a reason. |
| **US-4.4** | ✅ | **As a voter**, I want to browse upcoming, active, and past elections filtered by level (City, Regional, National, EU) and location so I can see which votes affect me. | Public `GET /api/election` supports filtering by `scope` and `country` (ordered by `StartDate`). |

---

### Epic 5: Voter Discovery & Multi-Facet Filtering (Phase 2 Priority)

| ID | Status | User Story | Acceptance Criteria |
| :--- | :---: | :--- | :--- |
| **US-5.1** | ✅ | **As a voter**, I want to **filter candidates by my beliefs and priority topics** (e.g., Healthcare, Education, Climate, Economy, Digital Rights) so I can quickly find candidates aligned with what I care about. | Multi-select belief/topic filter matches selected beliefs server-side and renders clear chips on candidate cards and detail pages. |
| **US-5.2** | ✅ | **As a voter**, I want to **filter candidates by election** (and election scope: City, Regional, National, EU) so I only see candidates I can actually vote for. | Selecting an election or jurisdiction scope filters the candidate directory to enrolled candidates in that election. |
| **US-5.3** | ✅ | **As a voter**, I want to **filter candidates by position** (e.g., Parliament, President, Prime Minister, Mayor, MEP) so I can compare contenders competing for the same office. | Position filter narrows candidates to those running for the selected office(s). |
| **US-5.4** | ✅ | **As a voter**, I want to **combine filters** (beliefs + election + position + party + keyword search) and clear them in one click so browsing feels effortless. | Backend `GET /api/candidate/all` accepts composable query params (`q`, `beliefs`, `electionId`, `scope`, `position`, `partyId`) with one-click filter reset in the UI. |
| **US-5.5** | 🔜 | **As a voter**, I want to **compare 2–3 candidates side by side** on their bio, agenda, beliefs, party, and track record so I can make an informed decision with low cognitive effort. | Clean comparison view showing standardized fields in aligned columns. |

---

### Epic 6: Political News, Accountability Point System & Promise Tracking

| ID | Status | User Story | Acceptance Criteria |
| :--- | :---: | :--- | :--- |
| **US-6.1** | ✅ | **As a voter**, I want a **News & Political Actions page** (`/news`) with a **changeable location filter** (City, Region, Country, EU/Scope, saved in `localStorage`) so I can follow election announcements and political actions where I live—or switch to any other region anytime. | `GET /api/news` filters by `scope`, `country`, `region`, `city`, `type`, and `promiseRelevantOnly`; active location persists locally and can be changed or cleared anytime. |
| **US-6.2** | ✅ | **As a voter**, I want candidates to earn or lose **Accountability Points** strictly from **concrete political actions** (never from general news or election announcements), with **2× higher weight** when an action relates directly to an election promise. | Deterministic backend scoring (`AccountabilityScoring`): `ElectionAnnouncement` = `0 pts`, `PoliticalAction` = `±5 pts` (`±10 pts` when promise-relevant), `PromiseUpdate` = `±12 pts` (`6 × 2`); score impact is visible on every card. |
| **US-6.3** | ✅ | **As a voter**, I want **party scores** to be calculated **strictly from their member candidates' scores** (never from party ads or general headlines) so a party's reputation reflects its members' real actions. | `GET /api/news/scores` computes `PartyScoreDto` exclusively by aggregating member candidates' scores (`TotalPoints` and `AveragePointsPerMember` so large parties cannot dominate solely through headcount). |
| **US-6.4** | ✅ | **As a candidate**, I want to publish individual, concrete **promises / policy commitments** (title, details, topic tag, optional election & target date) linked to my profile so voters know exactly what I commit to. | `CandidatePromise` entity linked to `CandidateProfile` (and optional `Election`); immutable creation timestamp (`CreatedAt`); strictly scoped to authenticated candidate via JWT `sub`. |
| **US-6.5** | ✅ | **As a candidate**, I want to update a promise's status (`Proposed`, `In Progress`, `Fulfilled`, `Compromised`, `Broken`) with a rationale and public **evidence link** so every status change is verifiable and auditable. | Status changes append to `PromiseStatusUpdate` history (previous status, new status, rationale, evidence URL, UTC timestamp) and display on `/candidates/:id` alongside the Accountability Scorecard. |
| **US-6.6** | ✅ | **As a voter**, I want **new laws and reforms** on `/news` with **attached politicians** (Sponsor, Voted For, Voted Against, Abstained) that directly affect those politicians' and parties' accountability points. | `NewsItemTypes.LawOrReform` supports multiple `NewsItemPoliticianAttachment` records with deterministic role/outcome/promise-relevance points that roll up into candidate and party scores. |
| **US-6.7** | ✅ | **As a voter**, I want an **AI Law & Reform Summarizer** to turn dense bills and reforms into short, neutral, plain-language summaries so I can understand legislation without legal jargon or cognitive pressure. | `POST /api/news/summarize-law` (`ILawSummaryService`) produces a neutral plain-language summary and key impacts (using Gemini API when configured, with a deterministic offline fallback) and displays it on law cards. |
| **US-6.8** | ✅ | **As a verified candidate**, I want to **verify/support or dispute** political actions and laws (a peer "like/verify" system connected to accountability points, with anti-self-voting and bounded caps) so trustworthy actions gain credibility without clique gaming. | `POST /api/news/{id}/react` allows registered candidates (never on their own action) to toggle `Support` (`+1 pt`) or `Dispute` (`-1 pt`), clamped to `[-5, +5]` per item with a unique `(NewsItemId, CandidateProfileId)` constraint. |
| **US-6.9** | 🔜 | **As a voter**, I want to filter the Accountability Scoreboard by location or election term and flag disputed actions for moderator review so long-term accountability stays fair and neutral. | Term/location-scoped scoreboard filters and moderator review queue for heavily disputed items. |

---

### Epic 7: Identity Verification Tiers, Anti-Bot Integrity & Safe Digital Voting

| ID | Status | User Story | Acceptance Criteria |
| :--- | :---: | :--- | :--- |
| **US-7.1** | 📋 | **As a candidate**, I want to register and verify my real-world government ID / eID on my profile so voters know every listed candidate is a real, unique person and never an impersonator or bot. | Identity verification (eIDAS, national eID, or KYC/NFC passport check) is required to activate an official candidate profile; stores only verification status, jurisdiction, and a non-reversible salted hash (never raw ID scans in app tables); displays a `Verified Candidate` badge. |
| **US-7.2** | 📋 | **As a platform safeguarding democracy**, I want to separate **Normal Viewers** (no ID required, read-only) from **ID-Verified Voters** and **ID-Verified Candidates** so only verified humans can cast likes/dislikes (Support/Dispute) that affect the accountability point system. | Unverified email accounts can freely read all public data but receive `403 Forbidden` if attempting to react (`POST /api/news/{id}/react`); ID-verified voters and candidates get strictly one reaction per item (with anti-self-voting and bounded point caps) so bot farms and paid troll networks cannot manipulate scores. |
| **US-7.3** | 🔮 | **As an ID-verified voter**, I want to verify my voter eligibility securely (ID / passport / national eID) and cast a safe, auditable digital vote inside GoodVote without revealing how I voted. | Zero-knowledge / separated identity-vs.-ballot architecture ensuring 1-person-1-vote eligibility alongside a secret ballot guarantee, end-to-end verifiable (E2E-V) receipts, and independent audit trails overseen by official election commissions. |

---

### Epic 8: Ad-Free Platform Sustainability & Minimum-Wage-Indexed Candidacy Fee

| ID | Status | User Story | Acceptance Criteria |
| :--- | :---: | :--- | :--- |
| **US-8.1** | 📋 | **As a candidate**, I want to pay a tiny, fair **maintenance micro-fee** (benchmarked around ~€1/\$1 in high-income countries and scaled proportionally lower based on regional minimum wage) to keep my active candidacy profile live so the platform stays 100% ad-free, independent of donors, and free of spam profiles. | Fee is calculated from the candidate's election jurisdiction minimum wage (e.g., `~0.1%` of local monthly minimum wage, capped at €1–€2/month and scaled down to cents in lower-income regions, plus a moderator-approved hardship waiver so poverty never blocks candidacy); lapses pause visibility after a grace period without erasing historical accountability logs. |
| **US-8.2** | 📋 | **As an elected candidate (winner)**, I want my profile to automatically transition to **`ElectedOfficial` status at zero cost** once I win an election so I stop paying the candidacy fee while voters retain permanent, uninterrupted access to my promise and law-voting accountability record. | When an `ElectionAuthority` confirms an election winner, billing stops automatically (`Status = ElectedOfficial`), the profile remains publicly live for the full term (and read-only archived afterward), and cannot be deleted to hide broken promises or negative points. |
| **US-8.3** | 📋 | **As a citizen**, I want a public **Platform Transparency & Funding Ledger** showing hosting/AI costs, candidate micro-fee totals, and any capped non-profit grants or citizen donations so I can verify GoodVote never sells influence, ads, or score boosts. | Public `/transparency` summary publishes monthly operating costs vs. revenue sources; strictly prohibits paid boosts, political ads, or uncapped donations. |

---

### Epic 9: ISO Compliance, Structured Audit Logging & Security Governance

| ID | Status | User Story | Acceptance Criteria |
| :--- | :---: | :--- | :--- |
| **US-9.1** | ✅ | **As a Platform Admin / Auditor**, I want **ISO/IEC 27001–aligned structured logging and an immutable Audit Trail** (with correlation IDs and ISO 8601 UTC timestamps) so every security-relevant event and accountability mutation can be traced without exposing PII or secrets. | Backend emits structured JSON logs with `X-Correlation-ID`, ISO 8601 UTC timestamps, route, status code, and latency; persists append-only `AuditLogs` (`GET /api/audit/mine` + domain mutation hooks + 401/403 security denials); redacts JWTs, Bearer tokens, passwords, and log-injection control characters. |
| **US-9.2** | 📋 | **As a citizen**, I want **ISO/IEC 27701 (Privacy / GDPR)** controls—including data minimization, self-service data export, retention limits, and transparent erasure rules—so my personal data is strictly protected. | Users can export their own account data in JSON; identity checks store only verification status + non-reversible salted hash (zero raw ID scans); automated retention policies purge stale operational logs; account deletion removes private PII while preserving public civic records of elected officials per legal transparency rules. |
| **US-9.3** | 🟡 | **As a security maintainer**, I want **ISO/IEC 27001 operational hardening**—rate limiting, strict HTTP security headers, automated vulnerability scanning in CI, and verified database backup/recovery procedures—so GoodVote resists abuse, DDoS, and tampering. | Implemented: ASP.NET Core global (`120/min`) + AI summarization (`10/min`) rate limiting (`429` + `Retry-After`) and baseline security headers (`CSP`, `HSTS`, `X-Content-Type-Options`, `X-Frame-Options`, `Referrer-Policy`, `Permissions-Policy`, `Cache-Control: no-store`). Remaining: CI CVE scanning & scheduled backup restore drills. |
| **US-9.4** | 🟡 | **As an international civic platform**, I want strict compliance with **ISO data, quality, and accessibility standards** (**ISO 8601**, **ISO 3166**, **ISO 639**, **ISO/IEC 25010**, and **ISO/IEC 40500 / WCAG 2.1 AA**) so GoodVote is reliable, interoperable, and accessible to every citizen. | Implemented: ISO 8601 UTC timestamps across logs/DB, `/health` liveness and `/ready` PostgreSQL readiness probes (ISO/IEC 25010). Remaining: strict ISO 3166 region code normalization and formal WCAG 2.1 AA audit. |

---

## 4. Recommended Implementation Order (Next Slices)

To deliver maximum user value quickly without breaking existing functionality:

1. **Slice A — Flexible Elections, Positions & Authority Roles (`US-4.1`, `US-4.2`, `US-4.4`, `US-2.3`):**
   - Extend `Election` model with `Scope` (`Municipal`, `Regional`, `National`, `Supranational`, `Custom`), `CountryCode`, `RegionName`, `CityName`, `Positions` (`List<string>` or `ElectionPosition`), and `Status`.
   - Add `CandidateElection` join entity (`CandidateProfileId`, `ElectionId`, `Position`).
   - Add `GET /api/election` (filterable) and `GET /api/party` endpoints, plus role-based `ElectionAuthority` authorization policy.
   - Add EF Core migration + full `Backend.Tests` (Services, Controllers, SQLite Repositories).
2. **Slice B — Multi-Facet Voter Filtering & Candidate Detail View (`US-5.1`–`US-5.4`, `US-2.2`, `US-2.4`):**
   - Add composable server-side filtering to `GET /api/candidate/all` (`q`, `beliefs`, `electionId`, `scope`, `position`, `partyId`) and structured belief/policy tags on `CandidateProfile`.
   - Build a clean, low-cognitive-load filter bar on the Candidate Directory (`/dashboard`) with belief chips, election selector, position selector, party selector, and search input synced to URL query params.
   - Add dedicated `/candidates/:id` detail page and wire `CandidacyProfileComponent` to real parties, beliefs, and election/position enrollment.
3. **Slice C — Agenda & Promise Tracking (`US-6.1`–`US-6.3`):**
   - Add `CandidatePromise` + append-only `PromiseStatusUpdate` models, endpoints, and Accountability Scorecard UI.

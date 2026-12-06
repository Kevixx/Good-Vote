# GoodVote — User Stories & Product Backlog

This document captures all user stories, authority rules, acceptance criteria, and phased delivery plans for **GoodVote**, grounded in two core principles:
1. **Democracy breaks down when voters are uninformed.**
2. **Every candidate deserves an equal playing field—ending paid political ads, campaign-spending dominance, and online influencer political persuasion so every citizen can form their own independent opinion while keeping open political conversation alive.**

---

## 1. Personas & Authority Model

| Persona | Who They Are | Key Permissions |
| :--- | :--- | :--- |
| **Visitor / Citizen** | Any person visiting GoodVote (unauthenticated or signed-in voter) | Read intro mission, browse & filter candidates, view elections, parties, and promise-tracking scorecards |
| **Candidate** | Registered user with a 1-to-1 `CandidateProfile` | Create/edit/delete own profile, state beliefs & policy agenda, found/join political parties, register to run in an election for a specific position, publish itemized promises |
| **Election Authority / Moderator** | Verified admin, civic commission, or accredited local/national/EU observer | Create, edit, and publish official elections; approve community-submitted election proposals; verify promise status evidence |
| **Platform Admin** | System administrator | Grant/revoke `ElectionAuthority` & `Moderator` roles, manage global position/belief catalogs, audit moderation logs |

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
| **US-6.6** | 🔜 | **As a voter**, I want to flag disputed political actions or inaccurate promise updates with counter-evidence so moderator review keeps the point system neutral and tamper-resistant. | Flag queue reviewed by verified moderators; prevents partisan gaming while preserving transparency. |
| **US-6.7** | 🔜 | **As a voter**, I want to filter the Accountability Scoreboard by location or election term and see a candidate's **promise fulfillment percentage** alongside raw points so scores stay fair across short- and long-serving candidates. | Term-scoped scoreboard + fulfillment ratio (`%` kept) derived from `CandidatePromise` records. |

---

### Epic 7: Future — Identity Verification & Safe Digital Voting

| ID | Status | User Story | Acceptance Criteria |
| :--- | :---: | :--- | :--- |
| **US-7.1** | 🔮 | **As a candidate**, I want to verify my real-world identity via government eID or passport so voters know my profile is genuinely mine and not an impersonator. | Integration with eID / KYC provider (e.g., eIDAS, MitID, NFC passport check); stores only verification status & non-reversible hash—never raw passport scans in app tables; displays a `Verified Identity` badge. |
| **US-7.2** | 🔮 | **As a citizen**, I want to verify my voter eligibility securely (ID / passport / national eID) so every eligible person gets exactly one vote in elections they belong to. | Zero-knowledge / separated identity-vs.-ballot design so eligibility is verified without linking a citizen's real name to how they voted (secret ballot guarantee). |
| **US-7.3** | 🔮 | **As a citizen**, I want to cast a safe, auditable digital vote inside GoodVote for approved elections and verify that my ballot was counted without revealing my choice. | End-to-end verifiable (E2E-V) voting protocol, cryptographic receipt verification, and independent audit trail overseen by official election commissions. |

---

## 4. Recommended Implementation Order (Phase 2 Blueprint)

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

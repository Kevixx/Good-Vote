# Frontend Agent Guide (Angular 22)

Read the repository-wide [`../AGENTS.md`](../AGENTS.md) first. This guide covers Angular architecture, SOLID practices, coding standards, and testing structure for `Frontend/`.

---

## 1. Tech Stack & Tooling

- **Framework:** Angular `22.1.x` (Standalone Components, Signals, Reactive Forms, `@angular/build:application`)
- **Language:** TypeScript `6.0.x` (strict compiler & template options in `tsconfig.json`)
- **Styling:** SCSS (`src/styles.scss` + component-scoped `*.scss`; production budget warns at `8kB`, errors at `16kB` per component)
- **Auth Client:** `@supabase/supabase-js` wrapped exclusively inside `AuthService`
- **Localization (i18n):** `@ngx-translate/core` + `@ngx-translate/http-loader` (`public/assets/i18n/en.json`), preloaded via `provideAppInitializer` in `src/app/app.config.ts`
- **Testing:** Vitest `4.x` via `@angular/build:unit-test` with `@vitest/browser-playwright` (headless Chromium) & `@vitest/coverage-v8`
- **Formatting:** Prettier (`.prettierrc`: `printWidth: 100`, `singleQuote: true`, Angular HTML parser)

---

## 2. Directory Structure & Ownership

```text
Frontend/
├── public/assets/
│   ├── i18n/en.json                 # All user-facing text & error strings
│   ├── icons/                       # Custom SVG icons (rendered via IconComponent)
│   └── images/                      # Static images
└── src/
    ├── test-setup.ts                # Global Vitest stubs (localStorage, matchMedia)
    ├── environments/                # environment.ts (prod) & environment.development.ts (localhost:5030)
    └── app/
        ├── app.config.ts            # Global providers, interceptors, i18n initializer
        ├── app.routes.ts            # Unauthenticated vs. guarded MainLayoutComponent routes
        ├── auth-interceptor.ts      # Functional HttpInterceptorFn attaching Bearer JWT
        ├── core/                    # Singleton services & functional route guards
        │   ├── auth/                # AuthService (Supabase Auth wrapper)
        │   ├── guards/              # authGuard, candidateGuard (CanActivateFn)
        │   └── services/            # candidate/, election/, news/, party/, promise/, theme.service.ts
        ├── shared/                  # Cross-feature reusable UI & contracts
        │   ├── components/          # Pure/presentational UI (candidate-card, badges, icon, logo, navbar, tooltip, main-layout-component)
        │   └── dtos/                # TypeScript interfaces matching Backend/Core/DTOs/
        └── features/                # Route-level smart/container feature views
            ├── intro/               # Public landing & mission page
            ├── access/              # login, forgot-password, update-password
            ├── dashboard/           # Authenticated landing page
            ├── candidate/           # candidate-list, candidate-detail, candidacy-profile
            ├── news/                # news-page (laws, AI summaries, peer verifications, scoreboard)
            ├── party/               # create-party
            └── election/            # create-election
```

### Placement Rules
- **Smart / container components** (route targets, form orchestration, service calls) go in `src/app/features/<domain>/<feature-name>/`.
- **Reusable presentational components** (inputs/outputs only, no domain HTTP calls) go in `src/app/shared/components/<name>/`.
- **API & state services** (`providedIn: 'root'`) go in `src/app/core/services/<domain>/`.
- **DTOs** go in `src/app/shared/dtos/` as TypeScript `interface` definitions (never embed ad-hoc payload shapes inside components).

---

## 3. SOLID Principles in Angular

1. **Single Responsibility (SRP)**
   - **Services** own HTTP requests, Supabase calls, DTO mapping, and shared reactive state (`ThemeService`, `AuthService`, `CandidateService`, etc.).
   - **Feature components** coordinate user interaction, form state, loading/error signals, and routing—never construct raw API URLs or call `HttpClient` directly.
   - **Shared components** render data passed via inputs and emit user intents via outputs.
   - **Custom validators** (e.g., `dateRangeValidator`) must be small pure functions decoupled from component state.

2. **Open/Closed (OCP)**
   - Compose cross-cutting HTTP and routing behavior through functional interceptors (`HttpInterceptorFn`) and functional guards (`CanActivateFn`) registered in `app.config.ts` and `app.routes.ts`.
   - Extend UI variants through inputs, CSS variables/themes (`ThemeService`), and `TranslatePipe` keys rather than duplicating components.

3. **Liskov Substitution (LSP)**
   - Keep service method signatures and Observable return types predictable and strictly typed (avoid `Observable<any>` in new code; return `Observable<CandidateDto>`, `Observable<void>`, `Observable<boolean>`, etc.).
   - Presentational components must gracefully handle optional/empty inputs (`bio`, `linkedInUrl`, `keyWords`, `partyIds`).

4. **Interface Segregation (ISP)**
   - Maintain separate DTO interfaces for distinct operations (e.g., `CreateCandidateDto` vs. `CandidateDto`, `CreatePartyDto` vs. `PartyDto`).
   - Do not pass whole services or oversized objects into shared components when a small input contract suffices.

5. **Dependency Inversion (DIP)**
   - Inject dependencies using Angular's `inject()` function (`private candidateService = inject(CandidateService)`).
   - Never import or instantiate Supabase clients outside `AuthService`.
   - Always inject `Router`, `TranslateService`, and domain services so unit tests can cleanly substitute mocks via `TestBed` providers.

---

## 4. Coding Conventions

- **Standalone Components Only:** Always set `standalone: true` and declare exact `imports: [...]` (no NgModules).
- **Signals for Component & UI State:** Use `signal()`, `computed()`, and `effect()` for reactive component state (`isLoading`, `errorMessage`, `pageReady`, theme state). Use RxJS for async HTTP streams and route guards.
- **Typed Reactive Forms:** Prefer `this.fb.nonNullable.group(...)` with explicit validators and clean helper methods (`isFieldInvalid`). Disable forms while submitting and re-enable on error.
- **No Hardcoded User-Facing Text:** Every visible label, button, validation hint, and error message must live in `public/assets/i18n/en.json` and be rendered with `TranslatePipe` or `this.translate.instant(...)`.
- **Clean Subscription Lifecycle:** HTTP `HttpClient` observables complete automatically; for any long-lived observable stream, use `takeUntilDestroyed()` or the `async` pipe.
- **File Naming:** Follow the existing convention in each folder (`*.ts`, `*.html`, `*.scss`, `*.spec.ts`, `*.service.ts`, `*-guard.ts`, `*-dto.ts`).
- **ISO Compliance & Fairness (ISO 639-1, ISO/IEC 40500 / WCAG 2.1 AA, ISO/IEC 27001):**
  - Keep all i18n bundles under ISO 639-1 codes (`public/assets/i18n/en.json`, etc.) with zero hardcoded visible strings.
  - Follow WCAG 2.1 AA / ISO/IEC 40500 semantics: explicit `<label>` or `aria-label` on icon/form controls, visible keyboard focus, semantic landmarks, and sufficient contrast in both light and dark themes.
  - Never log JWT tokens, passwords, or raw personal identifiers to `console` or store secrets in `localStorage`.
  - Keep candidate discovery lists randomly ordered (`CandidateListComponent.shuffleUnbiased`) — never sort discovery results alphabetically or chronologically.

---

## 4.1 Responsiveness & Multi-Screen Layout Rules

Every page, form, and shared component must work cleanly from small phones to wide desktop monitors without horizontal overflow, clipped controls, or misaligned sibling elements:

- **Standard Breakpoints:**
  - **Mobile (`<= 640px`):** Collapse multi-column grids (`grid-template-columns: 1fr`), stack inline filter/enrollment/date rows vertically, reduce outer horizontal padding to `1rem`, and allow chip/tab/button bars to wrap (`flex-wrap: wrap`).
  - **Tablet (`641px–900px` & `--breakpoint-md: 768px`):** Use 2-column grids for compact filters/cards; switch the navbar into its mobile drawer at `--breakpoint-md` (`768px`).
  - **Desktop (`> 900px`):** Cap page containers to readable widths (`max-width: 1120px` for directories, feeds, and landing pages; `640px` for multi-field forms; `450px` for focused access cards) and keep prose around `60ch–72ch`.
- **Flex/Grid Overflow Safety:** Always use `minmax(0, 1fr)` on CSS Grid columns and `min-width: 0` on growing flex children (`flex: 1`) so long text, URLs, or badges never blow out container widths.
- **Sibling Control Alignment:** In horizontal action bars (e.g., primary submit + delete icon button), use `align-items: stretch` so sibling buttons automatically match heights across all screen sizes and font scales.
- **Touch & Tap Targets:** Keep interactive buttons and icon controls comfortably clickable on mobile (at least `~40px–44px` hit height/width) and avoid relying solely on hover tooltips for critical actions.
- **Fluid Typography & Tables:** Use `clamp(...)` for display/page headings, wrap wide data tables in `.table-responsive` (`overflow-x: auto`), and stay within Angular's `8kB` warning / `16kB` error per-component SCSS budget by placing reusable primitives in `src/styles.scss`.
- **Viewport Verification:** Whenever creating or modifying UI layouts, verify structure and readability at mobile (`375px`), tablet (`768px`), and desktop (`1280px`).

---

## 5. Testing Structure & Guidelines

Every file under `src/app/` (components, services, guards, interceptors) has a **co-located `*.spec.ts`** file in the same directory.

### Standard Test Setup
- **Runner:** `ng test` (`@angular/build:unit-test` powered by Vitest `4.x` + Playwright Chromium).
- **Global Mocks:** Import `test-setup.ts` (relative path, e.g. `../test-setup`) whenever a test exercises `localStorage` or `window.matchMedia` (such as `App` or `ThemeService`).
- **Mocking Utilities:** Use `vi.fn()`, `vi.spyOn()`, and `vi.clearAllMocks()` from `'vitest'`.

### Patterns by Artifact Type

#### A. HTTP Services (`src/app/core/services/**/*.spec.ts`)
- Configure `TestBed` with `[provideHttpClient(), provideHttpClientTesting()]`.
- Inject `HttpTestingController` and **always call `httpMock.verify()` in `afterEach()`** so unexpected or unfulfilled requests fail the test.
- Assert exact URL (`${environment.apiUrl}/...`), HTTP method (`GET`/`POST`/`PUT`/`DELETE`), request payload, response mapping (e.g., `{ isCandidate: true } -> true`), and HTTP error propagation.

#### B. Standalone Components (`src/app/features/**/*.spec.ts`, `src/app/shared/components/**/*.spec.ts`)
- Import the standalone component in `TestBed.configureTestingModule({ imports: [MyComponent], providers: [...] })`.
- Provide mocked services via `{ provide: CandidateService, useValue: mockCandidateService }`, mocked `Router`/`ActivatedRoute`, and `provideTranslateService()` whenever the template or class uses `@ngx-translate/core`.
- Test:
  1. Creation & initial load (`ngOnInit` happy path, `204 No Content` / empty state, and error state).
  2. Form validation (invalid form blocks service call and marks controls touched; custom validators like `dateRangeValidator`).
  3. Submit/update/delete flows (loading signal toggles, form disable/re-enable, exact service payload, navigation on success, `errorMessage` signal on failure).
  4. User interactions & conditional DOM rendering (`fixture.detectChanges()`, querying rendered elements).

#### C. Functional Guards & Interceptors (`*-guard.spec.ts`, `auth-interceptor.spec.ts`)
- Invoke functional guards/interceptors inside `TestBed.runInInjectionContext(() => guard(...))`.
- Test both allow (`true`) and deny/redirect (`UrlTree` / `router.createUrlTree(...)` or `router.navigate(...)`) branches, as well as network/error fallbacks.
- For `authInterceptor`, verify that `Authorization: Bearer <token>` is attached when a token exists and omitted when unauthenticated.

---

## 6. Commands

Run inside `./Frontend`:

```bash
# Install dependencies (clean CI install)
npm ci

# Start local dev server (http://localhost:4200 -> http://localhost:5030)
npm start

# Production build (verifies TypeScript, strict templates, and bundle budgets)
npm run build

# Run unit tests in watch mode
npm test

# Run full CI test suite with coverage in headless Chromium
npm run test -- --watch=false --browsers=chromium --no-progress --coverage
```

# Bilingual (Arabic / English) localization plan

Status: Completed

## Outcome

The MVC site opens in Arabic (RTL) by default, offers an AR/EN switcher in the navigation and auth layouts that persists the choice in a cookie, and keeps every existing flow and test green in both cultures. Demo data is seeded locally and the full SQL/browser suite is the verification gate.

## Scope

- Full demo data seed on the local SQL Server instance.
- Request localization pipeline, default `ar`, supported `ar`/`en`, query-string and cookie culture providers.
- Culture switcher in shared layouts; RTL stylesheet/font selection; `lang`/`dir` per request.
- Localized UI copy in layouts and Razor views through a shared resource catalog.
- Localized data-annotation display names and validation messages.
- Localized controller user messages without changing TempData keys or business rules.
- Test configuration override so existing English assertions stay valid.

## Non-goals

- Changing domain enums, status comparison logic, routes, database schema, or business rules.
- Translating seeded proper names (people, emails, phone numbers).
- Adding new NuGet dependencies.
- Changing production fail-fast configuration checks.

## Tasks

| ID | Action | Files | Depends on | Acceptance criteria | Verification | Status |
| --- | --- | --- | --- | --- | --- | --- |
| S1 | Seed full demo data locally | none | — | Demo user, 3 trainers, 3 members, 3 health records, 3 memberships, 3 sessions, 2 bookings exist | Startup logs + full suite | Done |
| L1 | Localization infrastructure | Program.cs, Localization/* | S1 | Default ar, supported ar/en, query + cookie providers, no build errors | build + unit tests | Done |
| L2 | Culture switcher + RTL layouts | Views/Shared/*, wwwroot/css | L1 | AR/EN switch persists; lang/dir correct; RTL CSS loaded | browser smoke | Done |
| L3 | Localize views | all Views/**/*.cshtml | L1 | Visible copy switches between ar/en; no raw English left in Arabic mode | browser smoke | Done |
| L4 | Localize annotations and messages | BLL view models, controllers | L1 | Validation/display text and TempData messages follow culture | focused tests | Done |
| T1 | Full verification | tests, docs | L1-L4 | 152/152 with SQL + browser, both cultures render | dotnet test | Done |

## Checkpoints

1. After S1: baseline full suite green (152/152).
2. After L1: build green, default tests green.
3. After L4: full SQL + browser suite green, Arabic and English smoke check.

## Evidence log

- S1: `GYM_SEED_DEMO_DATA=true` startup seeded demo member user, 3 trainers, 3 members, 3 health records, 3 memberships, 3 sessions, 2 bookings.
- Baseline: `GYM_TEST_CONNECTION_STRING=... GYM_RUN_BROWSER_TESTS=1 dotnet test --project GymManagementSolution.slnx --no-build` -> total 152, failed 0, skipped 0.
- L1: `Program.cs` registers query/cookie culture providers with default `ar`; `LanguageController` writes `.AspNetCore.Culture=c%3Den%7Cuic%3Den` for EN; tests force English via the `Localization__DefaultCulture` process environment variable in `GymTestAppFactory`/`BrowserTestApp`.
- L2: `_Layout.cshtml` and `_AuthLayout.cshtml` expose AR/EN switchers, resolve RTL Bootstrap via `Url.Content`, load `/css/rtl.css`, and emit Arabic titles. HTTP smoke: AR pages render `lang="ar" dir="rtl"`, `?culture=en` renders `lang="en" dir="ltr"`, cookie persists EN, all static assets return 200, no unresolved `~/` links.
- L3/L4: `Localization/ar.json` holds the Arabic catalog (706 entries, no duplicate keys), including full-length keys for long sentences, plan descriptions, field labels, and validation copy. Catalog entries with English source text as keys fall back to English when absent, so existing English tests stay valid.
- T1 final: `dotnet build GymManagementSolution.slnx --nologo` -> 0 warnings, 0 errors; full SQL + browser suite -> total 152, failed 0, succeeded 152, skipped 0.
- SQL seed audit: demo trainer/member/health-record/membership/session/booking rows and `demo.member@gymmanagement.local` remain present alongside pre-existing user records.

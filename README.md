# Performance Review

A web app for managers to run semiannual performance reviews of their reports. Reviews mix
manager-authored criterion ratings with read-only external data (customer-service surveys and
attendance), combined by a weighted scoring formula. Each review has a per-period editing window
with a soft deadline, a grace window, and a hard cutoff after which it locks as-is.

Backend is an ASP.NET Core minimal API (.NET 10) over an in-memory seeded store. Frontend is a
Vite + React + TypeScript SPA.

## Setup and run

Requires the .NET 10 SDK and Node 20+.

```
make install   # restore .NET packages and npm install
make dev        # run API (:5256) and SPA (:5173) together
make test       # run the xUnit suite
make seed       # build a fresh seeded dataset and print counts
make build      # build the solution and the production SPA bundle
```

The SPA proxies `/api/*` to the API, so open http://localhost:5173 after `make dev`.

Data lives in memory and is seeded at startup, so `make seed` is mainly a way to inspect the seed.
There is no database to migrate or reset.

## Tradeoffs / Decisions

- Delegation UI flow not yet created. 
- Scoring calculation is simplified. 
- Score is pinned as-calculated at record time; weights not recorded. 
- Any manager can read employee reviews. 
- Notification system not built. 

## AI Use Disclosure

- AI used in initial project scaffolding, UI development, and testing/seeding.


## Test users

The login page shows these in development.

| username | password | role |
|---|---|---|
| `anthony.langosh@example.com` | `admin` | admin |
| `reynold.gibson@example.com` | `pw` | manager (skip-level) |
| `daren.emmerich@example.com` | `pw` | manager, reports to the skip-level |
| `briana.dietrich@example.com` | `pw` | manager, reports to the skip-level |

The two team managers review their own reports; the skip-level manager sits above them and gets the
lowest-performers view. The admin reads everything and edits the scoring config. The dashboard lists
only a manager's own reports (plus anyone delegated to them); use the search box to look up any
employee.

## Stack

ASP.NET Core minimal API with built-in DI, cookie authentication against the seeded users (no JWT),
`System.Text.Json`, and centralized error handling into a `{ code, message, fields? }` envelope.
Bogus generates the seed. The frontend uses `react-router-dom`, native `fetch` behind a thin typed
wrapper, `recharts` for the two charts, and CSS Modules. No EF Core, ORM, or component library.

## Architecture

Compiler-enforced layering: `Domain -> Application -> Infrastructure -> Api`.

- **Domain** holds entities, the period and deadline functions, and the scoring formula. No I/O.
- **Application** owns the source/repository interfaces and the services (review lifecycle,
  permissions, survey aggregation). It references Domain only, never Infrastructure.
- **Infrastructure** implements the interfaces with in-memory stores and the seeder.
- **Api** wires DI, cookie auth, error middleware, and the endpoints.

### Interface seam

The data sources sit behind interfaces in Application (`IEmployeeSource`,
`ICustomerSatisfactionSource`, `IAttendanceSource`, `IReviewStore`, `IUserStore`, plus a scoring
config store). There is one binding today, an in-memory seeded store. A SQLite store would be a
second binding behind the same interfaces; it is described here but not built. The point the seam
proves is interchangeability. Business logic lives in the services, never in the stores, so a second
store implementation needs no logic changes.

### Time

Every "what time is it" decision goes through `TimeProvider`. Production registers
`TimeProvider.System`; tests register `FakeTimeProvider` to control time. No service reads
`DateTime.UtcNow` directly, and date math is UTC.

To run the app at a pretend date, set `FakeNow` to a date the clock should freeze at, for example
`FakeNow=2026-07-15 make dev`. Leave it unset for real time. This is handy because the review window
only opens in the month after a period ends, so a fixed July date lands inside an editable window.

A period ends Jun 30 or Dec 31 and is reviewed the following month. The 15th of that month is the
soft deadline, the 15th through the 30th is a still-editable grace window, and after the 30th a
non-submitted review is treated as auto-submitted and locked. Status is a pure function of
`(periodEnd, today, state)` derived on read, so nothing persists the auto-lock transition. A
consequence: on a real calendar date outside the completion months, the current period is already
past its window and shows as locked. Authoring happens during the window; the end-to-end test drives
the clock through a full window to exercise it.

## Scoring

The overall score is a single pure function in Domain, unit-tested. It is a weighted sum of the
1-to-5 criterion ratings plus the 1-to-5 customer-satisfaction rating, minus a penalty that grows
with unexcused absences. Weights come from the scoring config.

- The weights over the positive terms (criteria plus customer) sum to 1, so the positive part lands
  on the 1-to-5 scale. The absence penalty then subtracts from it, so a score can dip below 1 when
  absences are high. The output range is roughly 1 to 5, which is what the distribution chart
  assumes.
- If no non-voided customer survey exists, the customer term is dropped and the remaining criterion
  weights are renormalized to sum to 1, keeping the score on the same scale.
- An incomplete review (a required criterion missing, for an auto-locked draft) scores null rather
  than scoring partial data.
- At submit, the scoring inputs and the computed score are snapshotted onto the review and it
  becomes immutable. Editing the config later does not change already-submitted scores.

## Permissions

- Any manager or admin may read any employee and any review (org-wide read, a simplification).
- Creating, editing, or submitting a review requires being the employee's direct manager or a
  delegate, and the review must still be editable per the deadline model. The editability check runs
  server-side on every write, so a review that locks between page load and save returns 403.
- The lowest-performers view is limited to skip-level managers (a manager who manages at least one
  other manager), scoped to their subtree.
- The admin writes only the scoring config.

## Tests

xUnit, no external services. Coverage centers on the error-prone surfaces: the scoring formula
(including the null and renormalization cases), the deadline status function across before-due,
grace, and post-cutoff, the permission branches, survey aggregation with voids, and one end-to-end
pass through `WebApplicationFactory` with `FakeTimeProvider` that starts a review, fills it, submits
it, advances the clock past the cutoff, and confirms it is locked and immutable.

# Decisions

> This is a living document.
> I add a decision here the moment I make it while building,
> Format for each decision:
> Problem -> Decision -> What I rejected and why.

## 1. Money is a Value Object, not a plain `long`

**Problem:** If money is just a `long`, you can accidentally do
`fee - discount` in the wrong order, or add a negative payment,
and the compiler won't stop you. The bug only shows up as a wrong receipt.

**Decision:** A `Money` type that holds whole Taka only.
Rounding happens in ONE place. A payment amount must be > 0.
A due amount can be 0, but never negative.

**Rejected:** Using `double` for money. Double loses paisa:
`0.1 + 0.2 = 0.30000000004`. In finance, that is a bug, not a rounding error.

## 2. Idempotency-Key on money writes

**Problem:** Cashier double-clicks "Take Payment", or the network
retries. Without protection, 2 payments are created for 1 click.

**Decision:** Frontend sends `Idempotency-Key: <uuid>` on
`POST /students/{id}/payments` and `POST /payments/{id}/reversal`.
Backend saves the key with the payment. If the same key comes again, return the SAME payment,
don't create a new one.

**Rejected:** Only disabling the button. Button-disable fails
on network retry, page refresh, or 2 tabs open.

## 3. Receipt numbers: locked counter, no gaps

**Problem:** Two cashiers pay at the same time. `MAX(receipt) + 1`
gives both the same number, or a gap if one payment fails.

**Decision:** `ReceiptCounter` table, one row per branch.
`SELECT ... FOR UPDATE` locks that row. Increment the counter +
create the payment in the SAME transaction. Rollback = no gap.

Format: `001-0000001` = Branch Code (3 digits) + Sequence (7 digits, zero-padded).
Each branch has its own sequence, so Branch 001 and Branch 002
can both have `0000001` without collision.

**Rejected:** C# `lock()`. Only works on ONE server. Spec says multi-instance.
**Rejected:** Redis-only counter. If payment fails after Redis increments,
you get a gap. DB transaction avoids that.
**Rejected:** `MAX(receipt) + 1`. Race condition, duplicate or gap.

## 4. Dhaka Time is a service, not DateTime.Now

**Problem:** Spec says "Day = Bangladesh time". If the server is in
the USA, `DateTime.Now` gives the USA day. The collection report
would be wrong by one day.

**Decision:** `DhakaClock` service. One place converts
UTC -> Asia/Dhaka (UTC+6). All reports, `receivedAt` validation,
and reversal-day logic use it.

**Rejected:** Storing local time in DB. We always store UTC in DB,
convert to Dhaka only when showing to the cashier.
**Rejected:** Storing Dhaka time in DB. If server moves to another
country, all old data is wrong. DB = UTC always. UI = convert UTC -> Dhaka via DhakaClock.
Collection report groups by Dhaka day, not UTC day.

## 5. Migrations, not EnsureCreated

**Problem:** `EnsureCreated()` creates tables but cannot be
rolled back, and cannot track changes safely later.

**Decision:** EF Core Migrations. `dotnet ef migrations add`
creates a versioned change, like git for the DB.

## 6. Multi-instance safe

**Problem:** Spec says the app must run as multiple instances.
C# `lock()` only works on ONE instance. Two servers would
both think they have the lock.

**Decision:** Redis lock + Postgres row lock (`FOR UPDATE`).
Both work across instances.

## 7. What I would change in production

- Real Auth (JWT) + roles: Admin / Cashier. Spec says no login,
  so we skip it, but we leave a TODO where auth would go.
- Outbox table for audit events.
- Separate Read models for reports, so reports don't slow down payments.

## 8. Why Money is a `record`, not a `class`

**Problem:** If Money is a plain `long`, anyone can set it to -100.

**Decision:** `Money` is a `record` with `private set`.
You can only create it through the constructor, which rejects negatives.
`Add()` / `Subtract()` return a NEW Money, never change the old one.

**Rejected:** Public `set` on Amount. That would let any code do
`payment.Amount = -500` and corrupt the ledger.

## 9. Why SnapshotFee exists

**Problem:** Changing a Course fee must NOT change already-enrolled
students' payable.

**Decision:** `EnrollmentCourse.SnapshotFee` copies the fee at enrollment
time. `Student.TotalPayable` is calculated once from snapshots and
never recalculated.

## 10. Why we use Migrations, and why Unique Indexes in DB + Service

**Problem:** Two requests at the same millisecond can both pass the
Service check and create duplicates.

**Decision:** Unique indexes in DB are the last line of defense.
Service gives clean 422 error, DB prevents race-condition duplicates.
This is called "defense in depth".

**Rejected:** Only Service check. It fails under concurrency.
**Rejected:** Only DB check. DB error message is ugly for cashier.

## 11. Discount rounding: AwayFromZero, in ONE place

**Problem:** C# default rounding is banker's rounding: 100.5 -> 100.
Cashier expects school rounding: 100.5 -> 101.

**Decision:** All discount calculations use Math.Round(..., AwayFromZero).
Rounding happens only in EnrollmentService, nowhere else.

**Rejected:** Rounding in frontend. Frontend rounding can differ by browser.
**Rejected:** Rounding in multiple places. Two places = two different results.

## 12. Collection Report: Reversal counts on reversal day, not payment day

**Problem:** Payment on Dec 10, reversed on Dec 11. Which day's collection
does it reduce? If we just sum valid payments, Dec 10 looks correct
but Dec 11 looks too high.

**Decision:** Collection for a Dhaka day = Sum(payments RECEIVED that day)

- Sum(reversals CREATED that day). Reversal reduces the day it happened.

**Rejected:** Just sum valid payments by ReceivedAt. It hides reversals
and makes daily cash not match actual cash in drawer.

## 13. Errors: 400 vs 422 vs 404

**Problem:** Frontend needs to know WHY it failed. All errors as 500 is useless.

**Decision:**

- 400 = Your request is malformed. Missing Idempotency-Key, bad JSON, bad date format.
- 422 = Your request is well-formed, but business rule says no. Overpayment, duplicate enrollment, future date.
- 404 = Not found. Student / Payment / Branch doesn't exist.
- 201 = Created. Enroll / Payment succeeded and created a new thing.
- 200 = OK. Report / Reversal succeeded, no new thing created.
- 409 = Conflict. Double-reversal — payment already reversed.

**Rejected:** Return 200 with { success: false }. Frontend can't use HTTP caching / tools, and Postman shows green for errors.

## 14. Docker: Host=postgres, not localhost, and depends_on healthy

**Problem:** Last project failed with "Failed to fetch" because API
tried Host=localhost inside Docker. localhost in Docker = the API
container itself, not Postgres.

**Decision:** In Docker, ConnectionStrings Host = service name "postgres".
API depends_on postgres with service_healthy, so API waits until
Postgres is ready. Auto-migrate on startup for this assessment.

**Rejected:** Hard-coding Host=localhost in appsettings.json.
**Rejected:** Manual `dotnet ef database update` every time - forgettable.

## 15. Redis: Cache + Graceful Degradation

**Problem:** Due Report scans all students. If cashier refreshes 10x,
Postgres gets 10 heavy queries.

**Decision:** Cache Due Report for 30 seconds in Redis.
Key = "due:branch:X:program:Y". After payment/reversal, will delete all
"due:\*" keys (cache invalidation).

**Graceful degradation:** If Redis is down, API still works.
GetAsync returns null, SetAsync does nothing, no crash.
Reports just get slower, not broken.

**Rejected:** Cache for 5 minutes. Due would be stale, cashier would
take payment for already-paid student.
**Rejected:** No cache invalidation. Cache would show old due forever.

## 16. Linter: ESLint over OxLint

**Decision:** Use ESLint.

**Why:** ESLint is the industry standard for React.

**Rejected:** OxLint. Faster (Rust), but newer, smaller ecosystem,
and speed doesn't matter for a 10-file frontend. Using a bleeding-edge
tool in an assessment project looks like showing off, not engineering.
Choose boring, proven tools for assessment projects.

## 17. Controllers + CORS

**Problem:** Frontend on localhost:5173 could not call API on localhost:8080, browser blocked it.

**Decision:** CORS policy `AllowFrontend` with `WithOrigins("http://localhost:5173").AllowAnyMethod().AllowAnyHeader()`.

**Rejected:** `AllowAnyOrigin()` — too open, allows any site to call the API. PDF wants branch-scoped, controlled access.

## 18. CORS: AllowAnyHeader for Idempotency-Key

**Problem:** GET /students worked, POST /payments failed with `Network Error`. Browser blocked it, backend never saw it.

**Decision:** CORS must be `AllowAnyHeader()` — custom header `Idempotency-Key` needs explicit CORS allow. GET has no custom header, so it worked.

**Rejected:** Removing Idempotency-Key header — loses double-charge protection.

## 19. Postgres timestamptz rejects DateTimeKind.Unspecified

**Problem:** `500: Cannot write DateTime with Kind=Unspecified to PostgreSQL type 'timestamp with time zone'`. Frontend sends `"2026-12-11"` → C# makes it `Unspecified`.

**Decision:** `DateTime.SpecifyKind(req.ReceivedAt.Date.AddHours(-6), DateTimeKind.Utc)`. Dhaka midnight = previous day 18:00 UTC. All dates stored UTC, shown as Dhaka.

**Rejected:** Change column to `timestamp without time zone` — breaks the UTC rule, breaks Dhaka report.

## 20. Windows timezone ID is different

**Problem:** `TimeZoneInfo.FindSystemTimeZoneById("Asia/Dhaka")` works in Docker/Linux, crashes on `dotnet run` Windows.

**Decision:** Try `Asia/Dhaka`, fallback to `Bangladesh Standard Time` (Windows ID).

**Rejected:** Hardcode one ID — breaks the other OS.

## 21. Duplicate controller = CS0579 + CS0101

**Problem:** Pasted new `PaymentsController` on top of old one. Two classes, same name, same namespace.

**Decision:** One file, one class: only `Controllers/PaymentsController.cs`. Deleted duplicate / `_1` file. Verified with `Get-ChildItem -Recurse -Filter *.cs | Select-String "class PaymentsController"` → must show 1 line.

**Rejected:** Rename second to `PaymentsController2` — hides dead code.

## 22. Take Payment: Overpay, Future Date, Reversal

**Problem:** How to stop cashier mistakes without hiding them?

**Decision:**

- If `Amount > Due`, return `422` with `Overpay: Due is {due} Tk`. Verified: Student 2, Due 3568, try 99999 → 422.
- If `ReceivedAt` date (Dhaka) > today (Dhaka), return `422` — future date not allowed.
- Reversal never deletes. Set `IsReversed = true` + insert `Reversal` row with `Reason` + `CreatedAtUtc`. Second reversal = `409 Conflict`.
- Verified: Student 2, 2000 Tk → Receipt `001-0000003`, Due 5568 → 3568. Old reversed payments `001-0000001` (500) and `001-0000002` (400) do not count toward Paid.

**Rejected:** Auto-adjust amount to Due — hides cashier mistake, PDF forbids it.
**Rejected:** Hard delete payment on reversal — destroys audit trail, receipt gaps appear.
**Rejected:** Trust frontend date picker — user can send any date via API.

## 23. Dashboard UI: Card buttons, not blue links

**Problem:** Dashboard with blue text links looked cheap, hard to click, not like a cashier app.

**Decision:** White cards with colored round icon + title + description + `Open →`. Grid 1 / 2 / 3 columns. Same navigation, no new logic, no PDF change.

**Rejected:** Keep blue links — bad UX for cashier. Rejected: Add new features to Dashboard — PDF says Dashboard is navigation only.

## 24. Students list: Program + Courses from snapshot, not Course table

**Problem:** Students page showed only Payable / Paid / Due. Cashier couldn't tell which program / courses a student took.

**Decision:** `GET /api/students` returns `programName` (lookup by `Student.ProgramId`) + `courses` from `EnrollmentCourse.CourseName` (snapshot name).

**Rejected:** Join to `Course` table. If admin renames / deletes a Course, old students' history would change or go blank. Snapshot name never changes. PDF REQUIRED: list must show what student enrolled in.

## 25. Due Report: only Due > 0, sorted Due desc

**Problem:** Due Report listed fully-paid students too, sorted by Name. Cashier had to scan to find who actually owes.

**Decision:** Skip `due <= 0` in `ReportsController.Due`, sort by `Due` desc. Also returns `programName` + `courses` like Students.

**Rejected:** Return all students and filter in frontend — wastes bandwidth, and API contract should mean "due".

## 26. Collection Report: Reversal counts on reversal day

**Problem:** Already decided in #12, verified in Step 15: Mirpur today Payments 0, Reversals 900 → Net -900 is correct. A day with only reversals goes negative.

**Decision:** Keep `totalPayments = sum(Received that Dhaka day)`, `totalReversed = sum(Reversals Created that Dhaka day)`, `net = payments - reversed`. No filtering of reversed payments from `totalPayments` — otherwise same-day payment + reversal would give -2000 instead of 0.

## 27. Invoice: 1 API call, not 2

**Problem:** Invoice called `GET /students/{id}` + `GET /students/{id}/payments`. Second endpoint doesn't exist → 404, payments empty.

**Decision:** Use only `GET /api/students/{id}` which already returns `Courses` (with `SnapshotFee`), `Payments` (with `ReceiptNumber`, `IsReversed`, `ReversalReason`), `Paid`, `Due`. Deleted `getStudentPayments` from `api.js`.

**Rejected:** Add a new `/payments` endpoint — duplicate data, 2 sources of truth.

## 28. No global Branch selector in header — NOT IN PDF

**Problem:** Top-bar Branch selector + per-page Branch dropdown fought each other. Top said `narayanGanj`, Students dropdown said `All Branches`, list showed all branches.

**Decision:** Deleted global selector from `Layout.jsx`. Each page owns its own Branch: Enroll form (PDF REQUIRED), Students filter, Reports filter. One source of truth per page, no reload hack.

**Rejected:** Keep both and sync via `localStorage` + custom events — fragile, confusing to reviewer, NOT IN PDF.

## 29. Search: case-insensitive + live, all 3 ways work

**Problem:** Search `abdur` found nothing, `Abdur` found 2. Cashier shouldn't have to guess capitalisation. And search required clicking Search / Enter.

**Decision:**

- Backend: `EF.Functions.ILike(s.Name, "%...%")` in Postgres. `ABDUR == abdur == Abdur`. Applies to Students + Invoice (both use `GET /api/students?search=`).
- Frontend Students: live search with 300ms debounce on typing + Enter + Search button all call the same `load()`. Button kept, not deleted.

**Rejected:** `ToLower()` in C# — works but can't use Postgres index, slower. `Contains` — case-sensitive in Postgres.
**Rejected:** Live-only, no button — cashier on slow network wants explicit Search.

---

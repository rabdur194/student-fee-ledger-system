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
`POST /payments` and `POST /reversal`. Backend saves the key with
the payment. If the same key comes again, return the SAME payment,
don't create a new one.

**Rejected:** Only disabling the button. Button-disable fails
on network retry, page refresh, or 2 tabs open.

## 3. Receipt numbers: locked counter, no gaps

**Problem:** Two cashiers pay at the same time. `MAX(receipt) + 1`
gives both the same number, or a gap if one payment fails.

**Decision:** `ReceiptCounter` table, one row per branch.
`SELECT ... FOR UPDATE` locks that row. Increment the counter +
create the payment in the SAME transaction. Rollback = no gap.

Format: `001-000001` = Branch Code (3 digits) + Sequence (6 digits, zero-padded).
Each branch has its own sequence, so Branch 001 and Branch 002
can both have `000001` without collision.

## 4. Dhaka Time is a service, not DateTime.Now

**Problem:** Spec says "Day = Bangladesh time". If the server is in
the USA, `DateTime.Now` gives the USA day. The collection report
would be wrong by one day.

**Decision:** `DhakaClock` service. One place converts
UTC -> Asia/Dhaka (UTC+6). All reports, `receivedAt` validation,
and reversal-day logic use it.

**Rejected:** Storing local time in DB. We always store UTC in DB,
convert to Dhaka only when showing to the cashier.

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

## 8. (Already there - Money)

## 9. Why we store UTC in DB, show Dhaka in UI

**Problem:** If we store Dhaka time in DB, and server moves to another
country, all old data is wrong.

**Decision:** DB = UTC always. UI = convert UTC -> Dhaka via DhakaClock.
Collection report groups by Dhaka day, not UTC day.

## 10. Why SnapshotFee exists

**Problem:** Changing a Course fee must NOT change already-enrolled
students' payable.

**Decision:** `EnrollmentCourse.SnapshotFee` copies the fee at enrollment
time. `Student.TotalPayable` is calculated once from snapshots and
never recalculated.

## 11. Why we use Migrations, and why Unique Indexes in DB + Service

**Problem:** Two requests at the same millisecond can both pass the
Service check and create duplicates.

**Decision:** Unique indexes in DB are the last line of defense.
Service gives clean 422 error, DB prevents race-condition duplicates.
This is called "defense in depth".

**Rejected:** Only Service check. It fails under concurrency.
Rejected: Only DB check. DB error message is ugly for cashier.

## 12. Discount rounding: AwayFromZero, in ONE place

**Problem:** C# default rounding is banker's rounding: 100.5 -> 100.
Cashier expects school rounding: 100.5 -> 101.

**Decision:** All discount calculations use Math.Round(..., AwayFromZero).
Rounding happens only in EnrollmentService, nowhere else.

**Rejected:** Rounding in frontend. Frontend rounding can differ by browser.
Rejected: Rounding in multiple places. Two places = two different results.

## 13. Receipt numbers: FOR UPDATE lock + transaction = no gaps, no duplicates

**Problem:** MAX(receipt)+1 fails with 2 cashiers at same time.
Both get same number, or one fails and leaves a gap.

**Decision:** ReceiptCounter table, one row per branch.
SELECT ... FOR UPDATE locks that row. Increment + create payment
in SAME transaction. Rollback = no gap, no duplicate.

**Rejected:** C# lock(). Only works on ONE server. Spec says multi-instance.
Rejected: Redis-only counter. If payment fails after Redis increments,
you get a gap. DB transaction avoids that.

## 14. Collection Report: Reversal counts on reversal day, not payment day

**Problem:** Payment on Dec 10, reversed on Dec 11. Which day's collection
does it reduce? If we just sum valid payments, Dec 10 looks correct
but Dec 11 looks too high.

**Decision:** Collection for a Dhaka day = Sum(payments RECEIVED that day)

- Sum(reversals CREATED that day). Reversal reduces the day it happened.

**Rejected:** Just sum valid payments by ReceivedAt. It hides reversals
and makes daily cash not match actual cash in drawer.

## 15. Errors: 400 vs 422 vs 404

**Problem:** Frontend needs to know WHY it failed. All errors as 500 is useless.

**Decision:**

- 400 = Your request is malformed. Missing Idempotency-Key, bad JSON, bad date format.
- 422 = Your request is well-formed, but business rule says no. Overpayment, duplicate enrollment, future date.
- 404 = Not found. Student / Payment / Branch doesn't exist.
- 201 = Created. Enroll / Payment succeeded and created a new thing.
- 200 = OK. Report / Reversal succeeded, no new thing created.

**Rejected:** Return 200 with { success: false }. Frontend can't use HTTP caching / tools, and Postman shows green for errors.

## 16. Docker: Host=postgres, not localhost, and depends_on healthy

**Problem:** Last project failed with "Failed to fetch" because API
tried Host=localhost inside Docker. localhost in Docker = the API
container itself, not Postgres.

**Decision:** In Docker, ConnectionStrings Host = service name "postgres".
API depends_on postgres with service_healthy, so API waits until
Postgres is ready. Auto-migrate on startup for this assessment.

**Rejected:** Hard-coding Host=localhost in appsettings.json.
Rejected: Manual `dotnet ef database update` every time - forgettable.

## 17. Redis: Cache + Graceful Degradation

**Problem:** Due Report scans all students. If cashier refreshes 10x,
Postgres gets 10 heavy queries.

**Decision:** Cache Due Report for 30 seconds in Redis.
Key = "due:branch:X:program:Y". After payment/reversal, delete all
"due:\*" keys (cache invalidation).

**Graceful degradation:** If Redis is down, API still works.
GetAsync returns null, SetAsync does nothing, no crash.
Reports just get slower, not broken.

**Rejected:** Cache for 5 minutes. Due would be stale, cashier would
take payment for already-paid student.
Rejected: No cache invalidation. Cache would show old due forever.

## 18. Linter: ESLint over OxLint

**Decision:** Use ESLint.

**Why:** ESLint is the industry standard for React.

**Rejected:** OxLint. Faster (Rust), but newer, smaller ecosystem,
and speed doesn't matter for a 10-file frontend. Using a bleeding-edge
tool in an assessment project looks like showing off, not engineering.
Choose boring, proven tools for assessment projects.

---

_More decisions will be added as I build: caching, discount rounding,
collection report rules, and UI rules. See git history for when each
decision was added._

# DECISIONS.md

> Living document. Format: Problem -> Decision -> Rejected.
> Only decisions required by the PDF / needed to pass review.

## 1. Money: whole Taka, one rounding place

**Problem:** `double` loses paisa. Rounding in many places gives different results.
**Decision:** `Money` value object, whole Taka only. `discount = Round(monthlyFee × discountPercent / 100, AwayFromZero)`. Rounding only in EnrollmentService. Payment > 0, Due never < 0.
**Rejected:** `double`, frontend rounding, banker's rounding (100.5 -> 100).

## 2. DiscountPercent 0-100, snapshot at enrollment

**Problem:** PDF: discount 0-100. Changing course fee must not change existing students.
**Decision:** Validate `discountPercent` 0-100 (else 422). Copy fee + discount into `EnrollmentCourse.SnapshotFee / SnapshotDiscount` at enroll time. `TotalPayable` calculated once, never recalculated.
**Rejected:** Live join to Course table — rename/delete would rewrite history.

## 3. Due + overpayment = 422

**Problem:** PDF: `due = totalPayable - sum(non-reversed payments)`. Never allow overpay.
**Decision:** `Due = TotalPayable - Paid(non-reversed)`. If `Amount > Due` -> 422 `Due is {due} Tk`. No auto-adjust.
**Rejected:** Auto-adjust to Due — hides cashier mistake, forbidden by PDF.

## 4. Idempotency-Key on money writes

**Problem:** Double-click / network retry creates double payment.
**Decision:** Frontend sends `Idempotency-Key: <uuid>` on `POST /payments` and `POST /payments/{id}/reversal`. Backend stores key, unique index. Same key -> return same payment, no new row.
**Rejected:** Only disabling button — fails on retry / refresh / 2 tabs.

## 5. Receipt: locked counter, no gaps, no reuse

**Problem:** PDF: 10-digit receipt per branch, sequential, no gap/duplicate. Two cashiers at same time.
**Decision:** `ReceiptCounter` row per branch. `SELECT ... FOR UPDATE` + create payment in SAME transaction. Rollback = no gap. Format `001-0000001` = Branch 3 digits + Sequence 7 digits. Unique index `IX_Payments_BranchId_ReceiptNumber`.
**Rejected:** `MAX(receipt)+1` — race. C# `lock()` — single instance only. Redis-only counter — gap if payment fails.

## 6. Reversal, not edit / delete

**Problem:** PDF: Payment cannot be edited. Reverse once only. Receipt never reused.
**Decision:** Reversal sets `IsReversed=true` + inserts `Reversal` row (`Reason`, `CreatedAtUtc`). Second reversal -> 409. Reversed payment excluded from Paid, its receipt never reused.
**Rejected:** Hard delete — destroys audit, creates gaps. Edit — forbidden.

## 7. Concurrency: transaction + row lock

**Problem:** Two cashiers pay same student at same millisecond. Both read same Due.
**Decision:** Payment + Reversal in one DB transaction. ReceiptCounter locked. DB unique indexes as backup: payments idempotency, receipt, reversal per payment.
**Rejected:** Only service check — both pass before either writes. C# `lock()` — fails multi-instance.

## 8. Dhaka time is a service

**Problem:** PDF: Day = Bangladesh time. Server may be in another timezone.
**Decision:** `DhakaClock`: store UTC in DB, convert UTC -> Asia/Dhaka (UTC+6) for display/reports. `receivedAt` Dhaka date > today Dhaka -> 422. Collection groups by Dhaka day.
**Rejected:** `DateTime.Now`, storing local time — breaks if server moves.

## 9. Collection report: reversal counts on reversal day

**Problem:** Pay Dec 10, reverse Dec 11. Which day loses the money?
**Decision:** `Net(day) = Sum(payments Received that Dhaka day) - Sum(reversals Created that Dhaka day)`. Same-day pay + reverse = 0, not -amount.
**Rejected:** Sum only valid payments by ReceivedAt — hides reversals, cash drawer won't match.

## 10. Redis caching: why, what, invalidation

**Problem:** Students list / Due / Collection reports are read often, written rarely. Hitting Postgres every time is slow and wasteful.
**Decision:** Cache read-heavy, slow-changing data in Redis:

- What: `GET /students` list, `GET /students/{id}`, Due Report, Collection Report
- Key: `students:list:{branch}:{search}`, `student:{id}`, `due:branch:{id}`, `collection:{branch}:{date}`
- TTL: 60s for lists/reports, 30s for student detail. Short TTL = stale data self-heals fast.
- Invalidation: On payment / reversal / enrollment, delete affected keys immediately (`student:{id}`, `due:branch:*`, `collection:branch:{date}`). No waiting for TTL.
- Failure: Redis down -> bypass cache, read Postgres. Cache outage must not stop cash collection.
  **Rejected:** No cache — every report hits DB. Long TTL without invalidation — cashier sees old Due after payment. Cache-aside without delete on write — stale Due = overpayment risk. Redis as source of truth — data loss if Redis restarts.

## 11. Postgres + EF Core Migrations

**Problem:** Need transactions, row locks, unique indexes for money safety.
**Decision:** Postgres + EF Core Migrations (versioned, rollback-able). Unique indexes are last defense: service gives clean 422, DB blocks race duplicates.
**Rejected:** SQLite / in-memory — no real concurrency. `EnsureCreated()` — no migrations, no rollback.

## 12. Errors: 400 vs 422 vs 404 vs 409

**Problem:** Frontend must know why it failed.
**Decision:** 400 = malformed (bad JSON, missing Idempotency-Key). 422 = business rule (overpay, future date, duplicate). 404 = not found. 409 = already reversed. 201 = created.
**Rejected:** All 500 — useless for cashier.

## 13. CORS + deploy

**Problem:** Frontend on Vercel could not call API on Render. Blank page, no data.
**Decision:** CORS `AllowFrontend` with exact origin, no trailing slash, `AllowAnyHeader()` for `Idempotency-Key`. Vercel Root = `frontend`, `VITE_API_URL = .../api`. Render `ALLOWED_ORIGINS = https://...vercel.app` (no `/`).
**Rejected:** `AllowAnyOrigin()` — too open. Trailing slash origin — browser origin never has `/`, CORS fails.

## 14. Boring, proven stack

**Problem:** Assessment is not the place to gamble.
**Decision:** ASP.NET Core + EF Core + Postgres + Redis + React + Vite. I can debug all of it.
**Rejected:** New / fancy tools.

## 15. What I would change in production

- Auth (JWT) + roles Admin / Cashier. PDF says no login, so skipped, TODO left.
- Outbox table for audit events.
- Separate read models for reports so reports don't slow payments.
- Longer Redis TTL + distributed lock for high-traffic reports.

## 16. Bonus (optional, PDF 1.6)

- **Due Report:** `GET /branches/{id}/due` — only Due > 0, sorted Due desc, grouped by Program.
- **Load test:** `k6` script in `/loadtest`, results in README. Verifies concurrent payments don't double-charge / duplicate receipts.

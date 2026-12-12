# Student Fee & Due Ledger

Cashier app for a coaching center. A cashier picks a branch,
enrolls students, takes payments, reverses wrong payments,
and sees daily collection + dues + invoice.

## What it does (PDF)

- **Enroll:** Branch + Program + Courses, snapshot fee at enrollment, discount %, payable never changes
- **Students:** List + search by name/mobile (case-insensitive, live), Program + Courses columns, Payable / Paid / Due
- **Take Payment:** Amount ≤ Due, no future date, Idempotency-Key, receipt `001-0000001` no gaps
- **Reversal:** Never deletes, sets `IsReversed` + `Reversal` row with reason, 2nd reversal = 409
- **Reports:** Daily Collection = Payments received that Dhaka day − Reversals created that Dhaka day. Due Report = only Due > 0, Due desc
- **Invoice:** 1 API call, course-wise snapshot fees, discount, payments with reversal reason, Print
- **Admin / Setup:** Branches / Programs / Courses, fee change does NOT change old students (snapshot)

## How to run

```bash
docker compose up --build -d
```

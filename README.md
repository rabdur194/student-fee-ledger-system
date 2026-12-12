# Student Fee & Due Ledger

I built this for a coaching center cashier. One cashier, one branch at a time.
She enrolls a student, takes payment, prints invoice, reverses a wrong payment,
and at day end she checks collection and who still owes.

Live:

- Frontend (Vercel): https://student-fee-ledger-system.vercel.app
- Backend (Render): https://student-fee-ledger-system.onrender.com
- Backend health: https://student-fee-ledger-system.onrender.com/api/branches -> `[]` if DB is fresh, that's normal

Local:

- Frontend: http://localhost:5173
- Backend: http://localhost:8080

## How I think about this app

Ledger, not CRUD. Money never gets edited. A wrong payment is never deleted.
It gets reversed, with a reason, and the old receipt stays in history.
If I ever lose that rule, the daily cash won't match the drawer.

Rules I never break:

- Money is `bigint` (whole Taka). No `double`, no `float`. `0.1 + 0.2` is not a rounding error in finance.
- Fee is snapshotted at enrollment. If admin changes a course fee later, old students don't move.
- Due = TotalPayable - sum(non-reversed payments). Overpay = 422, never auto-adjust.
- Receipt is `BranchCode-7digit`, per branch, no gaps, no duplicates. `001-0000001`, `010-0000001` are different branches, both can have `0000001`.
- Reversal is once only. Second reversal = 409.
- Day = Bangladesh day (Asia/Dhaka), not server day. DB stores UTC, UI shows Dhaka.
- Same Idempotency-Key = same payment back, no double charge on double-click / retry.

## Cashier workflow

1. Admin -> Branch: create `Jigatola / 010`, `Mirpur / 001`. Duplicate code -> 422.
2. Admin -> Program: create program + courses with fees. Example: `HSC` -> `Physics 3560`, `Chemistry 3400`.
3. Enroll: pick branch + program + courses, set discount %. I calculate TotalFee, Discount, Payable once and save it. I never recalculate it later.
4. Students: search by name / mobile / ID. Search is case-insensitive, live typing + Enter + Search button all work.
5. Take Payment: pick student, amount <= Due, date <= today (Dhaka), Idempotency-Key auto-generated. Get receipt.
6. Wrong payment? Reversal with reason. Payment stays, `IsReversed = true`, Due goes back up.
7. Invoice: one API call, shows snapshot fees, discount, all payments + reversal reason, Print button.
8. Reports: Collection = payments received that Dhaka day - reversals created that Dhaka day. Due = only Due > 0, sorted Due desc.

## Architecture

```
Browser (React + Vite, Vercel)
   |
   | HTTPS, CORS AllowFrontend, Idempotency-Key header
   v
ASP.NET Core 10 API (Render, Docker)
   |-- Controllers (thin, only HTTP + status codes)
   |-- Services (Enrollment / Payment / Reversal / Report) - all business rules live here
   |-- EF Core + Postgres (Render Postgres)
   |-- Redis (Render Key Value) - cache only, API works if Redis is down
   |
Postgres tables: Branches, StudyPrograms, Courses, Students,
EnrollmentCourses (snapshot), Payments, Reversals, ReceiptCounters
```

Why I split it like this: Controller should not know how Due is calculated.
If I change Due logic tomorrow, I change one Service, not 5 controllers.
Same for Dhaka time - one `DhakaClock`, not `DateTime.Now` scattered everywhere.

## API - all 11 from PDF §1.4

| Method | Path                                           | What it does                                                                |
| ------ | ---------------------------------------------- | --------------------------------------------------------------------------- |
| POST   | /api/branches                                  | Create branch, duplicate Code -> 422                                        |
| GET    | /api/branches                                  | List branches                                                               |
| POST   | /api/programs                                  | Create program + courses                                                    |
| GET    | /api/programs                                  | List programs + courses                                                     |
| PATCH  | /api/courses/{id}                              | Change CurrentFee only, old students untouched                              |
| POST   | /api/students                                  | Enroll, snapshot fees, calculate payable                                    |
| GET    | /api/students?search=&branchId=                | List, ILike search                                                          |
| GET    | /api/students/{id}                             | Details + snapshot courses + payments + Paid / Due                          |
| POST   | /api/students/{id}/payments                    | Take payment, Idempotency-Key header required, overpay 422, future date 422 |
| POST   | /api/payments/{id}/reversal                    | Reverse once, second = 409                                                  |
| GET    | /api/branches/{id}/collections?date=YYYY-MM-DD | Daily collection, net = payments - reversals that Dhaka day                 |

Errors: 400 = malformed, 422 = business rule says no, 404 = not found, 409 = already reversed, 201 = created.

## How to run locally

```bash
# 1. Clone
git clone https://github.com/rabdur194/student-fee-ledger-system.git
cd student-fee-ledger-system

# 2. Start everything - Postgres + Redis + API
docker compose up --build

# 3. In another terminal, frontend
cd frontend
npm install
npm run dev
# open http://localhost:5173
```

No manual migration. API runs `Migrate()` on startup.

Seed for quick test (do it in UI, no Postman needed):

- Branch: `Jigatola / 010`
- Program: `HSC`, Courses: `Physics 3560`, `Chemistry 3400`
- Student: `Abdur Rahman`, discount 20% -> Payable 5568
- Pay 2000 -> Due 3568, Receipt `010-0000001`

## Env vars

Backend (Render -> Environment, also `docker-compose.yml` locally):

| Key                                    | Local                                                                                 | Render                                                                                                         |
| -------------------------------------- | ------------------------------------------------------------------------------------- | -------------------------------------------------------------------------------------------------------------- |
| ConnectionStrings\_\_DefaultConnection | `Host=postgres;Port=5432;Database=student_fee_db;Username=postgres;Password=postgres` | `Host=dpg-...;Port=5432;Database=...;Username=...;Password=...;SSL Mode=Require;Trust Server Certificate=true` |
| Redis                                  | `redis:6379`                                                                          | `redis://red-...:6379` - Program.cs strips `redis://` for StackExchange.Redis                                  |
| ALLOWED_ORIGINS                        | `http://localhost:5173`                                                               | `https://student-fee-ledger-system.vercel.app` - NO trailing slash, CORS breaks if you add `/`                 |
| PORT                                   | `8080`                                                                                | Set by Render, usually `10000`. Program.cs reads `PORT`, don't hardcode.                                       |

Frontend (Vercel -> Environment Variables):

| Key          | Value                                                                                          |
| ------------ | ---------------------------------------------------------------------------------------------- |
| VITE_API_URL | `https://student-fee-ledger-system.onrender.com/api` - must end with `/api`, no trailing slash |

## How I deployed

Backend - Render:

- Dockerfile at `backend/StudentFeeLedger.Api/Dockerfile`, base `aspnet:10.0` + `sdk:10.0` (plain tags, no bookworm/alpine guessing)
- `apt-get install libgssapi-krb5-2` - without this, Npgsql crashes on Render with `Cannot load library libgssapi_krb5.so.2`
- Env vars above -> Manual Deploy -> Live

Frontend - Vercel:

- Import repo, Root Directory = `frontend`, Framework = `Vite`, Build = `npm run build`, Output = `dist`
- Env `VITE_API_URL` -> Deploy
- Then go back to Render, set `ALLOWED_ORIGINS` to real Vercel URL, redeploy backend. If you skip this, frontend loads but data is empty (CORS).

## How I tested (PDF checklist)

I tested all of these on live, not just localhost:

- [ ] Overpay -> 422, Due unchanged
- [ ] Future date -> 422
- [ ] Same Idempotency-Key twice -> same payment back, no duplicate
- [ ] Double reversal -> 409
- [ ] Receipt no gaps, per-branch sequence
- [ ] Fee change does not change old payable
- [ ] Collection = payments - reversals on reversal day, can go negative on reversal-only day
- [ ] Due Report only Due > 0, Due desc
- [ ] Search `abdur` == `Abdur` == `ABDUR`
- [ ] All 11 APIs + all UI screens work without Postman / DB access

Bonus I did / didn't do:

- Load test: I did NOT run a formal 50-concurrent load test before submit. I tested double-click + same-key retry manually. In prod I would run `k6` with 50 concurrent payments on same student and expect exactly 1 payment. See DECISIONS.md #34.

## Project structure

```
student-fee-ledger-system/
  backend/StudentFeeLedger.Api/
    Controllers/  # thin HTTP layer
    Services/     # EnrollmentService, PaymentService, ReversalService, ReportService
    Data/         # AppDbContext, Migrations
    Program.cs    # DB + CORS + Redis + PORT + Migrate + app.Run()
    Dockerfile
  frontend/
    src/pages/    # Admin, Students, Enroll, Payment, Invoice, Reports, Dashboard
    src/api.js    # VITE_API_URL, Idempotency-Key
  docker-compose.yml
  DECISIONS.md    # why I chose what I chose
  AI_USAGE.md     # how I used AI, where it was wrong
```

## What I'd do in prod (not in PDF, so I didn't build it)

- Real auth: JWT + Admin / Cashier roles. PDF says no login, so I skipped it.
- Outbox table for audit events.
- Separate read models for Reports so reports don't slow payments.
- Rotate Render Postgres password after submit - I shared it in chat during debugging.

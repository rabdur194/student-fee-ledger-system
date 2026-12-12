# AI Usage

I used AI as a helper while building this project. I did not hand the
whole project to AI. I decided the architecture, I wrote / reviewed
every file, and I tested every feature myself in the browser + Postman.
AI just made me faster on boilerplate and debugging.

## What I used

- I have used chatgot AI for code help and debugging
- I did not use AI to generate the final submission without reading it

## What AI helped with

1. Boilerplate I already understood
   - React page skeletons (Students, Reports, Invoice, Admin)
   - Controller skeletons (Branches, Programs, Courses)
   - I changed the field names / logic to match my own Entities.cs
     after pasting, I did not keep AI's invented names.

2. Debugging errors I got stuck on
   - CORS `Network Error` on POST /payments -> AI pointed out
     `AllowAnyHeader()` was missing for `Idempotency-Key`.
     I verified it myself: GET worked, POST failed, after fix POST worked.
   - `Cannot write DateTime with Kind=Unspecified to timestamptz`
     -> AI suggested `DateTime.SpecifyKind(..., Utc)`.
     I verified by paying with a real date and checking the DB row.
   - Duplicate `PaymentsController` -> CS0579 / CS0101
     -> AI told me to delete the duplicate file, not rename it.
     I verified with `Get-ChildItem ... | Select-String`.

3. Explaining concepts I wanted to understand, not just copy
   - Why `Money` should not be `double`
   - Why `MAX(receipt)+1` fails with 2 cashiers
   - Why `SnapshotFee` must exist
   - I then wrote the reasoning in my own words in DECISIONS.md.
     If you ask me in an interview, I can explain all of these
     without looking at the file.

4. Small UI / UX cleanup
   - Dashboard cards instead of blue links
   - Live search debounce (300ms) in Students
   - I kept the Search button + Enter because I wanted all 3 ways
     to work, AI first suggested deleting the button and I said no.

## What AI did NOT do

- AI did not decide the architecture. I decided:
  Controller = HTTP only, Service = all rules, DB = Postgres + Redis.
- AI did not decide the business rules. I decided:
  Overpay = 422, Future date = 422, Double-reversal = 409,
  Reversal never deletes, Receipt = 001-0000001 with no gaps,
  Collection = payments that day - reversals that day,
  Due Report = only Due > 0, sorted Due desc.
- AI did not test for me. I tested every case myself:
  Abdur Rahman, Due 5568 -> paid 2000, receipt 001-0000003,
  Due 3568. Reversed 001-0000001 (500) and 001-0000002 (400)
  do not count toward Paid. Collection day with only reversals
  = -900, which is correct.
- AI did not write DECISIONS.md for me. I added a decision
  the moment I made it, in Problem -> Decision -> Rejected format,
  because I wanted the reviewer to see why, not just what.

## How I verified AI output

1. Never trusted code without running it.
   `dotnet build` + `docker compose up -d --build` + browser test.
2. If AI code used a field / method that did not exist in my
   project, I deleted it and fixed it to my real Entities.cs.
   Example: AI used `Course.Fee`, my real field is `Course.CurrentFee`.
3. If AI suggested a feature not in the PDF, I rejected it.
   Example: global Branch selector in header. I removed it.
   Example: auto-adjust overpay to Due. PDF forbids it, I kept 422.
4. I read every file before `git push`. If I cannot explain a line
   in an interview, I do not keep it.

## Ownership

This is my project. AI was like a senior sitting next to me -
it suggested, I decided, I tested, I fixed, I shipped.

# Student Fee & Due Ledger

Cashier app for a coaching center. A cashier picks a branch,
enrolls students, takes payments, reverses wrong payments,
and sees daily collection.

## How to run :

```bash
docker compose up --build -d
```

Architecture pre-plan:
Browser (React)
-> Controller (only HTTP, no rules)
-> Service (ALL business rules live here)
-> DbContext (C# -> SQL)
-> PostgreSQL + Redis

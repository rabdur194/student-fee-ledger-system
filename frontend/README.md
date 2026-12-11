# Student Fee & Due Ledger System

Fee ledger for Onnorokom Projukti — enroll students, take payments with receipt, reverse with audit, daily collection + due report.

## Stack

- Backend: .NET 10, ASP.NET Core, EF Core, PostgreSQL, Redis
- Frontend: React (Vite) + Tailwind
- Infra: Docker Compose (api + postgres + redis)

## How to run

```powershell
# Backend + DB + Redis
docker compose up --build -d

# Frontend
cd frontend
npm install
npm run dev
```

# Gestion RH (.NET 10)

Professional HR Management System built with `ASP.NET Core MVC` + `Entity Framework Core` (Code First).

## Features

- Authentication (Login / Logout)
- Role-based access (`Admin`, `Manager`, `RH`, `Employee`)
- Employee management (Admin CRUD)
- Leave requests workflow (Employee → Manager → RH)
- Overtime requests workflow (Employee → Manager → RH)
- Leave balance rules:
  - Leave approval deducts balance
  - Overtime approval credits balance
- Dashboard with request statistics
- History/Audit for `Admin`, `Manager`, `RH`
- RH Employees overview (all employees, balance, statuses)

---

## Tech Stack

- `.NET 10`
- `ASP.NET Core MVC`
- `Entity Framework Core 10`
- `SQL Server`
- `Bootstrap` + custom CSS

---

## Project Structure

- `Models/` → entities (`Employee`, `Role`, `LeaveRequest`, `OvertimeRequest`, `ActionHistory`...)
- `Data/` → `ApplicationDbContext`, `DbInitializer`
- `Controllers/` → MVC controllers
- `ViewModels/` → page-specific view models
- `Views/` → Razor views
- `Services/` → business services (history logging)
- `Migrations/` → EF Core migrations
- `wwwroot/` → static files (CSS/JS)

---

## Prerequisites

1. Install `.NET 10 SDK`
2. Install `SQL Server` (or LocalDB)
3. (Optional) Install EF tool:

```powershell
dotnet tool install --global dotnet-ef
```

---

## Database Configuration

You can configure the database in two ways:

### 1) `appsettings.json`

`ConnectionStrings:DefaultConnection` is already available.

### 2) Environment Variables (recommended)

The app supports:

- `ACCESSPOS_DB_CONNECTION=sqlsrv`
- `ACCESSPOS_DB_HOST=127.0.0.1`
- `ACCESSPOS_DB_PORT=1433`
- `ACCESSPOS_DB_DATABASE=gestion_rh`
- `ACCESSPOS_DB_USERNAME=access_user2`
- `ACCESSPOS_DB_PASSWORD=1234567890`

Optional workflow override:

- `ACCESSPOS_OVERTIME_HOURS_PER_LEAVE_DAY=8`

If these are set, they override default DB settings.

---

## Steps to Run (Step by Step)

## Step 1: Open terminal at project root

```powershell
cd C:\Users\OA\source\gestion_rh\gestion_rh\gestion_rh
```

## Step 2: Restore packages

```powershell
dotnet restore
```

## Step 3: Apply database migrations

```powershell
dotnet ef database update --project gestion_rh.csproj --startup-project gestion_rh.csproj
```

> If database is new, this command creates all required tables.

## Step 4: Run the project

```powershell
dotnet run --project gestion_rh.csproj --urls http://localhost:5008
```

## Step 5: Open browser

Go to:

- `http://localhost:5008`

---

## Seed Demo Accounts

Password for all users: `Pass@123`

- Admin: `admin@gestionrh.local`
- Manager: `manager@gestionrh.local`
- RH: `rh@gestionrh.local`
- Employee: `employee@gestionrh.local`

---

## Demo Scenario

1. Login as `employee@gestionrh.local` and submit leave/overtime request.
2. Login as `manager@gestionrh.local` and approve/reject at level 1.
3. Login as `rh@gestionrh.local` and finalize approval/rejection.
4. Check final status, approvers, and updated leave balance.
5. Open `History` (Admin/Manager/RH) to review audit trail.
6. RH can open `Employees Status` to view all employees and balances.

---

## Useful Commands

Build:

```powershell
dotnet build
```

Create migration:

```powershell
dotnet ef migrations add <MigrationName> --project gestion_rh.csproj --startup-project gestion_rh.csproj
```

Update database:

```powershell
dotnet ef database update --project gestion_rh.csproj --startup-project gestion_rh.csproj
```

---

## Notes

- Current target framework: `net10.0`
- Authentication is cookie-based.
- Authorization is role-based at controller/action level.
- `DbInitializer` seeds roles and demo users at startup.

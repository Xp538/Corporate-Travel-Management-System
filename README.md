# Corporate Travel Management System (TMS)

![Angular](https://img.shields.io/badge/Angular-22-DD0031?style=flat-square&logo=angular&logoColor=white)
![.NET](https://img.shields.io/badge/.NET-10.0-512BD4?style=flat-square&logo=dotnet&logoColor=white)
![EF Core](https://img.shields.io/badge/EF%20Core-10-512BD4?style=flat-square)
![SQL Server](https://img.shields.io/badge/SQL%20Server-SQLEXPRESS-CC2927?style=flat-square&logo=microsoftsqlserver&logoColor=white)
![JWT Auth](https://img.shields.io/badge/Auth-JWT%20Bearer-000000?style=flat-square&logo=jsonwebtokens&logoColor=black)
[![Live Demo](https://img.shields.io/badge/Live%20Demo-Vercel-000000?style=flat-square&logo=vercel&logoColor=white)](https://corporate-tms-deploy.vercel.app)

A full-stack corporate web application for managing business travel requests, automated policy compliance, dual-stage approvals, itinerary planning, expense claims with receipt uploads, reimbursements, spend analytics, and immutable audit logging.

> **Live Demo:** [https://corporate-tms-deploy.vercel.app](https://corporate-tms-deploy.vercel.app)  
*Please allow ~30–50 seconds on the first login request for the hosted backend to wake up.*

[Overview](#overview--requirements) • [Architecture](#system-architecture) • [Workflow](#approval-workflow) • [Features](#key-features) • [Setup](#getting-started) • [Demo Accounts](#pre-seeded-demo-accounts)

---

## Overview & Requirements

Corporate travel processes often suffer from manual email approvals, out-of-policy bookings, unverified expense receipts, and limited spend visibility. **Corporate TMS** addresses this by enforcing:

- **Policy Compliance Before Submission**: Department-specific travel policies take precedence over default company policies; budget overruns or disallowed travel classes are blocked with structured HTTP `400` violations (`BUDGET_LIMIT_EXCEEDED`, `TRAVEL_CLASS_DISALLOWED`).
- **Strict Dual-Stage Approval**: Every request must pass `Manager → Finance` review. Rejections require a mandatory comment and return the request to draft for editing while preserving approval history.
- **Secure Document & Role Isolation**: Receipts are stored outside webroot with GUID filenames and streamed only through authorized endpoints; role-based JWT guards separate `Employee`, `Manager`, `Finance`, and `Admin` actions.
- **Full Auditability**: Critical domain mutations (requests, approvals, itineraries, expenses, reimbursements, and policy updates) are written to an append-only `AuditLogs` table.

---

## System Architecture

```mermaid
flowchart TB
    UI["Angular 22 SPA (Standalone Components + JWT Interceptor)"]
    API["ASP.NET Core Web API (.NET 10 Controllers + Role Guards)"]
    SVC["Service Layer (Policy Engine, Approvals, Reporting, Audit)"]
    DATA["Repository Layer + EF Core 10"]
    DB[("SQL Server (SQLEXPRESS)")]
    FS[("Local Receipt Storage (Storage/Receipts)")]

    UI -->|REST / JSON + Bearer JWT| API
    API --> SVC
    SVC --> DATA
    DATA --> DB
    SVC --> FS
```

### Approval Workflow

```mermaid
flowchart LR
    A[Employee Drafts Request] --> B{Policy Check}
    B -- Violation --> A
    B -- Compliant --> C[Manager Approval]
    C -- Rejected --> A
    C -- Approved --> D[Finance Approval]
    D -- Rejected --> A
    D -- Approved --> E[Itinerary & Expense Claims]
    E --> F[Finance Review & Reimbursement]
```

### Core Domain Model

```mermaid
erDiagram
    Department ||--o{ ApplicationUser : has
    Department ||--o| TravelPolicy : configures
    ApplicationUser ||--o{ TravelRequest : submits
    TravelRequest ||--o{ Itinerary : contains
    TravelRequest ||--o{ Expense : tracks
    ApplicationUser ||--o{ AuditLog : generates
```

---

## Key Features

| Role | Capabilities |
|---|---|
| **Employee** | Draft, edit, submit, and cancel travel requests; manage approved trip itineraries; submit categorized expenses (`Food`, `Stay`, `Transport`, `Other`) with receipt uploads; view personal travel history. |
| **Manager** | Review pending requests in the Manager queue; approve to Finance or reject with mandatory feedback. |
| **Finance** | Perform final budget approval; review submitted expenses; mark approved claims as `Pending` or `Paid` for reimbursement; access department and cost analytics. |
| **Admin** | Configure default and department-specific travel policies; manage users and departments; inspect the system-wide immutable audit trail. |

### Engineering Highlights
- **Authorized Receipt Streaming**: Accepts `.pdf`, `.png`, `.jpg`, `.jpeg` (up to `5 MB`) and streams files only to authorized owners or reviewers (non-owners receive HTTP `403`).
- **Spend Analytics**: Separates estimated trip budgets from approved actual expenses, tracks pending vs. paid reimbursements, and breaks down spend by department and category.

---

## Tech Stack & Project Structure

- **Frontend**: Angular 22 (`@angular/core` 22.2.0, standalone components, TypeScript)
- **Backend**: ASP.NET Core Web API (.NET 10, C# 13)
- **ORM & Database**: Entity Framework Core 10 + Microsoft SQL Server (`SQLEXPRESS`)
- **Authentication**: ASP.NET Core Identity + JWT Bearer tokens
- **API Docs**: Swagger / OpenAPI (`http://localhost:5000/swagger`)

### Backend NuGet Packages (`TravelManagement.Api.csproj`)
| Package | Version | Purpose |
|---|---|---|
| `Microsoft.EntityFrameworkCore.SqlServer` | `10.0.13` | SQL Server database provider for EF Core |
| `Microsoft.EntityFrameworkCore.Design` | `10.0.13` | EF Core CLI migrations and design-time tooling |
| `Microsoft.AspNetCore.Identity.EntityFrameworkCore` | `10.0.13` | User, role, and password management with EF Core |
| `Microsoft.AspNetCore.Authentication.JwtBearer` | `10.0.13` | JWT Bearer token validation and authentication |
| `Swashbuckle.AspNetCore` | `6.9.0` | OpenAPI / Swagger UI documentation |

### 3-Layer Architecture Pattern
The backend follows a strict **3-layer architecture** organized cleanly into folders within a single API project (avoiding unnecessary multi-project overhead for a single-developer codebase while preserving full separation of concerns):

1. **API / Presentation Layer (`Controllers/`, `DTOs/`)**: Handles HTTP routing, request validation, JWT/role authorization, and DTO mapping. **Controllers never access repositories or `ApplicationDbContext` directly.**
2. **Business Logic Layer (`Services/`)**: Encapsulates domain rules—policy validation, dual-stage approval transitions, expense/receipt handling, spend reporting, and audit logging.
3. **Data Access Layer (`Repository/`, `Data/`, `Entities/`)**: Abstracts EF Core queries and persistence behind repository interfaces.

All layers are decoupled through **interfaces and Dependency Injection (DI)** registered in `Program.cs`.

```text
Corporate_TMS/
├── backend/TravelManagement.Api/
│   ├── Controllers/          # 10 REST API controllers
│   ├── Data/                 # ApplicationDbContext & DbSeeder
│   ├── DTOs/                 # Request/response contracts
│   ├── Entities/             # Domain models (Department, TravelRequest, Expense, etc.)
│   ├── Migrations/           # EF Core database migrations
│   ├── Repository/           # Data access layer
│   ├── Services/             # Business logic & policy enforcement
│   ├── Storage/Receipts/     # Local receipt storage (uploads gitignored)
│   ├── appsettings.json      # Base config (placeholders for secrets)
│   └── Program.cs            # Startup, DI, JWT, Swagger, CORS
├── frontend/
│   ├── src/                  # Angular 22 standalone components & services
│   └── package.json
├── .gitignore
└── README.md
```

---

## Getting Started

### Prerequisites
- [.NET 10 SDK](https://dotnet.microsoft.com/download)
- [Node.js](https://nodejs.org/) (v20+ or v22+) & npm
- Microsoft SQL Server (`.\SQLEXPRESS` by default)

### 1. Clone the Repository
```bash
git clone <your-repository-url>
cd Corporate_TMS
```

### 2. Configure Local Backend Settings
Create `backend/TravelManagement.Api/appsettings.Development.json` (gitignored so local secrets stay on your machine):

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Server=.\\SQLEXPRESS;Database=CorporateTravelManagementDb;Trusted_Connection=True;MultipleActiveResultSets=true;TrustServerCertificate=True"
  },
  "Jwt": {
    "Key": "Your_Own_32_Plus_Character_Secret_Key_Here",
    "Issuer": "TravelManagementApi",
    "Audience": "TravelManagementClient",
    "ExpiryMinutes": 120
  },
  "Seed": {
    "DefaultPassword": "Password123!"
  }
}
```
> Update `DefaultConnection` if your SQL Server instance name differs from `.\SQLEXPRESS`.

### 3. Run the Backend API
```bash
cd backend/TravelManagement.Api

# Apply EF Core migrations (creates database and seeds demo data)
dotnet ef database update

# Start the API on port 5000
dotnet run --urls "http://localhost:5000"
```
- **Health Check**: `http://localhost:5000/api/health`
- **Swagger UI**: `http://localhost:5000/swagger`

### 4. Run the Frontend App
Open a new terminal:
```bash
cd frontend
npm install
npm start -- --port 4200
```
Open `http://localhost:4200` in your browser.

---

## Pre-Seeded Demo Accounts

On first run, `DbSeeder` initializes four demo accounts using `Seed:DefaultPassword` (default: `Password123!`):

| Role | Email | Password | Department |
|---|---|---|---|
| **Admin** | `admin@corp.com` | `Password123!` | IT |
| **Manager** | `manager@corp.com` | `Password123!` | IT |
| **Finance** | `finance@corp.com` | `Password123!` | Finance |
| **Employee** | `employee1@corp.com` | `Password123!` | IT |

> Public registration (`/register`) always assigns the `Employee` role.

---

<details>
<summary><strong>API Modules Overview (10 Controllers)</strong></summary>

| Controller | Responsibility |
|---|---|
| `AuthController` | Login, registration, JWT issuance |
| `TravelRequestsController` | Create, update, submit, cancel, approve/reject requests |
| `ItineraryController` | Manage travel segments and lodging for approved trips |
| `ExpensesController` | Expense claims, receipt upload/streaming, reimbursement status |
| `PoliciesController` | Default and department-specific travel policy rules |
| `ReportsController` | Cost overview, department spend, employee travel history |
| `AuditLogsController` | Admin-only immutable audit trail queries |
| `DepartmentsController` | Department management |
| `UsersController` | User management |
| `HealthController` | API health check endpoint |

</details>

---

## Scope Boundaries

- **Global Manager Queues**: All departments share global Manager approval queues — Managers review all pending requests across departments with no per-department separation.
- **Local Receipt Storage**: Receipts are stored on the local server filesystem (`Storage/Receipts/`) rather than external cloud blob storage.

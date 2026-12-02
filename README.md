# TeamDraft

[Español](README.es.md) · **English**

**A full-stack web application for building teams through a draft during corporate hackathons.**

TeamDraft originated as my final project for the Web Application Development vocational degree (DAW), during an internship at Diverxia Consulting. It addresses a real need: organizing participants into teams, allowing leaders to select members and giving organizers control over the event.

The application was deployed and used in a real corporate event involving approximately 50 concurrent users. This portfolio edition runs locally without paid hosting or external cloud services.

## Screenshots

Spanish-language interface. Screenshots show fictional users in the local edition; carousel images preserve the original project context.

| Participant selection | Latest pick display |
| --- | --- |
| [![Participant selection](docs/screenshots/draft.png)](docs/screenshots/draft.png) | [![Latest pick display](docs/screenshots/display.png)](docs/screenshots/display.png) |

| User management | Team details |
| --- | --- |
| [![User management](docs/screenshots/users.png)](docs/screenshots/users.png) | [![Team details](docs/screenshots/teams.png)](docs/screenshots/teams.png) |

| Event administration | User profile |
| --- | --- |
| [![Event administration](docs/screenshots/system.png)](docs/screenshots/system.png) | [![User profile](docs/screenshots/profile.png)](docs/screenshots/profile.png) |

| Sign in | Registration |
| --- | --- |
| [![Sign in](docs/screenshots/login.png)](docs/screenshots/login.png) | [![Registration](docs/screenshots/register.png)](docs/screenshots/register.png) |

## Features

- Registration as a participant or team leader, with profile photos and skill ratings.
- Automatic team creation when a leader registers.
- JWT authentication and role-based authorization.
- Participant search, filtering, sorting and paginated lists.
- Team selection (draft), with safeguards against assigning a participant twice.
- Organizer controls to open or pause the draft, review selection history and undo picks.
- Separate display window showing the latest selection and profile photo, refreshed every five seconds and kept open when navigating between dashboard tabs.
- User and team administration, coordinator creation and event reset.
- Responsive, mobile-first interface (currently in Spanish).

## Roles

| Role | Responsibilities |
| --- | --- |
| Admin | Manage coordinators, users, teams, draft and event reset. |
| Coordinator | Manage users and teams, operate the draft, display and selection history. |
| Leader | Select available participants when the draft is open and consult teams. |
| Participant | Consult their assigned team and other teams. |

## Technology stack

| Layer | Technologies |
| --- | --- |
| Frontend | React 19, TypeScript, Vite 8, React Router, CSS |
| Backend | C#, ASP.NET Core Web API (.NET 8), Swagger / OpenAPI |
| Persistence | MySQL 8, Entity Framework Core 8, Pomelo |
| Authentication | JWT bearer tokens, ASP.NET Core password hashing |
| Photos | Local storage in development; Cloudinary in production |
| Deployment | Docker, Render, Cloudflare Pages, Aiven MySQL |

## Architecture

```mermaid
flowchart LR
    A[React + TypeScript] -->|HTTP / JSON + JWT| B[ASP.NET Core Web API]
    B --> C[Entity Framework Core]
    C --> D[(MySQL)]
    B --> E[Photo service]
    E --> F[Local storage / Cloudinary]
```

The REST API separates controllers, DTOs, entities and services. EF Core migrations manage the database schema. Selection operations use explicit transactions and database constraints to protect assignment integrity. The display uses periodic HTTP polling rather than WebSockets.

```text
backend/TeamDraft.Api/   ASP.NET Core API, migrations and services
frontend/              React application, components and API clients
Dockerfile             Backend container configuration
```

## Run locally

### Requirements

- .NET 8 SDK
- MySQL Server 8 running locally
- Node.js 24 and npm (tested with Node 24.14.0)
- Entity Framework CLI 8 (`dotnet-ef`)
- Git (optional if downloading the source as a ZIP)

The commands below use PowerShell on Windows. Start from the repository root after cloning or extracting the project. No cloud account is required.

### 1. Create a database

Connect to your local MySQL instance using your preferred client and execute:

```sql
CREATE DATABASE IF NOT EXISTS teamdraft_portfolio
CHARACTER SET utf8mb4 COLLATE utf8mb4_unicode_ci;
```

Use a local MySQL account with permissions to create and modify tables in this database.

### 2. Configure and start the backend

```powershell
cd backend/TeamDraft.Api
$env:ASPNETCORE_ENVIRONMENT = "Development"
dotnet user-secrets init
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Server=localhost;Port=3306;Database=teamdraft_portfolio;User=YOUR_MYSQL_USER;Password=YOUR_MYSQL_PASSWORD;"
$bytes = New-Object byte[] 64
$rng = [System.Security.Cryptography.RandomNumberGenerator]::Create()
$rng.GetBytes($bytes)
$jwtKey = [Convert]::ToBase64String($bytes)
$rng.Dispose()
```

Replace the MySQL placeholders with your local credentials. Choose your own administrator password of at least 12 characters, then run:

```powershell
dotnet user-secrets set "Jwt:Key" "$jwtKey"
dotnet user-secrets set "BootstrapAdmin:Password" "YOUR_STRONG_ADMIN_PASSWORD"
dotnet restore
# If dotnet-ef is not installed:
# dotnet tool install --global dotnet-ef --version 8.0.8
dotnet ef database update
dotnet run --urls http://localhost:5000
```

The backend creates the initial `admin` account on first startup. Existing admin passwords are not overwritten by the bootstrap setting.

- Health check: http://localhost:5000/health
- Swagger: http://localhost:5000/swagger

### 3. Start the frontend

Open a second terminal at the repository root:

```powershell
cd frontend
npm ci
Set-Content -Path .env.local -Value "VITE_API_BASE_URL=http://localhost:5000"
npm run dev -- --port 5173 --strictPort
```

Visit http://localhost:5173 and sign in as `admin` using the password chosen in step 2. Keep both terminals running.

### 4. Try the draft

Create a coordinator from the admin panel. Register at least one leader (with a team name) and several participants. Open the draft from the organizer panel, open the selection display and sign in as a leader in a separate browser session to select participants.

## Verification and deployment

The portfolio edition was manually tested locally on 30 November 2026, including registration, roles, team creation, photo uploads, picks, undo, draft pause/reopening and display navigation. Both projects compiled successfully; npm and NuGet dependency audits reported no known vulnerabilities at that time. These checks are not a comprehensive security audit or a guarantee of production capacity.

The original deployment used Render, Cloudflare Pages, Aiven and Cloudinary. A permanent hosted demo is not required to run this edition. Keep secrets outside version control and do not include uploaded personal photos in the repository.

## Author and context

Developed as a DAW final project in collaboration with Diverxia Consulting. This repository presents the portfolio edition of the application, with its original corporate context preserved.

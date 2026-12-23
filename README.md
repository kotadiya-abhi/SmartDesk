# SmartDesk

[![CI](https://github.com/kotadiya-abhi/SmartDesk/actions/workflows/ci.yml/badge.svg)](https://github.com/kotadiya-abhi/SmartDesk/actions/workflows/ci.yml)

A support ticket system that uses machine learning to tag each new ticket with a category and a priority. Built with ASP.NET Core 8, React and SQL Server.

**Live demo:** https://smartdesk-abhi.runasp.net (free hosting, so the first load may be slow; use test data only)

## Screenshots

*Shown with sample data.*

**Sign in**

![Sign in page](docs/screenshots/login.png)

**All tickets (admin view), tagged automatically by category and priority**

![Ticket list](docs/screenshots/tickets.png)

**Admin dashboard**

![Admin dashboard](docs/screenshots/dashboard.png)

## Features

- **Automatic tagging:** an ML.NET model predicts each ticket's category (Bug, Billing, Feature, Access) and priority (Low, Medium, High)
- **Three roles:** user, agent and admin, each with its own view
- **Conversations:** public replies, plus internal notes that customers cannot see
- **Live notifications** over SignalR
- **Email notifications** over SMTP (off until configured)
- **Admin dashboard:** ticket counts, 30-day trend and agent performance
- **Assignment:** manual, or automatic to the least busy agent
- **Search and filters** by text and status

| Role | Can do |
|---|---|
| User | Create tickets, then follow and reply to their own |
| Agent | See assigned tickets, reply, add internal notes, change status |
| Admin | See all tickets, assign them, add agents, view the dashboard |

## Tech stack

| Part | Technology |
|---|---|
| API | ASP.NET Core 8, Entity Framework Core, JWT authentication, SignalR |
| Machine learning | ML.NET text classification |
| Database | SQL Server |
| Web | React, TypeScript, Vite, Tailwind CSS |
| Tests and delivery | xUnit, Moq, Docker Compose, GitHub Actions |

## Project layout

```
src/
  SmartDesk.API             Controllers, SignalR hub, startup
  SmartDesk.Application     Interfaces and request/response types
  SmartDesk.Domain          Entities, enums, access rules
  SmartDesk.Infrastructure  Database, services, email
  SmartDesk.ML              Trains the two models from Data/tickets.csv
  SmartDesk.Web             React front end
  SmartDesk.Tests           Unit tests
```

## Run with Docker

You need [Docker Desktop](https://www.docker.com/products/docker-desktop/).

1. Create a file named `.env` next to `docker-compose.yml`, or add to the one you have. These lines set up the first admin account:

   ```
   ADMIN_EMAIL=you@example.com
   ADMIN_PASSWORD=choose-a-strong-password
   ```

2. Build and start:

   ```
   docker compose up --build
   ```

3. Open http://localhost:3000 and sign in as that admin.

The models are trained while the image builds, and the database is created on first start. Add agents from **Dashboard > Add Agent**. Anyone who signs up on the website becomes a normal user.

## Run for development

You need the .NET 8 SDK, Node.js 20.19 or newer, and SQL Server on `localhost`. If yours is set up differently, change `ConnectionStrings:DefaultConnection` in `src/SmartDesk.API/appsettings.json`.

Train the models once (without them every ticket is tagged Bug / Medium):

```
dotnet run --project src/SmartDesk.ML
```

Start the API. On an empty database, set the two variables first to create the admin (PowerShell shown):

```
$env:Admin__Email = "you@example.com"
$env:Admin__Password = "choose-a-strong-password"
dotnet run --project src/SmartDesk.API --launch-profile http
```

Start the web app in a second terminal:

```
cd src/SmartDesk.Web
npm install
npm run dev
```

The web app runs at http://localhost:5173 and the API docs at http://localhost:5089/swagger.

## Deploy

The API can serve the website too, so one folder is all a Windows host needs. These steps are for [MonsterASP's free plan](https://www.monsterasp.net/ASP.NET-Freehosting/), which is meant for testing and learning, not for real customer data.

1. On the host, create a website and a SQL Server database, and copy the database connection string.
2. Create `src/SmartDesk.API/appsettings.Production.json`. Git ignores it.

   ```json
   {
     "ConnectionStrings": { "DefaultConnection": "your connection string" },
     "Jwt": { "Key": "a long random text, at least 32 characters" },
     "Admin": { "Email": "you@example.com", "Password": "a strong password" }
   }
   ```

3. Build the upload folder (needs the .NET 8 SDK and Node.js):

   ```
   powershell -ExecutionPolicy Bypass -File .\publish.ps1
   ```

4. Upload everything inside `publish/` to the website, using FTP or Web Deploy. The folder contains your database password, so do not share it.
5. Ask the host to turn on HTTPS **before** anyone signs in.

The database tables and the first admin are created when the site first starts.

## Tests

```
dotnet test SmartDesk.sln
```

GitHub Actions runs the tests, lints and builds the web app, and builds the Docker images on every pull request and every push to `main`.

## API

| Method and path | Who |
|---|---|
| `POST /api/auth/register`, `POST /api/auth/login` | Anyone |
| `GET /api/tickets`, `GET /api/tickets/{id}` | Signed in, limited by role |
| `POST /api/tickets` | User |
| `PUT /api/tickets/{id}/status` | Agent, Admin |
| `PUT /api/tickets/{id}/assign` | Admin |
| `POST /api/tickets/{id}/comments` | Anyone who can open the ticket |
| `GET`, `POST /api/tickets/{id}/attachments` | Anyone who can open the ticket |
| `GET /api/tickets/{id}/attachments/{attachmentId}/download` | Anyone who can open the ticket |
| `GET /api/notifications`, `PUT /api/notifications/read-all`, `PUT /api/notifications/{id}/read` | Signed in |
| `GET`, `POST /api/users/agents` | Admin |
| `GET /api/reports/dashboard` | Admin |
| `GET`, `PUT /api/settings/auto-assign` | Admin |

## Email

Email is off until you add SMTP details. With Docker, put them in `.env`:

```
SMTP_HOST=smtp.gmail.com
SMTP_PORT=587
SMTP_USERNAME=you@gmail.com
SMTP_PASSWORD=your-app-password
SMTP_FROM=you@gmail.com
```

Then run `docker compose up -d`. Gmail needs 2-Step Verification and an [app password](https://myaccount.google.com/apppasswords). The server must support STARTTLS.

For development, keep the values out of Git by using environment variables such as `$env:Email__SmtpHost`.

| Event | Email goes to |
|---|---|
| Ticket assigned, by hand or automatically | The agent |
| Status changed | The ticket's creator |
| Public reply by an agent or admin | The ticket's creator |
| Reply by the creator, or anything an admin writes | The assigned agent |

## Known limitations

- The passwords and keys in `docker-compose.yml` and `launchSettings.json` are for local use only. Never use them on a live site.
- MonsterASP's free plan cannot send email.
- Attachments work through the API, but the website has no upload button, and Docker does not keep uploaded files when the API container is recreated.
- The auto-assign setting resets when the API restarts.
- There is no password reset or account management yet.

# Moaasher Backend

**Backend API for the Moaasher Platform**

Moaasher is a stock analysis and investment decision-support platform focused on the Egyptian Exchange (EGX). This repository contains the backend application responsible for managing users, application data, business logic, and communication with external services, including AI-powered analysis services.

> **Project Status:** Under Development

---

## Overview

The Moaasher Backend is being developed using ASP.NET Core and Clean Architecture to provide a maintainable, scalable, and secure foundation for the platform.

The backend is designed to serve the Flutter mobile application and integrate with the AI service responsible for stock predictions, financial analysis, and risk assessment.

The system follows a modular architecture with clear separation of responsibilities and dependencies.

## Technology Stack

| Technology | Purpose |
|---|---|
| C# | Primary programming language |
| .NET 10 | Backend framework |
| ASP.NET Core Web API | REST API development |
| PostgreSQL | Relational database |
| Entity Framework Core 10 | ORM and data access |
| Npgsql | PostgreSQL provider |
| MediatR | Request handling and CQRS |
| FluentValidation | Application request validation |
| ASP.NET Core Identity | User accounts, password hashing, email confirmation, and roles |
| Resend | Transactional account emails |
| ASP.NET Core Rate Limiting | Per-IP limits on authentication routes |

*Additional technologies and packages will be introduced as development progresses.*

## Architecture

The project follows **Clean Architecture**, combined with pragmatic CQRS.

The solution is organized into five independent projects:

```text
Moaasher.Backend/
│
├── EGX.Vision.API/
│   └── Presentation Layer
│
├── EGX.Vision.Application/
│   └── Application Layer
│
├── EGX.Vision.Domain/
│   └── Domain Layer
│
├── EGX.Vision.Infrastructure/
│   └── Infrastructure Layer
│
├── EGX.Vision.Persistence/
│   └── Persistence Layer
│
├── .gitignore
└── EGX.Vision.slnx
```

### Layer Responsibilities

**1. Domain**

Contains the core business entities, value objects, enums, and domain rules.

- Independent of external frameworks and infrastructure.
- Contains the fundamental business concepts of the platform.

**2. Application**

Contains application use cases and business workflows.

- Commands and Queries.
- MediatR handlers.
- Application interfaces and abstractions.
- DTOs and request validation.
- Application-level behaviors.

**3. Persistence**

Responsible for database access and persistence.

- Entity Framework Core.
- PostgreSQL integration.
- DbContext and entity configurations.
- Database migrations.
- Data access implementations.

**4. Infrastructure**

Responsible for external integrations and technical services.

- AI service communication.
- External HTTP clients.
- Email services.
- File storage integrations.
- Background processing infrastructure when required.

**5. API**

The entry point of the backend application.

- REST API endpoints.
- Controllers.
- Authentication and authorization.
- Middleware.
- Dependency injection configuration.
- API documentation.

### Project Dependencies

```text
Domain
  └── No dependencies

Application
  └── Domain

Persistence
  ├── Application
  └── Domain

Infrastructure
  ├── Application
  └── Domain

API
  ├── Application
  ├── Persistence
  └── Infrastructure
```

Dependencies point inward, keeping the Domain independent from implementation details.

## Planned Core Modules

The backend is expected to support the following modules:

- **Authentication & Authorization:** User registration, login, and access control.
- **Stock Management:** Listed companies, stock information, and historical market data.
- **Stock Analysis:** Access to technical indicators and AI-generated analysis.
- **Predictions:** Retrieve predictions for different investment horizons.
- **Risk Management:** Store and expose AI-generated risk assessment results.
- **Watchlist:** Allow users to manage their tracked stocks.
- **Reports:** Generate detailed stock analysis reports.
- **Notifications:** Deliver relevant updates to users.

Authentication includes registration, login, email confirmation, password reset, and the Investor/Admin roles. Other listed modules remain planned.

## AI Service Integration

Moaasher uses a separate AI service responsible for machine learning and financial analysis.

The backend communicates with this service through defined API contracts.

The AI service is responsible for:

- Stock price predictions.
- Buy, Sell, and Hold probability estimation.
- Prediction explanations and contributing factors.
- Risk assessment and related metrics.
- Model evaluation results.

The backend is responsible for securely consuming, validating, storing, and exposing these results through its APIs.

The backend does not independently recalculate or modify AI-generated financial predictions.

## Getting Started

### Prerequisites

Make sure the following tools are installed:

- [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0)
- [PostgreSQL](https://www.postgresql.org/download/)
- [Visual Studio](https://visualstudio.microsoft.com/) or [Visual Studio Code](https://code.visualstudio.com/)
- [Git](https://git-scm.com/)

### Clone the Repository

```bash
git clone https://github.com/Moaasher/Moaasher.Backend.git

cd Moaasher.Backend
```

### Restore Dependencies

```bash
dotnet restore
```

### Build the Solution

```bash
dotnet build
```

### Run the API

```bash
dotnet run --project EGX.Vision.API
```

The API launch URLs depend on the local launch settings.

 
## Configuration & Secrets

Sensitive information must never be committed to the repository.

The API currently reads the PostgreSQL connection string from the
`MOASHER_CONNECTION` environment variable.

Authentication configuration is read from configuration providers, including environment variables and ASP.NET Core User Secrets:

- `AuthLinks__ClientBaseUrl`: client application's base URL used in confirmation and password-reset links. This is required at startup.
- `Jwt__Issuer` and `Jwt__Audience`: JWT issuer and audience.
- `Jwt__SigningKey`: secret signing key (at least 32 characters); keep it in user secrets or the deployment secret manager.
- `Jwt__AccessTokenMinutes`, `Jwt__RefreshTokenIdleDays`, and `Jwt__RefreshTokenAbsoluteDays`: optional token lifetimes (defaults are 15 minutes, 7 days idle, and 30 days absolute).
- `BootstrapAdmin__Email`, `BootstrapAdmin__Password`, and optionally `BootstrapAdmin__FullName`: credentials for creating the first Admin account when the database has no Admin. Store the password as a secret.
- `Brevo__ApiKey`, `Brevo__SenderEmail`, and `Brevo__SenderName`: required for email delivery outside Development. Development logs that email was suppressed and does not need Brevo credentials unless you want to send real test emails.

Do not commit these values. Real delivery requires a verified sender in Brevo.

Authentication routes are under `/api/auth`: `register`, `login`, `refresh`, `logout`, `confirm-email`, `resend-confirmation`, `forgot-password`, and `reset-password`. Registration accepts only `Email`; confirmation accepts `Email`, a six-digit `Code`, `FullName`, `Password`, `ConfirmPassword`, and `PhoneNumber`. Confirmation and password-reset codes expire after 10 minutes. Email confirmation is required before sign-in. New accounts receive `Investor`. Login and refresh return a JWT access token and a rotating opaque refresh token. Password reset requests are queued for background processing and always return the same accepted response; password reset revokes the user's active refresh tokens.

### Local Development

Set the environment variable before running the API.

**PowerShell:**

```powershell
$env:MOASHER_CONNECTION="Host=localhost;Port=5432;Database=moaasher;Username=postgres;Password=YOUR_PASSWORD"
```

Set the required local settings with User Secrets (run these from the repository root):

```powershell
dotnet user-secrets set "AuthLinks:ClientBaseUrl" "https://localhost:3000" --project EGX.Vision.API
dotnet user-secrets set "Jwt:Issuer" "EGX.Vision" --project EGX.Vision.API
dotnet user-secrets set "Jwt:Audience" "EGX.Vision.Client" --project EGX.Vision.API
dotnet user-secrets set "Jwt:SigningKey" ([Convert]::ToBase64String([Security.Cryptography.RandomNumberGenerator]::GetBytes(48))) --project EGX.Vision.API
dotnet user-secrets set "BootstrapAdmin:Email" "admin@example.com" --project EGX.Vision.API
dotnet user-secrets set "BootstrapAdmin:Password" "REPLACE_WITH_A_STRONG_PASSWORD" --project EGX.Vision.API
```

Set `BootstrapAdmin:FullName` if you want to customize the first administrator's display name. The example bootstrap email and password above are placeholders; replace them with credentials you control. Configure `Brevo:ApiKey`, `Brevo:SenderEmail`, and `Brevo:SenderName` outside Development. In Development, a missing API key keeps email delivery suppressed and logged; when an API key is configured, the application sends through Brevo. The password-reset queue is in memory, so jobs still waiting when the process stops are discarded. Do not paste secret values into chat or commit them.

Production secrets should be managed through environment variables or an appropriate secrets management solution.

## Development Workflow

The project uses a feature-based Git workflow.

- `main`: Stable branch.
- `feature/*`: New features and development tasks.
- `fix/*`: Bug fixes.
- `refactor/*`: Code improvements and restructuring.

### Contribution Process

1. Clone the repository.
2. Create a feature branch from `main`.
3. Implement your changes.
4. Test your implementation.
5. Commit your changes with meaningful messages.
6. Open a Pull Request targeting `main`.
7. Review and merge the Pull Request.

Direct commits to `main` should be avoided.

## Team & Collaboration

This repository is maintained under the **Moaasher GitHub Organization**.

Backend development is coordinated independently from the AI and Mobile repositories, with integration handled through documented API contracts.

## Repository

**GitHub:** https://github.com/Moaasher/Moaasher.Backend

---

**Moaasher — Building a smarter investment decision-support platform for the Egyptian Exchange.**

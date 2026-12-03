# Clean Architecture in this project

The backend separates leave rules, use cases, persistence, and HTTP delivery into .NET projects. Application code depends on the domain model and defines the interfaces it needs for storage and identity. Infrastructure implements those interfaces, and the API hosts register the implementations at startup.

## Project and folder structure

```text
src/
├── Domain/
│   └── Leave/
├── Application/
│   ├── Authentication/
│   └── Leave/
├── Infrastructure/
│   ├── Authentication/
│   ├── Leave/
│   └── Migrations/
├── Auth.Api/
│   └── Controllers/
└── Leave.Api/
    └── Controllers/
web/src/app/
├── core/
│   ├── api/
│   └── auth/
├── features/
│   ├── auth/
│   ├── employee/
│   └── manager/
└── shared/
```

| Project | Responsibility |
| --- | --- |
| Domain | `LeaveRequest` owns the request state and allowed transitions. `LeaveDetails` validates dates and reasons and calculates business days. The project has zero project or package references. |
| Application | `Authentication/` and `Leave/` contain the use-case services and the interfaces they depend on. `IIdentityStore`, `ILeaveRequests`, and `ILeaveReviews` define operations in application terms. |
| Infrastructure | Implements the interfaces with ASP.NET Core Identity and EF Core SQLite. It owns database mappings, migrations, and transactions for operations that need persisted state, such as checking overlapping dates or deducting leave on approval. |
| Auth.Api and Leave.Api | Compose dependencies and expose MVC endpoints. Controllers handle HTTP input, authenticated identity, and response mapping, then delegate use cases to Application. Both hosts validate JWTs and use the same SQLite file. |
| Angular | Standalone screens are grouped by role and feature. `core/` contains authentication and API clients, and `shared/` holds UI and display logic used by multiple screens. Angular calls the two APIs over HTTP. |

## Dependency direction

Each arrow points from a backend project to one of its direct project references.

```mermaid
flowchart TD
    Auth["Auth.Api"] --> App["Application"]
    Leave["Leave.Api"] --> App
    Auth --> Infra["Infrastructure"]
    Leave --> Infra
    Infra --> App
    Infra --> Domain["Domain"]
    App --> Domain
```

For dependency inversion, Application owns `ILeaveRequests` and `ILeaveReviews`, Infrastructure implements them in `SqliteLeaveRequests`, and both hosts register the implementation through `AddLeavePersistence`. Domain rules can therefore run in isolation, while integration tests exercise the actual SQLite constraints and transaction behavior. [Application contract](../src/Application/Leave/ILeaveRequests.cs) · [Persistence registration](../src/Infrastructure/PersistenceRegistration.cs)

The two API hosts share a database and migration history. Infrastructure contains the migrations, and setup applies them using Auth.Api as the EF Core startup project. The shared schema keeps local setup simple and requires both hosts to use compatible migrations. [Technical design](TECHNICAL-DESIGN.md)

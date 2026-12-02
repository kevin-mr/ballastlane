# Employee Leave Management

S0 provides two controller-based .NET API hosts, their shared EF Core SQLite configuration, and an Angular shell.

## Local development

Use the .NET 10 SDK selected by [global.json](global.json) and a Node.js version supported by Angular 22. This project was set up with Node.js 26 and npm 11.

Run these backend commands from the repository root.

    dotnet restore
    dotnet build --no-restore
    dotnet test --no-build

In each API terminal, from the repository root, set the same absolute SQLite file path. The parent directory must exist.

    mkdir -p .local
    export Database__Path="$PWD/.local/leave.db"

Start Auth.Api in one terminal and Leave.Api in another, with that setting in both.

    dotnet run --project src/Auth.Api
    dotnet run --project src/Leave.Api

The local profiles use http://localhost:5100 and http://localhost:5200 respectively. Check both health endpoints.

    curl --fail http://localhost:5100/health
    curl --fail http://localhost:5200/health

Start the Angular app in a separate terminal.

    cd web
    npm ci
    npm start

Open http://localhost:4200. Both API hosts allow that exact browser origin in Development. The frontend's API base URLs are in [web/src/environments/environment.ts](web/src/environments/environment.ts). Build the production bundle from `web/`.

    npm run build -- --configuration production

## Database and local authentication configuration

Infrastructure owns EF Core migrations. Starting in S1, the explicit setup command will be `dotnet ef database update --project src/Infrastructure --startup-project src/Auth.Api`, using the same database path as both hosts. Run setup before starting either API. S0 exercises SQLite in tests. The first application schema and Identity seed data belong to S1.

Both hosts define the same JWT issuer and audience. When JWT support is added in S1, supply the same `Jwt__SigningKey` through local environment configuration for both hosts. Keep signing keys and seed credentials out of committed files.

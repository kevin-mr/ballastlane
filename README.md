# Employee Leave Management

The application provides two controller-based .NET API hosts, shared EF Core SQLite persistence, and Angular registration and sign-in.

## Local development

Use the .NET 10 SDK selected by [global.json](global.json) and a Node.js version supported by Angular 22. This project was set up with Node.js 26 and npm 11.

Run these backend commands from the repository root.

    dotnet restore
    dotnet build --no-restore
    dotnet test --no-build

## Initialize the local database

From the repository root, create the local database directory and generate a signing key once. Both API hosts use this same key and database path.

    mkdir -p .local
    if [ ! -f .local/auth.env ]; then
      (umask 077; printf 'export Jwt__SigningKey=%s\n' "$(openssl rand -hex 32)" > .local/auth.env)
    fi
    source .local/auth.env
    export Database__Path="$PWD/.local/leave.db"

Use the repository-local EF tool to apply the migration through Auth.Api. Supply a local demo password of at least eight characters with uppercase and lowercase letters, a number, and a symbol.

    dotnet tool restore
    dotnet ef database update --project src/Infrastructure --startup-project src/Auth.Api
    export SeedManager__Email=manager@example.test
    printf 'Demo manager password\n'
    read -rs SeedManager__Password
    printf '\n'
    export SeedManager__Password
    dotnet run --project src/Auth.Api -- --seed-manager
    unset SeedManager__Password

Repeating the seed command keeps the existing manager password. Setup stops if the configured manager email belongs to an employee. Keep the local settings and demo password private.

## Start both APIs and Angular

In each API terminal, from the repository root, load the same local settings.

    source .local/auth.env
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

Open http://localhost:4200 to register an employee or sign in using the manager email and password from setup. The profile displays the account role. Tokens expire after 30 minutes, and refreshing the page returns you to sign-in.

Both API hosts allow the exact Angular origin in Development. The frontend's API base URLs are in [web/src/environments/environment.ts](web/src/environments/environment.ts). Build the production bundle from `web/`.

    npm run build -- --configuration production

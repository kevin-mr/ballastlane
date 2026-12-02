# Employee Leave Management

The application provides two controller-based .NET API hosts, shared EF Core SQLite persistence, and Angular workflows for employee leave requests and manager decisions.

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

Use the repository-local EF tool to apply pending migrations through Auth.Api. The same command upgrades an existing S1 database and preserves its accounts. On a new database, supply a local demo password of at least eight characters with uppercase and lowercase letters, a number, and a symbol.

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

## Try the employee workflow

Sign in as an employee and choose **View my leave**. A new employee sees 20 business days and an empty request list. Submit dates in the current calendar year, with the start on or after today in America/La_Paz. Opening a request shows its dates, business-day count, status, and reason. A pending request leaves the balance unchanged.

The API returns `400` for invalid dates or reasons, `404` for a missing request or one owned by someone else, and `409` for an overlap or insufficient balance. If the SQLite write lock times out, the API returns a retryable `409` with a distinct message.

Open a pending request and choose **Edit** to change its dates or reason, or **Withdraw** to remove it after confirmation. Both actions leave the balance unchanged. If another session changes the request, use **Reload request** to see the latest version.

For direct API calls, use the `version` returned by the leave detail endpoint as the `?version=<version>` query parameter to both `PUT` and `DELETE /api/leave-requests/{id}`. A successful edit returns the updated request with its new version, and withdrawal returns `204`.

## Try the manager workflow

Sign in with the manager account created during setup and choose **Review leave requests**. The list shows requests across employees, with pending requests first. Open a pending request and confirm an approval or rejection. Approval deducts the request's business days from the employee's current balance. If the balance is too low, the request stays pending. Rejection leaves the balance unchanged.

The manager API uses `POST /api/leave-requests/{id}/approve?version=<version>` and `POST /api/leave-requests/{id}/reject?version=<version>`. Both return the updated request on success. If the request changed after it was opened, reload it to get the current version.

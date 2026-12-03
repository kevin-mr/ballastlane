# Manual local setup and troubleshooting

Use these steps if the [README quick start](../README.md#quick-start) fails or if you want to run each service in its own terminal. Run the commands from the repository root unless stated otherwise.

## 1. Check the tools

Run `dotnet --version`, `node --version`, and `npm --version`. Install the SDK selected by [global.json](../global.json) and Node.js 26 with npm. In Windows PowerShell, use `npm.cmd` if your execution policy blocks `npm.ps1`. The first restore needs access to NuGet and npm.

## 2. Configure the APIs

Both APIs need the same signing key and absolute SQLite path. Run the block for your shell now, and repeat it in each new terminal used to start an API. It creates the key once under the ignored `.local` directory.

**Bash or Zsh**

```sh
mkdir -p .local
if [ ! -f .local/jwt-signing-key ]; then
  (umask 077; node -e 'process.stdout.write(require("node:crypto").randomBytes(32).toString("hex"))' > .local/jwt-signing-key)
fi
export Jwt__SigningKey="$(cat .local/jwt-signing-key)"
export Database__Path="$PWD/.local/leave.db"
export DOTNET_ENVIRONMENT=Development
export ASPNETCORE_ENVIRONMENT=Development
```

**Windows PowerShell**

```powershell
$demoDirectory = Join-Path (Get-Location).Path ".local"
New-Item -ItemType Directory -Force $demoDirectory | Out-Null
$keyFile = Join-Path $demoDirectory "jwt-signing-key"
if (-not (Test-Path -LiteralPath $keyFile)) {
    $bytes = New-Object byte[] 32
    $random = [System.Security.Cryptography.RandomNumberGenerator]::Create()
    $random.GetBytes($bytes)
    $random.Dispose()
    ([BitConverter]::ToString($bytes) -replace '-', '').ToLowerInvariant() |
        Set-Content -LiteralPath $keyFile -Encoding ASCII
}
$env:Jwt__SigningKey = (Get-Content -LiteralPath $keyFile -Raw).Trim()
$env:Database__Path = Join-Path $demoDirectory "leave.db"
$env:DOTNET_ENVIRONMENT = "Development"
$env:ASPNETCORE_ENVIRONMENT = "Development"
```

## 3. Build, migrate, and seed

```sh
dotnet build
dotnet tool restore
dotnet ef database update --no-build --project src/Infrastructure --startup-project src/Auth.Api
dotnet run --project src/Auth.Api --no-build --no-launch-profile -- --seed-demo
```

Auth.Api is the migration startup project for the shared SQLite database. The demo seed runs in Development when explicitly requested. It creates the [demo accounts](../README.md#demo-accounts) and leaves existing demo data in place on reruns.

Install the frontend dependencies with `npm --prefix web ci` in Bash or Zsh, or `npm.cmd --prefix web ci` in PowerShell.

## 4. Start the services

Open two terminals and run the environment block from step 2 in each. Start one API per terminal.

```sh
dotnet run --project src/Auth.Api --no-build
```

```sh
dotnet run --project src/Leave.Api --no-build
```

Use a third terminal for Angular. Run `npm --prefix web start` in Bash or Zsh, or `npm.cmd --prefix web start` in PowerShell. Open [http://localhost:4200](http://localhost:4200) after Angular finishes its first build.

Both API health endpoints should return `Healthy`. Check [Auth.Api on port 5100](http://localhost:5100/health) and [Leave.Api on port 5200](http://localhost:5200/health). Use the [README test commands](../README.md#run-the-tests) to verify the implementation.

## Troubleshooting

| Symptom | What to check |
| --- | --- |
| Restore or build fails | Check the installed SDK against `global.json`. Check registry access, then retry the failed command from the repository root. |
| Local port is already in use | Stop the service using port 4200, 5100, or 5200, then restart. Angular's API URLs and the APIs' development CORS settings use these ports. |
| SQLite file or signing key error | Repeat step 2 in both API terminals and run migrations from step 3. Verify that `.local/jwt-signing-key` contains 64 hexadecimal characters. |
| Documented password fails on an existing demo | Use the previous password. To start over, stop all services, move the `.local` directory to a backup location, and rerun setup to create a fresh database. |
| Backend source changes are missing after restart | Run `dotnet build` again before using the quick-start launcher or the manual `--no-build` commands. |

For direct API calls, get an access token from the auth login endpoint and send it in the `Authorization: Bearer <token>` header. Read the current request's `version` from its detail endpoint and pass it as `?version=<version>` when editing, withdrawing, approving, or rejecting.

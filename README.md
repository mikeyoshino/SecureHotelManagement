# SecureManagement

[Endpoint guards and database constraints](docs/endpoint-guards.md) · [UI specification](docs/ui/README.md) · [Interactive palette and room preview](docs/ui/index.html) · [PDF guide](docs/ui/SecureManagement-UI.pdf)

Local .NET 10 hotel management foundation. One Blazor Interactive Server app calls one controller-based API. PostgreSQL 17 is the only Compose service. This is development software. Both processes refuse non-Development hosting until production keys, storage and deployment policies are designed.

## Continue on another device

After cloning, follow the first-run steps below to create fresh development credentials and a local PostgreSQL volume. Git excludes the credentials, database contents and local build output.

For booking sync, start with the [22-task checklist](docs/booking-sync-tasks.md) and the [implementation plans in build order](docs/superpowers/plans/2026-12-23-booking-sync.md). Open the [offline UI reference](docs/ui/Stayline-Booking-Sync.html) from your checkout in a browser. Booking sync is still in planning. The current app does not require RabbitMQ.

## First run on Windows

Use the repository root in PowerShell with a .NET 10 SDK (10.0.102 or later 10.0 feature band), Docker Desktop running Linux containers, access to NuGet and permission to run local PowerShell scripts. Check that ports 55432, 7241 and 7242 are free.

```powershell
dotnet dev-certs https --trust
docker info
dotnet restore SecureManagement.slnx
./scripts/Initialize-Local.ps1 -SecretsOnly
docker compose up -d --wait
```

`Initialize-Local.ps1 -SecretsOnly` creates ignored local credentials in `.env` and `.local/staff.env`. Keep them with your PostgreSQL volume. The **Development API** checks the local database, applies pending EF Core migrations, registers the confidential client and seeds missing staff on startup before accepting requests. Restart the API after adding a migration. The Web host has no database setup responsibilities.

An empty Orchid Hotel in `hotel` gets 12 fictional rooms on two floors. To start without sample rooms, set `$env:Seed__RoomLayout = 'false'` before starting the API. The `hotel_test` database defaults to no sample layout. Existing room setup and staff permissions are preserved. For a one-time setup that exits without serving requests, `./scripts/Initialize-Local.ps1` still runs the API with `--initialize`.

### Start both hosts

From the repository root, with the existing local credentials, run the following command in a terminal that can access Docker Desktop.

```powershell
dotnet run --file scripts/StartLocal.cs
```

The launcher starts the Compose database, checks the development HTTPS certificate, starts the API and verifies its OpenID Connect discovery document before starting Web. Wait for the ready message, then open [Stayline](https://localhost:7242/). Ctrl+C stops the hosts and leaves PostgreSQL running. This launcher targets the development database. Use the individual scripts below for the test database.

If sign-in is temporarily unavailable, check the API terminal for database startup errors and open [issuer metadata](https://localhost:7241/.well-known/openid-configuration). Once that address returns JSON over trusted HTTPS, retry staff sign-in. The Web sign-in callback requires HTTPS on port 7242.

### Start each host separately

Run each host in its own fresh PowerShell window. Start the API first.

```powershell
./scripts/Start-Local.ps1 -App Api
```

```powershell
./scripts/Start-Local.ps1 -App Web
```

Open [Rooms](https://localhost:7242/) and choose **Staff sign in**. The browser redirects to the [local issuer](https://localhost:7241/.well-known/openid-configuration). The BFF exchanges the code with PKCE and keeps credentials in a per-process ticket store. Web uses the ASP.NET Core Data Protection key ring so its antiforgery cookie can survive restarts. Restarting Web ends its in-memory sessions. Reload any open tabs before signing in again. API access expires after 15 minutes and requires a new sign-in. Complete the confirmation at the issuer to end its sign-in cookie as well.

| Account | Hotel | Access |
| --- | --- | --- |
| ManagerA | Orchid Hotel | Manager |
| Viewer | Orchid Hotel | View only |
| ManagerB | The Harbour | Manager |
| Desk | Orchid Hotel | Front desk |
| Supervisor, Inspector | Orchid Hotel | Assignment, cleaning and independent inspection |
| Worker, WorkerTwo | Orchid Hotel | Assigned housekeeping |
| Maintenance | Orchid Hotel | Repairs and closures |

Find the account's password in `.local/staff.env` on your own machine. Never publish this file, the client secret or the database credentials. Do not share terminal output containing secrets. An existing database keeps its original credentials. Keep these files with the local volume.

## EF Core code-first migrations

Compose starts the PostgreSQL server. Each context owns its migrations and history.

| Order | Context | Location | Responsibility |
| --- | --- | --- | --- |
| 1 | `ProvisioningDbContext` | `src/SecureManagement.Infrastructure/Persistence/Migrations` | Development roles, schema ownership and grants |
| 2 | `StaffDbContext` | `src/Modules/SecureManagement.Identity/Persistence/Migrations` | Identity, hotels and membership |
| 3 | `TokenDbContext` | `src/SecureManagement.Api/Migrations` | OpenIddict clients, authorizations, scopes and tokens |
| 4 | `RoomsDbContext` | `src/Modules/SecureManagement.Rooms/Persistence/Migrations` | Inventory, versions, receipts, transitions and audit |
| 5 | `HousekeepingDbContext` | `src/Modules/SecureManagement.Housekeeping/Persistence/Migrations` | Jobs, participants and inspection policy |
| 6 | `MaintenanceDbContext` | `src/Modules/SecureManagement.Maintenance/Persistence/Migrations` | Tickets and closures |
| 7 | `GuestsDbContext` | `src/Modules/SecureManagement.Guests/Persistence/Migrations` | Guest contact details |
| 8 | `ReservationsDbContext` | `src/Modules/SecureManagement.Reservations/Persistence/Migrations` | Dated inventory and stays |

## แผนผังสถานะห้อง

Read the [room management design](docs/superpowers/specs/2026-12-22-room-management-design.md) and [plan](docs/superpowers/plans/2026-12-22-room-management.md). Back up existing data before the first upgrade. Starting the Development API applies the code-first migrations, including the PostgreSQL btree_gist extension. Number-only rooms keep their IDs and need floor and type setup before sale. Use `./scripts/Initialize-Local.ps1 -TestDatabase -RoomLayout` to opt into sample rooms on an empty test database.

As ManagerA, open **ตั้งค่าห้องพัก**. Add a building, a floor and a room type before adding rooms. Use **จัดงานแม่บ้าน** to assign a dirty room. In a separate browser, sign in as Worker, open **งานของฉัน**, start and submit. Sign in as Inspector to approve or return work under the default Strict policy. A person who worked on the job cannot approve it. The visible board checks revisions every five seconds.

Desk can create a booking from the room drawer, hold it for 30 minutes or confirm, verify an arrival, move the guest and check out. Party sizes are per room. Dates use Bangkok local time by default. Checkout records confirmation from an external cashier and requires a reference. Never enter card details, real personal data or secrets in this development system. Payment processing and issuing receipts are outside this workflow.

## Generating migrations

For example, after changing the Rooms model, generate a migration from the repository root.

```powershell
dotnet tool restore
dotnet ef migrations add AddRoomFloor --project src/Modules/SecureManagement.Rooms --context RoomsDbContext --output-dir Persistence/Migrations
```

Review the generated C# migration and model snapshot, then restart the Development API. Use `-TestDatabase` to target `hotel_test` instead of `hotel`. For the infrastructure context, also specify `--startup-project src/SecureManagement.Api`. For the token context, use `--output-dir Migrations`.

Development startup reads the local credential files for provisioning, migrations and seeding. Provisioning uses a dedicated, non-pooled admin connection. Application migrations run in a disposable scope as `sm_migrate`. Seeding and API requests use the restricted identity and hotel connections. PostgreSQL-specific role grants and row policies live inside EF migrations. Existing roles keep their passwords. The initial provisioning migration deliberately cannot be rolled back because roles may be shared across both databases. Make later permission changes in a new migration.

## Try the isolation boundary

1. As ManagerA, configure the building, floor and type above, then add an unused room number such as 101. Search for 101 and open its drawer. Adding it twice should show a conflict.
2. Open a separate private browser session as ManagerB. The first room should be absent. Configure the second hotel and create 101 here too. The two room IDs must differ.
3. Sign in as Viewer to see the Orchid room without the create action. Use **Authenticator** to enroll a TOTP app with password confirmation. A fresh login then requires a code. Development has no account recovery flow.
4. Open a second tab. Sign out from the first tab and confirm at the issuer. Refresh the directory in the second tab to see the expired-session message.

Stop both processes with Ctrl+C and use `docker compose down` to keep the named volume. Restart with `docker compose up -d --wait` and the two host commands. Room 101 should still be present. Do not use `down -v` on data you want to keep.

## Checks

```powershell
dotnet build SecureManagement.slnx
dotnet test SecureManagement.slnx --no-build
```

Database and browser tests are opt-in. For the live suite, stop both hosts. Use the isolated `hotel_test` database. The suite writes fictional data, temporarily changes Viewer membership and tests authenticator enrollment. Never use real credentials or hotel data.

```powershell
./scripts/Initialize-Local.ps1 -TestDatabase
dotnet build SecureManagement.slnx
./tests/SecureManagement.IntegrationTests/bin/Debug/net10.0/playwright.ps1 install chromium
```

Start each process in its own fresh terminal with `./scripts/Start-Local.ps1 -App Api -TestDatabase` and `./scripts/Start-Local.ps1 -App Web -TestDatabase`. In a third terminal run `./scripts/Test-Local.ps1`. The runner checks the local issuer and test database before enabling integration tests. Only the test observer can read audit records in the test database through its test policy. Run the normal setup again to return to local development.

## Where to work

- `src/Modules/SecureManagement.Rooms` contains one resource controller, domain invariants, EF mappings and separate ListRooms, GetRoom and CreateRoom folders.
- `src/SecureManagement.Contracts/Rooms` owns route constants, GUID URL building and HTTP DTOs. Routes are unversioned. The Web project references only Contracts.
- `src/Modules/SecureManagement.Identity` owns accounts, memberships, authentication screens and issuer actions. The API composes the OpenIddict provider and the scoped hotel services.
- `src/SecureManagement.Infrastructure` checks authorization and validation, binds an active hotel to a database transaction and records successful writes. Hotel identity comes from the validated token plus an active membership. A compromised runtime connection could change the session setting. RLS is one layer of defense.
- Configure `MediatR__LicenseKey` in the API environment if applicable. Check [MediatR licensing](https://mediatr.io/) for your organization's eligibility before deployment.
- See the [approved design](docs/superpowers/specs/2026-12-22-securemanagement-foundation-design.md) and [implementation plan](docs/superpowers/plans/2026-12-22-securemanagement-foundation.md). Production work includes mandatory privileged MFA, recovery, distributed ticket storage, signing key rotation, backup testing and security review.

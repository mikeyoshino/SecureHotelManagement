# SecureManagement Foundation Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Run two independent hotels through real staff sign-in and room management on a local development machine.

**Architecture:** A modular monolith hosts MVC controllers, Identity and OpenIddict in one API. A separate Blazor Interactive Server application handles browser sessions and calls the API over HTTPS. Each business operation checks membership, applies permissions and runs inside a tenant-scoped PostgreSQL transaction.

**Tech Stack:** .NET 10, EF Core 10, Npgsql, PostgreSQL 17, MediatR, FluentValidation, xUnit and Playwright.

**Spec:** [Approved foundation design](../specs/2026-12-22-securemanagement-foundation-design.md)

## Global Constraints

**Local verification, 22 December 2026.** The implementation is in the workspace. Checkboxes remain open where a step includes live verification, commits or a full build that could not run. See the [startup guide](../../../README.md).

- The full solution built and the runnable tests passed. Seven opt-in database, API and browser scenarios were skipped. The anonymous home page loaded in Chromium over loopback HTTP with a Blazor WebSocket connection.
- Compose configuration validated. The Docker daemon was unavailable. EF Core migrations for provisioning, staff, OpenIddict and rooms are included. All four contexts generated migration SQL with no pending model changes. Applying the migrations to live PostgreSQL remains unverified.
- The development HTTPS key was inaccessible. PowerShell scripts passed parser validation, but local script execution was restricted. Git metadata was read-only and there were no commits.

- Only PostgreSQL runs in Docker Compose. Bind it to `127.0.0.1:55432`. Start API at `https://localhost:7241` and Web at `https://localhost:7242`.
- One controller per resource. Each use case gets a folder with separate command or query, handler and validator files. Share unversioned routes via request constants.
- One active hotel membership at sign-in. No tenant selector, refresh grants, guest data or cross-module internal access.
- Keep all credentials outside tracked files. Use distinct migration, identity and hotel database roles. Never log tokens, request bodies or passwords.
- Run database and browser tests on an isolated test database. Treat skipped external tests as unverified. Commit each passing task by explicit paths if Git metadata is writable.

## Review Focus

- A constrained GUID template must render a URL that MVC accepts.
- Connection reuse after a failed operation must expose no previous tenant.
- Disabling a staff membership must affect the next call with an existing token.
- Concurrent submissions of equivalent room numbers must yield one creation and one conflict.
- An already open Blazor tab must lose access after logout in another tab.

---

## File map

Paths in the steps use these roots. Place each named type in its own matching file unless specified otherwise.

| Short name | Directory | Responsibility |
| --- | --- | --- |
| Api | `src/SecureManagement.Api` | Host, policies and Problem Details |
| Web | `src/SecureManagement.Web` | BFF, session store and interactive pages |
| Contracts | `src/SecureManagement.Contracts` | DTOs and routes |
| Kernel | `src/SecureManagement.SharedKernel` | Tenant and authorization interfaces |
| Infrastructure | `src/SecureManagement.Infrastructure` | Transaction, audit and pipeline behaviors |
| Identity | `src/Modules/SecureManagement.Identity` | OIDC, sign-in and membership |
| Rooms | `src/Modules/SecureManagement.Rooms` | Room domain, persistence, controller and features |
| Unit | `tests/SecureManagement.Tests` | Contract, unit and architecture tests |
| Integration | `tests/SecureManagement.IntegrationTests` | PostgreSQL, API and browser tests |

### Task 1 — Project boundaries and routes

**Files:** `global.json`, `Directory.Build.props`, `Directory.Packages.props`, `SecureManagement.slnx`, `.gitignore`, project files from the map, `Contracts/Common/BaseRequest.cs`, `Contracts/Rooms/RoomRequest.cs`, `Contracts/Rooms/{CreateRoom,GetRoom,ListRooms}/`, `Unit/RouteTests.cs`, `Unit/ArchitectureTests.cs`.

**Interfaces:** Expose `CreateRoomRequest(string Number)`, `ListRoomsRequest`, `GetRoomRequest.BuildRoute(Guid id)` and `RoomResponse(Guid Id, string Number)`. Each request has a public constant `Route`.

- [x] Create the solution and test projects targeting net10.0. Pin SDK 10.0.102 with latestFeature roll-forward. Ignore secrets, local data, build and test outputs. Select a writable temporary DOTNET_CLI_HOME for restricted shells and keep the existing NuGet cache available.
- [x] Write route and assembly dependency tests. Verify failure with `dotnet test --filter "RouteTests|ArchitectureTests"` before implementing contracts and references.

```csharp
Assert.Equal("api/rooms", CreateRoomRequest.Route);
Assert.Equal(ListRoomsRequest.Route, CreateRoomRequest.Route);
Assert.Equal($"api/rooms/{id:D}", GetRoomRequest.BuildRoute(id));
Assert.Equal(new[] { "SecureManagement.Contracts" }, SolutionReferences(web));
Assert.DoesNotContain("SecureManagement.Identity", SolutionReferences(rooms));
```

- [x] Wire the host to the two modules and Infrastructure. Restrict modules to Kernel and Contracts, Infrastructure to Kernel, Web to Contracts. Check domain dependencies on HTTP and EF via compiled metadata.
- [x] Implement protected prefix constants `ApiRoute` and `BaseRoute`. Replace `{id:guid}` in the GET template with the formatted GUID. Exercise actual MVC matching in Task 4.
- [ ] Repeat the filtered tests and `dotnet build`. Expect green tests and no build errors. Commit the skeleton and routes.

### Task 2 — Persistent PostgreSQL and tenant boundary

**Files:** `compose.yaml`, `Infrastructure/Persistence/ProvisioningDbContext.cs`, `Infrastructure/Persistence/Migrations/`, `scripts/Initialize-Local.ps1`, `Kernel/Tenancy/ITenantContext.cs`, `Kernel/Tenancy/ITenantStore.cs`, `Infrastructure/Tenancy/TenantTransaction.cs`, `Rooms/Domain/Room.cs`, `Rooms/Persistence/RoomsDbContext.cs`, `Rooms/Persistence/Migrations/`, `Integration/TenantIsolationTests.cs`.

**Interfaces:** `ITenantContext` exposes validated `Guid TenantId` and `Guid UserId`. Define `ITenantStore` with `Task<int> SaveChangesAsync(CancellationToken ct)` and implement it on RoomsDbContext. Register `TenantTransaction<TContext> where TContext : DbContext, ITenantStore` for RoomsDbContext in the host. Its `RunAsync<T>(Func<Task<T>> next, CancellationToken ct)` owns commit and rollback through the same scoped context as the handler. Keep EF references out of Kernel.

- [ ] Create the Compose health check, named volume, role bootstrap and local secret initialization. Provision separate test data on demand. Run `docker compose config --quiet` and `docker compose up -d --wait`. Expect a healthy PostgreSQL service.
- [ ] Write integration tests against the hotel runtime role, with pool size one and EF filters bypassed. Run `dotnet test --filter TenantIsolationTests` and observe missing schema or policy failures.

```csharp
Assert.Empty(await ReadWithoutTenantAsync());
Assert.Equal("42501", (await Assert.ThrowsAsync<PostgresException>(ForeignInsertAsync)).SqlState);
Assert.Empty(await ReadAfterRollbackOnSameConnectionAsync());
Assert.False(await CanTruncateOrBypassRlsAsync());
```

- [ ] Migrate a rooms schema, numeric-independent string number, UUID key, tenant column, unique (tenant, normalized number) and append-only runtime audit writes. Use the migration owner for DDL only. Enforce and force RLS on both tables with matching USING and WITH CHECK expressions.
- [x] Resolve the filter from the current context instance. Begin a transaction before calling parameterized `set_config('app.tenant_id', @tenant, true)`. Compare against `nullif(current_setting('app.tenant_id', true), '')::uuid`. Fail closed without context. Save and commit only after successful work.
- [ ] Repeat the integration tests and restart PostgreSQL. Verify persistence, rejected foreign updates and clean connection reuse on commit and rollback. Commit database setup and isolation.

### Task 3 — Staff identity and authorization

**Files:** `Identity/IdentityModule.cs`, `Identity/Persistence/IdentityDbContext.cs`, `Identity/Persistence/Migrations/`, `Identity/Controllers/{Account,Authorization}Controller.cs`, `Identity/Views/Account/`, `Identity/DevelopmentSeed.cs`, `Kernel/Authorization/IMembershipReader.cs`, `Api/Program.cs`, `Integration/IdentityTests.cs`.

**Interfaces:** `IMembershipReader.FindActiveAsync(Guid userId, CancellationToken ct)` returns a single active membership with its tenant and current permissions or null. Register the issuer at the API origin, client `securemanagement-web`, audience and scope `hotel-api`, callbacks `/signin-oidc` and `/signout-callback-oidc` at the Web origin.

- [ ] Write tests for missing and ambiguous membership, code redemption without PKCE, invalid redirect, revoked token and invalid audience. Run `dotnet test --filter IdentityTests` and verify rejection tests fail until configured.

```csharp
Assert.Null(await reader.FindActiveAsync(twoHotelUser, ct));
Assert.Equal(HttpStatusCode.Unauthorized, await CallWithWrongAudienceAsync());
Assert.Equal(HttpStatusCode.Unauthorized, await CallWithRevokedTokenAsync());
```

- [x] Use a separate identity schema and migrations history. Seed two hotels, two managers and one viewer idempotently only in Development with explicit opt-in and credentials supplied through secrets.
- [x] Add Identity login, lockout, rate limiting, MFA enrollment and challenge, protected logout and local return checks. Require antiforgery on cookie form submissions. Register code flow with PKCE, confidential client, restricted redirects, development certificates and token revocation. Exclude sensitive values from HTTP logs.
- [x] Configure local server validation, token-entry checks, scope, audience and issuer. Issue subject and hotel claims from the membership lookup. Use a test-only protected resource to check authentication before the Rooms controller is available.
- [ ] Repeat the tests with valid and invalid tokens. Expect only valid, correctly scoped tokens to succeed. Commit Identity and host configuration.

### Task 4 — Room operations and MediatR

**Files:** `Rooms/Controllers/RoomsController.cs`, `Rooms/RoomsModule.cs`, `Rooms/Features/{ListRooms,GetRoom,CreateRoom}/`, `Infrastructure/Behaviors/`, `Api/Program.cs`, `Unit/RoomTests.cs`, `Integration/RoomsApiTests.cs`.

**Interfaces:** `ListRoomsQuery` returns an ordered list of RoomResponse, `GetRoomQuery(Guid Id)` returns a RoomResponse or null, `CreateRoomCommand(string Number)` returns RoomResponse. Require `Rooms.View` for reads and `Rooms.Create` for writes.

- [x] Write the API and domain tests. Run `dotnet test --filter "RoomTests|RoomsApiTests"` and confirm the missing actions fail.

```csharp
Assert.Equal(HttpStatusCode.NotFound, await GetAsOtherHotelAsync(created.Id));
Assert.Equal(HttpStatusCode.Forbidden, await CreateAfterMembershipDisabledAsync());
Assert.Equal(new[] { 201, 409 }, (await RaceCreateAsync(" 101a ", "101A")).Order());
Assert.Equal(created.Id, (await FollowLocationAsync(response)).Id);
Assert.Equal(1, await CountCommittedCreationAuditsAsync(created.Id));
```

- [x] Implement normalized uppercase trimmed room numbers and 1–32 character validation. Map only the room-number constraint violation to 409. Check invalid input, identical numbers across hotels and ordering.
- [x] Register authorization, validation, transaction and audit behaviors. Compare the token hotel against the live membership, reject missing permission, assign tenant server-side and log denials separately. Persist successful write metadata atomically. Test rollback and audit redaction.
- [ ] Add MVC actions using the contract constants and shared permission policies. Map 400, 401, 403, 404 and 409 to Problem Details. Verify 201 Location resolves, cookies alone fail and spoofed tenant inputs cannot switch hotels.
- [ ] Repeat tests and expect all assertions to pass under the runtime credentials. Commit Rooms and pipeline.

### Task 5 — Blazor BFF and end-to-end verification

**Files:** `Web/Program.cs`, `Web/Authentication/{SessionStore,SessionTokenHandler}.cs`, `Web/Features/Rooms/{RoomsApiClient.cs,List.razor,Details.razor,Create.razor}`, `Web/Components/`, `Integration/BrowserTests.cs`, `README.md`.

**Interfaces:** Implement `ITicketStore` in memory with absolute expiration. Resolve each call by the authenticated circuit's session identifier. Expose `RoomsApiClient.ListAsync`, `GetAsync(Guid id)` and `CreateAsync(CreateRoomRequest request)` with cancellation support and explicit error states.

- [ ] Write Playwright tests using separate browser contexts for hotels and two tabs for one session. Run `dotnet test --filter BrowserTests` to observe missing Web behavior.

```csharp
Assert.Empty(browserBearerHeaders);
Assert.False(await ViewerCanSeeCreateAsync());
Assert.True(await SecondTabRequiresLoginAfterLogoutAsync());
Assert.True(await ExpiredSessionRequiresLoginAsync());
```

- [x] Configure server-side OIDC code exchange, separate secure cookies and a per-call session lookup. Revoke the token, remove the ticket and end issuer login on logout. Never attach tokens to other origins. Test session expiry during an interactive circuit.
- [ ] Add login, logout, room list, details and creation with clear validation, duplicate, forbidden and expired-session states. Test manager creation, viewer denial, MFA setup and challenge, and isolation of two hotels with room 101.
- [ ] Document prerequisites, secret setup, migrations, development seeding, HTTPS trust, local startup, smoke tests, shutdown, MediatR license conditions and production exclusions. Verify from a fresh test database and again after a restart.
- [ ] Run `dotnet build SecureManagement.slnx` and `dotnet test SecureManagement.slnx --no-build` with PostgreSQL and the browser available. Report each unexecuted check explicitly. Commit the Web app, tests and runbook.

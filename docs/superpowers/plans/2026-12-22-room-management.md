# Room Management Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Deliver แผนผังสถานะห้อง and its linked setup, housekeeping, maintenance, booking and stay workflows for a medium or large hotel.

**Architecture:** Keep the modular monolith and group each operation in a feature folder. API handlers coordinate module services inside one tenant transaction. Blazor Interactive Server uses its BFF to request the permitted board, details and actions.

**Tech Stack:** .NET 10, ASP.NET Core MVC controllers, MediatR, FluentValidation, Identity, OpenIddict, EF Core, Npgsql, PostgreSQL 17, xUnit and Playwright.

**Spec:** [Approved design](../specs/2026-12-22-room-management-design.md) · [Stayline page 04.01](../../ui/Stayline-Hotel-PMS.html) · [UI guide](../../ui/README.md)

## Global Constraints

- One independent hotel per tenant. Derive the hotel and user from the validated identity and check live membership on every request.
- Keep API and Web local and PostgreSQL in Compose. Keep the Development guard, authenticator, logout and server-held tokens.
- Use unversioned request route constants derived from base requests, one controller per resource and distinct command, query, handler and validator files. No minimal endpoints.
- Use EF Core code-first migrations only. Keep provider-specific grants, constraints and RLS in C# migrations. No standalone SQL scripts.
- Persist UTC event times, hotel-local stay dates and decimal rates. Defaults are Asia/Bangkok, local noon checkout, THB, Strict inspection and a 30-minute hold.
- Preserve normalized 1–32 printable character room numbers, leading zeros and IDs. Enforce uniqueness across the entire hotel, including retired rooms.
- Keep guest identity, contact, requests, prices and settlement information out of unauthorized responses, operational task text, logs, notifications and browser storage.
- Follow the Thai labels, status meanings and [palette](../../ui/tokens.css). Exclude sample role switching, fictitious live data, payment processing and unrelated PMS menus.

## Review Focus

1. An assigned worker loses a room while its drawer is open. Remove it from details, counts, search, old links and the next refresh.
2. A response is lost after a successful move. A retry must leave exactly one new occupancy, one turnover job and one audit outcome.
3. A VIP becomes the next arrival after direct cleaning. Require review by someone who did none of the cleaning, even after reassignment.
4. An overdue guest stays through local midnight. Block the new current night and keep the waiting arrival intact.
5. A repair ends during an occupied OOS stay. Preserve DND and require post-maintenance turnover exactly once when that guest leaves.

---

## File map and conventions

Paths below use these roots, relative to the repository.

| Root | Path | Responsibility |
| --- | --- | --- |
| A | `src/SecureManagement.Api` | Composition, authorization policies, cross-module handlers, exceptions |
| K | `src/SecureManagement.SharedKernel` | Tenant and identity interfaces without framework references |
| I | `src/SecureManagement.Infrastructure` | Transaction, behaviors, provisioning |
| C | `src/SecureManagement.Contracts` | HTTP requests, route builders, public replies |
| M | `src/Modules/SecureManagement.<Name>` | Module ownership. Use Identity, Rooms, Housekeeping, Maintenance, Guests or Reservations in place of M |
| W | `src/SecureManagement.Web` | Interactive components, typed clients, isolated styles |
| U, L | `tests/SecureManagement.Tests`, `tests/SecureManagement.IntegrationTests` | Unit and live tests respectively |

**File naming.** For each listed operation `Op` on resource `R`, create `C/R/Op/OpRequest.cs` and `C/R/Op/OpResponse.cs` when it has a dedicated reply. Use `C/R/RRequest.cs` (existing `C/Rooms/RoomRequest.cs` for Rooms) for the shared route prefix. Put `OpCommand.cs` or `OpQuery.cs`, `OpHandler.cs` and `OpValidator.cs` under the owner's `Features/R/Op/` and route through `Controllers/RController.cs`. Keep existing Rooms slices in place. A owns orchestration across modules through public interfaces in each module's `Features/`. Never call a second MediatR request inside a handler. New Blazor components live under `W/Features/Rooms/` (abbreviated **UI**) beside their `.razor.css`.

**Module setup.** When a task introduces module X, add `M/SecureManagement.X.csproj`, `M/XModule.cs`, `M/Persistence/XDbContext.cs`, `M/Persistence/XDesignFactory.cs` and `M/Persistence/Migrations/`. Match Rooms project references. Update `SecureManagement.slnx`, API and test project references, `A/Program.cs`, `A/HotelOperations.cs` and `U/ArchitectureTests.cs`. Register controllers, validators, handlers and the scoped context. Give each context its own lower-case schema, EF history and migration order after prerequisites. Staff and token stores keep their existing paths.

**Migration checks.** Generate each named model change using the owning project and context, for example `dotnet ef migrations add RoomSetup --project src/Modules/SecureManagement.Rooms --context RoomsDbContext --output-dir Persistence/Migrations`. Review snapshots and migration order. Add tenant query filters, composite tenant keys and foreign keys, force RLS with read and write policies, and grant only needed operations to `sm_hotel`. Use `sm_migrate` for migration. Run `dotnet ef migrations has-pending-model-changes` with the same project and context after generation.

**Test loop.** Run commands from the repository root. Each test excerpt names a test and its essential assertions. Build fixtures in that test file using real handlers or the existing `SignIn.As` and disposable `hotel_test` data. Use an injected `TimeProvider` for deterministic boundaries. For live tests follow the [README](../../../README.md#checks) to initialize and start both test hosts. In the test terminal load `. ./scripts/Local-Environment.ps1 -TestDatabase -Role Test` and run `if ((Invoke-RestMethod https://localhost:7241/development/test-database) -ne 'hotel_test') { throw 'Wrong database' }` before filtered runs. The wrapper passes the role credentials and opt-in flag to the child process only. Restart test hosts after changes, applying migrations with `./scripts/Initialize-Local.ps1 -TestDatabase` first. A skipped live test is unverified. At each commit step stage only that task’s changes with `git add -p` and `git add --` followed by the new file paths and run the given command if Git metadata is writable. Otherwise keep changes local and report the limitation.

### Task 1: Preserve staff access and define the six roles

**Files:** Modify `Identity/{Persistence/StaffDbContext,MembershipReader,DevelopmentSeed}.cs`, `A/HotelOperations.cs`, `scripts/{Initialize-Local,Local-Environment}.ps1`. Create `C/Rooms/StaffPermissions.cs`, `Identity/StaffDirectory.cs`. Test `U/MembershipTests.cs` and `L/RoleAccessTests.cs`.

**Interfaces:**
- Consumes `Task<ActiveMembership?> IMembershipReader.FindActiveAsync(Guid userId, CancellationToken ct)`.
- Produces `StaffPermissions.For(HotelRole role) → IReadOnlySet<string>` and `Task<StaffChoice[]> StaffDirectory.WorkersAsync(Guid tenantId, CancellationToken ct)` returning eligible IDs and display names.

- [ ] **Step 1** Write the failing cases in `RoleAccessTests`.

```csharp
// Existing_memberships_and_ambiguous_accounts
Assert.Equal(["Rooms.View"], viewer.Permissions.Order().ToArray());
Assert.Contains("Rooms.Create", manager.Permissions);
Assert.Null(ambiguous);
// Worker_scope_and_downgrade_with_same_token
Assert.DoesNotContain("Rooms.View", worker.Permissions);
Assert.Equal(403, (int)afterDowngrade.StatusCode);
```

- [ ] **Step 2** Run `Invoke-LocalDotnet 'test SecureManagement.slnx --filter "FullyQualifiedName~RoleAccessTests|FullyQualifiedName~MembershipTests"'`. Expect failure because the current membership has only a Manager flag.

- [ ] **Step 3** Add `HotelRole` and a `StaffRoles` migration. Map the old boolean to Manager or Viewer, update every caller including tests and remove the redundant flag once backfilled. Retain the exactly-one-active-membership rule.

- [ ] **Step 4** Encode the design’s permissions matrix as a six-row theory. Separate hotel-wide view, assigned view, guest access, setup, assignment, work, inspection, reporting, repairs, closures, reception and cancellation approval. Derive board access from those capabilities, keeping Viewer’s sole permission. Deny unknown roles. Exclude ambiguous, inactive and foreign workers.

- [ ] **Step 5** Register live policies. Keep workers off the old unrestricted routes until Task 6 scopes them. Add generated local passwords and idempotent Development fixtures for `Desk`, `Supervisor`, `Inspector`, `Worker`, `WorkerTwo` and `Maintenance` in Orchid. Extend existing local files without replacing secrets. Test a demotion using the original token.

- [ ] **Step 6** Repeat the Step 2 command. Require all selected tests to pass with zero skips.

- [ ] **Step 7** `git commit -m "map active hotel memberships to operational permissions"`

### Task 2: Commit business records and audit entries together

**Files:** Modify `I/{Tenancy/TenantTransaction,Behaviors/HotelBehavior,Persistence/ProvisioningDbContext}.cs`, `A/{Program,HotelOperations,ApiErrors}.cs`, `Rooms/Persistence/RoomsDbContext.cs`, `K/Tenancy/ITenantStore.cs`. Create `I/Tenancy/HotelSession.cs`, `K/Tenancy/ChangeRecord.cs`. Test `L/HotelTransactionTests.cs`.

**Interfaces:**
- Consumes `Task<T> IHotelTransaction.RunAsync<T>(Func<Task<T>> next, CancellationToken ct)` and `IAuditedWrite<T>.ResourceId(T result)`.
- Produces `HotelSession.Connection` (scoped `NpgsqlConnection`), `Task HotelSession.EnlistAsync(DbContext context, CancellationToken ct)` and `void ITenantStore.Record(ChangeRecord change)` for per-room transitions.

- [ ] **Step 1** Write the failing cases in `HotelTransactionTests`.

```csharp
// Failure_after_first_save_rolls_back_both_contexts
Assert.Equal(firstBackendPid, secondBackendPid);
Assert.Equal((0, 0, 0), (roomsSaved, dependentRows, auditRows));
// Pooled_connection_and_audit_permissions
Assert.Empty(visibleWithoutTenant);
Assert.Equal("42501", auditUpdate.SqlState);
```

- [ ] **Step 2** Run `Invoke-LocalDotnet 'test SecureManagement.slnx --filter FullyQualifiedName~HotelTransactionTests'`. Expect failure because only Rooms participates in the transaction.

- [ ] **Step 3** Introduce `OperationalSchemas` in provisioning for housekeeping, maintenance, guests and reservations. Keep auth separate. Configure runtime operational contexts with one non-owned connection and migrations with the migration connection.

- [ ] **Step 4** Begin one transaction, set local `app.tenant_id` once, enlist each participating context via `UseTransactionAsync`, save in dependency order, commit once, then detach and clear even on cancellation. Use a second mapped test context for the rollback test. Keep single-store callers working.

- [ ] **Step 5** Add `AuditTransitions` in Rooms. Persist actor, tenant, resource, time, transition, old/new states, reason code, policy revision and decision, correlation and request ID. Keep detailed free text in protected source records. Preserve the original single event for legacy create. Map known business conflicts to sanitized 409 responses and test rollback on audit failure.

- [ ] **Step 6** Repeat the Step 2 command. Require all selected tests to pass with zero skips.

- [ ] **Step 7** `git commit -m "share a tenant transaction across operational contexts"`

### Task 3: Upgrade and configure hotel inventory

**Files:** Modify `Rooms/{Domain/Room,Persistence/RoomsDbContext,Features/CreateRoom/CreateRoomHandler}.cs`. Create `Rooms/Domain/{Building,Floor,RoomType,Amenity,RoomLink,HotelSettings}.cs`, `Rooms/Features/RoomInventory.cs` and Rooms-owned `RoomSetup` operations `GetSetup`, `SaveBuilding`, `SaveFloor`, `SaveRoomType`, `SaveAmenity`, `SaveRoom`, `RemoveSetupItem`, `RetireRoom`. Test `U/RoomTests.cs`, `L/RoomSetupTests.cs`.

**Interfaces:**
- Consumes `CreateRoomRequest(string Number)` and the existing `RoomResponse`.
- Produces `Task<RoomProfile[]> RoomInventory.ReadAsync(Guid[] ids, CancellationToken ct)` with ID, version, configuration, location, effective rates, capacities, amenities and flags. `SaveRoomRequest` carries optional ID, number, floor, type, overrides, accessibility, smoking, notes and connecting IDs.

- [ ] **Step 1** Write the failing cases in `RoomSetupTests`.

```csharp
// Upgrade_preserves_identity_and_prevents_sale
Assert.Equal((oldId, "001A", false), (room.Id, room.Number, room.Configured));
Assert.Equal(409, (int)duplicateInSecondBuilding.StatusCode);
Assert.Equal(201, (int)otherHotel.StatusCode);
// Overrides_and_links
Assert.Equal(1800m, afterOverrideRemoved.Rate);
Assert.Equal([a.Id], b.ConnectedIds);
Assert.Equal(400, (int)selfLink.StatusCode);
```

- [ ] **Step 2** Run `Invoke-LocalDotnet 'test SecureManagement.slnx --filter "FullyQualifiedName~RoomSetupTests|FullyQualifiedName~RoomTests"'`. Expect failure because rooms currently contain only a number and identity.

- [ ] **Step 3** Create `RoomSetup` migration with nullable setup references for old rooms, version, active flag, ordered buildings/floors, type beds, adult/child limits, rate, default amenities, nullable overrides and hotel settings. Keep `uq_room_number`. Test upgrade from the prior migration on a populated isolated test database. Preserve number-only POST as incomplete.

- [ ] **Step 4** Implement manager-only setup slices with existing number normalization. Reject referenced deletes, invalid limits, cross-hotel keys and duplicate links. Store each unordered room pair once in canonical ID order. Distinguish cleared overrides from an explicitly empty amenity set.

- [ ] **Step 5** Expose effective profiles. New configured rooms start vacant, dirty and in service. Keep retirement reversible through configuration, retaining history. Introduce `IRoomUsage.CheckAsync(Guid[] roomIds, CancellationToken ct) → Task<RoomUse[]>` in `Rooms/Features/IRoomUsage.cs` with pending work, open closure, stay and future party sizes. Register each new module’s adapter in A as introduced. Block retirement or invalid capacity reductions, including inherited changes.

- [ ] **Step 6** Repeat the Step 2 command. Require all selected tests to pass with zero skips.

- [ ] **Step 7** `git commit -m "preserve existing rooms and add hotel inventory setup"`

### Task 4: Protect conflicting commands and lost responses

**Files:** Create `Rooms/Features/RoomLocks.cs`, `Rooms/Domain/CommandReceipt.cs`, `C/Common/WriteStamp.cs`, `I/Behaviors/RetryBehavior.cs`, `K/Tenancy/IReceiptStore.cs`. Modify Rooms persistence, Task 3 writes and API registrations. Test `L/RoomConcurrencyTests.cs`.

**Interfaces:**
- Consumes `HotelSession.Connection` and `RoomProfile.Version` (`long`).
- Produces `WriteStamp(Guid RequestId, RoomVersion[] Rooms)` with `RoomVersion(Guid Id, long Version)`. For configuration writes also require the expected revision of the settings being edited. `Task RoomLocks.AcquireAsync(RoomVersion[] expected, CancellationToken ct)` and `MutationResult(Guid ResourceId, RoomVersion[] Rooms)` for new writes.

- [ ] **Step 1** Write the failing cases in `RoomConcurrencyTests`.

```csharp
// Concurrent_rename_and_idempotent_replay
Assert.Equal([200, 409], racingCodes.Order().ToArray());
Assert.Equal(first.ResourceId, retry.ResourceId);
Assert.Equal(1, versionAfter - versionBefore);
Assert.Equal(409, (int)changedPayload.StatusCode);
```

- [ ] **Step 2** Run `Invoke-LocalDotnet 'test SecureManagement.slnx --filter FullyQualifiedName~RoomConcurrencyTests'`. Expect failure because the current pipeline has no write preconditions or replay record.

- [ ] **Step 3** Add `CommandReceipts` migration and a unique tenant, actor and request key. Store operation, payload digest and non-sensitive result IDs and versions. Put the behavior inside the transaction after authorization. Recheck current resource visibility before replay and skip duplicate audit emission.

- [ ] **Step 4** Lock configuration or policy rows first when applicable, then all affected room rows in database ID order with `FOR UPDATE`. Derive affected IDs server-side, reject missing versions and re-read dependencies under lock. On conflicts roll back and return 409. Increment affected versions once per successful command. Include both sides of links and rooms inheriting a type change. Return a configuration revision from `GetSetup` for edits affecting no rooms.

- [ ] **Step 5** Apply stamps to all new writes including settings creates with an empty room set. Keep the original create contract and uniqueness behavior. Exercise simultaneous duplicate requests, different payloads with the same ID and retry after a failed save.

- [ ] **Step 6** Repeat the Step 2 command. Require all selected tests to pass with zero skips.

- [ ] **Step 7** `git commit -m "serialize room mutations and deduplicate successful retries"`

### Task 5: Enforce inspection policy and independent approval

**Files:** Introduce Housekeeping. Create `Housekeeping/Domain/{InspectionPolicy,CleaningJob,Participation}.cs`, `Housekeeping/Features/HousekeepingService.cs` and Housekeeping-owned `InspectionPolicies` operations `GetPolicy`, `SavePolicy`. Test `U/InspectionPolicyTests.cs`.

**Interfaces:**
- Consumes `IHotelTransaction.RunAsync<T>` and stable user IDs from `ITenantContext`.
- Produces `InspectionDecision InspectionPolicy.Evaluate(Guid typeId, bool vip, bool postMaintenance)`, `void CleaningJob.Require(InspectionDecision decision)` and `bool CleaningJob.CanInspect(Guid staffId)`. Decision stores required flag, revision and reasons.

- [ ] **Step 1** Write the failing cases in `InspectionPolicyTests`.

```csharp
// Strict_default_and_selective_union
Assert.True(defaultPolicy.Evaluate(type, false, false).Required);
Assert.False(selective.Evaluate(otherType, false, false).Required);
Assert.Equal(3, selective.Evaluate(type, true, true).Reasons.Count);
// Reassignment_and_policy_relaxation
Assert.True(job.ReviewRequired);
Assert.False(job.CanInspect(originalWorker));
Assert.False(job.CanInspect(submitter));
Assert.True(job.CanInspect(independentSupervisor));
```

- [ ] **Step 2** Run `dotnet test tests/SecureManagement.Tests --filter FullyQualifiedName~InspectionPolicyTests`. Expect failure because there is no inspection policy.

- [ ] **Step 3** Persist `CleaningHistory` with versioned per-hotel policy, selected room types, job status, source, urgency, participants, submitter, decision history and predecessor. Enforce at most one open job per hotel and room. Restrict policy changes to managers.

- [ ] **Step 4** Use the Task 4 receipt pipeline and policy revision for `SavePolicy`. Implement Strict, Standard and Selective. Reject empty Selective rules. Test type, VIP and post-maintenance individually, combined and unmatched. Evaluate at creation and before completion. Only add requirements on open work and retain the decision evidence.

- [ ] **Step 5** Record each worker on start or resume. Reject sign-off by assignee, submitter or any participant even after role changes. Model rework with a required defect reason and independent reinspection. Store review-only follow-ups linked to the original cleaning and carry its participants forward.

- [ ] **Step 6** Repeat the Step 2 command. Require all selected tests to pass with zero skips.

- [ ] **Step 7** `git commit -m "record inspection decisions and enforce separation of duties"`

### Task 6: Run housekeeping and restrict worker visibility

**Files:** Create A-owned `Housekeeping` operations `SendToCleaning`, `AssignWorker`, `StartCleaning`, `FinishCleaning`, `InspectRoom`, `GetWorkQueue`, `A/Features/Rooms/{RoomScope,RoomOperations}.cs`, `Rooms/Features/IRoomScope.cs`. Modify `Housekeeping/Features/HousekeepingService.cs`, `Rooms/Features/{ListRooms/ListRoomsHandler,GetRoom/GetRoomHandler}.cs`, `Rooms/Controllers/RoomsController.cs`. Test `L/WorkCycleTests.cs`.

**Interfaces:**
- Consumes `RoomLocks.AcquireAsync`, `RoomInventory.ReadAsync`, `StaffDirectory.WorkersAsync` and Task 5 decisions.
- Produces `Task<Guid[]> RoomScope.VisibleAsync(CancellationToken ct)`, `Task RoomOperations.TurnoverAsync(Guid roomId, bool postMaintenance, CancellationToken ct)` and `Task<WorkState[]> HousekeepingService.ReadAsync(Guid[] roomIds, CancellationToken ct)` for status, assignment, task, urgency and review requirement.

- [ ] **Step 1** Write the failing cases in `WorkCycleTests`.

```csharp
// Worker_loses_scope_after_reassignment
Assert.Empty(formerWorkerRooms);
Assert.Equal(404, (int)formerWorkerDetail.StatusCode);
Assert.Equal(403, (int)viewerWrite.StatusCode);
// Strict_rework_and_independent_pass
Assert.Equal(["Dirty","Cleaning","PendingInspection","Rework","Cleaning","PendingInspection","Clean"], states);
Assert.Null(accepted.AssigneeId);
Assert.False(accepted.Urgent);
```

- [ ] **Step 2** Run `Invoke-LocalDotnet 'test SecureManagement.slnx --filter FullyQualifiedName~WorkCycleTests'`. Expect failure because job commands and scoped reads do not exist.

- [ ] **Step 3** Implement the room scope via a Rooms-owned `IRoomScope` interface in `Rooms/Features/IRoomScope.cs` and an API adapter. Introduce a read policy accepting full or assigned view in the controller and both query permission checks. Apply scope before legacy list, detail and every new resource lookup. Use 404 outside scope and 403 on a visible denied operation. Restrict workers to current assigned work, including submitted reviews.

- [ ] **Step 4** Implement dirty, assigned, cleaning, submitted, rework and approved transitions. Require details, active local worker, urgency selection and confirmation with reason for started reassignments. Reject duplicate assignment. Keep unassigned work visible to supervisors. Supersede obsolete jobs explicitly during turnover.

- [ ] **Step 5** Expose urgent-first personal tasks, assignment and inspection queues with waiting, cleaning and submitted counts, search and status. Compute direct finish or submission on the server. Exercise Standard completion, stricter settings mid-job, same-role inspectors and hidden policy reasons. Register pending work for retirement checks.

- [ ] **Step 6** Repeat the Step 2 command. Require all selected tests to pass with zero skips.

- [ ] **Step 7** `git commit -m "implement scoped work queues and room cleaning transitions"`

### Task 7: Record repairs and manage closures

**Files:** Introduce Maintenance. Create `Maintenance/Domain/{RepairTicket,Closure}.cs`, `Maintenance/Features/MaintenanceService.cs`, A-owned `Repairs` operations `ReportRepair`, `ListRepairs`, `CompleteRepair` and `Closures` operations `CloseRoom`, `ReturnRoom`. Modify `A/Features/Rooms/RoomOperations.cs`. Test `L/ClosureTests.cs`.

**Interfaces:**
- Consumes `RoomScope.VisibleAsync`, `RoomLocks.AcquireAsync` and `RoomOperations.TurnoverAsync`.
- Produces `Task<MaintenanceState[]> MaintenanceService.ReadAsync(Guid[] roomIds, CancellationToken ct)` with mode, closure, repair summary and deferred cleaning. `Task<bool> MaintenanceService.TakeDeferredCleaningAsync(Guid roomId, CancellationToken ct)` consumes the flag once.

- [ ] **Step 1** Write the failing cases in `ClosureTests`.

```csharp
// Ticket_is_independent_of_closure
Assert.Equal("InService", afterReport.Mode);
Assert.Equal("OOO", afterEstimate.Mode);
Assert.Equal(409, (int)prematureReturn.StatusCode);
// Explicit_return_creates_single_post_repair_job
Assert.True(Assert.Single(openJobs).PostMaintenance);
Assert.Equal("Dirty", returned.Cleanliness);
```

- [ ] **Step 2** Run `Invoke-LocalDotnet 'test SecureManagement.slnx --filter FullyQualifiedName~ClosureTests'`. Expect failure because no repairs or closures are persisted.

- [ ] **Step 3** Add `RepairHistory` with one open closure per room. Capture issue, equipment, urgency, notes, responsible team, reporter, timestamp and completion. Limit workers to assigned rooms. Keep ticket details restricted and register closure usage for retirement.

- [ ] **Step 4** Require vacancy, reason, OOO or OOS and estimated local return date today or later. Link a same-room ticket or create one atomically. Suspend OOO work with a reason, block assignment and cleaning and keep OOS work possible. Reject conflicting closures and implicit reopening.

- [ ] **Step 5** Require explicit permission and completed repairs for return. Supersede obsolete work and start post-maintenance turnover if vacant. Persist a deferred flag for an occupied OOS return. Verify estimates and ordinary repair completion cannot reopen rooms. Tasks 8–10 connect live reservations and occupancy.

- [ ] **Step 6** Repeat the Step 2 command. Require all selected tests to pass with zero skips.

- [ ] **Step 7** `git commit -m "support repair tickets and explicit room closures"`

### Task 8: Quote and reserve single or multiple rooms

**Files:** Introduce Guests and Reservations. Create `Guests/{Domain/Guest,Features/GuestDirectory}.cs`, `Reservations/Domain/{Reservation,Allocation,Stay,StayWindow}.cs`, `Reservations/Features/InventoryService.cs`, A-owned `Reservations` operations `QuoteRooms`, `HoldRooms`, `ConfirmRooms`, `ReleaseHold`, `GetReservation`. Test `U/StayWindowTests.cs`, `L/ReservationTests.cs`.

**Interfaces:**
- Consumes `RoomInventory.ReadAsync`, `RoomLocks.AcquireAsync`, `MaintenanceService.ReadAsync` and injected `TimeProvider`.
- Produces `Task<Availability[]> InventoryService.ReadAsync(Guid[] roomIds, DateOnly arrival, DateOnly departure, CancellationToken ct)`, `Task<Guid> GuestDirectory.SaveAsync(GuestInput input, CancellationToken ct)` and `QuoteResponse(DateOnly Arrival, DateOnly Departure, QuotedRoom[] Rooms, decimal Total, string Currency)`.

- [ ] **Step 1** Write the failing cases in `ReservationTests`.

```csharp
// Adjacent_dates_hold_expiry_and_per_room_rates
Assert.True(adjacent.Available);
Assert.Equal(7200m, twoNightsTwoRooms.Total); // 1600 + 2000 per night
Assert.False(atMinute29.Available);
Assert.True(atMinute30.Available);
// Concurrent_overlapping_groups
Assert.Equal([200, 409], competingCodes.Order().ToArray());
Assert.Empty(losingAllocations);
Assert.Empty(losingGuestRecords);
```

- [ ] **Step 2** Run `Invoke-LocalDotnet 'test SecureManagement.slnx --filter "FullyQualifiedName~ReservationTests|FullyQualifiedName~StayWindowTests"'`. Expect failure because there is no date inventory or group write.

- [ ] **Step 3** Add `GuestRecords` then `ReservationInventory` with a guest reference, booking group, priced allocation per room, status, expiry, party, source, restricted requests and stay records. Use a unique filtered open-stay index. Enforce non-overlap with a tenant/room/date-range exclusion constraint for blocking allocations via `btree_gist` provisioned in the EF migration. Keep historical intervals. Expire stale holds under lock before reallocation and filter them by time on reads. Quote without mutating data. Lock every room in a held group before changing its allocations.

- [ ] **Step 4** Quote the selected room’s earliest free night in the next 365 local dates and same-type alternatives. Enforce 1–60 nights and 1–10 distinct rooms, valid party sizes against individual effective capacity, `[arrival, departure)` dates and per-room totals. Reject OOO, incomplete or inactive rooms. Mark OOS for explicit acknowledgement. Return room versions for review.

- [ ] **Step 5** On hold, direct confirmation or conversion recheck eligibility and rates under ordered locks. Require guest name, phone, source and party. Persist guest and all allocations in one transaction. Preserve accepted rates, reject expired holds, release explicitly and reserve all rooms or none. Test adjacent stays, exact expiry, limits and rollback. Register current and future use in setup and OOO checks.

- [ ] **Step 6** Repeat the Step 2 command. Require all selected tests to pass with zero skips.

- [ ] **Step 7** `git commit -m "quote and reserve hotel inventory atomically"`

### Task 9: Manage upcoming bookings, conflicts and late VIPs

**Files:** Create A-owned `Reservations` operations `EditReservation`, `ReassignRoom`, `RequestCancellation`, `DecideCancellation`, `ListCancellationRequests`, `A/Features/Rooms/ArrivalReview.cs` and `Reservations/Domain/CancellationRequest.cs`. Modify Tasks 6–8 services and handlers. Test `L/ArrivalReviewTests.cs`.

**Interfaces:**
- Consumes `InventoryService.ReadAsync`, `CleaningJob.Require`, `RoomOperations.TurnoverAsync` and `RoomLocks.AcquireAsync`.
- Produces `Task ArrivalReview.ReconcileAsync(Guid roomId, CancellationToken ct)` and `Task<ArrivalSummary[]> InventoryService.UpcomingAsync(Guid roomId, CancellationToken ct)` ordered by arrival then ID.

- [ ] **Step 1** Write the failing cases in `ArrivalReviewTests`.

```csharp
// Move_next_VIP_to_directly_cleaned_room
Assert.Equal("PendingInspection", direct.Cleanliness);
Assert.False(direct.Ready);
Assert.False(review.CanInspect(previousCleaner));
Assert.Equal("Clean", independentlyApproved.Cleanliness);
// Cancellation_and_closure_conflict
Assert.Equal(409, (int)oooWithHold.StatusCode);
Assert.True(pending.StillAllocated);
Assert.Empty(afterApproval.ActiveAllocations);
```

- [ ] **Step 2** Run `Invoke-LocalDotnet 'test SecureManagement.slnx --filter FullyQualifiedName~ArrivalReviewTests'`. Expect failure because changing the next arrival cannot yet trigger inspection.

- [ ] **Step 3** Add `CancellationRequests` migration and front desk editing of guest, dates, party, special requests, VIP flag and reassignment. Revalidate both rooms under lock, preserve agreed rates and require OOS acknowledgement. Protect configuration reductions and OOO against active holds, future reservations and stays. Provide affected records only to authorized reception users.

- [ ] **Step 4** Allow reception to submit a reasoned cancellation request. Managers may approve, decline or directly cancel with reason. Preserve pending inventory and release on approval. Persist pending requests for the reservation drawer.

- [ ] **Step 5** Reconcile both previous and new next arrivals on all mutations including confirmation, cancellation and VIP changes. When Selective VIP applies, retain independent approval, strengthen open work or create one linked pending inspection after direct completion. Defer for occupied rooms until turnover. Test that repeated reconciliation creates no duplicate review and no guest data reaches workers.

- [ ] **Step 6** Repeat the Step 2 command. Require all selected tests to pass with zero skips.

- [ ] **Step 7** `git commit -m "reconcile arrivals and inspection on reservation changes"`

### Task 10: Check in, queue, move and check out guests

**Files:** Create `Reservations/Domain/{ArrivalWait,DepartureConfirmation}.cs`, `A/Features/Rooms/RoomState.cs` and A-owned `Stays` operations `QueueArrival`, `CheckIn`, `SetDnd`, `ChangeDeparture`, `MoveGuest`, `CheckOut`. Modify `InventoryService.cs`, `RoomOperations.cs`, `ArrivalReview.cs` and Task 7 handlers. Test `U/RoomStateTests.cs` and `L/StayTests.cs`.

**Interfaces:**
- Consumes `ArrivalReview.ReconcileAsync`, `MaintenanceService.TakeDeferredCleaningAsync`, `RoomOperations.TurnoverAsync`, `InventoryService.ReadAsync` and Task 4 receipts.
- Produces `static RoomState Evaluate(RoomProfile room, WorkState work, MaintenanceState maintenance, StaySnapshot? stay, HotelSettings settings, DateTimeOffset now)` in `RoomState`. `Task<StaySnapshot[]> InventoryService.CurrentAsync(Guid[] roomIds, CancellationToken ct)` includes stay ID, room, DND and planned and approved departure.

- [ ] **Step 1** Write the failing cases in `StayTests`.

```csharp
// Local_noon_to_next_midnight_in_Bangkok
Assert.True(at1159.DueOut);
Assert.True(at1200.Overdue);
Assert.False(afterMidnight.CurrentNightAvailable);
Assert.True(afterMidnight.UnreservedLaterNightAvailable);
Assert.True(existingArrival.Waiting);
// OOS_return_during_DND_and_lost_move_response
Assert.True(afterReturn.Dnd);
Assert.Equal((1, 1, 1), (openStays, sourceTurnovers, moveAudits));
Assert.True(Assert.Single(sourceJobs).PostMaintenance);
Assert.False(oldRoom.Dnd);
Assert.Equal(409, (int)missingSettlement.StatusCode);
```

- [ ] **Step 2** Run `Invoke-LocalDotnet 'test SecureManagement.slnx --filter "FullyQualifiedName~StayTests|FullyQualifiedName~RoomStateTests"'`. Expect failure because stay lifecycle and deadline checks are absent.

- [ ] **Step 3** Add `StayOperations` migration. Evaluate physical readiness separately from allocation, with clean, configured, active, vacant and in service required. Apply approved departure time and hotel-local midnight. Never vacate by time. Exclude the current local night on quotes for overdue rooms. Repeat the check under lock for confirmation, holds, changes and arrivals. Keep overlapping arrivals and charges unchanged. Test extension conflicts.

- [ ] **Step 4** Offer suitable alternatives or persist a wait entry with urgent preparation. Recheck arrival dates, guest verification, terms, capacity, conflicts, VIP review, vacancy and cleaning at check-in. Require fresh OOS acknowledgement even after assignment. Do not let a rejected check-in roll back a necessary review silently. Commit the review and return a typed `ReviewRequired` outcome without creating a stay. Block admission until approved.

- [ ] **Step 5** Prevent either closure while occupied. Preserve ongoing OOS warnings. Enforce stay DND on start, resume and completion even if enabled mid-job. Allow routine occupied cleaning once cleared. Test occupied clean display, OOS before and after departure and deferred turnover.

- [ ] **Step 6** Move with a reason, stable locks on both rooms, destination checks and unchanged rate and guest. End the old occupancy segment, clear its DND, transfer the allocation and create exactly one turnover. Test replay with the same request ID and audit correlation.

- [ ] **Step 7** Require balance settlement confirmation and external reference, minibar, keys and deposit checks. End the stay and release inventory atomically with DND reset, deferred cleaning consumption and turnover. Reject incomplete checks without writing. Do not accept payment instruments or issue receipts.

- [ ] **Step 8** Repeat the Step 2 command. Require all selected tests to pass with zero skips.

- [ ] **Step 9** `git commit -m "enforce arrival stay and checkout invariants"`

### Task 11: Serve the authorized board and room drawer

**Files:** Create A-owned `Rooms` operations `GetBoard`, `GetBoardRoom`, `GetBoardRevision` using the existing `Rooms/Controllers/RoomsController.cs` as dispatch entry. Create `A/Features/Rooms/{BoardReader,RoomActions}.cs`, `C/Rooms/{BoardFilter,BoardRow,RoomDrawer}.cs`. Modify `U/RouteTests.cs`. Test `L/BoardTests.cs`.

**Interfaces:**
- Consumes `RoomScope.VisibleAsync`, `RoomState.Evaluate`, `InventoryService.UpcomingAsync`, role capabilities and batched module reads.
- Produces `BoardResponse(BoardRow[] Rows, BoardCounts Counts, int Total, int Page, string Revision, string[] Capabilities)`, `BoardResponse` also carries the signed-in hotel label and permitted filter choices as init properties. `RoomDrawer` with permitted actions, version and optional restricted details, `RevisionResponse(string Revision)`. GET `api/rooms/board`, `api/rooms/{id:guid}/board`, `api/rooms/board/revision`.

- [ ] **Step 1** Write the failing cases in `BoardTests`.

```csharp
// Nine_matching_rooms_and_one_hidden_room
Assert.Equal((8, 1, 9), (page1.Rows.Length, page2.Rows.Length, readyTab.Counts.All));
Assert.Equal(2, readyTab.Total);
Assert.DoesNotContain("guest", workerJson, StringComparison.OrdinalIgnoreCase);
Assert.DoesNotContain("settlement", viewerJson, StringComparison.OrdinalIgnoreCase);
Assert.Equal(before, afterHiddenRoomChange);
Assert.NotEqual(before, afterVisibleReassignment);
```

- [ ] **Step 2** Run `Invoke-LocalDotnet 'test SecureManagement.slnx --filter "FullyQualifiedName~BoardTests|FullyQualifiedName~RouteTests"'`. Expect failure because the only available list is an unpaged directory.

- [ ] **Step 3** Put the three query message types in Rooms so its controller can reference them. Register their handlers in A. Reuse `RoomRequest` constants and typed URL builders. Scope rooms before search, counts or detail. Read a consistent committed snapshot across modules, using bounded set queries without per-room calls.

- [ ] **Step 4** Combine location, text (number, type, worker or task), queue and status. Count all, ready, occupied, waiting including rework, cleaning and pending review before status filtering. Order by building, floor, number and ID. Page the table by eight, clamp removed pages and group the complete matching tile set by location.

- [ ] **Step 5** Project flags, responsible staff, tasks, urgency, due and overdue warnings, maintenance, next review and permitted actions via the same rules as commands. Restrict assigned staff and omit forbidden properties entirely. Limit current guest, dated upcoming reservations, cancellation items, internal notes and prices by permission. Verify raw responses for all roles, including 404 and 403.

- [ ] **Step 6** Compute an opaque deterministic revision from the sorted visible IDs and versions, permitted role and assignment changes, visible configuration and applicable policy and time-dependent transitions. Reflect expiry and midnight without needing a write. Exclude inaccessible changes. Test filtered pages, unassigned work and bounded query count with a large fixture.

- [ ] **Step 7** Repeat the Step 2 command. Require all selected tests to pass with zero skips.

- [ ] **Step 8** `git commit -m "provide scoped room board details and change detection"`

### Task 12: Build the Thai menu, table, tiles and drawer

**Files:** Modify `W/{Components/Home.razor,Components/App.razor,Program.cs,wwwroot/hotel.css}`, `UI/{List.razor,Details.razor,RoomsApiClient.cs,RoomPage.cs}` and `L/BrowserTests.cs` and `W/SecureManagement.Web.csproj`. Create `UI/Board/{RoomMenu,RoomFilters,RoomTable,RoomTiles,RoomDrawerPanel}.razor`, `UI/Board/BoardState.cs` and `UI/Board/RoomDrawerPanel.razor.js`. Test `L/BoardBrowserTests.cs` and `U/WebTests.cs`.

**Interfaces:**
- Consumes `SessionTokenHandler.SendAsync`, Task 11 DTOs and the approved Thai screen.
- Produces `Task<BoardResponse> RoomsApiClient.BoardAsync(BoardFilter filter, CancellationToken ct)`, `Task<RoomDrawer> RoomsApiClient.DrawerAsync(Guid id, CancellationToken ct)` and `Task BoardState.ReloadAsync(CancellationToken ct)` scoped to the board component.

- [ ] **Step 1** Write the failing cases in `BoardBrowserTests`.

```csharp
// Table_tiles_and_keyboard_return
await Expect(page.GetByRole(AriaRole.Heading, new() { Name = "แผนผังสถานะห้อง" })).ToBeVisibleAsync();
await Expect(page.Locator("tbody tr")).ToHaveCountAsync(8);
await Expect(page.GetByRole(AriaRole.Dialog)).ToHaveCountAsync(0); // after Escape
await Expect(opener).ToBeFocusedAsync();
Assert.Equal(scrollBefore, scrollAfter);
```

- [ ] **Step 2** Run `Invoke-LocalDotnet 'test SecureManagement.slnx --filter "FullyQualifiedName~BoardBrowserTests|FullyQualifiedName~BrowserTests|FullyQualifiedName~WebTests"'`. Expect failure because the signed-in home renders an English directory.

- [ ] **Step 3** Serve the shared tokens through Web static assets and scope Thai typography, blue active sidebar, grey canvas and white panels to the authenticated shell. Keep the fixed hotel name, authenticator and sign-out. Show only working, permitted entries. Use the assigned queue by default for workers.

- [ ] **Step 4** Implement combined search, Apply, Reset, page reset, counts, tabs, previous, next, numbered pages, empty state, table columns and grouped tiles. Pair accessible icons and Thai text with status colors. Distinguish สะอาด with มีผู้พัก from พร้อมเข้า. Test nine rooms, combined filters and reset.

- [ ] **Step 5** Open the drawer from row, tile, keyboard control and `/rooms/{Id:guid}`. Save layout, search, page, scroll and opener in component state. Implement focus containment, Escape, ×, discard confirmation and focus restoration. Support stacked filters, collapsible menu and full-width drawer at 390px. Render permitted status and task data immediately.

- [ ] **Step 6** Update existing browser and Web assertions for Thai authenticated content and pagination. Keep signed-out login, MFA, `/rooms/new`, isolation, logout, cross-tab invalidation and absence of browser bearer headers under test.

- [ ] **Step 7** Repeat the Step 2 command. Require all selected tests to pass with zero skips.

- [ ] **Step 8** `git commit -m "replace the directory with the accessible Thai room board"`

### Task 13: Configure rooms from the board

**Files:** Modify `UI/Create.razor`, `UI/Board/{RoomMenu,RoomDrawerPanel}.razor`, `W/Program.cs`, `A/Program.cs`. Create `UI/Setup/{Buildings,RoomTypes,Amenities,Rooms,RoomEditor,InspectionPolicy}.razor`, `UI/Setup/SetupClient.cs`, `UI/Board/CommandForm.cs`, `A/DevelopmentRoomSeed.cs`. Test `L/SetupBrowserTests.cs`.

**Interfaces:**
- Consumes Tasks 3–5 setup and policy contracts and `BoardState.ReloadAsync`.
- Produces `Task<MutationResult> CommandForm.SubmitAsync(Func<WriteStamp,CancellationToken,Task<MutationResult>> send, CancellationToken ct)` binds a stable stamp per submission. `Task<GetSetupResponse> SetupClient.GetAsync(CancellationToken ct)` and typed writes for each setup operation.

- [ ] **Step 1** Write the failing cases in `SetupBrowserTests`.

```csharp
// Finish_legacy_setup_and_restore_defaults
await Expect(page.GetByText("001A", new() { Exact = true }).First).ToBeVisibleAsync();
await Expect(rate).ToHaveValueAsync("1800");
await Expect(saveSelectiveWithoutRules).ToBeDisabledAsync();
await Expect(viewer.GetByText("ตั้งค่าห้องพัก")).ToHaveCountAsync(0);
```

- [ ] **Step 2** Run `Invoke-LocalDotnet 'test SecureManagement.slnx --filter FullyQualifiedName~SetupBrowserTests'`. Expect failure because settings and policy controls are missing.

- [ ] **Step 3** Wire manager-only อาคารและชั้น, ประเภทห้องพัก, จัดการห้องพัก, สิ่งอำนวยความสะดวก and นโยบายตรวจห้อง to typed clients. Support ordering, edits, constraint explanations and removal of unused configuration. Show inspection conditions and Strict default.

- [ ] **Step 4** Share the full room editor between quick-add, setup and incomplete-room drawer. Include defaults, override reset, reciprocal connections, flags, notes, retirement and conflict messages. Add an opt-in Development layout for empty hotels only. Verify rerunning initialization leaves existing records intact.

- [ ] **Step 5** Implement pending, success, validation, denied, retry and conflict handling. Disable duplicate submissions, preserve request ID for uncertain retries and require explicit review with a new version after 409. Reload the board on success. Exercise both legacy completion and creating a configured room.

- [ ] **Step 6** Repeat the Step 2 command. Require all selected tests to pass with zero skips.

- [ ] **Step 7** `git commit -m "connect room setup and inspection settings to the board"`

### Task 14: Connect housekeeping and maintenance actions

**Files:** Create `UI/Work/{WorkQueue,Assignment,Inspection,RepairTicket,Closure}.razor` and `UI/Work/WorkClient.cs`. Modify `UI/Board/{RoomMenu,RoomDrawerPanel}.razor`, `W/Program.cs`. Test `L/WorkBrowserTests.cs`.

**Interfaces:**
- Consumes Tasks 6–7 endpoints and `CommandForm.SubmitAsync`.
- Produces `Task<GetWorkQueueResponse> WorkClient.QueueAsync(GetWorkQueueRequest request, CancellationToken ct)` and typed methods matching each housekeeping, repair and closure request, returning `Task<MutationResult>` on writes.

- [ ] **Step 1** Write the failing cases in `WorkBrowserTests`.

```csharp
// Phone_worker_and_second_inspector
await Expect(worker.GetByText("งานของฉัน").First).ToBeVisibleAsync();
await Expect(startDuringDnd).ToBeDisabledAsync();
await Expect(worker.GetByText("ตรวจรอยเปื้อน")).ToBeVisibleAsync();
await Expect(inspector.GetByText("ผ่านการตรวจ")).ToBeVisibleAsync();
await Expect(worker.GetByText(guestName)).ToHaveCountAsync(0);
```

- [ ] **Step 2** Run `Invoke-LocalDotnet 'test SecureManagement.slnx --filter FullyQualifiedName~WorkBrowserTests'`. Expect failure because the drawer has no work forms.

- [ ] **Step 3** Wire จัดงานแม่บ้าน, งานของฉัน and ตรวจรับห้อง to shared filters and queues. Add ส่งทำห้อง, มอบหมายแม่บ้าน, worker choices, reassignment confirmation, urgency, task description, submitted counts and next legal action.

- [ ] **Step 4** Implement เริ่มทำ, ส่งตรวจ, เสร็จสิ้น, ผ่านการตรวจ and ส่งกลับแก้ with a visible defect reason. Verify all three policies with distinct staff sessions, including blocked self-review and DND changes during cleaning.

- [ ] **Step 5** Build room-prefilled แจ้งซ่อม, ticket detail and completion, ปิดห้อง and คืนห้อง. Include estimate, ticket link, conflict display, deferred post-repair work and next inspection. Check both closure types, authorized conflict detail and restricted mobile reporting.

- [ ] **Step 6** Repeat the Step 2 command. Require all selected tests to pass with zero skips.

- [ ] **Step 7** `git commit -m "wire housekeeping and maintenance actions into Thai queues"`

### Task 15: Connect the guest journey to the drawer

**Files:** Create `UI/FrontDesk/{Booking,QuoteReview,ReservationDetails,Cancellations,Arrival,Stay,Departure}.razor`, `UI/FrontDesk/FrontDeskClient.cs`. Modify `UI/Board/RoomDrawerPanel.razor`, `W/Program.cs`. Test `L/FrontDeskBrowserTests.cs`.

**Interfaces:**
- Consumes Tasks 8–10 operations, `CommandForm.SubmitAsync` and `BoardState.ReloadAsync`.
- Produces `Task<QuoteResponse> FrontDeskClient.QuoteAsync(QuoteRoomsRequest request, CancellationToken ct)` and `Task<GetReservationResponse> FrontDeskClient.GetAsync(Guid id, CancellationToken ct)` plus typed reservation and stay writes.

- [ ] **Step 1** Write the failing cases in `FrontDeskBrowserTests`.

```csharp
// Hold_to_departure_and_return_to_same_board
await Expect(review.GetByText("7,200.00")).ToBeVisibleAsync();
await Expect(checkoutWithoutReference).ToBeDisabledAsync();
await Expect(roomAfterDeparture.GetByText("รอทำความสะอาด")).ToBeVisibleAsync();
await Expect(numberFilter).ToHaveValueAsync("001A");
```

- [ ] **Step 2** Run `Invoke-LocalDotnet 'test SecureManagement.slnx --filter FullyQualifiedName~FrontDeskBrowserTests'`. Expect failure because there is no booking or stay editor.

- [ ] **Step 3** Offer จองห้องนี้ for eligible rooms. Prefill the room and first available date. Capture all booking fields, show per-room nights, price, totals, expiry and OOS acknowledgement. Requote edited selections. Require review before holding or confirming.

- [ ] **Step 4** Show authorized current and upcoming details by date. Connect edits, confirmation, release, reassignment, cancellation requests and manager decisions. Link unavailable arrivals to alternatives or urgent waiting. Show conflict and overdue warnings without automatic changes.

- [ ] **Step 5** Collect verification, stay terms and fresh OOS acceptance at arrival. Support DND, late departure and reasoned moves. Require departure checks and the external settlement reference, with clear Thai copy explaining cashier confirmation. Verify source turnover, preserved filters, forbidden roles and no guest information in navigation URLs.

- [ ] **Step 6** Repeat the Step 2 command. Require all selected tests to pass with zero skips.

- [ ] **Step 7** `git commit -m "complete front desk workflows from the room drawer"`

### Task 16: Refresh safely across sessions and verify the release

**Files:** Create `UI/Board/{BoardRefresh.cs,BoardVisibility.js}` and `L/BoardRefreshTests.cs`. Modify `UI/{List.razor,RoomsApiClient.cs,Board/BoardState.cs}`, `L/TenantIsolationTests.cs` and `README.md`.

**Interfaces:**
- Consumes `RevisionResponse`, `BoardState.ReloadAsync`, `SessionTokenHandler.SendAsync` and the existing Playwright login flow.
- Produces `Task<RevisionResponse> RoomsApiClient.RevisionAsync(CancellationToken ct)` and `Task BoardRefresh.RunAsync(CancellationToken ct)` disposed with the interactive component.

- [ ] **Step 1** Write the failing cases in `BoardRefreshTests`.

```csharp
// Two_sessions_and_revocation
Assert.Equal(TimeSpan.FromSeconds(5), pollingPeriod);
Assert.Equal(0, hiddenTabPolls);
await Expect(deskStatus).ToHaveTextAsync("พร้อมเข้า", new() { Timeout = 7500 });
await Expect(editNote).ToHaveValueAsync("คงข้อความนี้");
await Expect(staleSave).ToBeDisabledAsync();
await Expect(revokedWorker.GetByText("001A")).ToHaveCountAsync(0);
```

- [ ] **Step 2** Run `Invoke-LocalDotnet 'test SecureManagement.slnx --filter "FullyQualifiedName~BoardRefreshTests|FullyQualifiedName~TenantIsolationTests"'`. Expect failure because no revision loop runs.

- [ ] **Step 3** Poll only on visible interactive boards with a cancellable five-second timer. Avoid overlapping calls. Refresh on visibility return and after a local mutation. Ignore obsolete responses, keep filters, scroll and drafts and mark stale forms until explicitly reconciled. Retain the previous version for any unsaved draft.

- [ ] **Step 4** Recheck scope for an open drawer on revision change. Clear protected state on lost access or expired session, including drafts and action controls. Verify former workers lose search, counts, detail and old links after reassignment. Exercise sign-out from another tab, safe retry on network interruption and disposal.

- [ ] **Step 5** Exercise all operational schemas using the runtime role. Assert foreign-tenant writes and cross-hotel references fail, restricted counts omit hidden records, rollback leaves no orphan writes, audit records are append-only and no guest contact, token, special request or settlement reference appears in logs or audit.

- [ ] **Step 6** Compare Thai table, tiles, filters, menus, drawers, forms and keyboard behavior with page 04.01 at desktop and 390px. Cover all six roles, both hotels and the seven [acceptance checks](../specs/2026-12-22-room-management-design.md#acceptance-checks). Update README with upgrade order, local fixtures, launch and verification steps, cashier boundary and remaining production limitations.

- [ ] **Step 7** Run `dotnet build SecureManagement.slnx`, `dotnet test tests/SecureManagement.Tests` and `./scripts/Test-Local.ps1` with fresh test hosts. Require successful build and all suites passing with zero skipped live tests. Repeat initialization on populated test data and confirm stable IDs, staff, configuration and migration history. Record actual outcomes and any unavailable infrastructure.

- [ ] **Step 8** Repeat the Step 2 command. Require all selected tests to pass with zero skips.

- [ ] **Step 9** `git commit -m "refresh scoped room state and verify cross-session behavior"`

# BS-15 · Simulated provider — Implementation Plan

> **For agentic workers**  
> Follow the [shared implementation plan](../2026-12-23-booking-sync.md) and its review rules if implementation is later authorized. All steps below are pending.

**Goal**  
Let the team exercise realistic direct-provider behavior without any live hotel connection.

**Architecture**  
The fake provider presents the same property, mapping, booking retrieval and availability delivery boundaries used by BookingSync. Keep a separate simulated source of truth so reconciliation can find missed events.

**Technology**  
The .NET BookingSync host, controller APIs, RabbitMQ and PostgreSQL.

**Specification**  
[Checklist item](../../../booking-sync-tasks.md#bs-15) · [Simulation controls](../../../ui/Stayline-Booking-Sync.html#BS-15) · [Plan index](../2026-12-23-booking-sync.md)

## Scope and dependencies

Use fictional property grants, mappings and reservations. Cover creation, modification, cancellation, authorization failures, duplicates, outages and overbooking. Prevent any production access, external requests or real credentials. Use RabbitMQ locally alongside PostgreSQL in the future development setup.

**Checklist dependencies**  
[BS-14 · Service boundary](bs-14-booking-sync-service.md)

**Additional integration checks**  
[BS-02 · Provider cards](bs-02-provider-cards.md). Use a fixture for isolated design checks until these capabilities are ready.

## Where the work belongs

[Api / DevelopmentController.cs](../../../../src/SecureManagement.Api/DevelopmentController.cs) · [Api / DevelopmentDatabase.cs](../../../../src/SecureManagement.Api/DevelopmentDatabase.cs) · [Api / DevelopmentRoomSeed.cs](../../../../src/SecureManagement.Api/DevelopmentRoomSeed.cs) · [Tests / DevelopmentStartupTests.cs](../../../../tests/SecureManagement.Tests/DevelopmentStartupTests.cs) · [IntegrationTests / RoomBoardLiveTests.cs](../../../../tests/SecureManagement.IntegrationTests/RoomBoardLiveTests.cs)

Add a simulated provider adapter and scenario fixtures under BookingSync, a development-only scenario controller and a clearly labeled Web simulator panel. Add startup exclusion and adapter contract tests.

**Proposed work locations**

- BookingSync · Providers / Simulated / SimulatedProvider.cs
- Web · Features / BookingChannels / SimulateBooking.razor
- Unit and component tests · ProviderSimulationTests.cs

## Implementation steps

- [ ] **1. Establish the failing scenario.** Prepare a fictional Bangkok property with three room types and a second property with similar names in Phuket. Use one incomplete room description so the owner must decide a match. Verify identifiers cannot cross the two grants.

- [ ] **2. Confirm the baseline.** Run the scenario in ProviderSimulationTests.cs before adding the behavior. Record the first missing outcome and distinguish it from a failed test environment.

- [ ] **3. Prepare isolated sample properties.** Define deterministic sample catalogs, grant outcomes, provider reservation IDs, revisions and branch-local dates. Keep test-only data in an isolated store. Use a controllable clock so replaying a scenario produces the same transitions.

- [ ] **4. Define event scenarios.** Offer new booking, change, cancellation, duplicate, older revision, missing event, unavailable provider, rejected authorization and oversell scenarios. Include a receipt that can be lost after the simulated provider has already accepted an update.

- [ ] **5. Use the operational path.** Feed scenarios through normal authenticated ingestion and delivery paths. Keep a provider-side log of last accepted availability and acknowledgements. Scope reset to the selected test fixture and require confirmation before clearing its history.

- [ ] **6. Restrict simulator access.** Gate the panel, endpoints and adapter on explicit development or test configuration. Reject real credentials and real destination addresses. Keep fixtures independent of the normal hotel database and out of live registration.

- [ ] **7. Verify behavior and recovery.** Run the same two-night scenario twice after resetting only the test property. Verify identical provider revisions and inventory. Disable simulation and verify the controls, endpoint and outbound calls are unavailable.

- [ ] **8. Review the change.** Rerun the initial scenario and related regression tests. Record the results alongside BS-15, check the diff for unrelated changes and commit this task separately once reviewed.

## Completion evidence and handoff

Supply repeatable fixtures for the wizard, recovery and acceptance tests. Keep all six logos illustrative. A successful simulation does not establish live provider support.

---

Previous in build order · [BS-13 · Safety buffer](bs-13-safety-buffer.md)  
Next in build order · [BS-06 · Property verification](bs-06-property-verification.md)

# BS-21 · Acceptance checks — Implementation Plan

> **For agentic workers**  
> Follow the [shared implementation plan](../2026-12-23-booking-sync.md) and its review rules if implementation is later authorized. All steps below are pending.

**Goal**  
Verify the complete simulated release from owner authorization through front-desk recovery.

**Architecture**  
Use isolated PostgreSQL and RabbitMQ test resources with the real API, BFF, BookingSync and a deterministic fake provider. Verify outcomes in the browser, database, broker and provider log.

**Technology**  
Playwright, .NET test projects, PostgreSQL and RabbitMQ in isolated test environments.

**Specification**  
[Checklist item](../../../booking-sync-tasks.md#bs-21) · [Acceptance scenarios](../../../ui/Stayline-Booking-Sync.html#BS-21) · [Plan index](../2026-12-23-booking-sync.md)

## Scope and dependencies

Exercise cross-branch isolation, mobile and keyboard navigation, failed grants, wizard cancellation, recovery, duplicate and out-of-order messages, a concurrent last-room walk-in, persistent alerts and disconnect with pending work. Measure provider receipt to visible alert and outbound confirmation separately.

**Checklist dependencies**  
[BS-04 · Disconnect safely](bs-04-disconnect.md) · [BS-10 · Test and activate](bs-10-activation.md) · [BS-20 · Overbooking cases](bs-20-overbooking.md)

## Where the work belongs

[IntegrationTests / BrowserTests.cs](../../../../tests/SecureManagement.IntegrationTests/BrowserTests.cs) · [IntegrationTests / RoomBoardLiveTests.cs](../../../../tests/SecureManagement.IntegrationTests/RoomBoardLiveTests.cs) · [IntegrationTests / TenantIsolationTests.cs](../../../../tests/SecureManagement.IntegrationTests/TenantIsolationTests.cs) · [IntegrationTests / HotelTransactionLiveTests.cs](../../../../tests/SecureManagement.IntegrationTests/HotelTransactionLiveTests.cs) · [Tests / ArchitectureTests.cs](../../../../tests/SecureManagement.Tests/ArchitectureTests.cs) · [Tests / GuardCatalogueTests.cs](../../../../tests/SecureManagement.Tests/GuardCatalogueTests.cs)

Add booking sync acceptance scenarios to the existing test projects, extend the local test launcher and record the acceptance evidence in a test report. Keep fixtures separate from hotel data.

**Proposed work locations**

- Integration tests · BookingSyncBrowserTests.cs
- Integration tests · BookingSyncRecoveryTests.cs
- Integration tests · BookingSyncAcceptanceTests.cs

## Implementation steps

- [ ] **1. Establish the failing scenario.** First verify the active API points to the designated hotel_test database, the broker namespace is disposable and the provider destination is simulated. Abort before seeding if any target is ambiguous. Rehearse the refusal with an intentionally mismatched test configuration.

- [ ] **2. Confirm the baseline.** Run the scenario in BookingSyncAcceptanceTests.cs before adding the behavior. Record the first missing outcome and distinguish it from a failed test environment.

- [ ] **3. Check migration safety.** Run migration checks against an empty database and a populated copy containing fictional allocations, expired holds and stays. Compare counts, overlap protection and branch visibility. Confirm a second startup creates no duplicate seeds or bookings.

- [ ] **4. Verify owner workflows.** Walk through the six cards, pending approval, wrong property, manual correction, cancelled creation, saved Orchid Suite, rate mapping, test, activation and disconnect. Verify the old mapping survives failed edits. Check keyboard focus, mobile widths, Thai text and alert recovery.

- [ ] **5. Exercise failure and concurrency.** Run parallel last-room attempts from walk-in and imported booking sessions. Introduce duplicate, stale and missed events, a worker restart, broker outage, delayed acknowledgement and a disconnect with work queued. Compare each nightly balance and audit trail with the expected timeline.

- [ ] **6. Measure delivery and recovery.** Measure receipt to commit, commit to visible alert and commit to provider acknowledgement separately. Record normal, peak and recovery observations, including the oldest outstanding message. Exclude upstream delivery delays from the internal measurements and report them separately when known.

- [ ] **7. Verify behavior and recovery.** Review authorization denials, service identity isolation, duplicate effects, leaked guest data, lost confirmations and unreconciled inventory. Record failures with correlation references only. Rerun failed cases after repair and verify existing room and identity tests still pass.

- [ ] **8. Review the change.** Rerun the initial scenario and related regression tests. Record the results alongside BS-21, check the diff for unrelated changes and commit this task separately once reviewed.

## Completion evidence and handoff

Deliver the environment description, pass and failure counts, skipped checks, observed latency and unresolved risks. A simulated pass is evidence for the simulator release only.

---

Previous in build order · [BS-10 · Test and activate](bs-10-activation.md)  
Next in build order · [BS-22 · Live access gate](bs-22-live-readiness.md)

# BS-11 · Nightly inventory — Implementation Plan

> **For agentic workers**  
> Follow the [shared implementation plan](../2026-12-23-booking-sync.md) and its review rules if implementation is later authorized. All steps below are pending.

**Goal**  
Count saleable rooms for each night and prevent two sales from taking the same last unit.

**Architecture**  
Introduce a room type reservation commitment that can exist before a room number. Keep physical allocations as assignments against that commitment and use a common inventory transaction for both sales paths.

**Technology**  
C#, EF Core, PostgreSQL and the existing room and reservation modules.

**Specification**  
[Checklist item](../../../booking-sync-tasks.md#bs-11) · [Nightly availability](../../../ui/Stayline-Booking-Sync.html#BS-11) · [Plan index](../2026-12-23-booking-sync.md)

## Scope and dependencies

Count every night from arrival up to checkout. Include active holds, existing assigned and unassigned reservations, and unavailable rooms exactly once. Validate the entire stay, including assignment feasibility. Allocate all requested units atomically. Use EF Core code-first migrations with a check against existing allocations.

**Checklist dependencies**  
[BS-01 · Branch access](bs-01-branch-access.md)

## Where the work belongs

[Reservations / Allocation.cs](../../../../src/Modules/SecureManagement.Reservations/Domain/Allocation.cs) · [Reservations / Stay.cs](../../../../src/Modules/SecureManagement.Reservations/Domain/Stay.cs) · [Reservations / ReservationsDbContext.cs](../../../../src/Modules/SecureManagement.Reservations/Persistence/ReservationsDbContext.cs) · [Api / HotelData.cs](../../../../src/SecureManagement.Api/Features/Rooms/HotelData.cs) · [Api / RoomWriter.cs](../../../../src/SecureManagement.Api/Features/Rooms/RoomWriter.cs) · [Infrastructure / TenantTransaction.cs](../../../../src/SecureManagement.Infrastructure/Tenancy/TenantTransaction.cs)

Add reservation commitments, type-night concurrency records and a nightly availability service in Reservations. Update the API inventory readers and their callers. Add code-first migrations, backfill checks and concurrent PostgreSQL tests.

**Proposed work locations**

- Reservations · Domain / ReservationCommitment.cs
- Reservations · Features / Inventory / NightlyInventory.cs
- Integration tests · NightlyInventoryTests.cs

## Implementation steps

- [ ] **1. Establish the failing scenario.** Create a two-night booking from 24 to 26 December. Verify the 24th and 25th lose two rooms each, the 26th stays unchanged and a second attempt to sell the last unit cannot commit.

- [ ] **2. Confirm the baseline.** Run the scenario in NightlyInventoryTests.cs before adding the behavior. Record the first missing outcome and distinguish it from a failed test environment.

- [ ] **3. Model each reserved unit.** Model one commitment per booked unit with branch, type, stay dates, group, state and optional assignment. Link existing allocations through a staged migration. Record ambiguous historic types for review instead of guessing from a room that has since changed type.

- [ ] **4. Reconcile existing bookings.** Compare old and new counts per branch, room type, date and status before switching reads. Preserve the physical overlap rule. Change room-only queries so unassigned commitments are visible without inventing room numbers. Stop cutover for unresolved discrepancies. During a staged rollout, keep the legacy path authoritative until the comparison passes. If new unassigned bookings already exist, suspend writes and reconcile them before any rollback to the old model.

- [ ] **5. Calculate every night.** Use branch-local business dates and an exclusive checkout date. Exclude rooms that are unavailable, respect maintenance and stay restrictions, expire holds consistently, and count an assigned reservation and its linked stay once. Include direct reservations and unassigned demand.

- [ ] **6. Coordinate concurrent writers.** Lock or version every affected type and night in stable order, including both ranges on amendments. Competing writers must update the same concurrency record. Re-evaluate the full stay against a fresh transaction on conflict, including physical room continuity and capacity.

- [ ] **7. Verify behavior and recovery.** Test adjacent stays, partial closures, holds expiring during a wait, different free rooms on different nights and rollback during a group booking. Reconcile test data before and after migration and verify isolation between identical room numbers at different branches.

- [ ] **8. Review the change.** Rerun the initial scenario and related regression tests. Record the results alongside BS-11, check the diff for unrelated changes and commit this task separately once reviewed.

## Completion evidence and handoff

Expose remaining units and a version per night to quoting, assignment and publication. Keep raw availability separate from buffers and external stop-sale decisions.

---

Previous in build order · [BS-02 · Provider cards](bs-02-provider-cards.md)  
Next in build order · [BS-14 · Service boundary](bs-14-booking-sync-service.md)

# BS-13 · Safety buffer — Implementation Plan

> **For agentic workers**  
> Follow the [shared implementation plan](../2026-12-23-booking-sync.md) and its review rules if implementation is later authorized. All steps below are pending.

**Goal**  
Allow owners to protect a configurable amount of each branch’s room stock for local sales.

**Architecture**  
Keep one buffer policy per branch and room type. Apply it once to the remaining type inventory before sending a shared online count to every supported channel.

**Technology**  
C#, EF Core, PostgreSQL and the existing room and reservation modules.

**Specification**  
[Checklist item](../../../booking-sync-tasks.md#bs-13) · [Inventory settings](../../../ui/Stayline-Booking-Sync.html#BS-13) · [Plan index](../2026-12-23-booking-sync.md)

## Scope and dependencies

Accept nonnegative whole numbers including zero. Calculate online availability as max(0, remaining sellable rooms minus buffer) once per night across the shared pool. Preserve front-desk access to reserved stock. Preview the result, record changes and refresh affected channels.

**Checklist dependencies**  
[BS-11 · Nightly inventory](bs-11-nightly-inventory.md)

## Where the work belongs

[Rooms / Inventory.cs](../../../../src/Modules/SecureManagement.Rooms/Domain/Inventory.cs) · [Rooms / RoomsDbContext.cs](../../../../src/Modules/SecureManagement.Rooms/Persistence/RoomsDbContext.cs) · [Api / SetupService.cs](../../../../src/SecureManagement.Api/Features/Rooms/SetupService.cs) · [Api / RoomOperations.cs](../../../../src/SecureManagement.Api/Features/Rooms/RoomOperations.cs) · [Web / SetupPanel.razor](../../../../src/SecureManagement.Web/Features/Rooms/SetupPanel.razor)

Add the buffer policy and migration in Rooms, a projected availability query and an audited update feature. Add the Web inventory settings table and policy tests.

**Proposed work locations**

- Web · Features / BookingChannels / InventorySettings.razor
- Rooms · Domain / SafetyBuffer.cs
- Unit and component tests · SafetyBufferTests.cs

## Implementation steps

- [ ] **1. Establish the failing scenario.** Start Bangkok with ten Deluxe King rooms available and a buffer of two. Verify every connected channel receives eight and a local walk-in can still use buffered stock. Phuket should retain its independent policy.

- [ ] **2. Confirm the baseline.** Run the scenario in SafetyBufferTests.cs before adding the behavior. Record the first missing outcome and distinguish it from a failed test environment.

- [ ] **3. Define branch policy.** Store a branch-bound room type, nonnegative whole-room value, version and audit information. Use zero for migrated room types without an existing decision. Reject fractions, negative values and references to another branch.

- [ ] **4. Preview the online count.** Show remaining rooms, editable buffer and projected online rooms for a selected night. Preview edits immediately. A buffer greater than remaining inventory yields zero online rooms without cancelling reservations. Explain this outcome before saving.

- [ ] **5. Save and schedule updates.** Recheck permissions, active room type and policy version on save. Record the change and schedule recalculation for the affected sale window in the same transaction. Coalesce updates for identical counts.

- [ ] **6. Respect unresolved conflicts.** Give a conflict stop-sale priority over the normal buffer. A policy change must never reopen a blocked night. Use the current inventory version when the owner returns after a concurrent sale.

- [ ] **7. Verify behavior and recovery.** Test zero, exact remaining quantity, a larger buffer, two providers, an inactive type, a closed room and two owners saving different versions. Compare the preview with delivered values after a concurrent walk-in.

- [ ] **8. Review the change.** Rerun the initial scenario and related regression tests. Record the results alongside BS-13, check the diff for unrelated changes and commit this task separately once reviewed.

## Completion evidence and handoff

Return the accepted policy and recalculated projection. If delivery is pending, distinguish a saved setting from an acknowledged update.

---

Previous in build order · [BS-12 · Room assignment](bs-12-room-assignment.md)  
Next in build order · [BS-15 · Simulated provider](bs-15-simulator.md)

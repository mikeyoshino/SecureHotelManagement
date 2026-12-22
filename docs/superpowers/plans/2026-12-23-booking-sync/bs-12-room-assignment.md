# BS-12 · Room assignment — Implementation Plan

> **For agentic workers**  
> Follow the [shared implementation plan](../2026-12-23-booking-sync.md) and its review rules if implementation is later authorized. All steps below are pending.

**Goal**  
Let advance bookings reserve a room type while the front desk can still assign a specific room at arrival.

**Architecture**  
Preserve the existing walk-in, physical room and check-in safeguards. Add an assignment queue for confirmed units without room numbers and reuse the same nightly availability decision.

**Technology**  
C#, EF Core, PostgreSQL and the existing room and reservation modules.

**Specification**  
[Checklist item](../../../booking-sync-tasks.md#bs-12) · [Assign rooms](../../../ui/Stayline-Booking-Sync.html#BS-12) · [Plan index](../2026-12-23-booking-sync.md)

## Scope and dependencies

An imported booking reserves a type without a room number. A walk-in can receive a physical room immediately. Both paths recheck the same inventory transactionally. Assignment or reassignment must not consume a second unit. Keep physical room overlap protections.

**Checklist dependencies**  
[BS-11 · Nightly inventory](bs-11-nightly-inventory.md)

## Where the work belongs

[Api / FrontDesk.cs](../../../../src/SecureManagement.Api/Features/Rooms/FrontDesk.cs) · [Api / FrontDesk.Stays.cs](../../../../src/SecureManagement.Api/Features/Rooms/FrontDesk.Stays.cs) · [Api / BoardReader.cs](../../../../src/SecureManagement.Api/Features/Rooms/BoardReader.cs) · [Api / ReservationsController.cs](../../../../src/SecureManagement.Api/Controllers/ReservationsController.cs) · [Web / FrontDeskPanel.razor](../../../../src/SecureManagement.Web/Features/Rooms/FrontDeskPanel.razor) · [Web / RoomShell.razor](../../../../src/SecureManagement.Web/Features/Rooms/RoomShell.razor)

Add query and assignment features in Reservations, a Web unassigned arrivals list and an assignment dialog. Extend reservation flow, stay-window and room concurrency tests.

**Proposed work locations**

- Web · Features / Reservations / UnassignedArrivals.razor
- API · Features / Reservations / AssignRoom / AssignRoomHandler.cs
- Integration tests · RoomAssignmentTests.cs

## Implementation steps

- [ ] **1. Establish the failing scenario.** Reserve two Deluxe King units without numbers. Assign rooms 301 and 302 and confirm availability remains eight after it already fell from ten to eight.

- [ ] **2. Confirm the baseline.** Run the scenario in RoomAssignmentTests.cs before adding the behavior. Record the first missing outcome and distinguish it from a failed test environment.

- [ ] **3. Separate advance sales from walk-ins.** Separate type selection from optional room choice for advance bookings. Preserve requested quantity, party and group references. For a walk-in, create the commitment and physical assignment together or roll both back.

- [ ] **4. Offer eligible rooms.** Show arrival, departure, quantity, assigned count and current branch in a staff-only list. Offer rooms that meet type, capacity and the entire stay window. Display closures and existing warnings using the current room setup and front-desk rules.

- [ ] **5. Commit the assignment.** At assignment, recheck the unassigned unit, booking revision, room version and remaining commitments. Link the unit to the physical allocation. Require a valid room before check-in. Reassignment must release the previous room only after the destination passes.

- [ ] **6. Refresh affected operations.** Preserve eligibility and room readiness checks when moving guests, extending stays or checking out. Refresh both the unassigned list and affected board rows after commit. Deny silent room-type upgrades.

- [ ] **7. Verify behavior and recovery.** Exercise two clerks assigning the same unit, an occupied destination, a late departure, checkout next to another arrival and a walk-in competing with an import. Check that no unit is duplicated or hidden.

- [ ] **8. Review the change.** Rerun the initial scenario and related regression tests. Record the results alongside BS-12, check the diff for unrelated changes and commit this task separately once reviewed.

## Completion evidence and handoff

Return the updated assignment and room versions. On stale selection show the remaining valid options, retain the reservation and require staff to choose again.

---

Previous in build order · [BS-05 · Provider instructions](bs-05-owner-instructions.md)  
Next in build order · [BS-13 · Safety buffer](bs-13-safety-buffer.md)

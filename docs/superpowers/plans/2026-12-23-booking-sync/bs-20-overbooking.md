# BS-20 · Overbooking cases — Implementation Plan

> **For agentic workers**  
> Follow the [shared implementation plan](../2026-12-23-booking-sync.md) and its review rules if implementation is later authorized. All steps below are pending.

**Goal**  
Retain every confirmed external booking when inventory is insufficient and give authorized staff a safe resolution workflow.

**Architecture**  
Track the unresolved provider obligation separately from any successful local allocation. Apply a stop-sale to the affected room type and nights until the remaining obligations can be fulfilled.

**Technology**  
Reservation and notification modules, controller APIs, PostgreSQL and Blazor.

**Specification**  
[Checklist item](../../../booking-sync-tasks.md#bs-20) · [Conflict review](../../../ui/Stayline-Booking-Sync.html#BS-20) · [Plan index](../2026-12-23-booking-sync.md)

## Scope and dependencies

For insufficient stock, store the external confirmation without double-allocating a room. Stop affected online sales for the conflicting nights. Alert authorized staff and show the requested quantity, shortfall and alternatives. Record the resolution, recheck availability and resume only when safe. Never silently upgrade or cancel.

**Checklist dependencies**  
[BS-17 · Reservation changes](bs-17-reservation-changes.md) · [BS-18 · Outbound availability](bs-18-availability.md) · [BS-19 · Persistent notifications](bs-19-notifications.md)

## Where the work belongs

[Reservations / Allocation.cs](../../../../src/Modules/SecureManagement.Reservations/Domain/Allocation.cs) · [Api / FrontDesk.cs](../../../../src/SecureManagement.Api/Features/Rooms/FrontDesk.cs) · [Api / RoomOperations.cs](../../../../src/SecureManagement.Api/Features/Rooms/RoomOperations.cs) · [Web / FrontDeskPanel.razor](../../../../src/SecureManagement.Web/Features/Rooms/FrontDeskPanel.razor) · [Web / AppModal.razor](../../../../src/SecureManagement.Web/Components/AppModal.razor)

Add conflict cases and resolution history in Reservations. Add case list, alternatives and resolution actions in the API, and a Web case panel. Use the notification and outbound availability features. Add conflict race tests.

**Proposed work locations**

- Reservations · Domain / OverbookingCase.cs
- Web · Features / Reservations / ConflictReview.razor
- Integration tests · OverbookingCaseTests.cs

## Implementation steps

- [ ] **1. Establish the failing scenario.** Simulate AG-983452 requesting two Orchid Suite rooms when one is free. Expect a retained confirmation, one open case, a shortfall of one and zero published rooms on that night. No physical room may be allocated twice.

- [ ] **2. Confirm the baseline.** Run the scenario in OverbookingCaseTests.cs before adding the behavior. Record the first missing outcome and distinguish it from a failed test environment.

- [ ] **3. Retain the unfulfilled obligation.** Record the external reservation identity, revision, requested units, previous commitment if amended, affected nights and shortage. Retain existing valid assignments. Protect remaining stock from competing sales without counting the same capacity twice. Keep unrelated types and nights available. For a new request for two rooms with one free, protect the single remaining unit against sale. When resolving, convert that protection to a commitment or release it in the same transaction.

- [ ] **4. Stop the affected sales.** Open or update one case for the unresolved obligation. Commit the protected inventory, case, audit, notification and outbound stop-sale together. Route repeated or amended events to the existing case and recalculate the shortfall.

- [ ] **5. Present staff alternatives.** Show staff the shortage by date, original confirmation and alternatives that satisfy the entire stay. Allow a permitted staff member to propose a change or an upgrade with recorded authorization. Do not cancel, upgrade or imply provider approval automatically.

- [ ] **6. Resolve under current conditions.** At resolution recheck permissions, current provider revision, room availability and competing cases. Require a reason and evidence of any external agreement. Release protection only when the obligation is fulfilled or a verified cancellation removes it. Recompute publishable stock.

- [ ] **7. Verify behavior and recovery.** Race two resolvers, cancel externally while an alternative is open and leave a second case affecting the same night. Verify one resolution wins, unresolved nights remain blocked and dismissal alone cannot change the case.

- [ ] **8. Review the change.** Rerun the initial scenario and related regression tests. Record the results alongside BS-20, check the diff for unrelated changes and commit this task separately once reviewed.

## Completion evidence and handoff

Retain the decision trail with actor and time. A stale resolution returns the latest case for review and leaves the stop-sale in place.

---

Previous in build order · [BS-19 · Persistent notifications](bs-19-notifications.md)  
Next in build order · [BS-10 · Test and activate](bs-10-activation.md)

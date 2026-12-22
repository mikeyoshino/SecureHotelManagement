# BS-09 · Rate plan mapping — Implementation Plan

> **For agentic workers**  
> Follow the [shared implementation plan](../2026-12-23-booking-sync.md) and its review rules if implementation is later authorized. All steps below are pending.

**Goal**  
Associate every required provider rate plan with its local meaning while preserving the price actually booked.

**Architecture**  
Room type mapping and rate plan mapping are distinct. A branch may sell the same room on multiple plans without creating another room inventory pool.

**Technology**  
Blazor Interactive Server, controller APIs, MediatR and the simulated provider catalog.

**Specification**  
[Checklist item](../../../booking-sync-tasks.md#bs-09) · [Setup · 4 of 5](../../../ui/Stayline-Booking-Sync.html#BS-09) · [Plan index](../2026-12-23-booking-sync.md)

## Scope and dependencies

For each room and required plan show external ID, currency and payment responsibility. Match a local plan and flag unsupported combinations. Preserve the booked amount and source. Keep price management on the provider side.

**Checklist dependencies**  
[BS-07 · Room suggestions](bs-07-room-matching.md) · [BS-08 · Create a room type](bs-08-create-room-type.md)

## Where the work belongs

[Rooms / Inventory.cs](../../../../src/Modules/SecureManagement.Rooms/Domain/Inventory.cs) · [Reservations / Allocation.cs](../../../../src/Modules/SecureManagement.Reservations/Domain/Allocation.cs) · [Api / FrontDesk.cs](../../../../src/SecureManagement.Api/Features/Rooms/FrontDesk.cs) · [Web / FrontDeskPanel.razor](../../../../src/SecureManagement.Web/Features/Rooms/FrontDeskPanel.razor)

Add a minimal local plan catalog, external plan bindings and a code-first migration in Channels. Add the rate plan wizard step and a mapping validator. Cover currency, price preservation and multiple-plan scenarios.

**Proposed work locations**

- Web · Features / BookingChannels / Setup / RatePlans.razor
- Channels · Features / RatePlans / RatePlanMapping.cs
- Unit and component tests · RatePlanMappingTests.cs

## Implementation steps

- [ ] **1. Establish the failing scenario.** Set the local room rate to 4,500 THB and supply a provider booking at a different amount. Confirm the imported amount and currency must remain unchanged even after a local rate edit.

- [ ] **2. Confirm the baseline.** Run the scenario in RatePlanMappingTests.cs before adding the behavior. Record the first missing outcome and distinguish it from a failed test environment.

- [ ] **3. Identify required plans.** Retrieve plans for the verified property and each confirmed room. Show the provider plan ID, name, inclusion terms, currency and collection party. Use the confirmed pairing to prevent selecting a plan belonging to another external room.

- [ ] **4. Bind each combination.** Provide local plan descriptions such as Room only and Breakfast included as explicit sample records. Require owner selection for every required combination. Key bindings by property, external room and external plan so repeated plan IDs do not collide.

- [ ] **5. Check money and collection terms.** Compare the external currency and payment responsibility with supported branch settings. Block missing or incompatible values with row-level reasons. Hold a later incompatible import for review while retaining its external reference. Never request or persist card credentials.

- [ ] **6. Version the selections.** Record the confirmed mappings and catalog versions. If an owner changes a room pairing, invalidate the related plan selection and the final test. Keep mapping edits from changing historic reservations.

- [ ] **7. Verify behavior and recovery.** Test a reused plan ID, missing breakfast plan, unavailable currency, unknown payment party and two plans selling the last unit. Confirm one shared inventory pool and zero outgoing prices.

- [ ] **8. Review the change.** Rerun the initial scenario and related regression tests. Record the results alongside BS-09, check the diff for unrelated changes and commit this task separately once reviewed.

## Completion evidence and handoff

Supply activation with the complete room and rate mapping. Reservation imports retain external monetary facts alongside the local plan snapshot.

---

Previous in build order · [BS-08 · Create a room type](bs-08-create-room-type.md)  
Next in build order · [BS-03 · Manage a connection](bs-03-connection-details.md)

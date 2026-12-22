# BS-07 · Room suggestions — Implementation Plan

> **For agentic workers**  
> Follow the [shared implementation plan](../2026-12-23-booking-sync.md) and its review rules if implementation is later authorized. All steps below are pending.

**Goal**  
Reduce manual matching while keeping the owner in control of every room type.

**Architecture**  
The wizard compares the verified external catalog to one branch’s active room types. It stores stable identifiers and the owner’s decision separately from the displayed suggestions.

**Technology**  
Blazor Interactive Server, controller APIs, MediatR and the simulated provider catalog.

**Specification**  
[Checklist item](../../../booking-sync-tasks.md#bs-07) · [Setup · 3 of 5](../../../ui/Stayline-Booking-Sync.html#BS-07) · [Plan index](../2026-12-23-booking-sync.md)

## Scope and dependencies

Show external names and IDs alongside Stayline room types. Use names, bed configuration and occupancy where available. Explain the proposal, allow corrections and leave ambiguous matches blank. Block missing or duplicate mappings in this first design. Require explicit confirmation after edits.

**Checklist dependencies**  
[BS-06 · Property verification](bs-06-property-verification.md)

## Where the work belongs

[Rooms / Inventory.cs](../../../../src/Modules/SecureManagement.Rooms/Domain/Inventory.cs) · [Api / SetupService.cs](../../../../src/SecureManagement.Api/Features/Rooms/SetupService.cs) · [Contracts / RoomInput.cs](../../../../src/SecureManagement.Contracts/Rooms/RoomInput.cs) · [Web / SetupPanel.razor](../../../../src/SecureManagement.Web/Features/Rooms/SetupPanel.razor)

Add a room catalog query, a suggestion service and a confirmation feature under BookingChannels. Create the Web room mapping step with reason labels. Add comparison examples and confirmation tests.

**Proposed work locations**

- Web · Features / BookingChannels / Setup / RoomMapping.razor
- Channels · Features / RoomMapping / RoomMatchSuggestions.cs
- Unit and component tests · RoomMappingTests.cs

## Implementation steps

- [ ] **1. Establish the failing scenario.** Prepare Deluxe Double with a king bed for two guests, Superior Twin Room for two and Orchid Suite without bed or capacity data. Expect two explained suggestions and one blank selection.

- [ ] **2. Confirm the baseline.** Run the scenario in RoomMappingTests.cs before adding the behavior. Record the first missing outcome and distinguish it from a failed test environment.

- [ ] **3. Read both catalogs.** Read only active, authorized external products and the active local catalog. Keep provider room IDs intact. Normalize comparison text and known bed terms while preserving original names, Thai spelling, bed counts and separate adult and child capacity.

- [ ] **4. Rank compatible rooms.** Offer a suggestion when compatible capacity, bed configuration and the room name identify one credible candidate. Leave ties, missing facts and contradictions for manual review. Display the information used so the owner can challenge a match.

- [ ] **5. Support owner corrections.** Give each row a selectable local type and a Create room type action. Mark prior confirmed pairs distinctly. Warn on different bed configurations. Require every active room to have a unique local selection under the initial one-to-one policy.

- [ ] **6. Confirm a versioned mapping.** Revalidate all pairs on confirmation against the verified property and both catalog versions. Clear confirmation and the connection test after any edit. On catalog changes preserve unaffected draft rows and highlight those requiring another decision.

- [ ] **7. Verify behavior and recovery.** Try similarly named suites, two local rooms with identical attributes, a duplicate selection and a retired room type. Confirm the owner can correct a suggestion, return from a later step and retain their choices.

- [ ] **8. Review the change.** Rerun the initial scenario and related regression tests. Record the results alongside BS-07, check the diff for unrelated changes and commit this task separately once reviewed.

## Completion evidence and handoff

Pass a confirmed set of external and local room type identifiers to rate mapping. Confirming room types alone must never publish inventory.

---

Previous in build order · [BS-16 · Durable delivery](bs-16-durable-delivery.md)  
Next in build order · [BS-08 · Create a room type](bs-08-create-room-type.md)

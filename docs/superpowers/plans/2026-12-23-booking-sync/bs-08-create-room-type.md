# BS-08 · Create a room type — Implementation Plan

> **For agentic workers**  
> Follow the [shared implementation plan](../2026-12-23-booking-sync.md) and its review rules if implementation is later authorized. All steps below are pending.

**Goal**  
Create a missing branch room type without leaving the mapping wizard or dropping earlier selections.

**Architecture**  
Reuse the existing room setup rules and modal shell. Treat room creation and physical room configuration as one deliberate branch-level save, followed by a separate mapping confirmation.

**Technology**  
Blazor Interactive Server, controller APIs, MediatR and the simulated provider catalog.

**Specification**  
[Checklist item](../../../booking-sync-tasks.md#bs-08) · [Create room type](../../../ui/Stayline-Booking-Sync.html#BS-08) · [Plan index](../2026-12-23-booking-sync.md)

## Scope and dependencies

Open the shared modal from an unmatched row. Prefill available data. Validate name, beds, occupancy, local THB rate and room configuration using the existing setup rules. Cancel preserves all draft matches. Saving selects the new branch-specific type and returns to the same row for confirmation.

**Checklist dependencies**  
[BS-07 · Room suggestions](bs-07-room-matching.md)

**Additional integration checks**  
[BS-13 · Safety buffer](bs-13-safety-buffer.md). Use a fixture for isolated design checks until these capabilities are ready.

## Where the work belongs

[Web / SetupPanel.razor](../../../../src/SecureManagement.Web/Features/Rooms/SetupPanel.razor) · [Web / AppModal.razor](../../../../src/SecureManagement.Web/Components/AppModal.razor) · [Web / CheckboxList.razor](../../../../src/SecureManagement.Web/Components/CheckboxList.razor) · [Api / SetupService.cs](../../../../src/SecureManagement.Api/Features/Rooms/SetupService.cs) · [Api / RoomSetupController.cs](../../../../src/SecureManagement.Api/Controllers/RoomSetupController.cs) · [Contracts / RoomInput.cs](../../../../src/SecureManagement.Contracts/Rooms/RoomInput.cs)

Extract shared room type fields within Web Features Rooms and add a CreateMappedRoomType action to RoomSetup. Reuse the branch inventory services. Add component, setup transaction and interrupted-wizard tests.

**Proposed work locations**

- Web · Features / Rooms / RoomTypeFields.razor
- API · Features / RoomSetup / CreateMappedRoomType / CreateMappedRoomTypeHandler.cs
- Integration tests · MappedRoomTypeTests.cs

## Implementation steps

- [ ] **1. Establish the failing scenario.** Start with two confirmed suggestions and the unmatched Orchid Suite row. Cancel creation after editing a field. The prior rows, selected provider, scroll position and keyboard focus must survive.

- [ ] **2. Confirm the baseline.** Run the scenario in MappedRoomTypeTests.cs before adding the behavior. Record the first missing outcome and distinguish it from a failed test environment.

- [ ] **3. Prefill the form.** Open the form from that row with branch, provider, external name and room ID visible. Prefill only reliable data. Validate a trimmed name of up to 100 characters, beds up to 200, adults from 1 to 100, children from 0 to 100 and a nonnegative local nightly rate with at most two decimals and a maximum of 100 million.

- [ ] **4. Validate the room configuration.** Require room setup permission as well as connection access. Check duplicate names within this branch, active amenities and available physical rooms. Never derive the number of actual rooms from a provider listing or silently take a room from another type. Validate amenity selections against the current branch and reject retired entries. A prefilled provider name is a suggestion, never an inventory identifier.

- [ ] **5. Confirm inventory.** Show eligible unassigned rooms by building and floor. Confirm the selected rooms and branch buffer. If none qualify, keep the draft and explain which inventory setup is missing. Recheck each selected room’s version before saving.

- [ ] **6. Save and return to the wizard.** Save the new type and selected room associations together. On success reload the local catalog, select the new type on the initiating row and require the owner to confirm all pairs. Explain that the saved type survives closing the wizard and is not yet published.

- [ ] **7. Verify behavior and recovery.** Check that rooms 501 and 502 with one protected room produce one online room. Race another manager assigning 502, retry a timed-out save and test a permission change. A failed save leaves no partial type or double assignment.

- [ ] **8. Review the change.** Rerun the initial scenario and related regression tests. Record the results alongside BS-08, check the diff for unrelated changes and commit this task separately once reviewed.

## Completion evidence and handoff

Return the new branch type and refreshed inventory version. Cancellation before saving makes no changes. On conflict keep the form open with actionable guidance.

---

Previous in build order · [BS-07 · Room suggestions](bs-07-room-matching.md)  
Next in build order · [BS-09 · Rate plan mapping](bs-09-rate-plans.md)

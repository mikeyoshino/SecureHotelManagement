# BS-03 · Manage a connection — Implementation Plan

> **For agentic workers**  
> Follow the [shared implementation plan](../2026-12-23-booking-sync.md) and its review rules if implementation is later authorized. All steps below are pending.

**Goal**  
Let the owner inspect the active property and review changes before they affect booking traffic.

**Architecture**  
Keep the verified configuration separate from an editable draft. The details view joins configuration and successful delivery history for one branch only.

**Technology**  
OpenIddict, ASP.NET Core controllers, Blazor Interactive Server and PostgreSQL.

**Specification**  
[Checklist item](../../../booking-sync-tasks.md#bs-03) · [Connection details](../../../ui/Stayline-Booking-Sync.html#BS-03) · [Plan index](../2026-12-23-booking-sync.md)

## Scope and dependencies

Display the branch, provider property, last successful reservation import and availability delivery. Allow an owner to review or change mappings through the same wizard. Preserve the working mapping until its replacement passes validation.

**Checklist dependencies**  
[BS-02 · Provider cards](bs-02-provider-cards.md)

**Additional integration checks**  
[BS-09 · Rate plan mapping](bs-09-rate-plans.md). Use a fixture for isolated design checks until these capabilities are ready.

## Where the work belongs

[Web / AppModal.razor](../../../../src/SecureManagement.Web/Components/AppModal.razor) · [Web / AppFeedback.razor](../../../../src/SecureManagement.Web/Components/AppFeedback.razor) · [Web / List.razor.cs](../../../../src/SecureManagement.Web/Features/Rooms/List.razor.cs) · [Api / ApiErrors.cs](../../../../src/SecureManagement.Api/ApiErrors.cs)

Add a connection detail query, a mapping draft feature and a Web connection details panel. Extend the Channels store with versioned configurations and a redacted activity history. Add version conflict and modal tests.

**Proposed work locations**

- Web · Features / BookingChannels / ConnectionDetails.razor
- API · Features / BookingChannels / ConnectionDetails / ConnectionDetailsHandler.cs
- Unit and component tests · ConnectionDetailsTests.cs

## Implementation steps

- [ ] **1. Establish the failing scenario.** Open an active Agoda connection with a newer failed send after an earlier success. Verify the design can show both timestamps and the failure without misrepresenting the last success.

- [ ] **2. Confirm the baseline.** Run the scenario in ConnectionDetailsTests.cs before adding the behavior. Record the first missing outcome and distinguish it from a failed test environment.

- [ ] **3. Read the connection summary.** Return the provider property, branch, confirmed room and rate plan pairs, last successful import, last acknowledged availability update and a short actionable reason for any failure. Paginate history and exclude credentials, payment data and guest contact details.

- [ ] **4. Handle modal loading.** Open the shared modal immediately. Put loading, failure and retry inside it. Cancel outstanding reads on close. Provide separate links to mapping review and disconnect.

- [ ] **5. Isolate proposed changes.** Start edits from a copy of the active version. Record the branch, initiating owner, provider and source version. Preserve active processing while the owner changes or cancels the draft.

- [ ] **6. Detect stale edits.** On an intervening edit or disconnect, invalidate the stale draft and explain which configuration must be reloaded. Send a reviewed replacement through the same verification and activation checks as a new setup.

- [ ] **7. Verify behavior and recovery.** Open two edit sessions, save one and attempt to save the second. Verify the second cannot overwrite the first. Check cancel, retry, stale authorization and history isolation.

- [ ] **8. Review the change.** Rerun the initial scenario and related regression tests. Record the results alongside BS-03, check the diff for unrelated changes and commit this task separately once reviewed.

## Completion evidence and handoff

The result is a read-only operational summary plus a draft tied to an exact version. A failed replacement leaves the last working configuration intact unless the provider has revoked access.

---

Previous in build order · [BS-09 · Rate plan mapping](bs-09-rate-plans.md)  
Next in build order · [BS-04 · Disconnect safely](bs-04-disconnect.md)

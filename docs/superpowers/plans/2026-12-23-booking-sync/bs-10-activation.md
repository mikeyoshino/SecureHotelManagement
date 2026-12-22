# BS-10 · Test and activate — Implementation Plan

> **For agentic workers**  
> Follow the [shared implementation plan](../2026-12-23-booking-sync.md) and its review rules if implementation is later authorized. All steps below are pending.

**Goal**  
Activate a verified property only after the owner sees the consequences of the first availability update.

**Architecture**  
Test a versioned draft without publishing. Activate in recoverable steps so an interrupted import or partial send can resume without duplicate bookings.

**Technology**  
Blazor Interactive Server, controller APIs, MediatR and the simulated provider catalog.

**Specification**  
[Checklist item](../../../booking-sync-tasks.md#bs-10) · [Setup · 5 of 5](../../../ui/Stayline-Booking-Sync.html#BS-10) · [Plan index](../2026-12-23-booking-sync.md)

## Scope and dependencies

Require confirmed rooms and plans, valid permissions and a successful simulated test. Preview the first availability update after booking reconciliation and safety buffers. Any mapping change invalidates the test. Keep the card Not Connected until initial synchronization succeeds. Show retry guidance on failure.

**Checklist dependencies**  
[BS-09 · Rate plan mapping](bs-09-rate-plans.md) · [BS-13 · Safety buffer](bs-13-safety-buffer.md) · [BS-18 · Outbound availability](bs-18-availability.md)

**Additional integration checks**  
[BS-20 · Overbooking cases](bs-20-overbooking.md). Use a fixture for isolated design checks until these capabilities are ready.

## Where the work belongs

[Web / AppModal.razor](../../../../src/SecureManagement.Web/Components/AppModal.razor) · [Web / AppFeedback.razor](../../../../src/SecureManagement.Web/Components/AppFeedback.razor) · [Api / HotelOperations.cs](../../../../src/SecureManagement.Api/HotelOperations.cs) · [Infrastructure / TenantTransaction.cs](../../../../src/SecureManagement.Infrastructure/Tenancy/TenantTransaction.cs)

Add TestConnection and ActivateConnection features, a Channels activation history and a Web review step. Integrate the reconciliation, conflict and delivery services. Test restarts at each boundary.

**Proposed work locations**

- Web · Features / BookingChannels / Setup / ActivationReview.razor
- API · Features / BookingChannels / ActivateConnection / ActivateConnectionHandler.cs
- Integration tests · ConnectionActivationTests.cs

## Implementation steps

- [ ] **1. Establish the failing scenario.** Set up three room pairs with one stale rate plan. Verify the test identifies the affected plan and sends no availability, even if a previous test on another draft succeeded.

- [ ] **2. Confirm the baseline.** Run the scenario in ConnectionActivationTests.cs before adding the behavior. Record the first missing outcome and distinguish it from a failed test environment.

- [ ] **3. Preview the initial sale window.** Show branch, external property, required grants, each confirmed pairing, collection party and the first publishable counts by night. For the sample night show ten Deluxe King rooms remaining and eight online after the two-room buffer.

- [ ] **4. Test the exact configuration.** Check current authorization and all catalog versions. Test simulated provider access without side effects. Associate success with the exact draft and verified connection. Require another test after any relevant edit or permission change.

- [ ] **5. Reconcile outstanding bookings.** On explicit activation, reserve a new connection version and reconcile existing future bookings up to a recorded provider position. Capture changes arriving during import. Match previous external identities, isolate possible duplicates and prevent conflicting nights from opening.

- [ ] **6. Publish and confirm the first counts.** Recompute current inventory after reconciliation. Ask for renewed owner confirmation if the first publication differs materially from the preview. Deliver current counts and record each acknowledgement. Mark Connected only after the required initial sync succeeds.

- [ ] **7. Verify behavior and recovery.** Interrupt after half the bookings and after one outbound acknowledgement. Resume the same activation and prove no duplicate reservation, stale publication or second active connection. Test a simultaneous disconnect and an expired grant.

- [ ] **8. Review the change.** Rerun the initial scenario and related regression tests. Record the results alongside BS-10, check the diff for unrelated changes and commit this task separately once reviewed.

## Completion evidence and handoff

Show the failed stage, safe retry and last known success. Keep a failed first activation Not Connected. For a replacement, preserve the existing working version until cutover and explicitly reconcile any partial external changes.

---

Previous in build order · [BS-20 · Overbooking cases](bs-20-overbooking.md)  
Next in build order · [BS-21 · Acceptance checks](bs-21-acceptance.md)

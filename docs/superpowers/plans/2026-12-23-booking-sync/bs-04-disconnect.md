# BS-04 · Disconnect safely — Implementation Plan

> **For agentic workers**  
> Follow the [shared implementation plan](../2026-12-23-booking-sync.md) and its review rules if implementation is later authorized. All steps below are pending.

**Goal**  
Stop a single provider connection without losing reservations or sending obsolete inventory.

**Architecture**  
Disconnect changes the current connection version and invalidates pending work for the old version. The service checks that version again immediately before delivery.

**Technology**  
OpenIddict, ASP.NET Core controllers, Blazor Interactive Server and PostgreSQL.

**Specification**  
[Checklist item](../../../booking-sync-tasks.md#bs-04) · [Disconnect modal](../../../ui/Stayline-Booking-Sync.html#BS-04) · [Plan index](../2026-12-23-booking-sync.md)

## Scope and dependencies

Name the branch and provider. Explain lost imports, availability updates and continued external sales. Require acknowledgement and authorization. Cancel has no effect. On confirmation stop new sync and stale queued sends, reconcile in-flight work, retain bookings and history, and record the actor and time.

**Checklist dependencies**  
[BS-03 · Manage a connection](bs-03-connection-details.md)

**Additional integration checks**  
[BS-16 · Durable delivery](bs-16-durable-delivery.md). Use a fixture for isolated design checks until these capabilities are ready.

## Where the work belongs

[Web / AppModal.razor](../../../../src/SecureManagement.Web/Components/AppModal.razor) · [Api / RoomWriter.cs](../../../../src/SecureManagement.Api/Features/Rooms/RoomWriter.cs) · [Infrastructure / HotelBehavior.cs](../../../../src/SecureManagement.Infrastructure/Behaviors/HotelBehavior.cs) · [Infrastructure / TenantTransaction.cs](../../../../src/SecureManagement.Infrastructure/Tenancy/TenantTransaction.cs)

Add a DisconnectChannel command, validator, handler and confirmation dialog. Add a channel audit record and an invalidation signal for delivery processing. Test authorization, repeat submission and delayed delivery.

**Proposed work locations**

- Web · Features / BookingChannels / DisconnectDialog.razor
- API · Features / BookingChannels / DisconnectChannel / DisconnectChannelHandler.cs
- Integration tests · DisconnectChannelTests.cs

## Implementation steps

- [ ] **1. Establish the failing scenario.** Queue an availability change, then disconnect before the worker sends it. Establish that the former connection must lose permission to publish even after a later reconnect.

- [ ] **2. Confirm the baseline.** Run the scenario in DisconnectChannelTests.cs before adding the behavior. Record the first missing outcome and distinguish it from a failed test environment.

- [ ] **3. Explain the consequences.** Show the provider, branch and property ID. Explain that imports, amendments, cancellations and outbound updates stop while the external listing may continue selling. Tell the owner to check sales externally and confirm that existing reservations remain.

- [ ] **4. Verify the decision.** Require an unchecked acknowledgement and a deliberate destructive action. Recheck owner permission, property, branch and active version at submission. Treat a repeated identical request as one decision.

- [ ] **5. Invalidate the old connection.** Record the cutoff time, actor, reason if supplied and new version in the same transaction. Remove the active delivery grant, invalidate outstanding drafts and retain prior connections, bookings, mappings and history for reconciliation.

- [ ] **6. Settle pending deliveries.** Separate unsent work from requests already in flight. Suppress unsent work. Keep any uncertain outbound result for verification and any accepted inbound booking for a manual follow-up if access has ended. Do not promise that disconnect closes the listing. On reconnect, compare the provider’s reservations since the recorded cutoff, including modifications to older bookings, before the next first publish.

- [ ] **7. Verify behavior and recovery.** Prove that cancel and Escape have no effect, an unauthorized staff member is denied, a second confirmation is harmless and Phuket continues receiving updates. Reconnect and verify that the old queue cannot resume.

- [ ] **8. Review the change.** Rerun the initial scenario and related regression tests. Record the results alongside BS-04, check the diff for unrelated changes and commit this task separately once reviewed.

## Completion evidence and handoff

Return a Not Connected card with its last successful time. A failed local transaction retains the original connection. An uncertain remote cutoff must remain visible for follow-up.

---

Previous in build order · [BS-03 · Manage a connection](bs-03-connection-details.md)  
Next in build order · [BS-17 · Reservation changes](bs-17-reservation-changes.md)

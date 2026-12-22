# BS-18 · Outbound availability — Implementation Plan

> **For agentic workers**  
> Follow the [shared implementation plan](../2026-12-23-booking-sync.md) and its review rules if implementation is later authorized. All steps below are pending.

**Goal**  
Keep all connected channels aligned with current room availability and repair missed updates.

**Architecture**  
Record inventory changes locally before delivery. BookingSync publishes absolute counts from the latest branch projection and reconciles provider state independently of event notifications.

**Technology**  
The .NET BookingSync host, controller APIs, RabbitMQ and PostgreSQL.

**Specification**  
[Checklist item](../../../booking-sync-tasks.md#bs-18) · [Availability delivery](../../../ui/Stayline-Booking-Sync.html#BS-18) · [Plan index](../2026-12-23-booking-sync.md)

## Scope and dependencies

Recompute after a booking, cancellation, walk-in, room closure or buffer change. Publish the newest count per branch, room type and night to connected channels. Suppress superseded updates. Periodically reconcile missed changes and retry failures. Display last success separately from delivery errors.

**Checklist dependencies**  
[BS-13 · Safety buffer](bs-13-safety-buffer.md) · [BS-17 · Reservation changes](bs-17-reservation-changes.md)

## Where the work belongs

[Api / RoomOperations.cs](../../../../src/SecureManagement.Api/Features/Rooms/RoomOperations.cs) · [Api / FrontDesk.cs](../../../../src/SecureManagement.Api/Features/Rooms/FrontDesk.cs) · [Api / FrontDesk.Stays.cs](../../../../src/SecureManagement.Api/Features/Rooms/FrontDesk.Stays.cs) · [Api / SetupService.cs](../../../../src/SecureManagement.Api/Features/Rooms/SetupService.cs) · [Api / BoardReader.cs](../../../../src/SecureManagement.Api/Features/Rooms/BoardReader.cs)

Add availability projection, invalidation and acknowledgement features in Channels. Add PublishAvailability and ReconcileBookings in BookingSync. Add simulated delivery, missed-event and reconnect tests.

**Proposed work locations**

- BookingSync · Features / PublishAvailability / AvailabilityPublisher.cs
- BookingSync · Features / ReconcileBookings / BookingReconciler.cs
- Integration tests · AvailabilityDeliveryTests.cs

## Implementation steps

- [ ] **1. Establish the failing scenario.** Delay an update of six rooms, sell another room at the desk, then resume delivery. Verify the provider ultimately receives five and the delayed six cannot overwrite it.

- [ ] **2. Confirm the baseline.** Run the scenario in AvailabilityDeliveryTests.cs before adding the behavior. Record the first missing outcome and distinguish it from a failed test environment.

- [ ] **3. Record the changed nights.** Identify all changes that can affect a night, including imports, local bookings, hold expiry, room moves, closures, room retirement, buffers and case resolution. Persist the affected branch, room types and dates with the business change.

- [ ] **4. Project the current count.** Read the newest projection just before sending. Resolve only the current approved mappings. Apply stop-sales and the shared buffer once. Send absolute availability for supported dates and plans without pricing. Group compatible updates while tracking partial acknowledgements separately.

- [ ] **5. Prevent stale sends.** Serialize or version overlapping sends per connection and inventory cell. Recheck the connection generation after waiting and discard obsolete work. When delivery is uncertain, compare provider state or republish the latest absolute count before recording success. The delivery ledger must distinguish attempted, acknowledged and uncertain results. Historical acknowledgements for an earlier connection cannot advance the current version’s last-success time.

- [ ] **6. Recover missed events.** Run a recurring reconciliation over overlapping provider change windows. Store a cursor only after every page is durably recorded. Feed missed reservations through the same inbox and repair inventory drift. Keep notification-driven processing immediate when available.

- [ ] **7. Verify behavior and recovery.** Drop a cancellation, fail one page of a provider response, change the buffer during a retry and disconnect mid-send. Verify replay repairs missed work, the last success time stays accurate and one failed channel does not stall others.

- [ ] **8. Review the change.** Rerun the initial scenario and related regression tests. Record the results alongside BS-18, check the diff for unrelated changes and commit this task separately once reviewed.

## Completion evidence and handoff

Report channel-specific lag, failed ranges and the last confirmed send. Keep the last successful timestamp unchanged on failure and expose a retry path that recomputes current values.

---

Previous in build order · [BS-17 · Reservation changes](bs-17-reservation-changes.md)  
Next in build order · [BS-19 · Persistent notifications](bs-19-notifications.md)

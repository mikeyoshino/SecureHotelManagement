# BS-16 · Durable delivery — Implementation Plan

> **For agentic workers**  
> Follow the [shared implementation plan](../2026-12-23-booking-sync.md) and its review rules if implementation is later authorized. All steps below are pending.

**Goal**  
Preserve accepted booking events through restarts and apply each business change once despite duplicate delivery.

**Architecture**  
A transactional outbox records messages alongside the originating change. RabbitMQ delivers work to BookingSync. A durable inbox records what the API has already applied in the same transaction as the reservation.

**Technology**  
The .NET BookingSync host, controller APIs, RabbitMQ and PostgreSQL.

**Specification**  
[Checklist item](../../../booking-sync-tasks.md#bs-16) · [Event sequence](../../../ui/Stayline-Booking-Sync.html#BS-16) · [Plan index](../2026-12-23-booking-sync.md)

## Scope and dependencies

Persist events durably before acknowledging receipt. Combine a transactional outbox with an idempotent inbox. Serialize events for each branch, provider and external reservation. Check revisions or fetch the latest state when order is uncertain. Retry transient failures, isolate exhausted messages and support safe replay.

**Checklist dependencies**  
[BS-14 · Service boundary](bs-14-booking-sync-service.md) · [BS-15 · Simulated provider](bs-15-simulator.md)

## Where the work belongs

[Infrastructure / TenantTransaction.cs](../../../../src/SecureManagement.Infrastructure/Tenancy/TenantTransaction.cs) · [Api / RoomWriter.cs](../../../../src/SecureManagement.Api/Features/Rooms/RoomWriter.cs) · [Api / Program.cs](../../../../src/SecureManagement.Api/Program.cs) · [IntegrationTests / HotelTransactionLiveTests.cs](../../../../tests/SecureManagement.IntegrationTests/HotelTransactionLiveTests.cs)

Add channel inbox, outbox, retry and reconciliation records with code-first migrations. Add a durable publisher, ordered consumers and recovery controls. Add broker and crash-boundary integration tests.

**Proposed work locations**

- BookingSync · Messaging / ReservationConsumer.cs
- Channels · Persistence / BookingInbox.cs
- Integration tests · BookingDeliveryTests.cs

## Implementation steps

- [ ] **1. Establish the failing scenario.** Interrupt processing after the source event is recorded, after broker publication and after the API commits but before consumer acknowledgement. Each restart must recover the event without creating a second reservation.

- [ ] **2. Confirm the baseline.** Run the scenario in BookingDeliveryTests.cs before adding the behavior. Record the first missing outcome and distinguish it from a failed test environment.

- [ ] **3. Persist the received event.** Record a minimal event reference, branch-bound connection generation, external reservation ID, provider revision where available, receive time and correlation ID. Verify the source before durable acceptance. Keep guest details and provider secrets outside broker payloads. For a change notification that lacks booking details, schedule authenticated retrieval from the provider before applying any reservation change.

- [ ] **4. Route committed work.** Publish committed outbox entries to durable queues and record confirmed delivery. Retry an uncertain publication with the same identity. Use a stable routing key for each property and external booking, distributing independent bookings across ordered consumer partitions.

- [ ] **5. Apply booking order.** Allow one active processing sequence for a booking. Before applying a retry, check the inbox and latest provider revision. If the provider only signals a change or a gap exists, retrieve current state. FIFO receipt alone cannot establish provider chronology.

- [ ] **6. Settle or recover the delivery.** Commit the inbox decision, reservation effect, audit and resulting availability or notification work together. Acknowledge only after that outcome is durable. Classify invalid mappings separately from transient faults. Use bounded delayed retries and quarantine exhausted work with a redacted reason.

- [ ] **7. Verify behavior and recovery.** Replay the same event after a crash, an earlier revision after a cancellation and a failed job following disconnect. Verify unrelated branches progress, no stale work is sent and replay requires authorization and a recorded reason.

- [ ] **8. Review the change.** Rerun the initial scenario and related regression tests. Record the results alongside BS-16, check the diff for unrelated changes and commit this task separately once reviewed.

## Completion evidence and handoff

Provide a durable processing history for each external reservation. Recovery reports should distinguish pending, applied, superseded and review-required events without adding provider card statuses.

---

Previous in build order · [BS-06 · Property verification](bs-06-property-verification.md)  
Next in build order · [BS-07 · Room suggestions](bs-07-room-matching.md)

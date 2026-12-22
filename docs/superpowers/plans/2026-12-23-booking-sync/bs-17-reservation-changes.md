# BS-17 · Reservation changes — Implementation Plan

> **For agentic workers**  
> Follow the [shared implementation plan](../2026-12-23-booking-sync.md) and its review rules if implementation is later authorized. All steps below are pending.

**Goal**  
Turn confirmed provider reservations, modifications and cancellations into branch-level booking changes.

**Architecture**  
Use the existing reservation and guest modules through a dedicated import feature. Provider identity, guest contact and payment details have different rules from a walk-in form and must remain traceable.

**Technology**  
The .NET BookingSync host, controller APIs, RabbitMQ and PostgreSQL.

**Specification**  
[Checklist item](../../../booking-sync-tasks.md#bs-17) · [Reservation timeline](../../../ui/Stayline-Booking-Sync.html#BS-17) · [Plan index](../2026-12-23-booking-sync.md)

## Scope and dependencies

Identify a booking by branch, provider, provider property and reservation ID. A duplicate or stale update makes no change. Recheck each affected night and apply amendments atomically. A cancellation releases inventory once. Preserve confirmed external conflicts and escalate changes to checked-in stays.

**Checklist dependencies**  
[BS-11 · Nightly inventory](bs-11-nightly-inventory.md) · [BS-12 · Room assignment](bs-12-room-assignment.md) · [BS-16 · Durable delivery](bs-16-durable-delivery.md)

**Additional integration checks**  
[BS-09 · Rate plan mapping](bs-09-rate-plans.md). Use a fixture for isolated design checks until these capabilities are ready.

## Where the work belongs

[Api / ReservationsController.cs](../../../../src/SecureManagement.Api/Controllers/ReservationsController.cs) · [Api / FrontDesk.cs](../../../../src/SecureManagement.Api/Features/Rooms/FrontDesk.cs) · [Api / FrontDesk.Stays.cs](../../../../src/SecureManagement.Api/Features/Rooms/FrontDesk.Stays.cs) · [Reservations / Allocation.cs](../../../../src/Modules/SecureManagement.Reservations/Domain/Allocation.cs) · [Guests / Guest.cs](../../../../src/Modules/SecureManagement.Guests/Domain/Guest.cs) · [Tests / ReservationTests.cs](../../../../tests/SecureManagement.Tests/ReservationTests.cs)

Add external booking links and revision history in Reservations. Add import, amend and cancel features in the API and normalized messages in Contracts. Extend hotel-flow and live reservation tests.

**Proposed work locations**

- BookingSync · Features / ImportReservation / ReservationImporter.cs
- API · Features / Reservations / ApplyProviderChange / ApplyProviderChangeHandler.cs
- Integration tests · ProviderReservationTests.cs

## Implementation steps

- [ ] **1. Establish the failing scenario.** Use AG-983451 for two rooms on 24–26 December. Amend to one room, repeat the amendment, deliver an older version and then cancel twice. Verify the nightly free counts progress from ten to eight, nine and back to ten.

- [ ] **2. Confirm the baseline.** Run the scenario in ProviderReservationTests.cs before adding the behavior. Record the first missing outcome and distinguish it from a failed test environment.

- [ ] **3. Identify the reservation.** Resolve the verified branch, connection generation, external property and reservation identifier. Keep the external identity stable across reconnects. Match the provider room and plan through their identifiers. Do not merge people or bookings based on guest names.

- [ ] **4. Validate imported facts.** Validate stay dates, quantity, occupants, currency and payment responsibility. Preserve the provider amount, original source and references. Treat masked contact fields as unavailable rather than inventing a phone number or relaxing manual booking rules globally.

- [ ] **5. Protect the full group.** Create all requested units as one group of unassigned commitments. Recheck inventory across the entire stay. For amendments, retain the original commitment until the replacement succeeds and calculate only the net difference across both date ranges.

- [ ] **6. Process cancellations and exceptions.** Release capacity once on confirmed cancellation. For missing mappings, an already checked-in stay, an unresolved change or insufficient availability, retain the external facts and create a review outcome. Never silently check out a guest or discard a confirmed booking.

- [ ] **7. Verify behavior and recovery.** Test two hotels with the same external number, a late new event after cancellation, an amended group whose new night is full and a transaction failure after guest creation. Check the original group and audit history survive consistently.

- [ ] **8. Review the change.** Rerun the initial scenario and related regression tests. Record the results alongside BS-17, check the diff for unrelated changes and commit this task separately once reviewed.

## Completion evidence and handoff

Return one durable outcome per revision and a list of affected nights. Send availability and staff notification work only when the associated transaction commits.

---

Previous in build order · [BS-04 · Disconnect safely](bs-04-disconnect.md)  
Next in build order · [BS-18 · Outbound availability](bs-18-availability.md)

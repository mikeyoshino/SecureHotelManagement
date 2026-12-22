# Stayline booking sync — task list

[Implementation plan and build order](superpowers/plans/2026-12-23-booking-sync.md) · Each task below links to a detailed plan and its UI reference.

Planning only. All tasks are open. The [HTML reference](ui/Stayline-Booking-Sync.html#BS-02) contains static examples with fictional properties. Use the task links to review the intended screen, workflow or test scenario.

## Scope

The first release targets simulated direct connections for hotel groups. Import new reservations, changes and cancellations, and publish availability. The provider retains control of selling prices. Keep third-party channel manager choices out of the owner flow.

Use the existing C# controller API, shared request routes, feature folders and Blazor Interactive Server BFF. Reuse AppModal, AppFeedback and the existing form patterns. Use code-first EF Core migrations. The proposed standalone SecureManagement.BookingSync process and RabbitMQ are future work.

## How to use this list

The IDs follow the owner journey. Use the dependencies for build order. The proposed release includes BS-01 through BS-21. Treat BS-22 as a separate decision for each provider. The example uses Orchid Bangkok and Thai local time.

Review the proposed defaults before development. The examples assume one-to-one room type mapping for the initial release, per-user notification dismissal, and a requirement to confirm physical inventory before publishing. The final connection depends on successful verification.

## Access & settings

### BS-01

- [ ] **Define hotel-group ownership and branch permissions** · [Branch selector](ui/Stayline-Booking-Sync.html#BS-01) · [Implementation plan](superpowers/plans/2026-12-23-booking-sync/bs-01-branch-access.md)

The owner can switch between authorized branches. The API rechecks active membership and permission on every operation. Switching clears branch data, drafts and subscriptions. An unauthorized branch ID exposes no provider, room or guest data.

Can start independently.

### BS-02

- [ ] **Add Booking Channels under Settings** · [Provider list](ui/Stayline-Booking-Sync.html#BS-02) · [Implementation plan](superpowers/plans/2026-12-23-booking-sync/bs-02-provider-cards.md)

Show six logo cards, the branch’s property ID, mapped room count, last successful sync with local time zone and the correct actions. Filter by Connected or Not Connected. Incomplete setup and connection errors use Not Connected with a specific recovery hint. Never show third-party manager options.

Depends on [BS-01](#bs-01).

### BS-03

- [ ] **Show the verified connection and its history** · [Connection details](ui/Stayline-Booking-Sync.html#BS-03) · [Implementation plan](superpowers/plans/2026-12-23-booking-sync/bs-03-connection-details.md)

Display the branch, provider property, last successful reservation import and availability delivery. Allow an owner to review or change mappings through the same wizard. Preserve the working mapping until its replacement passes validation.

Depends on [BS-02](#bs-02).

### BS-04

- [ ] **Add an explicit, audited disconnect confirmation** · [Disconnect modal](ui/Stayline-Booking-Sync.html#BS-04) · [Implementation plan](superpowers/plans/2026-12-23-booking-sync/bs-04-disconnect.md)

Name the branch and provider. Explain lost imports, availability updates and continued external sales. Require acknowledgement and authorization. Cancel has no effect. On confirmation stop new sync and stale queued sends, reconcile in-flight work, retain bookings and history, and record the actor and time.

Depends on [BS-03](#bs-03).

## Owner setup

### BS-05

- [ ] **Give owners provider-specific preparation steps** · [Setup · 1 of 5](ui/Stayline-Booking-Sync.html#BS-05) · [Implementation plan](superpowers/plans/2026-12-23-booking-sync/bs-05-owner-instructions.md)

Explain where to authorize the connection and find the identifier for each provider. Include guidance on existing connections. Use sample properties and simulated grants only. Never request a portal password, OTP or API secret.

Depends on [BS-02](#bs-02).

### BS-06

- [ ] **Verify provider permission and branch ownership** · [Setup · 2 of 5](ui/Stayline-Booking-Sync.html#BS-06) · [Implementation plan](superpowers/plans/2026-12-23-booking-sync/bs-06-property-verification.md)

Use the simulated grant to verify property access and a trusted branch association. Show the returned property name and ID for confirmation. Reject a mismatched, unapproved or already-linked property without disclosing another branch. A typed ID alone never grants access.

Depends on [BS-05](#bs-05).

### BS-07

- [ ] **Suggest matches and require the owner to confirm** · [Setup · 3 of 5](ui/Stayline-Booking-Sync.html#BS-07) · [Implementation plan](superpowers/plans/2026-12-23-booking-sync/bs-07-room-matching.md)

Show external names and IDs alongside Stayline room types. Use names, bed configuration and occupancy where available. Explain the proposal, allow corrections and leave ambiguous matches blank. Block missing or duplicate mappings in this first design. Require explicit confirmation after edits.

Depends on [BS-06](#bs-06).

### BS-08

- [ ] **Create a missing room type inside the mapping wizard** · [Create room type](ui/Stayline-Booking-Sync.html#BS-08) · [Implementation plan](superpowers/plans/2026-12-23-booking-sync/bs-08-create-room-type.md)

Open the shared modal from an unmatched row. Prefill available data. Validate name, beds, occupancy, local THB rate and room configuration using the existing setup rules. Cancel preserves all draft matches. Saving selects the new branch-specific type and returns to the same row for confirmation.

Depends on [BS-07](#bs-07).

### BS-09

- [ ] **Map external rate plans without publishing prices** · [Setup · 4 of 5](ui/Stayline-Booking-Sync.html#BS-09) · [Implementation plan](superpowers/plans/2026-12-23-booking-sync/bs-09-rate-plans.md)

For each room and required plan show external ID, currency and payment responsibility. Match a local plan and flag unsupported combinations. Preserve the booked amount and source. Keep price management on the provider side.

Depends on [BS-07](#bs-07), [BS-08](#bs-08).

### BS-10

- [ ] **Preview and confirm activation for one property** · [Setup · 5 of 5](ui/Stayline-Booking-Sync.html#BS-10) · [Implementation plan](superpowers/plans/2026-12-23-booking-sync/bs-10-activation.md)

Require confirmed rooms and plans, valid permissions and a successful simulated test. Preview the first availability update after booking reconciliation and safety buffers. Any mapping change invalidates the test. Keep the card Not Connected until initial synchronization succeeds. Show retry guidance on failure.

Depends on [BS-09](#bs-09), [BS-13](#bs-13), [BS-18](#bs-18).

## Room inventory

### BS-11

- [ ] **Reserve capacity by branch, room type and night** · [Nightly availability](ui/Stayline-Booking-Sync.html#BS-11) · [Implementation plan](superpowers/plans/2026-12-23-booking-sync/bs-11-nightly-inventory.md)

Count every night from arrival up to checkout. Include active holds, existing assigned and unassigned reservations, and unavailable rooms exactly once. Validate the entire stay, including assignment feasibility. Allocate all requested units atomically. Use EF Core code-first migrations with a check against existing allocations.

Depends on [BS-01](#bs-01).

### BS-12

- [ ] **Support unassigned reservations and walk-ins** · [Assign rooms](ui/Stayline-Booking-Sync.html#BS-12) · [Implementation plan](superpowers/plans/2026-12-23-booking-sync/bs-12-room-assignment.md)

An imported booking reserves a type without a room number. A walk-in can receive a physical room immediately. Both paths recheck the same inventory transactionally. Assignment or reassignment must not consume a second unit. Keep physical room overlap protections.

Depends on [BS-11](#bs-11).

### BS-13

- [ ] **Configure the safety buffer per branch and room type** · [Inventory settings](ui/Stayline-Booking-Sync.html#BS-13) · [Implementation plan](superpowers/plans/2026-12-23-booking-sync/bs-13-safety-buffer.md)

Accept nonnegative whole numbers including zero. Calculate online availability as max(0, remaining sellable rooms minus buffer) once per night across the shared pool. Preserve front-desk access to reserved stock. Preview the result, record changes and refresh affected channels.

Depends on [BS-11](#bs-11).

## BookingSync

### BS-14

- [ ] **Plan the independently deployable SecureManagement.BookingSync service** · [Deployment diagram](ui/Stayline-Booking-Sync.html#BS-14) · [Implementation plan](superpowers/plans/2026-12-23-booking-sync/bs-14-booking-sync-service.md)

Separate provider delivery and reconciliation from the Web and API hosts. Use authenticated service access scoped to the branch. Keep reservation and inventory rules in one shared business path. Preserve controller APIs, feature folders and shared request routes. A worker outage must leave local front desk operations available.

Depends on [BS-01](#bs-01).

### BS-15

- [ ] **Define a development-only direct provider simulator** · [Simulation controls](ui/Stayline-Booking-Sync.html#BS-15) · [Implementation plan](superpowers/plans/2026-12-23-booking-sync/bs-15-simulator.md)

Use fictional property grants, mappings and reservations. Cover creation, modification, cancellation, authorization failures, duplicates, outages and overbooking. Prevent any production access, external requests or real credentials. Use RabbitMQ locally alongside PostgreSQL in the future development setup.

Depends on [BS-14](#bs-14).

### BS-16

- [ ] **Plan RabbitMQ ordering, deduplication and recovery** · [Event sequence](ui/Stayline-Booking-Sync.html#BS-16) · [Implementation plan](superpowers/plans/2026-12-23-booking-sync/bs-16-durable-delivery.md)

Persist events durably before acknowledging receipt. Combine a transactional outbox with an idempotent inbox. Serialize events for each branch, provider and external reservation. Check revisions or fetch the latest state when order is uncertain. Retry transient failures, isolate exhausted messages and support safe replay.

Depends on [BS-14](#bs-14), [BS-15](#bs-15).

### BS-17

- [ ] **Import new, amended and cancelled bookings** · [Reservation timeline](ui/Stayline-Booking-Sync.html#BS-17) · [Implementation plan](superpowers/plans/2026-12-23-booking-sync/bs-17-reservation-changes.md)

Identify a booking by branch, provider, provider property and reservation ID. A duplicate or stale update makes no change. Recheck each affected night and apply amendments atomically. A cancellation releases inventory once. Preserve confirmed external conflicts and escalate changes to checked-in stays.

Depends on [BS-11](#bs-11), [BS-12](#bs-12), [BS-16](#bs-16).

### BS-18

- [ ] **Send current availability and reconcile missed changes** · [Availability delivery](ui/Stayline-Booking-Sync.html#BS-18) · [Implementation plan](superpowers/plans/2026-12-23-booking-sync/bs-18-availability.md)

Recompute after a booking, cancellation, walk-in, room closure or buffer change. Publish the newest count per branch, room type and night to connected channels. Suppress superseded updates. Periodically reconcile missed changes and retry failures. Display last success separately from delivery errors.

Depends on [BS-13](#bs-13), [BS-17](#bs-17).

## Front desk

### BS-19

- [ ] **Push branch-scoped alerts to authorized staff** · [Notification centre](ui/Stayline-Booking-Sync.html#BS-19) · [Implementation plan](superpowers/plans/2026-12-23-booking-sync/bs-19-notifications.md)

After commit, persist and deliver booking events using SignalR. Keep them visible until explicitly dismissed, including after refresh or reconnect. Retain history. Restrict details to authorized staff. Closing a notification never resolves its linked case.

Depends on [BS-01](#bs-01), [BS-17](#bs-17).

### BS-20

- [ ] **Preserve the external reservation and open a case** · [Conflict review](ui/Stayline-Booking-Sync.html#BS-20) · [Implementation plan](superpowers/plans/2026-12-23-booking-sync/bs-20-overbooking.md)

For insufficient stock, store the external confirmation without double-allocating a room. Stop affected online sales for the conflicting nights. Alert authorized staff and show the requested quantity, shortfall and alternatives. Record the resolution, recheck availability and resume only when safe. Never silently upgrade or cancel.

Depends on [BS-17](#bs-17), [BS-18](#bs-18), [BS-19](#bs-19).

## Verification & rollout

### BS-21

- [ ] **Verify the owner and front-desk journeys end to end** · [Acceptance scenarios](ui/Stayline-Booking-Sync.html#BS-21) · [Implementation plan](superpowers/plans/2026-12-23-booking-sync/bs-21-acceptance.md)

Exercise cross-branch isolation, mobile and keyboard navigation, failed grants, wizard cancellation, recovery, duplicate and out-of-order messages, a concurrent last-room walk-in, persistent alerts and disconnect with pending work. Measure provider receipt to visible alert and outbound confirmation separately.

Depends on [BS-04](#bs-04), [BS-10](#bs-10), [BS-20](#bs-20).

### BS-22

- [ ] **Leave live connections for a separate provider rollout** · [Future readiness](ui/Stayline-Booking-Sync.html#BS-22) · [Implementation plan](superpowers/plans/2026-12-23-booking-sync/bs-22-live-readiness.md)

For each provider confirm commercial access, required certification, official owner instructions, test credentials and a controlled pilot. Verify available permissions, masking and data retention. Keep real connections disabled until the specific provider has cleared its requirements.

Depends on [BS-21](#bs-21).

## Provider references

Use the [Agoda owner guide](https://www.partnerhub.agoda.com/how-do-i-manage-my-channel-manager-connection/) and [certification guide](https://developer.agoda.com/supply/docs/certification) when preparing a pilot. Confirm the required partner agreement with [Traveloka Connect](https://developer.connect.traveloka.com/) and the connection types with [Booking.com](https://developers.booking.com/connectivity/docs/connections-api/connections-overview). See [the readiness sheet](ui/Stayline-Booking-Sync.html#BS-22) for additional provider links.

## Artwork in the HTML reference

Provider names and marks identify sample channels. Logo sources include [Agoda](https://commons.wikimedia.org/wiki/File:Agoda_logo_2019.svg), [Booking.com](https://commons.wikimedia.org/wiki/File:Booking.com_logo.svg), [Traveloka](https://en.wikipedia.org/wiki/File:Traveloka_Primary_Logo.png), [Expedia](https://cdn.worldvectorlogo.com/logos/expedia.svg), [Trip.com](https://commons.wikimedia.org/wiki/File:Trip.com_logo.svg) and [Airbnb](https://commons.wikimedia.org/wiki/File:Airbnb_Logo_B%C3%A9lo.svg).

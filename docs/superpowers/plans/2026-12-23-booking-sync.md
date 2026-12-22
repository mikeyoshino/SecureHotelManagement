# Stayline Booking Sync Implementation Plan

> **For agentic workers**  
> When implementation is separately authorized, use the superpowers subagent-driven-development or executing-plans skill. Each numbered task has its own unchecked implementation plan. This document authorizes no changes to a hotel.

**Goal**  
Enable owners to connect a simulated direct booking provider per branch and keep reservations and online availability consistent with front-desk operations.

**Architecture**  
The Web host handles owner and staff interactions through its backend for frontend. The API owns branch authorization and inventory transactions. A separately deployable SecureManagement.BookingSync process handles provider traffic and recovery through RabbitMQ. SignalR announces committed changes to staff.

**Technology**  
C# and .NET 10, ASP.NET Core controllers, MediatR, FluentValidation, Blazor Interactive Server, OpenIddict, EF Core, PostgreSQL, RabbitMQ, SignalR and Playwright.

**Specification**  
Start with the [22-task checklist](../../booking-sync-tasks.md) and [offline UI reference](../../ui/Stayline-Booking-Sync.html#BS-02). The numbered plans below expand that scope. Examples use fictional branch records and dates.

## Global constraints

- Keep implementation work pending. The proposed first release covers BS-01 through BS-21 in a simulated environment. BS-22 is a readiness assessment for later provider-specific work.
- Retain controller-based endpoints and unversioned routes. Use the existing shared base request and keep route definitions with request models. Group each feature’s request, validation, handling and tests by owner and purpose.
- Keep Web dependent on Contracts. Modules own their data and use the shared kernel and contracts. Cross-module orchestration belongs in the API. BookingSync must not update reservation tables independently.
- Keep the branch as the operational tenant. Authorize each request, background job and notification subscription for the selected branch. Keep tenant data, grant secrets, hotel contact details and payment details out of diagnostic messages.
- Use EF Core code-first migrations and protect new branch records with the existing isolation model. Keep migration and seed startup limited to Development. Do not introduce stand-alone database scripts.
- Use one branch inventory pool across direct channels. Keep provider prices and payment handling outside outbound synchronization. Use hotel-local nights and record event instants consistently for ordering and audit.
- Use the existing Thai interface, shared modal and color system. The only provider card statuses are Connected and Not Connected. Keep the reason for a failed connection separate from the status.
- Run the future .NET processes locally in development. PostgreSQL and the proposed RabbitMQ service belong in Docker Compose. The current repository still runs without that broker.
- Update the [endpoint guard catalogue](../../endpoint-guards.md) for each controller action. Describe its permissions, model validation, database checks, concurrency and failure outcomes. Include the existing architecture, guard catalogue and route checks in the affected review.

## Review focus

| Failure to guard against | Required outcome | Owning plan |
| --- | --- | --- |
| An old tab receives branch data after a switch | Reject the obsolete context and discard late results | [BS-01 · Branch access](2026-12-23-booking-sync/bs-01-branch-access.md) |
| Two nights each have a free room but no valid continuous stay | Reject the impossible assignment before consuming stock | [BS-11 · Nightly inventory](2026-12-23-booking-sync/bs-11-nightly-inventory.md) |
| A worker restarts after a booking commit and before acknowledgement | Record one business effect and settle the redelivery | [BS-16 · Durable delivery](2026-12-23-booking-sync/bs-16-durable-delivery.md) |
| A delayed update arrives after inventory has fallen again | Restore the current count and retain the true last-success time | [BS-18 · Outbound availability](2026-12-23-booking-sync/bs-18-availability.md) |
| Staff dismiss an alert while another unresolved case blocks the same night | Preserve both the remaining obligation and the stop-sale | [BS-20 · Overbooking cases](2026-12-23-booking-sync/bs-20-overbooking.md) |

## Build order

Numbering follows the UI journey. The sequence below groups tasks by the capabilities needed for an integrated test. Each task distinguishes checklist dependencies from additional integration prerequisites. Test fixtures can stand in for later work during isolated checks.

### 1. Establish access

Validate existing staff access and add an authorized branch selection.

- [BS-01 · Branch access](2026-12-23-booking-sync/bs-01-branch-access.md) · [Reference](../../ui/Stayline-Booking-Sync.html#BS-01)

### 2. Prepare the three foundations

Build the branch connection store, nightly reservation model and standalone service boundary. These can be reviewed independently.

- [BS-02 · Provider cards](2026-12-23-booking-sync/bs-02-provider-cards.md) · [Reference](../../ui/Stayline-Booking-Sync.html#BS-02)
- [BS-11 · Nightly inventory](2026-12-23-booking-sync/bs-11-nightly-inventory.md) · [Reference](../../ui/Stayline-Booking-Sync.html#BS-11)
- [BS-14 · Service boundary](2026-12-23-booking-sync/bs-14-booking-sync-service.md) · [Reference](../../ui/Stayline-Booking-Sync.html#BS-14)

### 3. Prepare the owner and operator paths

Set up provider guidance, assignment, buffer settings and repeatable simulated property data.

- [BS-05 · Provider instructions](2026-12-23-booking-sync/bs-05-owner-instructions.md) · [Reference](../../ui/Stayline-Booking-Sync.html#BS-05)
- [BS-12 · Room assignment](2026-12-23-booking-sync/bs-12-room-assignment.md) · [Reference](../../ui/Stayline-Booking-Sync.html#BS-12)
- [BS-13 · Safety buffer](2026-12-23-booking-sync/bs-13-safety-buffer.md) · [Reference](../../ui/Stayline-Booking-Sync.html#BS-13)
- [BS-15 · Simulated provider](2026-12-23-booking-sync/bs-15-simulator.md) · [Reference](../../ui/Stayline-Booking-Sync.html#BS-15)

### 4. Verify property access and delivery

Check grants and the durable message path before using real reservation handlers.

- [BS-06 · Property verification](2026-12-23-booking-sync/bs-06-property-verification.md) · [Reference](../../ui/Stayline-Booking-Sync.html#BS-06)
- [BS-16 · Durable delivery](2026-12-23-booking-sync/bs-16-durable-delivery.md) · [Reference](../../ui/Stayline-Booking-Sync.html#BS-16)

### 5. Complete the mapping wizard

Confirm room pairs, handle missing inventory and agree the meaning of rate plans.

- [BS-07 · Room suggestions](2026-12-23-booking-sync/bs-07-room-matching.md) · [Reference](../../ui/Stayline-Booking-Sync.html#BS-07)
- [BS-08 · Create a room type](2026-12-23-booking-sync/bs-08-create-room-type.md) · [Reference](../../ui/Stayline-Booking-Sync.html#BS-08)
- [BS-09 · Rate plan mapping](2026-12-23-booking-sync/bs-09-rate-plans.md) · [Reference](../../ui/Stayline-Booking-Sync.html#BS-09)

### 6. Connect operations

Use fixture connections for history and disconnect checks. Then process reservations, availability and alerts before enabling first-time activation.

- [BS-03 · Manage a connection](2026-12-23-booking-sync/bs-03-connection-details.md) · [Reference](../../ui/Stayline-Booking-Sync.html#BS-03)
- [BS-04 · Disconnect safely](2026-12-23-booking-sync/bs-04-disconnect.md) · [Reference](../../ui/Stayline-Booking-Sync.html#BS-04)
- [BS-17 · Reservation changes](2026-12-23-booking-sync/bs-17-reservation-changes.md) · [Reference](../../ui/Stayline-Booking-Sync.html#BS-17)
- [BS-18 · Outbound availability](2026-12-23-booking-sync/bs-18-availability.md) · [Reference](../../ui/Stayline-Booking-Sync.html#BS-18)
- [BS-19 · Persistent notifications](2026-12-23-booking-sync/bs-19-notifications.md) · [Reference](../../ui/Stayline-Booking-Sync.html#BS-19)

### 7. Prove safe activation

Protect against overselling before an owner can activate synchronization. Complete the integrated acceptance rehearsal.

- [BS-20 · Overbooking cases](2026-12-23-booking-sync/bs-20-overbooking.md) · [Reference](../../ui/Stayline-Booking-Sync.html#BS-20)
- [BS-10 · Test and activate](2026-12-23-booking-sync/bs-10-activation.md) · [Reference](../../ui/Stayline-Booking-Sync.html#BS-10)
- [BS-21 · Acceptance checks](2026-12-23-booking-sync/bs-21-acceptance.md) · [Reference](../../ui/Stayline-Booking-Sync.html#BS-21)

### 8. Separate future rollout

Assess one provider at a time. This is outside the simulated release.

- [BS-22 · Live access gate](2026-12-23-booking-sync/bs-22-live-readiness.md) · [Reference](../../ui/Stayline-Booking-Sync.html#BS-22)

## Responsibility map

| Area | Current starting point | Planned responsibility |
| --- | --- | --- |
| Identity | [Membership reader](../../../src/Modules/SecureManagement.Identity/MembershipReader.cs) | Replace the single-membership assumption with explicit branch grants and a selected session. |
| API | [Hotel operations](../../../src/SecureManagement.Api/HotelOperations.cs) and [hotel behavior](../../../src/SecureManagement.Infrastructure/Behaviors/HotelBehavior.cs) | Enforce staff and service permissions, validation, tenant transactions and audit. |
| Contracts | [Shared base request](../../../src/SecureManagement.Contracts/Common/BaseRequest.cs) | Describe requests, responses, shared routes and stable message identities. |
| Web | [Room shell](../../../src/SecureManagement.Web/Features/Rooms/RoomShell.razor) and [shared controls](../../../src/SecureManagement.Web/Components) | Reuse the shell, modal, feedback and checklist controls. Separate the channel wizard, case views and notification history into feature folders. |
| Rooms | [Room setup](../../../src/SecureManagement.Api/Features/Rooms/SetupService.cs) | Own physical room configuration, eligible room types and each branch’s buffer policy. |
| Reservations | [Allocation](../../../src/Modules/SecureManagement.Reservations/Domain/Allocation.cs) and [front desk](../../../src/SecureManagement.Api/Features/Rooms/FrontDesk.cs) | Own commitments, physical assignments, local reservation effects, external identities and overbooking cases. |
| Channels | New module under src/Modules/SecureManagement.Channels | Own connections, mapping versions, synchronization history, receipt tracking and durable delivery records. |
| BookingSync | New host under src/SecureManagement.BookingSync | Own provider adapters, ordered work, retries and reconciliation. Keep the simulator behind an explicit development boundary. |
| Notifications | New module under src/Modules/SecureManagement.Notifications | Own durable alert identities, audience, history and dismissal. Web delivers updates to authorized staff. |
| Tests | [Unit and component tests](../../../tests/SecureManagement.Tests) and [integration tests](../../../tests/SecureManagement.IntegrationTests) | Exercise isolated decisions first, then actual PostgreSQL, RabbitMQ and browser behavior against test-only resources. |

## Proposed decisions to review

The team selected direct provider connections, simulated development, owner-confirmed suggestions, in-wizard room creation, room-type reservations, branch buffers, RabbitMQ, persistent alerts and manual overbooking resolution. The following details are proposed implementation choices.

- Start with one external room type per local type on each connection. Several rate plans may share that room type. Review genuine many-to-one products before relaxing this constraint.
- Save an explicitly confirmed new room type to branch inventory even if the owner later abandons connection setup. It remains unpublished through the new channel until activation. Cancelling the creation dialog itself changes nothing.
- Scope dismissal to one staff account across its sessions. Leave shared case resolution independent of dismissal.
- Use a separate service identity, versioned connections and branch-scoped jobs. The plans describe logical responsibilities, not provider contracts or a selected live credential mechanism.
- Measure receipt, local commit, visible alert and provider acknowledgement separately. No provider delivery guarantee or numeric latency target has been approved.

## Worked acceptance example

Orchid Bangkok has ten Deluxe King rooms available on each of two nights and protects two for local sales. The same eight are advertised across the connected channels. A two-room booking reduces physical availability to eight and the online count to six. Assigning rooms 301 and 302 leaves both counts unchanged.

An amendment to one room restores one unit for each night. A duplicate amendment has no effect. Cancellation restores the original ten available and eight published. A separate two-room request with only one unit remaining produces an unresolved case and zero online availability for the affected nights. Closing the alert leaves the case open.

## How to review a task

Read its checklist item and reference screen first. Follow the proposed file boundaries and run the named scenario against the existing behavior before making changes. When the feature is complete, run its targeted tests and related regressions, record the result, and review the isolated change before marking the parent task complete. The future live readiness review records evidence and a decision instead of a software change.

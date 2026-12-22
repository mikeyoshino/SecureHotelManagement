# BS-19 · Persistent notifications — Implementation Plan

> **For agentic workers**  
> Follow the [shared implementation plan](../2026-12-23-booking-sync.md) and its review rules if implementation is later authorized. All steps below are pending.

**Goal**  
Deliver relevant web alerts promptly and keep them visible until each recipient explicitly dismisses them.

**Architecture**  
Store durable notifications and per-user dismissal records in the branch transaction. SignalR tells the authorized Blazor session when to refresh its inbox. The database remains authoritative after reconnect.

**Technology**  
Blazor Interactive Server, SignalR, controller APIs and PostgreSQL.

**Specification**  
[Checklist item](../../../booking-sync-tasks.md#bs-19) · [Notification centre](../../../ui/Stayline-Booking-Sync.html#BS-19) · [Plan index](../2026-12-23-booking-sync.md)

## Scope and dependencies

After commit, persist and deliver booking events using SignalR. Keep them visible until explicitly dismissed, including after refresh or reconnect. Retain history. Restrict details to authorized staff. Closing a notification never resolves its linked case.

**Checklist dependencies**  
[BS-01 · Branch access](bs-01-branch-access.md) · [BS-17 · Reservation changes](bs-17-reservation-changes.md)

## Where the work belongs

[Web / RoomShell.razor](../../../../src/SecureManagement.Web/Features/Rooms/RoomShell.razor) · [Web / List.razor.cs](../../../../src/SecureManagement.Web/Features/Rooms/List.razor.cs) · [Web / CommandForm.cs](../../../../src/SecureManagement.Web/Features/Rooms/CommandForm.cs) · [Web / SessionStore.cs](../../../../src/SecureManagement.Web/Authentication/SessionStore.cs) · [Web / AppFeedback.razor](../../../../src/SecureManagement.Web/Components/AppFeedback.razor) · [Api / HotelOperations.cs](../../../../src/SecureManagement.Api/HotelOperations.cs)

Add a Notifications module, branch-scoped list and dismiss actions, a server-side notification subscription and a reusable Web alert stack with history. Add two-user browser and permission tests.

**Proposed work locations**

- Web · Features / Notifications / NotificationStack.razor
- Notifications · Persistence / NotificationsDbContext.cs
- Integration tests · NotificationDeliveryTests.cs

## Implementation steps

- [ ] **1. Establish the failing scenario.** Create one booking for two authorized receptionists. Close the alert for the first user, refresh both browsers and reconnect the second. Only the second user should still have a persistent alert.

- [ ] **2. Confirm the baseline.** Run the scenario in NotificationDeliveryTests.cs before adding the behavior. Record the first missing outcome and distinguish it from a failed test environment.

- [ ] **3. Record notification recipients.** Generate one notification per relevant committed event and recipient scope. Give each alert a stable identity, branch, safe booking reference, category, time and link. Exclude guest contacts and payment data from push messages.

- [ ] **4. Refresh the authorized inbox.** Authorize the connection from the current session. Send a minimal wake-up signal after commit. Load undismissed items through the BFF and deduplicate by alert identity. On reconnect recover any missed items, including those committed during initial loading.

- [ ] **5. Present persistent alerts.** Render distinct booking, amendment, cancellation, failure and conflict alerts using text and color. Support keyboard dismissal, mobile scrolling and a history link. Never auto-dismiss or remove an alert merely because the user viewed the booking.

- [ ] **6. Remember dismissal.** Persist dismissal against the recipient. Synchronize the change across that user’s tabs. If saving fails, keep the alert visible with retry guidance. On branch switch, logout or access loss, immediately clear subscriptions and cached content.

- [ ] **7. Verify behavior and recovery.** Test an offline browser, duplicate pushes, multiple tabs, two staff members and a revoked branch grant. Check that a rollback produces no notification and that closing a conflict notification leaves its case open.

- [ ] **8. Review the change.** Rerun the initial scenario and related regression tests. Record the results alongside BS-19, check the diff for unrelated changes and commit this task separately once reviewed.

## Completion evidence and handoff

Expose pending alerts, a consistent unread count and history. Reuse the same protected detail route from the toast and history. The existing periodic board refresh remains a fallback for room state.

---

Previous in build order · [BS-18 · Outbound availability](bs-18-availability.md)  
Next in build order · [BS-20 · Overbooking cases](bs-20-overbooking.md)

# BS-01 · Branch access — Implementation Plan

> **For agentic workers**  
> Follow the [shared implementation plan](../2026-12-23-booking-sync.md) and its review rules if implementation is later authorized. All steps below are pending.

**Goal**  
Give a hotel-group owner one sign-in with a separately authorized working branch.

**Architecture**  
Identity membership and token issuance, the API permission check and the Web session must agree on the same branch. Keep each existing hotel as the operational tenant.

**Technology**  
OpenIddict, ASP.NET Core controllers, Blazor Interactive Server and PostgreSQL.

**Specification**  
[Checklist item](../../../booking-sync-tasks.md#bs-01) · [Branch selector](../../../ui/Stayline-Booking-Sync.html#BS-01) · [Plan index](../2026-12-23-booking-sync.md)

## Scope and dependencies

The owner can switch between authorized branches. The API rechecks active membership and permission on every operation. Switching clears branch data, drafts and subscriptions. An unauthorized branch ID exposes no provider, room or guest data.

This is the starting task. Preserve the existing single-branch experience for staff with one grant.

## Where the work belongs

[Identity / MembershipReader.cs](../../../../src/Modules/SecureManagement.Identity/MembershipReader.cs) · [Identity / StaffDbContext.cs](../../../../src/Modules/SecureManagement.Identity/Persistence/StaffDbContext.cs) · [Identity / AuthorizationController.cs](../../../../src/Modules/SecureManagement.Identity/Controllers/AuthorizationController.cs) · [Api / HotelOperations.cs](../../../../src/SecureManagement.Api/HotelOperations.cs) · [Web / SessionStore.cs](../../../../src/SecureManagement.Web/Authentication/SessionStore.cs) · [Web / RoomShell.razor](../../../../src/SecureManagement.Web/Features/Rooms/RoomShell.razor)

Add a branch selector to the shared Web shell, an Identity group membership migration and branch permission definitions in Contracts. Cover membership, session, role and tenant isolation tests.

**Proposed work locations**

- Web · Features / Branches / BranchSelector.razor
- Identity · BranchGrantService.cs
- Integration tests · BranchAccessTests.cs

## Implementation steps

- [ ] **1. Establish the failing scenario.** Give one owner Bangkok and Phuket access and a receptionist only Bangkok access. Demonstrate that the current single-membership lookup cannot issue the correct session for the owner.

- [ ] **2. Confirm the baseline.** Run the scenario in BranchAccessTests.cs before adding the behavior. Record the first missing outcome and distinguish it from a failed test environment.

- [ ] **3. Migrate memberships.** Preserve current hotel identifiers and staff memberships. Associate a hotel with its group and record owner grants explicitly. Do not convert existing managers into group owners during migration.

- [ ] **4. Choose the sign-in branch.** Have Identity list only allowed properties before issuing a hotel-scoped token. Select the sole permitted branch automatically. Deny a session with no active grant. Require owner authority for connection changes and separate front-desk permissions for bookings and cases. Update sign-in, authorization and refresh handling together. A refreshed token must retain a valid selection or require the user to choose again.

- [ ] **5. Replace the branch session.** On switch, validate the selected grant again, replace the server-side session and invalidate the previous branch context. Prompt before discarding drafts. Drop previous subscriptions, cancel pending reads and ignore late responses from the old branch.

- [ ] **6. Enforce the tenant boundary.** Recheck the current membership and branch claim on each API operation. Keep the database tenant scoped to the selected branch. Audit successful switches and denied access without recording guest information.

- [ ] **7. Verify behavior and recovery.** Switch with two browser tabs open, revoke a grant while a drawer is open and request a known room from the former branch. The previous session cannot read, write or receive alerts. Existing single-branch staff still sign in normally.

- [ ] **8. Review the change.** Rerun the initial scenario and related regression tests. Record the results alongside BS-01, check the diff for unrelated changes and commit this task separately once reviewed.

## Completion evidence and handoff

Downstream features receive one authorized branch, an actor and allowed actions. If a switch fails, show a branch selection or sign-in screen before rendering any hotel data.

---

Next in build order · [BS-02 · Provider cards](bs-02-provider-cards.md)

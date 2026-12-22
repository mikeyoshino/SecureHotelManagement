# BS-02 · Provider cards — Implementation Plan

> **For agentic workers**  
> Follow the [shared implementation plan](../2026-12-23-booking-sync.md) and its review rules if implementation is later authorized. All steps below are pending.

**Goal**  
Show the owner which direct booking channels are working for the selected branch.

**Architecture**  
A branch-scoped read returns one card per catalog entry. The owner page consumes a summary and never receives provider credentials.

**Technology**  
OpenIddict, ASP.NET Core controllers, Blazor Interactive Server and PostgreSQL.

**Specification**  
[Checklist item](../../../booking-sync-tasks.md#bs-02) · [Provider list](../../../ui/Stayline-Booking-Sync.html#BS-02) · [Plan index](../2026-12-23-booking-sync.md)

## Scope and dependencies

Show six logo cards, the branch’s property ID, mapped room count, last successful sync with local time zone and the correct actions. Filter by Connected or Not Connected. Incomplete setup and connection errors use Not Connected with a specific recovery hint. Never show third-party manager options.

**Checklist dependencies**  
[BS-01 · Branch access](bs-01-branch-access.md)

## Where the work belongs

[Web / RoomShell.razor](../../../../src/SecureManagement.Web/Features/Rooms/RoomShell.razor) · [Web / SidebarGroup.razor](../../../../src/SecureManagement.Web/Components/SidebarGroup.razor) · [Web / AppFeedback.razor](../../../../src/SecureManagement.Web/Components/AppFeedback.razor) · [Contracts / BaseRequest.cs](../../../../src/SecureManagement.Contracts/Common/BaseRequest.cs) · [Api / Program.cs](../../../../src/SecureManagement.Api/Program.cs)

Create a Channels module for connection records and their code-first migration. Add a list feature in API and Contracts, then place the provider grid and reusable card in the Web BookingChannels feature. Add card rendering and branch query tests.

**Proposed work locations**

- Web · Features / BookingChannels / ProviderCard.razor
- Channels · Persistence / ChannelsDbContext.cs
- Unit and component tests · ProviderCardTests.cs

## Implementation steps

- [ ] **1. Establish the failing scenario.** Start with two branches sharing Agoda but with different connection states and last success times. Capture the expected six cards for each branch, including providers with no record.

- [ ] **2. Confirm the baseline.** Run the scenario in ProviderCardTests.cs before adding the behavior. Record the first missing outcome and distinguish it from a failed test environment.

- [ ] **3. Register the connection store.** Register the module with the existing tenant transaction and development migration path. Give each branch and provider a single current connection record with a version, lifecycle state and separate success timestamps. Protect all operational records with the branch boundary.

- [ ] **4. Build the channel list.** Add a Settings entry with the Thai title ช่องทางการจอง. List Agoda, Booking.com, Traveloka, Expedia, Trip.com and Airbnb with local logos, readable names, property ID, mapping count and last successful sync in branch time. Use an empty marker before any success.

- [ ] **5. Translate connection state.** Display only Connected or Not Connected. Map unfinished authorization, failed setup, confirmed connection failure and disconnect to Not Connected. Explain a failure separately. Preserve the previous success time during retries. Distinguish a list load failure from a disconnected property.

- [ ] **6. Expose permitted actions.** Filter by status and search by provider name. Show Connect or Resume for an unfinished setup, and Manage and Disconnect for an active link. Offer recovery for a failed link without creating a second connection.

- [ ] **7. Verify behavior and recovery.** Check that counts, keyboard navigation, narrow layouts and a failed refresh. Switch branches during a slow request and check that no card from the first branch reappears.

- [ ] **8. Review the change.** Rerun the initial scenario and related regression tests. Record the results alongside BS-02, check the diff for unrelated changes and commit this task separately once reviewed.

## Completion evidence and handoff

The selected card supplies a branch-bound connection reference and version to the next screen. Keep the list mounted while a modal loads or reports an error.

---

Previous in build order · [BS-01 · Branch access](bs-01-branch-access.md)  
Next in build order · [BS-11 · Nightly inventory](bs-11-nightly-inventory.md)

# BS-05 · Provider instructions — Implementation Plan

> **For agentic workers**  
> Follow the [shared implementation plan](../2026-12-23-booking-sync.md) and its review rules if implementation is later authorized. All steps below are pending.

**Goal**  
Explain precisely what an owner needs to prepare before connecting each provider.

**Architecture**  
Use provider-specific guidance in a shared five-step wizard. The first release demonstrates the owner's actions with fictional permissions and property identifiers.

**Technology**  
Blazor Interactive Server, controller APIs, MediatR and the simulated provider catalog.

**Specification**  
[Checklist item](../../../booking-sync-tasks.md#bs-05) · [Setup · 1 of 5](../../../ui/Stayline-Booking-Sync.html#BS-05) · [Plan index](../2026-12-23-booking-sync.md)

## Scope and dependencies

Explain where to authorize the connection and find the identifier for each provider. Include guidance on existing connections. Use sample properties and simulated grants only. Never request a portal password, OTP or API secret.

**Checklist dependencies**  
[BS-02 · Provider cards](bs-02-provider-cards.md)

## Where the work belongs

[Web / AppModal.razor](../../../../src/SecureManagement.Web/Components/AppModal.razor) · [Web / SidebarGroup.razor](../../../../src/SecureManagement.Web/Components/SidebarGroup.razor) · [Web / SetupPanel.razor](../../../../src/SecureManagement.Web/Features/Rooms/SetupPanel.razor)

Create a provider guidance catalog and a preparation step within Web BookingChannels. Define a simulated permission response in Contracts. Test each provider guide and the Thai copy on mobile.

**Proposed work locations**

- Web · Features / BookingChannels / Setup / ProviderInstructions.razor
- Web · Features / BookingChannels / Setup / ProviderGuideCatalog.cs
- Unit and component tests · ProviderInstructionsTests.cs

## Implementation steps

- [ ] **1. Establish the failing scenario.** Open all six cards and check that each names the correct portal, identifier and required owner action. Verify there is no intermediary selector or credential form.

- [ ] **2. Confirm the baseline.** Run the scenario in ProviderInstructionsTests.cs before adding the behavior. Record the first missing outcome and distinguish it from a failed test environment.

- [ ] **3. Explain the Agoda setup.** For Agoda show the selected branch, how to locate its property ID beside its name, and the Partner Portal channel manager setting. Make clear that choosing Stayline there would require prior provider approval. Do not direct an owner to disconnect a working provider for the demo.

- [ ] **4. Tailor the other guides.** For Booking.com show the property connection request and required permissions. For Traveloka show TERA and confirmation of the hotel code with the account team. For Expedia and Trip.com show the property reference and connectivity settings. For Airbnb identify host authorization and listing IDs separately.

- [ ] **5. Simulate permission outcomes.** Offer simulated approval and pending outcomes. Mark the whole exercise as fictional. Keep the chosen provider and branch visible across the wizard. Clear dependent decisions whenever either changes.

- [ ] **6. Preserve the wizard context.** Carry only the chosen direct provider and grant scenario to property verification. Back and Cancel must preserve the previous working connection and avoid accidental data loss.

- [ ] **7. Verify behavior and recovery.** Complete the step with keyboard controls in Thai. Confirm no real authentication, access token, password, OTP, payment information or external submission occurs. Verify each guidance link against the provider readiness sheet.

- [ ] **8. Review the change.** Rerun the initial scenario and related regression tests. Record the results alongside BS-05, check the diff for unrelated changes and commit this task separately once reviewed.

## Completion evidence and handoff

The next step knows which identifier to request. Refresh the provider instructions during each future onboarding review because the portal steps may change.

---

Previous in build order · [BS-14 · Service boundary](bs-14-booking-sync-service.md)  
Next in build order · [BS-12 · Room assignment](bs-12-room-assignment.md)

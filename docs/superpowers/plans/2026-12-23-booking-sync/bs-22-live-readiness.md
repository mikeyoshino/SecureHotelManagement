# BS-22 · Live access gate — Implementation Plan

> **For agentic workers**  
> Follow the [shared implementation plan](../2026-12-23-booking-sync.md) and its review rules if implementation is later authorized. All steps below are pending.

**Goal**  
Define what must be proven before one real provider can be activated for a pilot property.

**Architecture**  
This is a future readiness decision for each provider. Keep live paths disabled while recording commercial, operational and technical evidence separately from the simulated release.

**Technology**  
Provider documentation, partner agreements and operational readiness evidence.

**Specification**  
[Checklist item](../../../booking-sync-tasks.md#bs-22) · [Future readiness](../../../ui/Stayline-Booking-Sync.html#BS-22) · [Plan index](../2026-12-23-booking-sync.md)

## Scope and dependencies

For each provider confirm commercial access, required certification, official owner instructions, test credentials and a controlled pilot. Verify available permissions, masking and data retention. Keep real connections disabled until the specific provider has cleared its requirements.

**Checklist dependencies**  
[BS-21 · Acceptance checks](bs-21-acceptance.md)

## Where the work belongs

[Api / Program.cs](../../../../src/SecureManagement.Api/Program.cs) · [Web / Program.cs](../../../../src/SecureManagement.Web/Program.cs) · [Api / DevelopmentDatabase.cs](../../../../src/SecureManagement.Api/DevelopmentDatabase.cs) · [Identity / IdentityModule.cs](../../../../src/Modules/SecureManagement.Identity/IdentityModule.cs) · [Tests / DevelopmentStartupTests.cs](../../../../tests/SecureManagement.Tests/DevelopmentStartupTests.cs)

Prepare a provider readiness record, owner guide, cutover checklist and rollback procedure under documentation. Any live adapter, production host configuration or real property connection belongs to separately authorized work.

**Proposed work locations**

- Documentation · Provider readiness dossier
- Documentation · Pilot and recovery checklist
- Review record · Provider pilot readiness review

## Readiness review steps

- [ ] **1. Define the refusal case.** Attempt to select live access with a missing agreement, expired grant or incomplete production readiness record in a future test environment. Specify that the connection must remain unavailable and the simulator must never impersonate a certified provider.

- [ ] **2. Verify the starting evidence.** Identify exactly which onboarding evidence is simulated, which has been verified by the provider and which is missing.

- [ ] **3. Collect onboarding evidence.** Record the provider, target property, onboarding contact, supported permission scopes, identifiers, mapping model, event delivery method, historical booking coverage and availability restrictions. Verify each fact against the current provider documentation and agreement at that time.

- [ ] **4. Verify each provider separately.** For Agoda check certification and property authorization. For Booking.com confirm connection permissions. For Traveloka confirm the hotel code and activation process. Review Expedia, Trip.com and Airbnb independently, especially listing-based inventory and shared rate plans.

- [ ] **5. Assess operational readiness.** Document the production prerequisites separately, including key custody, service identity, web endpoints, recovery, monitoring, data handling and support ownership. Retain the existing Development-only restriction until a production deployment design is approved.

- [ ] **6. Prepare the cutover.** Plan one pilot branch. Inventory all existing connections and reservations, agree a cutoff with the former provider, compare outstanding stays, establish a provider cursor and reconcile before publishing. Define who can pause the cutover if counts diverge.

- [ ] **7. Rehearse recovery.** Rehearse lost access, wrong property, stale inventory and delayed cancellation using test accounts only. Verify rollback starts by preventing competing writers, captures missed changes, restores the previously agreed operating procedure and obtains a final stock comparison.

- [ ] **8. Record the decision.** Attach the evidence and owner for each outstanding item. Keep unapproved properties disabled.

## Completion evidence and handoff

Produce a separate proceed or hold decision for each provider with named evidence owners, remaining gaps and a rollback contact. No production credentials, deployment or live booking changes are part of this planning task.

---

Previous in build order · [BS-21 · Acceptance checks](bs-21-acceptance.md)  
[Return to the plan index](../2026-12-23-booking-sync.md)

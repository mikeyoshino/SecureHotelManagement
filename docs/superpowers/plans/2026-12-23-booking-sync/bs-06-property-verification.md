# BS-06 · Property verification — Implementation Plan

> **For agentic workers**  
> Follow the [shared implementation plan](../2026-12-23-booking-sync.md) and its review rules if implementation is later authorized. All steps below are pending.

**Goal**  
Prevent a valid-looking property number from connecting the wrong hotel.

**Architecture**  
Treat the identifier as a lookup hint. The API must verify the property, the provider grant and the owner’s branch separately before returning any mapping data.

**Technology**  
Blazor Interactive Server, controller APIs, MediatR and the simulated provider catalog.

**Specification**  
[Checklist item](../../../booking-sync-tasks.md#bs-06) · [Setup · 2 of 5](../../../ui/Stayline-Booking-Sync.html#BS-06) · [Plan index](../2026-12-23-booking-sync.md)

## Scope and dependencies

Use the simulated grant to verify property access and a trusted branch association. Show the returned property name and ID for confirmation. Reject a mismatched, unapproved or already-linked property without disclosing another branch. A typed ID alone never grants access.

**Checklist dependencies**  
[BS-05 · Provider instructions](bs-05-owner-instructions.md)

**Additional integration checks**  
[BS-15 · Simulated provider](bs-15-simulator.md). Use a fixture for isolated design checks until these capabilities are ready.

## Where the work belongs

[Api / HotelOperations.cs](../../../../src/SecureManagement.Api/HotelOperations.cs) · [Web / SessionTokenHandler.cs](../../../../src/SecureManagement.Web/Authentication/SessionTokenHandler.cs) · [Contracts / BaseRequest.cs](../../../../src/SecureManagement.Contracts/Common/BaseRequest.cs) · [Infrastructure / TenantTransaction.cs](../../../../src/SecureManagement.Infrastructure/Tenancy/TenantTransaction.cs)

Add a VerifyProperty feature and a branch-scoped verified property record in Channels. Create the Web verification step and a provider verification adapter. Cover duplicate claims, stale grants and lookup privacy in integration tests.

**Proposed work locations**

- Web · Features / BookingChannels / Setup / VerifyProperty.razor
- API · Features / BookingChannels / VerifyProperty / VerifyPropertyHandler.cs
- Integration tests · PropertyVerificationTests.cs

## Implementation steps

- [ ] **1. Establish the failing scenario.** Use a Bangkok owner with a Phuket sample code, a valid Bangkok code with a pending grant and an already-linked property. All three must fail before any provider catalog is disclosed.

- [ ] **2. Confirm the baseline.** Run the scenario in PropertyVerificationTests.cs before adding the behavior. Record the first missing outcome and distinguish it from a failed test environment.

- [ ] **3. Validate the property reference.** Accept the appropriate property or listing reference as text. Apply provider-specific length and format rules, preserving significant leading zeros. Obtain the branch from the authenticated context and validate the current setup permission.

- [ ] **4. Verify the provider grant.** Query the simulator for the provider's canonical identifier, authorized property, grant state, account and granted operations. Require reservation access and the ability to publish availability. Compare with a trusted branch association established separately from the entered value.

- [ ] **5. Confirm the correct branch.** Show the verified property name and identifier alongside the selected branch. Require confirmation. Use the same safe failure message for an unknown property and a property belonging to someone else. Explain pending authorization without exposing other accounts.

- [ ] **6. Protect the binding.** Bind the verification result to the branch, owner, provider, external identifier, grant and draft version. Prevent competing claims with a database uniqueness rule for the provider’s actual identifier scope. Permit a reconnect to the same verified branch after review.

- [ ] **7. Verify behavior and recovery.** Race two requests for the same property. Confirm just one binding survives. Change the grant after verification, then attempt activation and verify access is checked again.

- [ ] **8. Review the change.** Rerun the initial scenario and related regression tests. Record the results alongside BS-06, check the diff for unrelated changes and commit this task separately once reviewed.

## Completion evidence and handoff

Return a verified reference for retrieving rooms and plans. Keep declined, expired or mismatched requests Not Connected. Use the simulated fixture until the dedicated provider simulator is available.

---

Previous in build order · [BS-15 · Simulated provider](bs-15-simulator.md)  
Next in build order · [BS-16 · Durable delivery](bs-16-durable-delivery.md)

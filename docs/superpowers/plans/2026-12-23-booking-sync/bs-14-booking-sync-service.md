# BS-14 · Service boundary — Implementation Plan

> **For agentic workers**  
> Follow the [shared implementation plan](../2026-12-23-booking-sync.md) and its review rules if implementation is later authorized. All steps below are pending.

**Goal**  
Run SecureManagement.BookingSync independently so front-desk operations can continue through a provider or broker outage.

**Architecture**  
The controller API owns business writes and the branch transaction. BookingSync performs provider communication, message consumption and reconciliation through a narrowly authorized service identity.

**Technology**  
The .NET BookingSync host, controller APIs, RabbitMQ and PostgreSQL.

**Specification**  
[Checklist item](../../../booking-sync-tasks.md#bs-14) · [Deployment diagram](../../../ui/Stayline-Booking-Sync.html#BS-14) · [Plan index](../2026-12-23-booking-sync.md)

## Scope and dependencies

Separate provider delivery and reconciliation from the Web and API hosts. Use authenticated service access scoped to the branch. Keep reservation and inventory rules in one shared business path. Preserve controller APIs, feature folders and shared request routes. A worker outage must leave local front desk operations available.

**Checklist dependencies**  
[BS-01 · Branch access](bs-01-branch-access.md)

## Where the work belongs

[Api / Program.cs](../../../../src/SecureManagement.Api/Program.cs) · [Api / HotelOperations.cs](../../../../src/SecureManagement.Api/HotelOperations.cs) · [Identity / IdentityModule.cs](../../../../src/Modules/SecureManagement.Identity/IdentityModule.cs) · [Infrastructure / HotelBehavior.cs](../../../../src/SecureManagement.Infrastructure/Behaviors/HotelBehavior.cs) · [Infrastructure / TenantTransaction.cs](../../../../src/SecureManagement.Infrastructure/Tenancy/TenantTransaction.cs) · [Tests / ArchitectureTests.cs](../../../../tests/SecureManagement.Tests/ArchitectureTests.cs)

Add the BookingSync host to the solution, its configuration, health reporting and feature folders. Add service contracts and protected controller operations. Update Compose and local startup documentation for RabbitMQ alongside PostgreSQL.

**Proposed work locations**

- BookingSync · Program.cs
- API · Controllers / BookingSyncController.cs
- Integration tests · BookingSyncHostTests.cs

## Implementation steps

- [ ] **1. Establish the failing scenario.** Start Web and API without the worker or broker. Record a local booking and confirm the desk still operates. An unavailable worker should appear as a delivery issue, not block a database transaction.

- [ ] **2. Confirm the baseline.** Run the scenario in BookingSyncHostTests.cs before adding the behavior. Record the first missing outcome and distinguish it from a failed test environment.

- [ ] **3. Separate process responsibilities.** Give the new host a separate executable, configuration, cancellation lifecycle and deployment identity. Keep Web dependent only on Contracts. Keep provider SDKs and broker concerns out of the room domain and all browser components.

- [ ] **4. Authorize background work.** Define distinct service permissions for retrieving work, submitting changes and reporting delivery. Authenticate the worker separately from staff. Resolve each job to a server-owned connection and branch. Record a service actor and correlation details without borrowing a staff session or bypassing tenant checks. The API owns access to the work records. BookingSync requests time-limited claims on eligible records, then reports the broker or provider outcome. Expired claims must be recoverable by another instance.

- [ ] **5. Expose operating health.** Add independent readiness for the broker, provider adapter and API, plus liveness and oldest pending work. Keep secrets out of logs. Make shutdown stop new deliveries, finish safe work and return unfinished work for retry.

- [ ] **6. Document restarts.** Document startup order, individual restarts and local troubleshooting. Keep the current development-only host restriction. Plan API-owned migrations and development seeding once, never from every worker replica.

- [ ] **7. Verify behavior and recovery.** Prove that a worker cannot change a connection, read arbitrary guest records or operate on another branch by substituting a job identifier. Restart it while the desk stays signed in. Verify a second worker can join without changing the API configuration.

- [ ] **8. Review the change.** Rerun the initial scenario and related regression tests. Record the results alongside BS-14, check the diff for unrelated changes and commit this task separately once reviewed.

## Completion evidence and handoff

The next tasks receive a runnable isolated service boundary, a service identity and health signals. No provider is contacted until the simulated adapter is configured.

---

Previous in build order · [BS-11 · Nightly inventory](bs-11-nightly-inventory.md)  
Next in build order · [BS-05 · Provider instructions](bs-05-owner-instructions.md)

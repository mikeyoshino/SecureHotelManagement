# Endpoint guards for the hotel PMS

This guide covers 38 hotel operations and 13 session, identity and development controller actions. It describes what the server currently enforces. The last section identifies limits worth reviewing. A hidden button alone gives no API protection.

[Room board](#room-board-and-inventory) · [Setup](#room-setup) · [Housekeeping](#housekeeping) · [Repairs](#repairs-and-closures) · [Reservations](#reservations) · [Stays](#stays) · [Sign-in](#sessions-identity-and-development) · [Database](#postgresql-constraints) · [Gaps](#gaps-to-review)

## Guards shared by hotel operations

1. **Access token and membership.** OpenIddict validates the bearer token, audience and token entry. The API requires the `hotel-api` scope and nonempty GUIDs for `sub` and `hotel`. A database lookup must find exactly one active membership for the user across all hotels, with a recognized role and the same hotel. Current membership determines permissions. The server derives actor and tenant IDs.
2. **Binding and validation.** ASP.NET Core binds route, query and JSON fields. Invalid model state, including malformed typed values or missing required bodies, returns 400. A route that fails the `guid` constraint does not match. The MediatR behavior checks the operation permission again and runs registered FluentValidation rules. Most field and state checks below run in handlers and domain methods. Default values on input records can satisfy a rule even if the client omitted the field.
3. **Visibility.** `Board` means `View` or `Assigned`. `View` covers the hotel's rooms. `Assigned` limits a housekeeper to rooms with an open job assigned to them, including suspended jobs and those awaiting inspection. Reassignment or closing the job removes that visibility. A room outside scope is treated as missing.
4. **Data isolation.** Operational EF contexts share one PostgreSQL repeatable-read transaction with a transaction-local `app.tenant_id`, EF tenant filters and forced row-level security. Identity uses its own store. A failed write rolls back operational changes, including audit rows.

[API access](../src/SecureManagement.Api/HotelOperations.cs) · [Membership](../src/Modules/SecureManagement.Identity/MembershipReader.cs) · [Permissions](../src/SecureManagement.Contracts/Rooms/StaffPermissions.cs) · [Pipeline](../src/SecureManagement.Infrastructure/Behaviors/HotelBehavior.cs) · [Scope](../src/SecureManagement.Api/Features/Rooms/RoomScope.cs) · [Transaction](../src/SecureManagement.Infrastructure/Tenancy/TenantTransaction.cs)

| Role | Permission names used below |
|---|---|
| Manager | View, Create, Setup, Assign, Work, Inspect, Report, Repair, Guests, Cancel |
| FrontDesk | View, Guests, Report |
| Supervisor | View, Assign, Work, Inspect, Report |
| Housekeeper | Assigned, Work, Report |
| Maintenance | View, Report, Repair |
| Viewer | View |

### Additional rules for all 30 stamped POST actions

These apply to **every row** under setup, housekeeping, repairs, closures, reservations and stays. The two POSTs in the board and inventory table have their own rules.

- **Model.** `Data` and `Stamp` must exist. `Stamp.RequestId` must be a nonempty GUID. `Stamp.Rooms` must be an array of non-null entries with unique nonempty room IDs and versions ≥ 0. An empty array passes structural validation. `RoomId` must be nonempty except for setup.
- **Access.** The controller and MediatR operation require Board. The writer loads visible state, resolves any nonempty `RoomId`, then enforces the narrower permission in the table. An invisible ID can produce 404 before a missing capability produces 403.
- **Retry.** A receipt is keyed by hotel, actor and request ID. After the access checks, the same serialized operation and request return the saved result. Reusing the key with different content causes 409. Concurrent first submissions may still conflict.
- **Concurrency.** The writer resolves all supplied room IDs, locks those rows in ID order with `FOR UPDATE`, then refreshes the clock. Before commit it requires the matching version of every existing room actually touched, including the primary room and affected related rooms. An omitted or stale required version fails the operation. Extra visible rooms may be locked without a version check if untouched. New rooms start at version zero.
- **Commit.** The writer advances touched existing room versions and records a per-room before/after transition, one operation audit and one receipt in the same transaction. The result contains the resource ID, touched versions and any notice. An operation can succeed with a notice that inspection is pending.

[Request models](../src/SecureManagement.Contracts/Rooms) · [Validators and handlers](../src/SecureManagement.Api/Features) · [Writer](../src/SecureManagement.Api/Features/Rooms/RoomWriter.cs) · [Hotel snapshot](../src/SecureManagement.Api/Features/Rooms/HotelData.cs)

### Response codes

| HTTP | Meaning for hotel endpoints |
|---|---|
| 400 | Binding, FluentValidation or an explicit invalid-input failure |
| 401 | Missing or invalid authentication |
| 403 | Permission, membership, assignee or inspector check failed |
| 404 | Missing or hidden room, reference, job, allocation or current stay, or an unmatched route |
| 409 | Default business conflict, stale version, request ID reuse, EF concurrency, serialization or deadlock. The handler also maps unique, exclusion and foreign-key violations wrapped by EF to 409. |
| 500 | Unmapped exception. In particular, a deferred constraint violation raised directly at commit can miss the EF exception mapping. |

The [exception handler](../src/SecureManagement.Api/ApiErrors.cs) returns Problem Details for mapped exceptions. Some domain checks use 409 even when triggered by form fields. Identity forms and protocol responses follow separate rules.

## Room board and inventory

| Endpoint | Permission | Request checks | Database and business checks |
|---|---|---|---|
| `GET /api/rooms` | Board | No arguments | Visible rooms only, sorted by number. Returns ID and number, including inactive and incomplete rooms. |
| `GET /api/rooms/{id:guid}` | Board | GUID route | Match visible room by ID or return 404. Returns ID and number. |
| `POST /api/rooms` | Create | `Number` is trimmed and uppercased invariantly, then checked for 1–32 characters and no control characters. Domain creation also requires a hotel ID. | Unique number per hotel enforced at insert. Creates an unconfigured room and audits it. Returns 201. No write stamp, setup revision or retry receipt. |
| `GET /api/rooms/board` | Board | `BoardFilter` accepts building, floor, search, queue, status, page and tiles. Search is trimmed and case-insensitive across number, type, task and worker. | Scope first. Housekeepers are forced to Mine. Mine requires Work and prioritizes urgent assigned rooms. Inspect requires Inspect and pending review. Assign requires Assign and active, configured, non-clean, non-OOO rooms. Counts precede the status filter. Table pages clamp to range with eight rows each. Tiles return all matches. |
| `GET /api/rooms/board/revision` | Board | No arguments | Digest of local date, permissions, visible IDs, versions and overdue flags. Includes live holds for Guests, worker choices for Assign and setup revision for Setup. Returns no guest records. |
| `GET /api/rooms/{id:guid}/board` | Board | GUID route | Visible room required. Workers require Assign. Repair details and closure ticket ID require Repair. Closure reason requires Repair or Guests. Only Guests get active bookings, guest contacts and alternative rooms. Alternatives are active, configured and outside OOO. Availability is rechecked on write. |
| `GET /api/rooms/setup` | Setup | No arguments | Rechecks Setup. Returns hotel catalog, room details, links, versions, settings revision and inspection policy with its own revision. |
| `POST /api/rooms/quote` | Guests | `RoomId` and `BookingInput`. Default arrival searches the next 365 candidate nights starting today for a one-night stay in the requested room. Applies booking limits below. No contact or stamp required. | Requested room must exist and be first in the result. Requires enough available rooms of its type, ordered by requested room then ordinal number. Returns versions, rates, OOS warnings, currency and sum of nightly rates × nights. Creates no hold. |

`Ready` means active, configured with floor and type, vacant, in service and latest job Clean. Occupancy comes from an unended stay. Waiting includes Dirty and Rework. InProgress adds Cleaning. Other filters include Occupied, Overdue, Inactive, Incomplete and exact cleaning state or service mode. Unknown queue names fall back to the visible set. Unknown statuses generally give zero results.

[Basic room handlers](../src/Modules/SecureManagement.Rooms/Features) · [Board reader and action visibility](../src/SecureManagement.Api/Features/Rooms/BoardReader.cs)

## Room setup

All eight actions require **Setup** and the stamped rules. `Stamp.Revision` must match hotel settings. Success increments that revision. For catalog saves, a blank GUID creates and a nonempty ID must resolve in the correct catalog. A name must be nonblank and at most 100 characters before trimming.

**Capacity and price** require 1–100 adults, 0–100 children and a rate from 0 through 100,000,000 with at most two decimal places of precision. Room overrides inherit from the type when null. Each supplied amenity list must contain distinct existing hotel IDs. Effective capacity must cover every active allocation in the room.

**Deactivation** blocks active allocations, an unended stay, a current closure, an open cleaning job or an incomplete repair. Active allocations include every Confirmed or InHouse allocation and Held allocations whose expiry is still in the future.

| Endpoint | Model checks | Database and business checks |
|---|---|---|
| `POST /api/room-setup/save-building` | `SetupItem` name rule. Integer order. | Create or update building. Touch all rooms on its floors. |
| `POST /api/room-setup/save-floor` | `SetupItem` name rule. Integer order and building ID. | Building must exist. Create or update floor and touch rooms on it. |
| `POST /api/room-setup/save-amenity` | `SetupItem` name rule. | Create or update amenity. No per-room version advance for a rename. |
| `POST /api/room-setup/save-room-type` | `SetupItem` name, capacity and price rules. Beds nonblank, at most 200 characters. Non-null amenity list. | Resolve amenities. Check effective capacity and inactive-room state for every room of this type and touch each room. |
| `POST /api/room-setup/remove-setup-item` | `ItemKey.Id` | Resolve building, floor, type or amenity. Reject use in policy types, room amenities, room type or floor references, type amenities or floor building references. |
| `POST /api/room-setup/save-room` | `RoomInput` uses the normalized number rule. Notes non-null and at most 1,000 characters. Connected IDs non-null, distinct and exclude self. Optional overrides follow the capacity, price and amenity rules. | Floor, type, connected rooms and existing room on edit must resolve. Enforce capacity, per-hotel number uniqueness and deactivation rules. Add or remove ordered links and touch both changed endpoints. |
| `POST /api/room-setup/retire-room` | `ItemKey.Id` | Existing room must pass deactivation checks. Marks inactive and retains history. |
| `POST /api/room-setup/save-policy` | `PolicyInput` mode Strict, Standard or Selective. Types non-null. Selective requires VIP, repair or at least one type. | Match policy revision separately and resolve every type. Advance policy revision. Re-evaluate and touch every open job. Existing inspection requirements remain set. |

[Setup service](../src/SecureManagement.Api/Features/Rooms/SetupService.cs) · [Room domain](../src/Modules/SecureManagement.Rooms/Domain/Room.cs)

## Housekeeping

All actions use `WorkInput` and the stamped rules. A new turnover needs an active, configured room outside OOO. Turnover supersedes any open predecessor and carries forward post-maintenance review, including deferred work once vacant. An existing job operation requires an open job outside OOO.

Strict policy always requests inspection. Standard adds no requirement. Selective checks configured room types, VIP preparation and post-maintenance flags. VIP preparation uses the in-house allocation first, otherwise the earliest confirmed allocation with departure after today. Once required, inspection stays required on that job.

| Endpoint | Permission | Model checks | Database and business checks |
|---|---|---|---|
| `POST /api/housekeeping/send-to-cleaning` | Assign | Optional urgent flag | Reject an existing open job. Create turnover and flag urgency. Occupancy and DND do not prevent scheduling. |
| `POST /api/housekeeping/assign-worker` | Assign | Task nonblank, ≤300. Reason non-null, ≤500. Reassigning during Cleaning needs confirmation and a nonblank reason. | Worker must have exactly one active membership and be a Housekeeper, Supervisor or Manager in this hotel. Create turnover if needed. Reject suspended, closed, pending-inspection or same-assignee jobs. Reassignment during Cleaning records history and resets to Dirty. |
| `POST /api/housekeeping/start-cleaning` | Work | Actor comes from authentication | Current assignee only. Require Dirty or Rework, unsuspended and no do-not-disturb (DND). Record worker and enter Cleaning. |
| `POST /api/housekeeping/finish-cleaning` | Work | Actor comes from authentication | Current assignee only, Cleaning, unsuspended and no DND. Re-evaluate policy. Record submitter. Enter PendingInspection or close Clean and clear urgency and assignment. |
| `POST /api/housekeeping/inspect-room` | Inspect | Pass flag. Failure requires a nonblank reason. | No DND. Open, unsuspended PendingInspection job. Inspector must differ from assignee, submitter and every recorded worker. Pass records inspector and closes Clean. Failure records history and enters Rework. |

[Job transitions](../src/Modules/SecureManagement.Housekeeping/Domain/CleaningJob.cs) · [Policy evaluation](../src/Modules/SecureManagement.Housekeeping/Domain/InspectionPolicy.cs) · [Worker eligibility](../src/Modules/SecureManagement.Identity/StaffDirectory.cs)

## Repairs and closures

All actions use `RepairInput` and the stamped rules. OOO means out of order and blocks sale. OOS means out of service and permits some operations with explicit acknowledgement.

| Endpoint | Permission | Model checks | Database and business checks |
|---|---|---|---|
| `POST /api/repairs/report-repair` | Report | Nonblank issue ≤500 and team ≤100. Equipment non-null ≤200 and notes non-null ≤1,000. | Visible room required. Actor and timestamp set by server. Multiple tickets allowed. No active, configured, vacancy or DND check here. |
| `POST /api/repairs/complete-repair` | Repair | Ticket ID | Ticket must belong to this room and be incomplete. Server records completion time. A closure stays in place until return. |
| `POST /api/closures/close-room` | Repair | Mode OOO or OOS. Estimate today or later in hotel time. Nonblank reason ≤500. Empty ticket ID also triggers report validation. | Active room, no open stay or current closure. OOO also requires no active allocations and suspends any open cleaning job. Link an incomplete ticket for this room or create one. |
| `POST /api/closures/return-room` | Repair | Confirm must be true | Current closure required. Its linked ticket in this room must be complete. Only OOS may return while occupied. In that case defer turnover. Otherwise start post-maintenance turnover immediately. |

[Room operations](../src/SecureManagement.Api/Features/Rooms/RoomOperations.cs) · [Closure rules](../src/Modules/SecureManagement.Maintenance/Domain/Closure.cs)

## Reservations

All actions use `BookingInput` and the stamped rules. An allocation represents one room within a booking group. Where required, `Data.Id` identifies an allocation belonging to the specified room.

- **Booking limits.** Arrival on or after the hotel-local date, 1–60 nights, 1–10 rooms, at least one adult and nonnegative children. Occupant counts apply to each room.
- **Contact.** Nonblank name ≤150, phone ≤40 and source ≤80. Requests non-null and ≤1,000. Name and phone are stored trimmed.
- **Availability.** Room active, configured and outside OOO. Adults and children must each fit effective capacity. No overlapping active allocation in the half-open interval from arrival up to departure, excluding the allocation being changed where applicable. An overdue unended stay blocks a new arrival today. The deadline is departure plus late time or hotel checkout time. Cleanliness is checked separately on admission.
- **New selection.** Requote on the server. `Selected` must equal the ordered quoted rooms including each ID, version, number, rate and OOS warning. OOS requires `Acknowledge` where indicated. The server uses its own rates.
- **Reconciliation.** For a vacant room with a job, re-evaluate inspection requirements. A previously clean room without an inspector can be sent back for VIP review. Expired holds lose application-level eligibility by time. Selected inventory writes mark expired rows `Expired` to release the database exclusion constraint.

| Endpoint | Permission | Model checks | Database and business checks |
|---|---|---|---|
| `POST /api/reservations/hold-rooms` | Guests | Booking limits, contact, new selection and OOS acknowledgement | Availability for every quoted room. Expire old holds there. Create a guest and group with one 30-minute hold per room. Touch every selected room. |
| `POST /api/reservations/confirm-rooms` | Guests | Empty ID uses all new-booking checks. Otherwise supply an existing hold ID. Acknowledge OOS for each affected room. | Direct booking uses the hold creation checks and creates Confirmed rows. A hold conversion requires a live Held row on this room. Every Held group member must still be live, arrive today or later and pass availability excluding itself. Preserve held prices. Touch and reconcile affected rooms. |
| `POST /api/reservations/release-hold` | Guests | Hold ID | Matching live Held row required. Release all still-Held rows in its group, touch and reconcile the rooms. |
| `POST /api/reservations/edit-reservation` | Guests | Allocation ID, booking limits, quantity exactly one, contact and OOS acknowledgement | Active Held or Confirmed only. Recheck availability excluding this allocation. Expire old holds. Changed contact creates a separate guest record for this allocation. Preserve rate and reconcile this room. |
| `POST /api/reservations/reassign-room` | Guests | Allocation ID, different destination and OOS acknowledgement for destination | Active Held or Confirmed only. Destination must exist and fit the original dates and occupants. Expire old destination holds. Move this allocation, retain the original rate, clear waiting and reconcile both rooms. |
| `POST /api/reservations/request-cancellation` | Guests | Allocation ID and nonblank reason ≤500 | Confirmed and no pending request. Store the reason. Room inventory stays reserved. |
| `POST /api/reservations/decide-cancellation` | Cancel | Allocation ID, approval flag and nonblank reason ≤500 | Confirmed required. Rejection needs a pending request. Approval may be direct. Append decision, actor and reasons, clear request and reconcile. Only approval changes status to Cancelled. |

[Booking and quote handlers](../src/SecureManagement.Api/Features/Rooms/FrontDesk.cs) · [Allocation rules](../src/Modules/SecureManagement.Reservations/Domain/Allocation.cs)

## Stays

All six actions require **Guests**, `StayInput` and the stamped rules. `Data.Id` is the **allocation ID**. An arrival must be Confirmed with arrival ≤ today < departure. A current stay must be unended and match both room and allocation.

**Admission** requires vacancy, a Clean job, availability for today through departure excluding this allocation and OOS acknowledgement. When Selective VIP inspection applies to a VIP allocation and the Clean job lacks an inspector, check-in or move can instead create a review-only job and return a notice. The guest has not been admitted or moved in that outcome.

| Endpoint | Model checks | Database and business checks |
|---|---|---|
| `POST /api/stays/queue-arrival` | Allocation ID | Eligible arrival and room not Ready. Mark waiting. Prioritize an open job or create urgent turnover when vacant and in service. |
| `POST /api/stays/check-in` | Verified and Terms must both be true. OOS acknowledgement on admission. | Eligible arrival and no open stay. Run VIP review or admission checks. Admission creates a stay, sets InHouse and clears waiting. |
| `POST /api/stays/set-dnd` | Dnd boolean | Current stay required. Sets or clears DND for that stay. |
| `POST /api/stays/change-departure` | Date on or after today, after arrival and within 60 nights. Late time or hotel checkout must give a future local timestamp. | Current stay and active allocation. Recheck capacity and availability over the revised stay excluding itself. Expire old holds, update both dates and set optional late time. |
| `POST /api/stays/move-guest` | Different destination, nonblank reason ≤500 and OOS acknowledgement for destination | Current stay, active allocation and departure after today. Existing vacant target must pass availability for remaining nights. Expire old holds and check VIP review. On admission move the allocation with arrival reset to today, carry late time, record reason, end old stay and start turnover. Both room versions required. |
| `POST /api/stays/check-out` | Balance, Minibar, Keys and Deposit must all be true. Settlement reference nonblank, ≤80 characters and fewer than 13 digit characters. | Current stay and active allocation. Store trimmed reference, complete allocation, end stay, clear DND and start turnover. Waiting arrivals make turnover urgent. |

[Stay handlers](../src/SecureManagement.Api/Features/Rooms/FrontDesk.Stays.cs) · [Overdue rule](../src/Modules/SecureManagement.Reservations/Domain/Stay.cs)

## Sessions, identity and development

The Web backend for frontend (BFF) keeps the access token server-side. The three account POSTs require antiforgery validation and share the login rate policy of 20 requests per remote IP per one-minute window, with 429 on exhaustion. Account pages disable caching. Identity configures a minimum password length of 14 for password creation and a 15-minute lockout after five failures for lockout-enabled accounts.

| Endpoint | Request and access checks | Identity store or other behavior |
|---|---|---|
| `GET /session/login` | Web initiates an OpenID Connect code challenge with PKCE. Fixed return path to the site root. | Uses the configured web client and hotel API scope. A discovery connection failure returns a non-cacheable 503 page with a retry link. |
| `POST /session/logout` | Web antiforgery required | If a session token exists, attempt remote revocation with client credentials and a five-second timeout. Continue local and OIDC sign-out on HTTP failure or timeout. |
| `GET /account/login` | Public form. Only a local return URL is accepted. | Fallback to enrollment. No credentials checked. |
| `POST /account/login` | Nonempty username and password, local return URL | Identity verifies password with lockout enabled. A second factor is challenged when required. Failure shows a generic message. |
| `GET /account/verify` | Public form with local return URL filtering | Rendering the form alone establishes no session. |
| `POST /account/verify` | Trim authenticator code, local return URL | Identity requires a pending two-factor sign-in and valid authenticator code. No persistent login or remembered client. |
| `GET /account/enroll` | Authenticated Identity session | Current user must resolve. Show enrollment state without disclosing the key. |
| `POST /account/enroll` | Authenticated session. Recheck password with lockout before setup. Trim supplied code. | User must exist. Already enabled returns status only. Create a key if missing. Verify authenticator token before enabling and refreshing the session. |
| `GET /connect/authorize` | Identity cookie, registered client `securemanagement-web`, hotel-api scope and OpenIddict request checks including registered redirect and PKCE | Existing user and single active membership. Issue subject, hotel and permission claims with hotel-api as resource. |
| `POST /connect/token` | OpenIddict client, authorization code and PKCE validation. Authenticated exchange principal with GUID subject. | Recheck single active membership and exact hotel claim. Issue access token with 15-minute lifetime. Hotel operations check current permissions again. |
| `GET /connect/logout` | OpenIddict end-session request handling | Renders confirmation. No controller sign-out on GET. |
| `POST /connect/logout` | Antiforgery and OpenIddict end-session handling | Sign out Identity and complete protocol sign-out. |
| `GET /development/test-database` | No authorization attribute. Development only. | Both configured connection database names must be `hotel_test`. Otherwise 404. This compares names without checking connectivity. |

OpenIddict handles `POST /connect/revoke` with its client and token checks, plus discovery at `GET /.well-known/openid-configuration` and the public keys at the advertised `jwks_uri`. The Web authentication middleware handles `/signin-oidc` and `/signout-callback-oidc`. These protocol routes are separate from the application controllers.

[Web session](../src/SecureManagement.Web/Authentication/StaffSessionController.cs) · [Identity controllers](../src/Modules/SecureManagement.Identity/Controllers) · [Client and cookie configuration](../src/Modules/SecureManagement.Identity/IdentityModule.cs) · [Development probe](../src/SecureManagement.Api/DevelopmentController.cs)

## PostgreSQL constraints

These are database backstops defined in the EF models and code-first migrations. A handler lookup alone does not imply a foreign key.

| Area | Database enforcement |
|---|---|
| [Inventory](../src/Modules/SecureManagement.Rooms/Persistence) | Unique hotel and room number, 32-character column. Tenant-aware floor → building, room → floor and room → type references. Both room link endpoints reference rooms in the tenant. Ordered pair check and uniqueness prevent self-links and duplicate pairs. Unique receipt per tenant, actor and request. Room version and settings revision are EF concurrency tokens. The application role has insert-only access to the audit table. |
| [Housekeeping](../src/Modules/SecureManagement.Housekeeping/Persistence) | Tenant-aware room reference, one open cleaning job per room and one inspection policy per hotel. |
| [Maintenance](../src/Modules/SecureManagement.Maintenance/Persistence) | Tickets and closures reference rooms in the tenant. One unreturned closure per room. The service checks the linked ticket against the room. |
| [Reservations](../src/Modules/SecureManagement.Reservations/Persistence) | Allocations reference a room and guest in the tenant. Departure must follow arrival. Deferred GiST exclusion prevents overlapping Held, Confirmed or InHouse date ranges in the same room and hotel. Departure day may be the next arrival day. Expired rows still marked Held participate until updated. Stays reference a room in the tenant. One unended stay per room. |

## Gaps to review

- **Approval and verification.** A manager can directly approve cancellation. There is no separate requester/approver requirement. Check-in identity and terms and checkout settlement are staff attestations. The API does not verify an identity document, payment processor response or account balance. The digit-count check alone cannot guarantee safe payment data.
- **Input restrictions.** Search length is limited in Blazor only. There is no server allowlist for queue names, phone format, booking source or maintenance team. Catalog names need not be unique. Order values have no business range. Inspection failure reasons have no explicit maximum. Setup can accept a separate nonempty `RoomId` different from `Data.Id`. The writer resolves and touches the extra room.
- **Operational choices.** Reassignment and guest moves may change type without repricing. There is no automatic no-show transition in these handlers. An expired hold is ignored by time and cleaned up on selected writes. A repair report can target a visible inactive or incomplete room even if the drawer hides the action. Closing a room does not require it to be configured, although starting turnover does.
- **Enforcement boundaries.** Amenity and policy type arrays are checked in application code. Job worker eligibility, closure-to-ticket matching and stay-to-allocation matching also depend on handlers. The general API has no equivalent of the login rate policy. MFA enrollment is optional in this development configuration.

The [route coverage test](../tests/SecureManagement.Tests/GuardCatalogueTests.cs) checks that each controller method and route appears here. It cannot verify the accuracy of the prose or exercise live database constraints.

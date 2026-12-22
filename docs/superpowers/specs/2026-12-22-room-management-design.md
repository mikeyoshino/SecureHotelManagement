# Room management · แผนผังสถานะห้อง

Approved · 22 December 2026

## What staff should be able to do

From one Thai-language board, front desk staff can see which rooms are actually ready, open a room, and take the next permitted action without losing their place. A housekeeper can finish a job from a phone. The front desk sees the resulting change without reloading the page. Keep occupancy, cleaning and maintenance separate so that completing one team’s work cannot silently override another team’s decision.

Use [Stayline](../../ui/Stayline-Hotel-PMS.html) page 04.01 as the interaction reference. See `roomTable`, `roomsView`, `roomDetail`, `staffRoomDetail`, `personalTasks`, `taskPermission`, `roomOp` and `startroom`. Use the [UI specification](../../ui/README.md) and [tokens](../../ui/tokens.css) for the shared palette and accessible states. Preserve the [foundation](2026-12-22-securemanagement-foundation-design.md), particularly one independent hotel per tenant, server-side access checks and EF Core code-first migrations.

## Approaches and decisions

| Decision | Selected | Trade-off |
| --- | --- | --- |
| Feature boundary | A. All board actions with supporting functionality | Full PMS modules would delay the board. A room-only screen would leave guest and booking actions unusable. |
| Property setup | A. Configurable buildings, floors, room types, amenities and rooms | More setup than floor-only or number-derived layouts, but villas and multiple buildings are supported. |
| Numbering | A. Unique room number per hotel | A hotel may use A101 and B101. Allowing repeated numbers per building or configurable numbering would require a second identifier during operations. |
| Inspections | C. Strict, Standard or Selective per hotel | More rules to test than a single universal workflow. Strict is the default. No self-inspection whenever review is required. |

The remaining details are proposed implementation decisions. This is a multi-module project with one user-facing workflow. The implementation plan should order the work by end-to-end flows that can be tested independently.

## Navigation and presentation

Use the Stayline sidebar, Thai typography with an appropriate fallback, blue active navigation, white panels and grey canvas. Only show destinations that work and that the signed-in user may access. Keep the signed-in hotel fixed. Do not expose Stayline's demo role switcher, hotel switcher, sample identities or browser data store.

```text
ห้องพักและแม่บ้าน
  แผนผังสถานะห้อง   04.01
  จัดงานแม่บ้าน       assignment queue
  งานของฉัน          assigned work
  ตรวจรับห้อง         inspection queue
ตั้งค่าห้องพัก
  อาคารและชั้น
  ประเภทห้องพัก
  จัดการห้องพัก
  สิ่งอำนวยความสะดวก
  นโยบายตรวจห้อง
```

The three work queues reuse board queries and actions with appropriate filters. The housekeeper's board opens their assigned tasks only. The existing directory entry point leads to the board after sign-in. Keep the existing signed-out landing, authenticator and sign-out paths available.

| Area | Expected behavior |
| --- | --- |
| Default table | Open in table mode as Stayline does. Tabs for all, ready and occupied with counts. Eight rows per page with previous, next and page selection. Columns for number, type, floor, capacity, occupancy, operational status and details. Show the building with floor when applicable. |
| Board | Switch between table and tiles. Show counts of ready, waiting or cleaning, and pending inspection. Include rework in waiting. Group tiles by building and floor. Show number, type, occupancy, cleaning, maintenance, assigned worker or next task, urgency, rework and do-not-disturb flags. |
| Find a room | Search number, type, assignee or task. Combine building, floor and status filters. Provide Apply and Reset, result counts and a clear empty state. Counts use the permitted room set and current location/search filters before the selected status. Reset pagination when criteria change. |
| Drawer | Open from a row, tile or details control. Show full number, type, statuses, flags, responsible staff, task and applicable actions. Show current guest, dates and upcoming active reservations in date order only with guest permission. Open the selected booking or offer จองห้องนี้ for an eligible vacant room. |
| Continuity | Preserve query, filter, layout and scroll when closing a drawer or returning from an action. Close with × or Escape, restore focus, and confirm discarding changed forms. Show pending, success, denied, stale and retry states. On smaller screens use a collapsible sidebar, stacked filters and a full-width drawer. |

Cards, counts and actions reflect the same server-side rules. An occupied clean room displays สะอาด and มีผู้พัก. Reserve พร้อมเข้า for rooms that actually qualify. Include text and icons alongside status colors. Use blue for work in progress, green for ready, orange for attention, red for blocking problems and grey for inactive rooms.

## Hotel configuration

Managers manage buildings and their ordered floors, room types and amenities. A type defines bed configurations, maximum adults and children, base nightly rate and default amenities. Each room belongs to one building via a floor and one room type. Store overrides for capacities, rate and amenities. Removing an override restores the type default. Include accessibility and smoking flags, internal notes, active status and connecting-room links. Links are symmetric, unique, within the hotel and exclude self-links. Connecting rooms remain individually bookable.

Keep the normalized room number unique within the hotel, including retired rooms. Preserve leading zeros, trim and uppercase, and retain the existing 1–32 printable character validation for compatibility. Never derive floor from digits. Keep immutable IDs across renames. Reject retirement with an active stay, pending work, open closure or future active booking. Preserve history. Prevent deletion of referenced configuration and reject capacity changes that invalidate future bookings.

Proposed upgrade path: retain existing room IDs and numbers, mark missing setup explicitly and keep those rooms off sale until configured. Managers can finish setup from the board. New rooms start vacant, dirty and in service. The quick-add flow uses the same validation as settings. Supply a development-only example hotel layout for testing without changing real room records.

## State and readiness

| Dimension | Canonical values | Source |
| --- | --- | --- |
| Occupancy | Vacant or occupied | Actual stay. Due out and overdue are derived using the hotel's local clock, scheduled departure and approved late departure. |
| Housekeeping | Dirty, cleaning, pending inspection, clean, rework | Current housekeeping job and last accepted completion |
| Maintenance | In service, OOS or OOO | Open closure, independent of ordinary repair requests |
| Flags | Do not disturb, urgent, VIP preparation | DND is tied to the stay, urgency and VIP preparation to the job or applicable reservation. |

Proposed defaults are Asia/Bangkok, local noon checkout and THB. Store event times in UTC and stay dates in hotel-local time. Show due out on departure day before the deadline and overdue from the deadline until checkout. Never infer vacancy from time alone.

- **Ready now** requires a configured active room, no current stay, clean status and in-service maintenance. A booking for another guest still blocks allocation for its dates. Counts of physical readiness and availability for sale are different.
- **Sellable for dates** requires an active configured room, no OOO closure and no overlapping active reservation, hold or stay. Use arrival-inclusive, departure-exclusive intervals. Recheck current occupancy at check-in, including overstays.
- **OOS** is for issues that allow continued use, such as a faulty second television. The room stays in inventory with a visible warning. Require explicit acknowledgement by authorized front desk staff at assignment and check-in. Require clean and vacant at check-in. Keep the warning open during the stay and allow routine housekeeping subject to DND. Never count OOS as unconditionally ready. If the issue now prevents occupancy, move the guest before switching to OOO.
- **OOO** blocks sale and assignment until explicitly returned. Both closure types require an unoccupied room. Block OOO if any current or future reservation or hold conflicts. Show the affected records to authorized staff for reassignment. Do not expose guest names to maintenance staff.
- **Overstay.** After the departure deadline, block new holds and bookings for the current local night while the guest remains. Re-evaluate as the local date advances. Later nights stay bookable unless covered by an approved extension or another conflict. Keep existing same-day arrivals, warn reception about the conflict and offer reassignment or waiting. Never cancel an arrival or extend the previous guest's charges automatically. Check this rule under the same lock as booking and check-in.

## Housekeeping and inspection

### Policy selected by the hotel

| Setting | On completion of a cleaning job |
| --- | --- |
| Strict (default) | Every job enters รอตรวจ. |
| Standard | The person cleaning can complete the job directly. |
| Selective | Require review if **any enabled rule** matches. Other jobs complete directly. |

A manager chooses one or more room types, VIP preparation and/or return from maintenance. Require at least one rule in Selective mode. VIP preparation is a per-stay flag set by authorized staff. Match the current stay or next arrival being prepared for the room. Housekeeping receives only a review requirement, without guest identity or VIP details.

**Proposed timing:** Determine whether inspection is required at job creation. Recheck before completion so a new VIP arrival, stricter setting or changed room type can add review. Never waive a requirement already attached to an open job. Record the policy revision and matching reasons for the decision. A change from Strict to Standard applies to new jobs. A pending review or rework still needs independent sign-off.

**Late VIP assignment.** With the VIP rule enabled, check again when a confirmed VIP stay becomes the next arrival for a vacant room, including reassignment and changes to the VIP flag. If the latest cleaning passed an independent inspection, keep that approval. If it finished directly, create a review linked to that cleaning, carry forward the worker IDs and remove readiness until inspection passes. Do not ask for repeat cleaning unless the inspector finds a defect. If occupied, apply this rule to the next turnover. Recheck on check-in so an uninspected substitution cannot bypass the rule.

### Work cycle

1. ส่งทำห้อง creates a dirty job. Checkout, transfer out and return from repair also create cleaning work. Maintain at most one active cleaning job per room. Supersede obsolete work explicitly and preserve its history.
2. มอบหมายแม่บ้าน selects an active hotel staff member, required task details and urgency. Support unassigned work and reassignment with confirmation and reason when already started. Prevent duplicate assignments. Block cleaning on OOO rooms.
3. งานของฉัน shows only the worker's rooms, urgent first, with waiting, cleaning and submitted counts. Provide room and type search, status filter, task details, repair reporting and the next legal action. DND prevents starting or resuming work. If DND is enabled during cleaning, pause progression until cleared. Keep the assigned task visible.
4. เริ่มทำ takes dirty or rework to cleaning. Record who actually did the work. On completion the API chooses ส่งตรวจ or เสร็จสิ้น according to the policy. Never accept a client-supplied bypass.
5. An authorized independent inspector chooses ผ่านการตรวจ or ส่งกลับแก้. Require a reason on return. Show the reason on the worker's task. Rework goes back through cleaning and review. Compare stable staff IDs against the assignee, submitter and everyone who worked on that job, even after reassignment or a role change. Different staff with the same role may inspect one another.
6. Direct completion or approval clears active assignment and urgency and sets cleanliness to clean. Recompute readiness. An occupied room stays occupied.

## Maintenance

แจ้งซ่อม opens a room-prefilled request for issue details, equipment if relevant, urgency, notes and responsible team. Capture reporter and timestamp. Workers may only report assigned rooms. A repair request alone does not close the room. Maintenance staff can see open tickets for the room and record completion.

ปิดห้อง requires OOO or OOS, a reason and an estimated return date no earlier than today. Link an existing ticket or open one in the same transaction. Confirm conflicts before saving. Suspend outstanding housekeeping work for OOO with a recorded reason. The estimated date never reopens the room automatically. คืนห้อง requires completed work and an explicit authorized confirmation. Clear the closure and retain its history. If vacant, start a dirty job marked as post-maintenance, superseding any obsolete job. If an OOS room is occupied, preserve the stay and DND and require post-maintenance cleaning at the next checkout or move. If the guest leaves before repair completion, retain the OOS warning during normal turnover. Show the next required inspection in the drawer.

## Supporting guest and reservation flows

The room board owns entry points into other modules. Implement real persisted commands behind them. Keep separate full reservation, cashier, CRM, inventory distribution and maintenance administration menus outside this milestone.

- **จองห้องนี้.** Prefill the room and earliest available night within the next 365 days. Allow stay dates, guest name, phone, party size, source, quantity of same-type rooms and special requests. Preserve the prototype's 60-night and 10-room limits. Recalculate availability, capacity and the price for each selected room. Review dates, nights, room numbers and total before placing a hold or confirming. Save all rooms or none. Retain the accepted rates. A held room blocks availability until confirmed, released or expired. Propose a visible 30-minute default hold period.
- **Reservation details.** Show current and upcoming stays with dates, status and permitted guest details. Allow authorized users to edit, confirm or release holds, reassign future rooms, cancel with reason, check in, move and check out. Managers authorize cancellation, reception submits a request. A minimal pending request list lives in the reservation drawer. Cancelled, expired or completed stays release inventory.
- **Arrival.** Validate dates, occupancy, capacity, conflicting bookings, readiness and any OOS acknowledgement. If unavailable, offer a suitable alternative or queue for the room and flag the task urgent. Record the front desk checks for guest verification and acceptance of stay terms. A booking by itself does not mark the room occupied.
- **During the stay.** Authorized staff can toggle DND, adjust departure after a conflict check, or move the guest with a reason. Retain the agreed rate and guest association. Mark the old room vacant and dirty, reset its DND, and start work in the same transaction.
- **Departure.** The prototype checks the balance, minibar, keys and deposit before checkout. Proposed first-release boundary is to record confirmation and a settlement reference from the existing cashier process. Block checkout without it and the required checks. Do not collect card details or represent a confirmation as a processed payment. On checkout, end the stay, clear DND and send the room to housekeeping atomically. In-app payment processing, receipt issuance, refunds, split bills, physical keycard integration and cross-hotel transfers would require separate designs.

## Permissions

Map the following capabilities to hotel memberships in Identity. Keep existing Manager and Viewer memberships valid. Add development fixtures for the other roles and a second eligible inspector. Management of user accounts is outside the board. Use stable user IDs, never the display name, for assignments and separation of duties.

| Role | Room and guest visibility | Actions |
| --- | --- | --- |
| Manager | All hotel rooms and operational guest information | Configure rooms and policies, front desk actions, assign, work, inspect independently, close and return rooms, approve cancellations |
| Front desk | All hotel rooms and operational guest information | Reservation and stay operations, DND, request repairs and cancellations |
| Housekeeping supervisor | All hotel rooms, no guest identity or financial details | Assign, clean, inspect independently, return for rework and request repairs |
| Housekeeper | Assigned rooms only, occupancy indicator without guest identity | Start, finish, submit and report repairs on assigned rooms |
| Maintenance | Hotel room status and repair details without guest identity | Report, manage repairs, close and return rooms |
| Existing viewer | Read-only operational room data without names or financial details | View only |

Restrict counts, search, detail responses, audit views and notifications at the API. Omit unauthorized guest fields rather than hiding returned data with CSS. Reject writes from unauthorized accounts, out-of-hotel references and stale sessions. A room outside the user's visibility returns 404. A forbidden operation on a visible room returns 403. Keep guest contact and special requests out of operational task text and notifications.

## Technical delivery

- Follow the modular monolith with Rooms, Housekeeping, Maintenance, Reservations and Guests. Keep Identity as the source of staff memberships. Use a controller per resource, feature folders, MediatR commands and queries, FluentValidation and shared unversioned route constants. Preserve existing room IDs and endpoint behavior for compatible clients. Propose a separate board query and explicit commands for workflow transitions instead of a writable status field.
- Use code-first EF migrations for all additions. Give each module its own context, schema and history. Extend provisioning for schema grants. Apply RLS, tenant-aware foreign keys, filtered indexes where needed and EF query filters. Keep runtime users separate from owners. Restrict updates of audit records. Extend the current single-context transaction behavior so a cross-module operation shares one PostgreSQL connection, tenant setting and transaction. Use explicit module interfaces and API-level orchestration. Roll back business records and audit entries together on failure.
- Serialize conflicting operations by locking affected rooms in stable ID order. Use a version check for drawer commands, enforce non-overlapping active dates and only one open stay per room, and protect retries with request IDs. On 409 show the latest permitted state and ask the user to review before resubmitting. Store actor, hotel, time, old and new statuses, reason, policy decision and correlation ID. Keep sensitive guest data out of logs.
- Use the Blazor server BFF and typed API clients. Proposed refresh is a scoped, authenticated board revision check every five seconds while visible, with immediate refresh after a successful local command. Refresh only changed views, preserve unsaved form values, mark stale edits and discard protected data on access loss. Scope revisions to visible rooms and refresh on membership changes. No browser access tokens or client-side role selection.
- Builder discretion covers exact C# types, migration names, API route suffixes, internal query projections, local seed identifiers and component factoring. The reference's fixed staff names, display numbers and clock are sample data only.

## Acceptance checks

1. Compare Thai table, tiles, drawers, actions, validation, mobile navigation and keyboard focus against the reference using Playwright. Exercise all six roles, search and filter combinations, empty results, pagination and existing deep links.
2. Upgrade a populated hotel using EF migrations. Retain room IDs and leading zeros. Reject duplicate normalized room numbers across buildings in one hotel. Allow the same number in a second hotel. Verify type overrides, connecting-room constraints and inactive rooms.
3. Run Strict, Standard and Selective end to end. Test every trigger alone and combined, no match, reassignment, DND while cleaning, rework, attempted self-approval, same-role independent approval and policy changes while work is open.
4. Exercise a reservation through hold, confirmation, check-in, move and checkout. Verify due-out and overdue boundaries, waitlist, early release, simultaneous booking attempts, expired holds and checkout checks. Confirm no partial multi-room bookings.
5. Exercise repairs, both closure types, booking conflicts, OOS acknowledgement and explicit return. A repaired room must pass the selected cleaning path before becoming ready.
6. On real PostgreSQL, test cross-hotel reads and writes, role changes, restricted counts, hidden guest data, transaction rollback, competing staff updates and audit redaction. In two browser sessions, check that the front desk sees a committed change on the next refresh without losing filters.
7. Verify OOS before and after guest departure, an overstay across local midnight with an existing arrival, and a late VIP move to both previously inspected and directly completed rooms.

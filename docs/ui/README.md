# SecureManagement UI specification

[Interactive guide](index.html) · [Five-page PDF](SecureManagement-UI.pdf) · [CSS tokens](tokens.css)

[Booking sync task list](../booking-sync-tasks.md) · [Booking sync UI reference](Stayline-Booking-Sync.html#BS-02)

The booking sync reference uses fictional properties and sample data. Open the HTML file locally and use the task index to review the screens and workflows. Each task ID links back to its checklist entry.

The Blazor room board follows [Stayline Hotel PMS](Stayline-Hotel-PMS.html) and uses the shared color scales. The navigation shows implemented features available to the current staff member. Hotel and role come from the authenticated account. The board keeps guest names out of the tiles. Authorized staff can view guest details in the room drawer.

The earlier interactive guide and PDF document the palette and initial design examples.

### Reusing the modal

Render [AppModal](../../src/SecureManagement.Web/Components/AppModal.razor) as soon as the user opens a form. Set `Loading` while fetching its data and supply `LoadError` and `OnRetry` for recoverable errors. The component keeps the close button available while loading and renders the form only when ready.

```razor
@if (open)
{
    <AppModal Title="เพิ่มห้องพัก" Drawer="true" Loading="loading"
              LoadError="@loadError" OnRetry="LoadAsync" OnClosed="Close"
              ConfirmDiscard="true" CloseDisabled="saving">
        @* Form fields and actions *@
    </AppModal>
}
```

Use the default centered layout for smaller dialogs such as filters. The parent owns the request and cancels it on close. Keep existing content mounted when saving, disable its inputs, and call `MarkCleanAsync()` after success. Use `CloseAsync()` to dismiss a modal after applying a form. See [the room board](../../src/SecureManagement.Web/Features/Rooms/List.razor) for both layouts.

### Palette examples

Open `index.html` directly in a browser. Select a swatch to copy the hex value. In **Rooms**, switch between Manager and Viewer, try adding 101 twice and create a new room. The example runs in memory and never contacts a hotel API. The sign-in examples are static.

## Palette

Use the family and shade to look up an exact value in [tokens.css](tokens.css). For example, the reference labels the error family red, so `--error-text` uses `--red-800`. White and black are additional contrast references. White is also the surface for cards and fields.

| Shade | Grey | Primary | Error | Warning | Success |
| --- | --- | --- | --- | --- | --- |
| 50 | `#F0F1F3` | `#E8F1FD` | `#FEECEB` | `#FEF4E6` | `#E7F8F0` |
| 100 | `#D0D3D9` | `#B6D3FA` | `#FAC5C1` | `#FDDDB3` | `#B6E9D1` |
| 200 | `#B9BDC7` | `#93BDF8` | `#F8A9A3` | `#FBCC8E` | `#92DEBA` |
| 300 | `#989FAD` | `#629FF4` | `#F5827A` | `#FAB55A` | `#60CF9B` |
| 400 | `#858D9D` | `#448DF2` | `#F36960` | `#F9A63A` | `#41C588` |
| 500 | `#667085` | `#1570EF` | `#F04438` | `#F79009` | `#12B76A` |
| 600 | `#5D6679` | `#1366D9` | `#DA3E33` | `#E18308` | `#10A760` |
| 700 | `#48505E` | `#0F50AA` | `#AA3028` | `#AF6606` | `#0D824B` |
| 800 | `#383E49` | `#0C3E83` | `#84251F` | `#884F05` | `#0A653A` |
| 900 | `#2B2F38` | `#092F64` | `#651D18` | `#683C04` | `#084D2D` |

## Color decisions

Use the role names below when styling components. Keep the five scales intact so changing a role later updates every component that uses it.

| Use | CSS tokens | Rule |
| --- | --- | --- |
| Background and panels | `--canvas`, `--surface`, `--divider` | Grey 50 behind white panels. Grey 100 separates decorative edges. |
| Text | `--heading`, `--body`, `--muted` | Use grey 900 for page titles, 800 for values and 600 for captions or instructions. |
| Links and selection | `--link`, `--link-hover`, `--selected`, `--selected-text` | Underline text links. Add an outline, check or other persistent marker to the selected surface. |
| Primary action | `--action`, `--action-hover`, `--action-pressed`, `--on-action` | Blue 500 → 600 → 700 with opaque white labels. Normal state has 4.57:1 contrast. |
| Secondary action | `--surface`, `--input-border`, `--body` | Use for Refresh, Cancel and toolbar Sign out. Use the selected fill on hover. |
| Keyboard focus | `--focus-ring`, `--focus-offset` | A 3 px blue 600 outline outside a 3 px gap on white or grey 50. Ensure it remains visible on invalid fields. |
| Disabled | `--disabled`, `--disabled-text` | Grey 100 and grey 700. Disable the control programmatically. Keep its label readable. |
| Information | `--info-bg`, `--info-text` | Blue 50 and 800. Use for progress and neutral guidance. |
| Error | `--error-bg`, `--error-text`, `--invalid` | Red 50 and 800. Use red 700 for the border of a field requiring correction. |
| Warning | `--warning-bg`, `--warning-text` | Orange 50 and 800. Include an action when staff need to act. |
| Success | `--success-bg`, `--success-text` | Green 50 and 800. Confirm completed work only after the API succeeds. |

A status always includes words. Add an icon for a banner, and hide decorative icons from screen readers. Use green for a completed action only. A room's presence in the directory conveys no availability, occupancy or housekeeping status.

## Layout and type

Use Segoe UI followed by the system sans-serif. Use tabular numbers for room IDs and codes, preserving zeros. The CSS uses rem for type. Measurements below assume a 16 px default.

| Role | Size / line height | Weight | Example |
| --- | --- | --- | --- |
| Page title | 32 / 40 px, compact 28 / 36 px | 650 | Rooms |
| Section or tile value | 20 / 28 px | 650 | 101A |
| Body and form values | 16 / 24 px | 400 | Enter a room number. |
| Controls and field labels | 14 / 20 px | 600 | Create room |
| Secondary copy | 14 / 20 px | 400 | Up to 32 characters |

- Use 4, 8, 12, 16, 24, 32 and 48 px spacing. Leave 8 px between a label and its control, 16 px between fields and 24 px before the primary action.
- Center directory content at up to 1200 px. Allow 32 px side gutters on large screens and 16 px on compact screens. Use 16 px gaps and 12 px corners for panels and room tiles. Allow a long identifier to wrap in full.
- At 640 px and below, let header navigation wrap and move the toolbar below the title. Keep two tiles only if both have at least 156 px of available width. Otherwise stack them.
- Inputs and buttons have 8 px corners, 44 px minimum height and a visible label. Use 12 px horizontal field padding and 16 px horizontal button padding. Allow heights to grow for zoom and translated labels.

## Screen behavior

### Rooms

The signed-out landing page has one **Staff sign in** action. Authenticated staff see **Rooms** and **Refresh**. Only users with `Rooms.Create` see **Add room**. The role switcher and Reset sample in the guide are demonstration controls.

| Situation | Behavior |
| --- | --- |
| Loading | Announce “Loading rooms…” through a polite status region. Prevent repeated refreshes. |
| Empty | Show “No rooms have been added to this hotel.” Keep Refresh and permitted actions. |
| Populated | Each tile is a single link named “Room” followed by its full number. Details include an All rooms link. |
| Create | One visible Room number label. Accept 1–32 printable characters after normalization. Preserve leading zeros, trim outer spaces and use uppercase. Disable repeat submission while creating. |
| Duplicate | Keep the entered value. Focus the invalid field, set `aria-invalid`, associate its message with `aria-describedby` and display “This room number is already in use.” |
| Created | Open the returned room and announce confirmation once. |
| Session expired | Clear protected data. Show a warning and a Staff sign in link. |
| Access denied or missing | Clear room details. Use “Access denied. Contact your hotel manager.” for 403 and “Room not found.” for 404. |
| Unavailable | Explain what failed and allow a manual retry. Avoid automatically repeating a create request. |

### Staff access

Use a single white panel up to 432 px wide on blue 50, with 32 px padding on desktop and 20 px on compact screens. Sign-in, MFA and sign-out use the same wordmark and control styles.

- **Staff sign in** uses Username and Password, standard autocomplete and a full-width Sign in button. Keep sign-in failure messages generic.
- **Verify sign in** uses one text field with a numeric keyboard and one-time-code autocomplete. Allow paste. Preserve leading zeros and focus the field after an invalid code.
- **Authenticator app** requests password confirmation before displaying a setup key. Keep long keys within the panel. After verification, replace the key with confirmation and a Return to rooms link.
- **Finish signing out** uses a single primary action, Sign out of this device. The toolbar action remains secondary.

## Reusing Blazor controls

The [shared components](../../src/SecureManagement.Web/Components) are available through the Web project's Razor imports. Use them for presentation and interaction. Keep permissions, API calls and the data being edited in the feature that owns the page.

| Component | How to use it |
| --- | --- |
| `AppModal` | Use a unique `Id` and a `Title`. Set `Drawer` for a side panel. Pass `Loading`, `LoadError` and `OnRetry` for data fetched on open. Keep the page's busy state separate. |
| `SidebarGroup` | Bind `Expanded`, supply an `Id`, `Icon` and `Title`, and put authorized links or buttons inside. Collapsed items stay out of the tab order. |
| `AppSearch` | Bind `Value` to draft text and submit with `OnSearch`. Set `Label` even when a placeholder is visible. For a header search, supply `Shortcut` and `Id` and handle the keyboard shortcut on the page. |
| `AppPager` | Supply a one-based `Page`, the filtered record count in `Total`, and a positive `PageSize`. Handle `Go` to fetch a page. The room board uses `BoardFilter.PageSize` on both sides of the API. |
| `AppFeedback` | Set `Error` for an alert, `Message` for a polite notice or `Busy` for progress. They take precedence in that order. |
| `CheckboxList<TValue>` | Supply unique value and label pairs as `Options`. Bind `Selected` to an array, or handle `SelectedChanged` to override inherited selections. Each edit returns a new array. |
| `Glyph`, `StaylineBrand`, `StaffWelcome` | Reuse existing icons, branding and the staff welcome screen. |

See [RoomShell](../../src/SecureManagement.Web/Features/Rooms/RoomShell.razor), [the board](../../src/SecureManagement.Web/Features/Rooms/List.razor) and [room setup](../../src/SecureManagement.Web/Features/Rooms/SetupPanel.razor) for working examples. Shared styles live in `hotel.css` and `modal.css`. Keep board layout overrides in `board.css`.

## Handoff and checks

Use [tokens.css](tokens.css) as the shared source when integrating the theme into [Blazor](../../src/SecureManagement.Web/wwwroot/hotel.css) and the [Identity layout](../../src/Modules/SecureManagement.Identity/Views/Shared/_Account.cshtml). The layout and preview styles in `guide.css` belong to this document only.

1. Check normal text at 4.5:1 or higher and large text, essential icons, field edges and focus indicators at 3:1 or higher. For this spec large text means at least 24 px regular or 19 px bold. Compare the unrounded ratio.
2. Check all tasks with keyboard only. Follow visual order, keep focus visible, and move focus to the new page heading after navigation. Use a polite status for progress and success and an alert for blocking errors.
3. Inspect 320, 390, 768 and 1440 px widths, 200% zoom, the longest room number and an expired session. No clipped controls, horizontal page scrolling or hidden recovery links.
4. Re-export the visual guide from a fresh browser session after changes. Print with CSS page size, backgrounds enabled and browser headers and footers off. Expect one page per section.

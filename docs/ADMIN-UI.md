# Administration UI/UX upgrade

Existing MVC/Razor and one shared admin.css. No frontend framework, additional database table, or changes to business logic for styling. Keep existing permissions and routes. F009 is paused until the administration upgrade is verified.

| Batch | Scope | Status |
|---|---|---|
| 01 | Common design system | PASS (48486808026) |
| 02 | Common admin layout | PASS (48487502265) |
| 03 | Common form and feedback | PASS (48488161521) |
| 04 | Login and dashboard | PASS (48488605732) |
| 05 | Company settings | PASS (48489098547) |
| 06 | User management | PASS (48489949242) |
| 07 | Roles and permissions | PASS (48491384506) |
| 08 | Audit log | PASS (48493152170) |
| 09 | Forms/lists UX and browser acceptance | Pending CI |

## Batch 01 design tokens
Navy #172b4d, primary blue #2563eb, spice accent #b45309, surface #ffffff, background #f8fafc, text #0f172a, muted #475569, success #15803d, danger #b91c1c, warning #92400e. Light only. The spice accent is provisional pending official brand assets. System font stack with Devanagari fallback, 14px body, 24px H1, 18px H2, 40px minimum control height, 48px nominal table rows, 240px sidebar, 6–8px radius, 16px spacing. Unified inputs, dropdowns, buttons, checkbox/radio controls, focus, disabled/invalid states and table styling. Actual icon integration and responsive navigation belong to batch 02; feedback behaviors to batch 03; screen-specific changes and translations remain later work. No new JS in batch 01.

CI checks served CSS and palette contrast, plus existing integrated HTTP/SQL acceptance. Browser visual and keyboard acceptance are not proven by those checks.

## Batch 02 common shell
Shared permission-filtered Razor navigation, inline SVG icons, 240px/64px desktop sidebar, sticky header, mobile expandable navigation, native account disclosure and logout, breadcrumbs and active-state accessibility. Desktop collapse is remembered per browser via localStorage; no server preference or personal data is stored. Mobile menu is inline rather than an overlay; Escape closes it and restores toggle focus. Without JS the sidebar remains visible and native profile disclosure works. Official logo, full localization, precise subpage breadcrumb labels and actual browser/keyboard verification remain pending. No backend or database changes. CI verifies shell markup and asset serving; it does not execute browser JavaScript.

## Batch 03 common form feedback
Normal POST/redirect/GET, no AJAX or new dependency. Shared script adds a submit-event guard and processing status to POST forms (no input values disabled), restores state on pageshow, and confirms account status, password reset, role assignment and permission changes through a native dialog with browser confirm fallback. Success remains server-confirmed inline notification with dismiss control. Server-side field messages added to login, user editor and company settings. HTML admin MVC error results render an encoded error view with original status codes; non-HTML clients retain existing responses. This does not cover all middleware errors, network outages or unhandled exceptions. Client duplicate-submit guard is not backend idempotency. Browser JS, focus and visual verification remain for batch 09. No database, authorization or business rule changes.

## Batch 04
Login restyled with local show/hide password, existing server validation and feedback; no authentication changes. Dashboard uses SQL aggregate counts only for corresponding view permissions; audit excerpts and security administration actions remain SuperAdmin-only. Existing /admin/preview route preserved. Counts cover current user and role records, not future business KPIs. Latest five audit rows use the existing audit store. UTC shown explicitly. No database schema changes or new dependencies. Official logo, localization and actual browser interaction/visual checks remain pending.

## Batch 05 — company branding
CompanySettings is the sole source of the company name and uploaded logo. Current admin layout, login and common MVC error view use shared brand metadata and mark; /branding/logo exposes only public branding image bytes, with no-store and nosniff. No uploaded logo means name initials; unavailable database falls back to VK Masale. Changes appear on next page load. PNG/JPEG/WebP up to 1 MiB; format signature/structure checks only, not full decoding or malware scanning. Existing settings authorization, transaction and audit retained. No duplicate storage, new table or column. Future website, commerce, dealer, mobile, invoice/PDF, report and email features must reuse this source when implemented; they do not yet exist. Browser visual verification and localization pending.

## Batch 06
User list uses parameterized SQL search, active/inactive and internal-role filters, stable server-side paging (10/25/50, default 25) and matching count. Account actions use native disclosure; staff with users.view see the list and internal role filter labels but not write controls. Creation and password reset require server-side confirmation; edit keeps immutable username. Existing authorization, password hashing, CSRF, transaction, audit and session rules remain. No schema changes. Single-user editor lookups now filter by ID; other legacy callers of ListAsync are not paginated in this batch. HTTP tests cover filtering, invalid pagination, mismatch rejection and prior behavior; actual browser interactions remain batch 09.

## Batch 07
Role list has name and internal/external filters; permission role list has search and real grant counts, visible only to Super Admin. Assignment has local search and selection count; hidden roles retain selection, and bulk role assignment is intentionally not offered because Super Admin grants full access. Permission matrix columns come from database action names and supports multiple permission codes per module/action; only registered permissions appear. Select all/clear all change local selection until the existing confirmed save; settings edit/view dependency remains server-enforced. No schema, role write, permission grant, session or authorization changes. Future modules still require registered permissions and server-side policies. HTTP regression tests added; actual browser interaction pending batch 09.

## Batch 08
Read-only audit log has parameterized username and inclusive IST calendar date range filters (converted to UTC half-open boundaries), existing actor ID/outcome/module filters, module dropdown populated from existing audit records, outcome indicators and empty state. UTC remains stored unchanged and exposed in timestamp tooltip/machine-readable time; IST is a fixed India business display choice, not a user-configurable timezone. Keyset pagination retains filters with 10/25/50/100 rows (default 100), older and newest links, and current-page count rather than expensive total count. Dashboard remains explicitly UTC. No new schema, libraries or changes to write/audit authorization; Super Admin only. Existing audit coverage, privacy and access checks remain. HTTP tests added for filters, invalid dates, cursor paging and local time markup; browser acceptance pending batch 09.

## Batch 09A — keyboard-first administration
Source review identified inconsistent form controls, generic subpage breadcrumbs, missing initial focus and Enter navigation, and row disclosure behavior. Existing Razor/CSS/JS now support explicit desktop first-field/search focus, invalid-field focus, Enter-to-next field in opted-in editors, login submission on final field, and safe focus on Save in other forms. Native textarea/select/file/checkbox interaction, mobile soft-keyboard behavior, server validation, CSRF and dangerous-action confirmations are preserved. Immediate password matching and Escape on row disclosures added. Shared filter CSS, editor action bars and keyboard-scrollable table regions standardized. Chromium acceptance is test-only, using temporary synthetic CI data; screenshots and results must be reviewed before calling administration complete. No new business module, route or database change. New UI patterns should be reused in future modules, not copied per page.

## Batch 09B — visual corrections from actual Chromium artifact
09A CI 48494187251 passed (zero build warnings/errors), 22 screenshots in artifact 16374809666. Reviewing desktop, tablet and mobile contact sheets revealed broken role/user/status words on narrow tables and 240px sidebar consuming tablet space at 768px. Shared CSS now preserves readable table widths and status labels, uses contained horizontal scrolling, and shows a common overflow hint. Navigation switches to compact hamburger at 900px in both CSS and JS. Browser test extended to capture edit/reset/role assignment/permission matrix and confirmation; tests verify scroll containment, hint visibility, tablet nav and word wrapping. No production dependencies or schema changes. Further visual review required after the new CI; actual mobile touch workflows, error-state screenshots, performance benchmarking and client usability acceptance are not yet complete.

## Batch 09C — compact settings and permission matrix
Company settings use four columns on wide desktop, two on tablet and one on mobile. The native upload control has a compact adjacent logo preview and an associated format/size hint; no new upload code or server rules. Permission cells visually distinguish checked values and have larger clickable labels. Existing permission dependency, confirmation, authorization and submission logic are unchanged. Browser acceptance adds layout column counts, local preview/size validation and settings permission dependency checks without saving permission changes. Visual acceptance, physical touch testing, sorting, save/error workflow and response-time measurements remain separate pending tasks.

## Batch 09D — list order and form feedback
User records sort by display name, username and ID in SQL before pagination. Roles remain internal-first and sort by name and ID; audit remains newest first. User and role actions have distinct success messages with next-step guidance for new inactive users. Invalid reset passwords and invalid/duplicate role names show feedback in the existing forms with the original HTTP error statuses. HTML error pages link to a fixed module route rather than always the dashboard. Authorization, anti-forgery, write transactions and schema are unchanged. CI and visual acceptance are still required.

# Administration UI/UX upgrade

Existing MVC/Razor and one shared admin.css. No frontend framework, additional database table, or changes to business logic for styling. Keep existing permissions and routes. F009 is paused until the administration upgrade is verified.

| Batch | Scope | Status |
|---|---|---|
| 01 | Common design system | PASS (48486808026) |
| 02 | Common admin layout | Pending CI |
| 03 | Common form and feedback | Pending |
| 04 | Login and dashboard | Pending |
| 05 | Company settings | Pending |
| 06 | User management | Pending |
| 07 | Roles and permissions | Pending |
| 08 | Audit log | Pending |
| 09 | Browser and regression acceptance | Pending |

## Batch 01 design tokens
Navy #172b4d, primary blue #2563eb, spice accent #b45309, surface #ffffff, background #f8fafc, text #0f172a, muted #475569, success #15803d, danger #b91c1c, warning #92400e. Light only. The spice accent is provisional pending official brand assets. System font stack with Devanagari fallback, 14px body, 24px H1, 18px H2, 40px minimum control height, 48px nominal table rows, 240px sidebar, 6–8px radius, 16px spacing. Unified inputs, dropdowns, buttons, checkbox/radio controls, focus, disabled/invalid states and table styling. Actual icon integration and responsive navigation belong to batch 02; feedback behaviors to batch 03; screen-specific changes and translations remain later work. No new JS in batch 01.

CI checks served CSS and palette contrast, plus existing integrated HTTP/SQL acceptance. Browser visual and keyboard acceptance are not proven by those checks.

## Batch 02 common shell
Shared permission-filtered Razor navigation, inline SVG icons, 240px/64px desktop sidebar, sticky header, mobile expandable navigation, native account disclosure and logout, breadcrumbs and active-state accessibility. Desktop collapse is remembered per browser via localStorage; no server preference or personal data is stored. Mobile menu is inline rather than an overlay; Escape closes it and restores toggle focus. Without JS the sidebar remains visible and native profile disclosure works. Official logo, full localization, precise subpage breadcrumb labels and actual browser/keyboard verification remain pending. No backend or database changes. CI verifies shell markup and asset serving; it does not execute browser JavaScript.

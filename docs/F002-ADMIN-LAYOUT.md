# F002 — Common Admin UI Layout

Scope: shared MVC Razor layout, sidebar, header, footer, content panel, responsive CSS, accessible landmarks, and an empty development dashboard. No auth, settings, business data or user operations yet. The preview is available only when ASPNETCORE_ENVIRONMENT is Development; never deploy with that environment. Planned items are disabled and are not routes. Production preview and settings routes must return 404 until secure access is implemented. The first visual palette is a provisional slate navigation with spice-red accents; no official brand logo was provided. English preview only; Hindi localization remains to be implemented with general settings and subsequent modules.

Local preview: run the Web project in the Development environment and open /admin/preview. CI tests the server-rendered page, stylesheet, and production route isolation. Visual browser testing is not covered by these HTTP checks.

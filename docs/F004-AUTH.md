# F004 — Secure admin login

Run SQL scripts 001 and 002 in order. Bootstrap the first administrator once via the CLI, not via a public registration route. Set VK_BOOTSTRAP_USERNAME and VK_BOOTSTRAP_PASSWORD in the secure process environment, run dotnet run --project src/VKMasale.Web -- --bootstrap-admin, then remove the variables. The password must be 12–128 characters; username 3–80 ASCII letters, digits, dot, underscore or hyphen. No default login or stored plaintext. The CLI refuses to create another user when any user already exists.

ASP.NET Core password hashing (Identity V3), cookie auth, CSRF, five failed attempts / 15-minute lockout, IP rate limit, 30-minute non-sliding cookie, current security stamp and active role validated on every protected request. One active session per user: a new login revokes the prior session; logout revokes the current stamp. Only the seeded SuperAdmin role can log in to admin for now. Users, Roles and UserRoles are shared foundations, not management screens. Later features add account/role/permission management.

Production cookies require HTTPS; production login POST refuses plain HTTP. Deploy behind properly configured TLS and trusted forwarded headers if using a reverse proxy; persist ASP.NET data-protection keys securely for deployments. Development HTTP is allowed only for local testing. No public production setup endpoint.

OTP, forgot/reset/change password, login history, device list, public registration, mobile JWT and configurable permissions are not implemented in this batch; track with upcoming user/security and client application features. Browser visual testing is not part of HTTP CI.

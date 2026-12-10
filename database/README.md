# SQL Server

Run numbered SQL scripts in order against the configured VKMasale database. F003 adds settings; F004 adds users, roles and user-role mapping; F006 seeds roles and classifies internal and external accounts. See docs/F004-AUTH.md for secure initial administrator setup. Never store production credentials in Git.

F008 adds audit logs. Apply 005-audit-logs.sql before startup or bootstrap; see docs/F008-AUDIT.md.

Batch 05: run 006-logo-webp.sql to extend the existing logo MIME constraint. No new tables or columns.

# Development standard — V2.0

Develop only on development; main is reserved for verified releases.
Implement one feature at a time: requirement, schema where needed, logic, UI where needed, functional and negative tests, commit, CI pass, freeze.
Keep one SQL Server database and shared ASP.NET Core business logic. No microservices or speculative tables.
English and Hindi are the initial languages. Customer, Dealer and Marketing Partner account data must be isolated; all sensitive actions require server-side authorization. Protect the last active Super Admin. No public settings endpoints.
The client SRS (41 pages, v1.0) is the requirement baseline. The original client document is not copied to this public repository.

## F001 acceptance
- Solution restores and builds in .NET 10.
- Application starts and /health returns 200; unimplemented admin routes return 404.
- Database diagnostic rejects missing configuration and invalid SQL credentials.
- Database diagnostic executes SELECT 1 on a temporary SQL Server.
- No real credentials or business tables committed.
- Verify CI before marking F001 complete.

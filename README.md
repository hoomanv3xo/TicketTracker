# Ticket Tracker

Ticket Tracker is a support ticket application built with ASP.NET Core, Blazor, Entity Framework Core, and SQL Server. Users sign in with ASP.NET Core Identity, create tickets, and discuss them in comments. Admin and Agent roles manage ticket status and see a dashboard backed by T-SQL stored procedures, while regular users see only their own tickets.

## Features

- Sign in with ASP.NET Core Identity (register, login, logout)
- Role-based access control (Admin, Agent, and regular users) with per-user ticket visibility
- Create tickets with validation (title, description, priority)
- Change ticket status from the list (staff only); `ClosedAt` is set when a ticket is resolved or closed and cleared when it is reopened
- Filter the list by status
- Ticket detail page with comments (joined to users)
- Dashboard backed by a SQL Server stored procedure (counts and average time to resolve), restricted to Admin and Agent
- xUnit tests for the status/`ClosedAt` rules and the access rules

## Tech stack

ASP.NET Core and Blazor (interactive server), C#, ASP.NET Core Identity, Entity Framework Core (Code First migrations), SQL Server LocalDB with T-SQL, xUnit, Git/GitHub.

## T-SQL in this repo

`sql/02_tsql_objects.sql` contains, and is safe to re-run:

- Indexes on `Tickets (Status)` (with included columns) and `TicketComments (TicketId, CreatedAt)`
- `usp_TicketStats` - dashboard numbers
- `usp_GetTickets` - filtered list with an optional parameter
- `vw_TicketLatestComment` - latest comment per ticket using a CTE and `ROW_NUMBER()`

## Security

**Authentication.** ASP.NET Core Identity with the Entity Framework Core store (SQL Server). Passwords are hashed by Identity and are never stored in plain text. Login uses an HttpOnly cookie, and form posts are protected by antiforgery tokens.

**Roles.** Two roles are seeded at startup: `Admin` and `Agent`. Users with no role are regular users.

| Capability | Regular user | Agent | Admin |
|---|---|---|---|
| Create tickets | Yes | Yes | Yes |
| View own tickets | Yes | Yes | Yes |
| View other users' tickets | No | Yes | Yes |
| Change ticket status | No | Yes | Yes |
| Open the dashboard | No | Yes | Yes |

**Data-level access.** Every ticket stores the ID of the account that created it. The access rule lives in one class (`TicketAccess`): staff see everything, other users see only their own tickets, and tickets with no owner are visible to staff only. Opening a ticket you may not view by URL shows "Ticket not found," so the page does not reveal whether the ticket exists.

**Testing.** 16 xUnit tests cover the access rules and the claim helpers (21 tests in total with the status rules). I also checked that they fail when the rule is broken: making `CanView` always allow access fails the three tests that guard against unauthorized viewing. The pages were verified manually with an Admin account and a regular account.

**Known limitations**

- The comment author is chosen from a seeded list of users, so it is not tied to the logged-in account. A user can post a comment under another name.
- Role assignment has no UI. Roles are granted with SQL.
- Email confirmation is disabled for local development, and no real email sender is configured.
- The staff-only status change is enforced in the page code but is not covered by an automated test.
- SSO and external login providers are not implemented.

## Screenshots

![Ticket list](docs/tickets.png)

![Dashboard](docs/dashboard.png)

## Run it locally

Requires the .NET 10 SDK and SQL Server LocalDB (included with Visual Studio).

1. Clone the repo.
2. Check the connection string in `appsettings.json` (defaults to `(localdb)\MSSQLLocalDB`).
3. Create the database: `dotnet ef database update`
4. Run the T-SQL objects: execute `sql/02_tsql_objects.sql` in SQL Server Object Explorer or SSMS.
5. Start the app: `dotnet run`, then register an account at `/Account/Register`.
6. To try the staff features, give an account the `Admin` role in the `AspNetUserRoles` table (the roles are created on first run), then log out and back in.
7. Run the tests: `dotnet test`

## Notes

- Timestamps are stored in UTC.
- Built to practice the ASP.NET Core / Blazor / SQL Server stack.

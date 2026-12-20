# Architecture

**Stack:** ASP.NET Core MVC (.NET 8), EF Core 8 Code-First, SQL Server, ASP.NET Core Identity.

**MVC flow:** request -> routing (`{controller=Home}/{action=Index}/{id?}`) -> controller action ->
service / `ApplicationDbContext` -> controller returns a view (strongly typed ViewModel) or redirects (POST-Redirect-GET).

| Folder | Purpose |
|---|---|
| `Models` | Entities, enums, `RoleNames` |
| `Data` | `ApplicationDbContext` (relationships, decimal precision, indexes) |
| `ViewModels` | Form/page models (prevent over-posting; users cannot post roles or prices) |
| `Services` | Business rules: booking, property, host application (role transition), check-in, files, logging, notifications |
| `Controllers` | Thin HTTP layer, constructor-injected services |
| `Seeders` | Roles, amenities, SuperAdmin (from configuration), optional demo data |
| `Views` | Razor; `_Layout` (public) and `_DashboardLayout` (Host/Admin sidebar), chosen in `_ViewStart` |

## Roles and access
- Register -> **Guest**. Admin approval of a HostApplication -> add **Host**, remove **Guest** (transaction).
- Only **SuperAdmin** (`UsersController`, `[Authorize(Roles="SuperAdmin")]` + in-action check) promotes a Guest to **Admin**.
- Controllers carry `[Authorize(Roles=...)]`; services re-check ownership (`Property.HostId == hostId`, `GuestId == userId`).
- Role changes, application decisions, booking status changes and logins are written to `ActivityLogs` (no secrets).

## Security measures
Global `AutoValidateAntiforgeryToken`; server-side validation + ViewModels; server-side pricing; image/document
validation by extension, size and magic bytes; random stored file names; guest documents stored outside `wwwroot`
and served only by `DocumentsController` to the guest or the booking's host; lockout on repeated failed logins;
security headers; roles refreshed on every request (`SecurityStampValidator` interval 0).

## Booking status flow
Pending -> Approved -> CheckedIn -> Completed; Pending/Approved -> Rejected/Cancelled.
Host can mark check-in only when the guest's check-in is Verified.

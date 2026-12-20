# Testing

**Automated (`Staybnb.Tests`, xUnit, EF in-memory):** pricing formula, date/guest/overlap/ownership rules in
`BookingService`, check-in JSON handling. Run: Visual Studio **Test > Run All Tests** or `dotnet test`.

> These tests have **not been executed** (no .NET SDK was available when the project was written).

**Manual checklist**
- [ ] Register -> user has only the Guest role; Guest cannot open `/Host/Dashboard` or `/Admin/Dashboard` (Access denied).
- [ ] Host application with no image is refused; with a non-image renamed `.jpg` is refused.
- [ ] Admin approves -> user is Host only; listing is active; notification + activity log written.
- [ ] Guest books: total matches formula; overlapping approved dates are refused; own property refused.
- [ ] Host approves/rejects; guest is notified. Another host cannot open the booking (404).
- [ ] Check-in: rules -> arrival -> upload -> submit -> host verifies -> mark checked in.
- [ ] A third user opening `/Documents/Open/{id}` gets Forbidden.
- [ ] Admin cannot see Users menu; `/Users` -> Access denied. SuperAdmin promotes a Guest to Admin.
- [ ] Messages: unread badge, read after opening. Notifications: mark read, delete, filters.

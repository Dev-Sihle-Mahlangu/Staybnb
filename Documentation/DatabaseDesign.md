# Database design

Identity tables (`AspNetUsers`, `AspNetRoles`, `AspNetUserRoles`, claims/logins/tokens) plus:

| Table | Key relationships |
|---|---|
| HostProperties | HostId -> AspNetUsers (restrict) |
| PropertyImages | PropertyId -> HostProperties (cascade) |
| Amenities, PropertyAmenities | many-to-many join (cascade) |
| Bookings | PropertyId -> HostProperties, GuestId -> AspNetUsers (restrict); index (PropertyId, CheckInDate, CheckOutDate) |
| Payments | 1:1 Booking (cascade) |
| Reviews, WishlistItems | Property + user; wishlist unique (UserId, PropertyId) |
| Messages | SenderId, ReceiverId -> AspNetUsers (restrict); index (ReceiverId, IsRead) |
| Notifications | UserId (cascade); index (UserId, IsRead) |
| ActivityLogs | UserId (set null); index CreatedAt |
| HostApplications | applicant, reviewer -> AspNetUsers (restrict); 1:1 Property; index Status |
| CheckInProcesses | 1:1 Property; `StepsJson` = `{rules:[], requiredDocuments:[]}` |
| GuestCheckIns | 1:1 Booking, -> CheckInProcess |
| GuestDocuments | GuestCheckInId (cascade); stores a server-generated file name only |

Money columns are `decimal(18,2)`. Enums are stored as `int` (see `Database/CreateSchema.sql` header).
`TotalPrice = (PricePerNight x Nights) + CleaningFee + ServiceFee`, ServiceFee = 12% of the nightly subtotal.

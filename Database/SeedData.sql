/* ============================================================
   Staybnb - optional Step 3: reference data (roles + amenities).
   Idempotent: only inserts rows that are missing. Deletes nothing.
   The app ALSO seeds these on startup, so this script is optional.

   The SuperAdmin account is NOT created here: it needs a hashed
   password, which only ASP.NET Core Identity can generate. Set
   SeedSuperAdmin:Email / Password (see README) and run the app.
   ============================================================ */
USE [StaybnbDb];
GO

INSERT INTO dbo.AspNetRoles (Id, Name, NormalizedName, ConcurrencyStamp)
SELECT CONVERT(nvarchar(450), NEWID()), r.Name, UPPER(r.Name), CONVERT(nvarchar(450), NEWID())
FROM (VALUES (N'Guest'), (N'Host'), (N'Admin'), (N'SuperAdmin')) AS r(Name)
WHERE NOT EXISTS (SELECT 1 FROM dbo.AspNetRoles x WHERE x.NormalizedName = UPPER(r.Name));

INSERT INTO dbo.Amenities (Name, IconClass)
SELECT a.Name, a.IconClass
FROM (VALUES
    (N'Wifi', N'bi-wifi'), (N'Kitchen', N'bi-cup-hot'), (N'Washer', N'bi-water'),
    (N'Dryer', N'bi-wind'), (N'Air Conditioning', N'bi-snow'), (N'Heating', N'bi-thermometer-half'),
    (N'Free Parking', N'bi-car-front'), (N'Pool', N'bi-droplet'), (N'Braai / BBQ', N'bi-fire'),
    (N'TV', N'bi-tv'), (N'Workspace', N'bi-laptop'), (N'Garden', N'bi-tree')
) AS a(Name, IconClass)
WHERE NOT EXISTS (SELECT 1 FROM dbo.Amenities x WHERE x.Name = a.Name);
GO

PRINT 'Reference data seeded.';
GO

/* ============================================================
   Staybnb - Step 2 (ALTERNATIVE to EF migrations): create all tables.
   Run in SSMS AFTER CreateDatabase.sql.

   Mirrors the EF Core model (ASP.NET Core Identity + Staybnb entities).
   Enums are stored as int:
     BookingStatus      0 Pending 1 Approved 2 Rejected 3 Cancelled 4 CheckedIn 5 Completed
     PaymentStatus      0 Pending 1 Paid 2 Refunded 3 Cancelled
     ApplicationStatus  0 Pending 1 Approved 2 Rejected
     CheckInStatus      0 NotStarted 1 InProgress 2 AwaitingVerification 3 Verified 4 ActionRequired 5 Completed
     DocumentStatus     0 Pending 1 Verified 2 Rejected

   SAFE: aborts (changes nothing) if the schema already exists.
   IMPORTANT: use EITHER this script OR EF migrations (Update-Database), not both.
   See Database/README.md.
   ============================================================ */
USE [StaybnbDb];
GO

IF OBJECT_ID(N'dbo.AspNetUsers', N'U') IS NOT NULL
BEGIN
    RAISERROR('Schema already exists in StaybnbDb. Nothing was changed.', 16, 1);
    SET NOEXEC ON;
END
GO

/* ---------- ASP.NET Core Identity ---------- */
CREATE TABLE dbo.AspNetRoles (
    Id nvarchar(450) NOT NULL CONSTRAINT PK_AspNetRoles PRIMARY KEY,
    Name nvarchar(256) NULL,
    NormalizedName nvarchar(256) NULL,
    ConcurrencyStamp nvarchar(max) NULL
);
CREATE UNIQUE INDEX RoleNameIndex ON dbo.AspNetRoles (NormalizedName) WHERE NormalizedName IS NOT NULL;

CREATE TABLE dbo.AspNetUsers (
    Id nvarchar(450) NOT NULL CONSTRAINT PK_AspNetUsers PRIMARY KEY,
    FirstName nvarchar(50) NOT NULL,
    LastName nvarchar(50) NOT NULL,
    ProfilePictureUrl nvarchar(300) NULL,
    CreatedAt datetime2 NOT NULL,
    UserName nvarchar(256) NULL,
    NormalizedUserName nvarchar(256) NULL,
    Email nvarchar(256) NULL,
    NormalizedEmail nvarchar(256) NULL,
    EmailConfirmed bit NOT NULL,
    PasswordHash nvarchar(max) NULL,
    SecurityStamp nvarchar(max) NULL,
    ConcurrencyStamp nvarchar(max) NULL,
    PhoneNumber nvarchar(max) NULL,
    PhoneNumberConfirmed bit NOT NULL,
    TwoFactorEnabled bit NOT NULL,
    LockoutEnd datetimeoffset NULL,
    LockoutEnabled bit NOT NULL,
    AccessFailedCount int NOT NULL
);
CREATE INDEX EmailIndex ON dbo.AspNetUsers (NormalizedEmail);
CREATE UNIQUE INDEX UserNameIndex ON dbo.AspNetUsers (NormalizedUserName) WHERE NormalizedUserName IS NOT NULL;

CREATE TABLE dbo.AspNetRoleClaims (
    Id int IDENTITY(1,1) NOT NULL CONSTRAINT PK_AspNetRoleClaims PRIMARY KEY,
    RoleId nvarchar(450) NOT NULL CONSTRAINT FK_AspNetRoleClaims_AspNetRoles_RoleId REFERENCES dbo.AspNetRoles(Id) ON DELETE CASCADE,
    ClaimType nvarchar(max) NULL,
    ClaimValue nvarchar(max) NULL
);
CREATE INDEX IX_AspNetRoleClaims_RoleId ON dbo.AspNetRoleClaims (RoleId);

CREATE TABLE dbo.AspNetUserClaims (
    Id int IDENTITY(1,1) NOT NULL CONSTRAINT PK_AspNetUserClaims PRIMARY KEY,
    UserId nvarchar(450) NOT NULL CONSTRAINT FK_AspNetUserClaims_AspNetUsers_UserId REFERENCES dbo.AspNetUsers(Id) ON DELETE CASCADE,
    ClaimType nvarchar(max) NULL,
    ClaimValue nvarchar(max) NULL
);
CREATE INDEX IX_AspNetUserClaims_UserId ON dbo.AspNetUserClaims (UserId);

CREATE TABLE dbo.AspNetUserLogins (
    LoginProvider nvarchar(128) NOT NULL,
    ProviderKey nvarchar(128) NOT NULL,
    ProviderDisplayName nvarchar(max) NULL,
    UserId nvarchar(450) NOT NULL CONSTRAINT FK_AspNetUserLogins_AspNetUsers_UserId REFERENCES dbo.AspNetUsers(Id) ON DELETE CASCADE,
    CONSTRAINT PK_AspNetUserLogins PRIMARY KEY (LoginProvider, ProviderKey)
);
CREATE INDEX IX_AspNetUserLogins_UserId ON dbo.AspNetUserLogins (UserId);

CREATE TABLE dbo.AspNetUserRoles (
    UserId nvarchar(450) NOT NULL CONSTRAINT FK_AspNetUserRoles_AspNetUsers_UserId REFERENCES dbo.AspNetUsers(Id) ON DELETE CASCADE,
    RoleId nvarchar(450) NOT NULL CONSTRAINT FK_AspNetUserRoles_AspNetRoles_RoleId REFERENCES dbo.AspNetRoles(Id) ON DELETE CASCADE,
    CONSTRAINT PK_AspNetUserRoles PRIMARY KEY (UserId, RoleId)
);
CREATE INDEX IX_AspNetUserRoles_RoleId ON dbo.AspNetUserRoles (RoleId);

CREATE TABLE dbo.AspNetUserTokens (
    UserId nvarchar(450) NOT NULL CONSTRAINT FK_AspNetUserTokens_AspNetUsers_UserId REFERENCES dbo.AspNetUsers(Id) ON DELETE CASCADE,
    LoginProvider nvarchar(128) NOT NULL,
    Name nvarchar(128) NOT NULL,
    Value nvarchar(max) NULL,
    CONSTRAINT PK_AspNetUserTokens PRIMARY KEY (UserId, LoginProvider, Name)
);

/* ---------- Staybnb tables ---------- */
CREATE TABLE dbo.Amenities (
    Id int IDENTITY(1,1) NOT NULL CONSTRAINT PK_Amenities PRIMARY KEY,
    Name nvarchar(50) NOT NULL,
    IconClass nvarchar(50) NOT NULL
);

CREATE TABLE dbo.HostProperties (
    Id int IDENTITY(1,1) NOT NULL CONSTRAINT PK_HostProperties PRIMARY KEY,
    Title nvarchar(100) NOT NULL,
    Description nvarchar(2000) NOT NULL,
    PricePerNight decimal(18,2) NOT NULL,
    HostId nvarchar(450) NOT NULL CONSTRAINT FK_HostProperties_AspNetUsers_HostId REFERENCES dbo.AspNetUsers(Id),
    Address nvarchar(250) NOT NULL,
    City nvarchar(100) NOT NULL,
    PropertyType nvarchar(50) NOT NULL,
    MaxGuests int NOT NULL,
    Bedrooms int NOT NULL,
    Beds int NOT NULL,
    Bathrooms int NOT NULL,
    CleaningFee decimal(18,2) NOT NULL,
    IsActive bit NOT NULL,
    CreatedAt datetime2 NOT NULL
);
CREATE INDEX IX_HostProperties_HostId ON dbo.HostProperties (HostId);
CREATE INDEX IX_HostProperties_IsActive_City ON dbo.HostProperties (IsActive, City);

CREATE TABLE dbo.PropertyImages (
    Id int IDENTITY(1,1) NOT NULL CONSTRAINT PK_PropertyImages PRIMARY KEY,
    PropertyId int NOT NULL CONSTRAINT FK_PropertyImages_HostProperties_PropertyId REFERENCES dbo.HostProperties(Id) ON DELETE CASCADE,
    ImageUrl nvarchar(300) NOT NULL
);
CREATE INDEX IX_PropertyImages_PropertyId ON dbo.PropertyImages (PropertyId);

CREATE TABLE dbo.PropertyAmenities (
    PropertyId int NOT NULL CONSTRAINT FK_PropertyAmenities_HostProperties_PropertyId REFERENCES dbo.HostProperties(Id) ON DELETE CASCADE,
    AmenityId int NOT NULL CONSTRAINT FK_PropertyAmenities_Amenities_AmenityId REFERENCES dbo.Amenities(Id) ON DELETE CASCADE,
    CONSTRAINT PK_PropertyAmenities PRIMARY KEY (PropertyId, AmenityId)
);
CREATE INDEX IX_PropertyAmenities_AmenityId ON dbo.PropertyAmenities (AmenityId);

CREATE TABLE dbo.Bookings (
    Id int IDENTITY(1,1) NOT NULL CONSTRAINT PK_Bookings PRIMARY KEY,
    PropertyId int NOT NULL CONSTRAINT FK_Bookings_HostProperties_PropertyId REFERENCES dbo.HostProperties(Id),
    GuestId nvarchar(450) NOT NULL CONSTRAINT FK_Bookings_AspNetUsers_GuestId REFERENCES dbo.AspNetUsers(Id),
    CheckInDate datetime2 NOT NULL,
    CheckOutDate datetime2 NOT NULL,
    GuestCount int NOT NULL,
    CleaningFee decimal(18,2) NOT NULL,
    ServiceFee decimal(18,2) NOT NULL,
    TotalPrice decimal(18,2) NOT NULL,
    Status int NOT NULL,
    CreatedAt datetime2 NOT NULL,
    DecisionAt datetime2 NULL
);
CREATE INDEX IX_Bookings_GuestId ON dbo.Bookings (GuestId);
CREATE INDEX IX_Bookings_PropertyId_CheckInDate_CheckOutDate ON dbo.Bookings (PropertyId, CheckInDate, CheckOutDate);

CREATE TABLE dbo.Payments (
    Id int IDENTITY(1,1) NOT NULL CONSTRAINT PK_Payments PRIMARY KEY,
    BookingId int NOT NULL CONSTRAINT FK_Payments_Bookings_BookingId REFERENCES dbo.Bookings(Id) ON DELETE CASCADE,
    Amount decimal(18,2) NOT NULL,
    Status int NOT NULL,
    CreatedAt datetime2 NOT NULL
);
CREATE UNIQUE INDEX IX_Payments_BookingId ON dbo.Payments (BookingId);

CREATE TABLE dbo.Reviews (
    Id int IDENTITY(1,1) NOT NULL CONSTRAINT PK_Reviews PRIMARY KEY,
    PropertyId int NOT NULL CONSTRAINT FK_Reviews_HostProperties_PropertyId REFERENCES dbo.HostProperties(Id) ON DELETE CASCADE,
    ReviewerId nvarchar(450) NOT NULL CONSTRAINT FK_Reviews_AspNetUsers_ReviewerId REFERENCES dbo.AspNetUsers(Id),
    Rating int NOT NULL,
    Comment nvarchar(1000) NULL,
    CreatedAt datetime2 NOT NULL
);
CREATE INDEX IX_Reviews_PropertyId ON dbo.Reviews (PropertyId);
CREATE INDEX IX_Reviews_ReviewerId ON dbo.Reviews (ReviewerId);

CREATE TABLE dbo.WishlistItems (
    Id int IDENTITY(1,1) NOT NULL CONSTRAINT PK_WishlistItems PRIMARY KEY,
    UserId nvarchar(450) NOT NULL CONSTRAINT FK_WishlistItems_AspNetUsers_UserId REFERENCES dbo.AspNetUsers(Id) ON DELETE CASCADE,
    PropertyId int NOT NULL CONSTRAINT FK_WishlistItems_HostProperties_PropertyId REFERENCES dbo.HostProperties(Id) ON DELETE CASCADE,
    CreatedAt datetime2 NOT NULL
);
CREATE UNIQUE INDEX IX_WishlistItems_UserId_PropertyId ON dbo.WishlistItems (UserId, PropertyId);
CREATE INDEX IX_WishlistItems_PropertyId ON dbo.WishlistItems (PropertyId);

CREATE TABLE dbo.Messages (
    Id int IDENTITY(1,1) NOT NULL CONSTRAINT PK_Messages PRIMARY KEY,
    SenderId nvarchar(450) NOT NULL CONSTRAINT FK_Messages_AspNetUsers_SenderId REFERENCES dbo.AspNetUsers(Id),
    ReceiverId nvarchar(450) NOT NULL CONSTRAINT FK_Messages_AspNetUsers_ReceiverId REFERENCES dbo.AspNetUsers(Id),
    Content nvarchar(2000) NOT NULL,
    Timestamp datetime2 NOT NULL,
    IsRead bit NOT NULL
);
CREATE INDEX IX_Messages_SenderId ON dbo.Messages (SenderId);
CREATE INDEX IX_Messages_ReceiverId_IsRead ON dbo.Messages (ReceiverId, IsRead);

CREATE TABLE dbo.ActivityLogs (
    Id int IDENTITY(1,1) NOT NULL CONSTRAINT PK_ActivityLogs PRIMARY KEY,
    UserId nvarchar(450) NULL CONSTRAINT FK_ActivityLogs_AspNetUsers_UserId REFERENCES dbo.AspNetUsers(Id) ON DELETE SET NULL,
    Action nvarchar(100) NOT NULL,
    ActivityType int NOT NULL,
    Details nvarchar(500) NULL,
    CreatedAt datetime2 NOT NULL
);
CREATE INDEX IX_ActivityLogs_UserId ON dbo.ActivityLogs (UserId);
CREATE INDEX IX_ActivityLogs_CreatedAt ON dbo.ActivityLogs (CreatedAt);

CREATE TABLE dbo.Notifications (
    Id int IDENTITY(1,1) NOT NULL CONSTRAINT PK_Notifications PRIMARY KEY,
    UserId nvarchar(450) NOT NULL CONSTRAINT FK_Notifications_AspNetUsers_UserId REFERENCES dbo.AspNetUsers(Id) ON DELETE CASCADE,
    Title nvarchar(100) NOT NULL,
    Message nvarchar(500) NULL,
    Type int NOT NULL,
    IsRead bit NOT NULL,
    Link nvarchar(300) NULL,
    CreatedAt datetime2 NOT NULL
);
CREATE INDEX IX_Notifications_UserId_IsRead ON dbo.Notifications (UserId, IsRead);

CREATE TABLE dbo.HostApplications (
    Id int IDENTITY(1,1) NOT NULL CONSTRAINT PK_HostApplications PRIMARY KEY,
    ApplicationUserId nvarchar(450) NOT NULL CONSTRAINT FK_HostApplications_AspNetUsers_ApplicationUserId REFERENCES dbo.AspNetUsers(Id),
    PropertyId int NOT NULL CONSTRAINT FK_HostApplications_HostProperties_PropertyId REFERENCES dbo.HostProperties(Id),
    Status int NOT NULL,
    AppliedAt datetime2 NOT NULL,
    ReviewedById nvarchar(450) NULL CONSTRAINT FK_HostApplications_AspNetUsers_ReviewedById REFERENCES dbo.AspNetUsers(Id),
    ReviewedAt datetime2 NULL,
    RejectionReason nvarchar(500) NULL
);
CREATE INDEX IX_HostApplications_ApplicationUserId ON dbo.HostApplications (ApplicationUserId);
CREATE UNIQUE INDEX IX_HostApplications_PropertyId ON dbo.HostApplications (PropertyId);
CREATE INDEX IX_HostApplications_ReviewedById ON dbo.HostApplications (ReviewedById);
CREATE INDEX IX_HostApplications_Status ON dbo.HostApplications (Status);

CREATE TABLE dbo.CheckInProcesses (
    Id int IDENTITY(1,1) NOT NULL CONSTRAINT PK_CheckInProcesses PRIMARY KEY,
    PropertyId int NOT NULL CONSTRAINT FK_CheckInProcesses_HostProperties_PropertyId REFERENCES dbo.HostProperties(Id) ON DELETE CASCADE,
    Title nvarchar(200) NOT NULL,
    StepsJson nvarchar(max) NOT NULL,
    CreatedAt datetime2 NOT NULL
);
CREATE UNIQUE INDEX IX_CheckInProcesses_PropertyId ON dbo.CheckInProcesses (PropertyId);

CREATE TABLE dbo.GuestCheckIns (
    Id int IDENTITY(1,1) NOT NULL CONSTRAINT PK_GuestCheckIns PRIMARY KEY,
    BookingId int NOT NULL CONSTRAINT FK_GuestCheckIns_Bookings_BookingId REFERENCES dbo.Bookings(Id) ON DELETE CASCADE,
    CheckInProcessId int NOT NULL CONSTRAINT FK_GuestCheckIns_CheckInProcesses_CheckInProcessId REFERENCES dbo.CheckInProcesses(Id),
    Status int NOT NULL,
    CurrentStep int NOT NULL,
    RulesAcceptedAt datetime2 NULL,
    ArrivalTime nvarchar(20) NULL,
    ContactPhone nvarchar(30) NULL,
    Notes nvarchar(500) NULL,
    SubmittedAt datetime2 NULL,
    CreatedAt datetime2 NOT NULL
);
CREATE UNIQUE INDEX IX_GuestCheckIns_BookingId ON dbo.GuestCheckIns (BookingId);
CREATE INDEX IX_GuestCheckIns_CheckInProcessId ON dbo.GuestCheckIns (CheckInProcessId);

CREATE TABLE dbo.GuestDocuments (
    Id int IDENTITY(1,1) NOT NULL CONSTRAINT PK_GuestDocuments PRIMARY KEY,
    GuestCheckInId int NOT NULL CONSTRAINT FK_GuestDocuments_GuestCheckIns_GuestCheckInId REFERENCES dbo.GuestCheckIns(Id) ON DELETE CASCADE,
    DocumentType nvarchar(100) NOT NULL,
    FileName nvarchar(200) NOT NULL,
    OriginalFileName nvarchar(200) NULL,
    Status int NOT NULL,
    UploadedAt datetime2 NOT NULL,
    ReviewedAt datetime2 NULL,
    ReviewNote nvarchar(250) NULL
);
CREATE INDEX IX_GuestDocuments_GuestCheckInId ON dbo.GuestDocuments (GuestCheckInId);
GO

SET NOEXEC OFF;
PRINT 'Staybnb schema created.';
GO

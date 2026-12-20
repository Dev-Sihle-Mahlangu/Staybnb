namespace Staybnb.Web.Models;

public enum BookingStatus
{
    Pending = 0,
    Approved = 1,
    Rejected = 2,
    Cancelled = 3,
    CheckedIn = 4,
    Completed = 5
}

public enum PaymentStatus
{
    Pending = 0,
    Paid = 1,
    Refunded = 2,
    Cancelled = 3
}

public enum ApplicationStatus
{
    Pending = 0,
    Approved = 1,
    Rejected = 2
}

public enum ActivityType
{
    Login = 0,
    Logout = 1,
    Registration = 2,
    RoleChange = 3,
    HostApplication = 4,
    Property = 5,
    Booking = 6,
    CheckIn = 7,
    Messaging = 8,
    System = 9
}

public enum NotificationType
{
    General = 0,
    Booking = 1,
    Message = 2,
    HostApplication = 3,
    CheckIn = 4,
    RoleChange = 5
}

public enum CheckInStatus
{
    NotStarted = 0,
    InProgress = 1,
    AwaitingVerification = 2,
    Verified = 3,
    ActionRequired = 4,
    Completed = 5
}

public enum DocumentStatus
{
    Pending = 0,
    Verified = 1,
    Rejected = 2
}

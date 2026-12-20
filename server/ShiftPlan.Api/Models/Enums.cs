namespace ShiftPlan.Api.Models;

public enum UserRole
{
    Manager,
    Employee
}

public enum ScheduleStatus
{
    Draft,
    Published
}

public enum ShiftType
{
    Day,
    Night
}

public enum RequestType
{
    Leave,
    Swap
}

public enum RequestStatus
{
    Pending,
    Approved,
    Rejected
}

public enum AbsenceStatus
{
    Reported,
    Verified
}

public enum NotificationKind
{
    SchedulePublished,
    RequestDecided,
    AbsenceVerified
}

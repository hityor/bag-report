namespace bar_report_backend.Data.Entities;

public enum BugStatus
{
    NEW,
    TEAM_ASSIGNED,
    IN_PROGRESS,
    DELAYED,
    FAILED,
    READY_FOR_REVIEW,
    REWORK,
    CLOSED
}

public enum Priority
{
    CRITICAL,
    HIGH,
    MEDIUM,
    LOW
}

public enum EventType
{
    CREATED,
    TEAM_ASSIGNED,
    DEVELOPERS_ASSIGNED,
    DEADLINE_CHANGED,
    FIX_ORDER_CHANGED,
    COMMENT_ADDED,
    DELAY_REPORTED,
    FIX_FAILED,
    READY_FOR_REVIEW,
    VERIFICATION_PASSED,
    VERIFICATION_FAILED
}

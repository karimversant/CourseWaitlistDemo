using CourseWaitlist.Domain;

namespace CourseWaitlist.Application;

public interface ICourseRepository
{
    CourseOffering GetOffering();
}

public enum RegistrationStatus { Enrolled, Waitlisted, AlreadyEnrolled, AlreadyWaitlisted, PrerequisiteNotMet, NotRegistered, Dropped, RemovedFromWaitlist, InvalidRequest }
public sealed record RegistrationResult(RegistrationStatus Status, string Message, string? LearnerId = null, string? PromotedLearnerId = null);
public sealed record CourseStatus(string CourseId, int Capacity, int AvailableSeats, IReadOnlyList<string> Enrolled, IReadOnlyList<string> Waitlisted);

public interface ICourseRegistrationService
{
    RegistrationResult Enroll(string? learnerId);
    RegistrationResult Drop(string? learnerId);
    CourseStatus GetStatus();
}

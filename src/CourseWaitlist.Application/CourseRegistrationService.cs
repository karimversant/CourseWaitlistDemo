namespace CourseWaitlist.Application;

public sealed class CourseRegistrationService(ICourseRepository repository) : ICourseRegistrationService
{
    // One lock covers the complete read/validate/write/promotion workflow.
    // This is intentionally a single-process synchronization strategy.
    private readonly object _gate = new();

    public RegistrationResult Enroll(string? learnerId)
    {
        if (string.IsNullOrWhiteSpace(learnerId))
            return new(RegistrationStatus.InvalidRequest, "LearnerId is required.");
        learnerId = learnerId.Trim();

        lock (_gate)
        {
            var course = repository.GetOffering();
            if (course.Enrolled.Contains(learnerId, StringComparer.OrdinalIgnoreCase))
                return new(RegistrationStatus.AlreadyEnrolled, "Learner is already enrolled.", learnerId);
            if (course.Waitlisted.Contains(learnerId, StringComparer.OrdinalIgnoreCase))
                return new(RegistrationStatus.AlreadyWaitlisted, "Learner is already on the waitlist.", learnerId);
            if (!course.MeetsPrerequisite(learnerId))
                return new(RegistrationStatus.PrerequisiteNotMet, "Learner does not satisfy the prerequisite.", learnerId);

            if (course.AvailableSeats > 0)
            {
                course.Enroll(learnerId);
                return new(RegistrationStatus.Enrolled, "Enrollment successful.", learnerId);
            }

            course.AddToWaitlist(learnerId);
            return new(RegistrationStatus.Waitlisted, "Course is full; learner added to the waitlist.", learnerId);
        }
    }

    public RegistrationResult Drop(string? learnerId)
    {
        if (string.IsNullOrWhiteSpace(learnerId))
            return new(RegistrationStatus.InvalidRequest, "LearnerId is required.");
        learnerId = learnerId.Trim();

        lock (_gate)
        {
            var course = repository.GetOffering();
            if (course.RemoveFromWaitlist(learnerId))
                return new(RegistrationStatus.RemovedFromWaitlist, "Learner was removed from the waitlist; no seat was opened.", learnerId);
            if (!course.RemoveEnrolled(learnerId))
                return new(RegistrationStatus.NotRegistered, "Learner is not enrolled.", learnerId);

            // FIFO among eligible learners. Ineligible entries are skipped and removed,
            // so they cannot block later eligible learners.
            string? promoted = null;
            while (course.Waitlisted.Count > 0)
            {
                var next = course.Waitlisted[0];
                course.RemoveFromWaitlist(next);
                if (!course.MeetsPrerequisite(next))
                    continue;
                course.Enroll(next);
                promoted = next;
                break;
            }

            return new(RegistrationStatus.Dropped, "Enrollment dropped.", learnerId, promoted);
        }
    }

    public CourseStatus GetStatus()
    {
        lock (_gate)
        {
            var c = repository.GetOffering();
            return new(c.CourseId, c.Capacity, c.AvailableSeats, c.Enrolled.ToArray(), c.Waitlisted.ToArray());
        }
    }
}

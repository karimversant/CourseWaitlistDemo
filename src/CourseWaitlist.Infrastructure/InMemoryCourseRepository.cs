using CourseWaitlist.Application;
using CourseWaitlist.Domain;

namespace CourseWaitlist.Infrastructure;

public sealed class InMemoryCourseRepository : ICourseRepository
{
    private readonly CourseOffering _offering = new(
        courseId: "COURSE-101",
        capacity: 2,
        prerequisiteQualifiedLearners: ["learner-001", "learner-002", "learner-003", "learner-004", "learner-005", "learner-006", "learner-007", "learner-008", "learner-009", "learner-010"]);

    public CourseOffering GetOffering() => _offering;
}

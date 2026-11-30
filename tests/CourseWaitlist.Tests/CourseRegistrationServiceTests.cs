using CourseWaitlist.Application;
using CourseWaitlist.Domain;
using FluentAssertions;
using Moq;
using Xunit;

namespace CourseWaitlist.Tests;

public sealed class CourseRegistrationServiceTests
{
    private static (CourseRegistrationService Service, CourseOffering Course) Create(int capacity = 2,
        params string[] eligible)
    {
        var course = new CourseOffering("TEST-1", capacity, eligible);
        var repo = new Mock<ICourseRepository>();
        repo.Setup(x => x.GetOffering()).Returns(course);
        return (new CourseRegistrationService(repo.Object), course);
    }

    [Fact]
    public void Enroll_WhenSeatAvailable_EnrollsLearner()
    {
        var (sut, _) = Create(2, "A");
        sut.Enroll("A").Status.Should().Be(RegistrationStatus.Enrolled);
        sut.GetStatus().AvailableSeats.Should().Be(1);
    }

    [Fact]
    public void Enroll_WhenFull_AddsEligibleLearnerToWaitlist()
    {
        var (sut, _) = Create(1, "A", "B");
        sut.Enroll("A");
        sut.Enroll("B").Status.Should().Be(RegistrationStatus.Waitlisted);
        sut.GetStatus().Waitlisted.Should().ContainSingle().Which.Should().Be("B");
    }

    [Fact]
    public void Enroll_DuplicateRequests_DoNotDuplicateRecords()
    {
        var (sut, _) = Create(1, "A", "B");
        sut.Enroll("A");
        sut.Enroll("A").Status.Should().Be(RegistrationStatus.AlreadyEnrolled);
        sut.Enroll("B");
        sut.Enroll("B").Status.Should().Be(RegistrationStatus.AlreadyWaitlisted);
        sut.GetStatus().Enrolled.Should().ContainSingle();
        sut.GetStatus().Waitlisted.Should().ContainSingle();
    }

    [Fact]
    public void Drop_PromotesEarliestEligibleWaitlistedLearner()
    {
        var (sut, _) = Create(1, "A", "B", "C");
        sut.Enroll("A"); sut.Enroll("B"); sut.Enroll("C");
        var result = sut.Drop("A");
        result.PromotedLearnerId.Should().Be("B");
        sut.GetStatus().Enrolled.Should().Contain("B");
        sut.GetStatus().Waitlisted.Should().ContainSingle().Which.Should().Be("C");
        sut.GetStatus().AvailableSeats.Should().Be(0);
    }

    [Fact]
    public void Enroll_WhenPrerequisiteFails_DoesNotChangeState()
    {
        var (sut, _) = Create(1, "A");
        sut.Enroll("X").Status.Should().Be(RegistrationStatus.PrerequisiteNotMet);
        sut.GetStatus().Enrolled.Should().BeEmpty();
        sut.GetStatus().Waitlisted.Should().BeEmpty();
    }

    [Fact]
    public void Drop_WhenLearnerNotEnrolled_ReturnsClearResultWithoutChangingState()
    {
        var (sut, _) = Create(1, "A");
        sut.Enroll("A");
        var before = sut.GetStatus();
        sut.Drop("missing").Status.Should().Be(RegistrationStatus.NotRegistered);
        sut.GetStatus().Should().BeEquivalentTo(before);
    }

    [Fact]
    public void Drop_WithBlankLearner_IsInvalid()
    {
        var (sut, _) = Create(1, "A");
        sut.Drop(" ").Status.Should().Be(RegistrationStatus.InvalidRequest);
        sut.GetStatus().Enrolled.Should().BeEmpty();
    }

    [Fact]
    public void Drop_SkipsAndRemovesIneligibleWaitlistEntry()
    {
        var (sut, course) = Create(1, "A", "C");
        sut.Enroll("A");
        course.AddToWaitlist("B"); // Simulates eligibility changing after joining.
        course.AddToWaitlist("C");
        var result = sut.Drop("A");
        result.PromotedLearnerId.Should().Be("C");
        sut.GetStatus().Waitlisted.Should().BeEmpty();
    }

    [Fact]
    public async Task ConcurrentEnrollment_NeverExceedsCapacity()
    {
        var (sut, _) = Create(3, Enumerable.Range(1, 100).Select(i => $"L{i}").ToArray());
        var tasks = Enumerable.Range(1, 100)
            .Select(i => Task.Run(() => sut.Enroll($"L{i}")));
        await Task.WhenAll(tasks);
        sut.GetStatus().Enrolled.Should().HaveCount(3);
        sut.GetStatus().Waitlisted.Should().HaveCount(97);
        sut.GetStatus().AvailableSeats.Should().Be(0);
    }
}

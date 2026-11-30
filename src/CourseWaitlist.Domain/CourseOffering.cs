namespace CourseWaitlist.Domain;

public sealed class CourseOffering
{
    private readonly List<string> _enrolled = [];
    private readonly List<string> _waitlisted = [];
    private readonly HashSet<string> _prerequisiteQualified = new(StringComparer.OrdinalIgnoreCase);

    public CourseOffering(string courseId, int capacity, IEnumerable<string>? prerequisiteQualifiedLearners = null)
    {
        if (string.IsNullOrWhiteSpace(courseId)) throw new ArgumentException("Course id is required.", nameof(courseId));
        if (capacity <= 0) throw new ArgumentOutOfRangeException(nameof(capacity), "Capacity must be greater than zero.");
        CourseId = courseId;
        Capacity = capacity;
        if (prerequisiteQualifiedLearners is not null)
            foreach (var learner in prerequisiteQualifiedLearners.Where(x => !string.IsNullOrWhiteSpace(x)))
                _prerequisiteQualified.Add(learner.Trim());
    }

    public string CourseId { get; }
    public int Capacity { get; }
    public IReadOnlyList<string> Enrolled => _enrolled.AsReadOnly();
    public IReadOnlyList<string> Waitlisted => _waitlisted.AsReadOnly();
    public int AvailableSeats => Capacity - _enrolled.Count;
    public bool MeetsPrerequisite(string learnerId) => _prerequisiteQualified.Contains(learnerId);

    public void Enroll(string learnerId) => _enrolled.Add(learnerId);
    public void AddToWaitlist(string learnerId) => _waitlisted.Add(learnerId);
    public bool RemoveEnrolled(string learnerId) => _enrolled.Remove(learnerId);
    public bool RemoveFromWaitlist(string learnerId) => _waitlisted.Remove(learnerId);
}

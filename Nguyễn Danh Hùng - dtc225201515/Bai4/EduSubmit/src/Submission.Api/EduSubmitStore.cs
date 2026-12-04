public sealed class EduSubmitStore
{
    public IReadOnlyList<Assignment> Assignments { get; } = Array.AsReadOnly<Assignment>(
    [
        new(1, "Bài 1: Web API", "Tạo máy chủ ASP.NET Core và máy khách HTTP."),
        new(2, "Bài 2: REST", "Dùng các phương thức HTTP và kiểm tra mã trạng thái."),
        new(4, "Bài 4: GraphQL", "Viết truy vấn và chọn các trường cần hiển thị.")
    ]);

    private readonly List<Submission> _submissions =
    [
        new(Guid.Parse("00000000-0000-0000-0000-000000000001"), 1, "SV001", "received", DateTimeOffset.UnixEpoch),
        new(Guid.Parse("00000000-0000-0000-0000-000000000002"), 1, "SV002", "received", DateTimeOffset.UnixEpoch),
        new(Guid.Parse("00000000-0000-0000-0000-000000000003"), 2, "SV001", "received", DateTimeOffset.UnixEpoch)
    ];

    public int CountSubmissions(int assignmentId)
    {
        lock (_submissions)
        {
            return _submissions.Count(submission => submission.AssignmentId == assignmentId);
        }
    }

    public Submission AddSubmission(CreateSubmissionRequest request)
    {
        var submission = new Submission(
            Guid.NewGuid(), request.AssignmentId, request.StudentCode.Trim(), "received", DateTimeOffset.UtcNow);

        lock (_submissions)
        {
            _submissions.Add(submission);
        }

        return submission;
    }

    public Submission? FindSubmission(Guid id)
    {
        lock (_submissions)
        {
            return _submissions.Find(submission => submission.Id == id);
        }
    }
}

public sealed record Assignment(int Id, string Title, string Description);
public sealed record CreateSubmissionRequest(int AssignmentId, string StudentCode, string RepositoryUrl);
public sealed record Submission(Guid Id, int AssignmentId, string StudentCode, string Status, DateTimeOffset ReceivedAt);

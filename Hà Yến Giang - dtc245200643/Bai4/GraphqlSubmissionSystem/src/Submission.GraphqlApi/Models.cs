public record Assignment(
    int Id,
    string Title,
    string Description,
    DateOnly DueDate,
    bool IsOpen,
    List<Submission> Submissions
);
public record Submission(string StudentCode, string Status);
public record GraphqlRequest(string Query);
public record GraphqlResponse(object? Data, List<string>? Errors)
{
    public bool HasErrors => Errors != null && Errors.Count > 0;

    public static GraphqlResponse FromError(string message)
    {
        return new GraphqlResponse(null, new List<string> { message });
    }
}
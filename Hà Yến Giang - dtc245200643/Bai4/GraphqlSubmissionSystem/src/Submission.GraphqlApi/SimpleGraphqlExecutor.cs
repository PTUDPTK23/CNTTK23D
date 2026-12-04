using System.Text.RegularExpressions;
public sealed class SimpleGraphqlExecutor
{
    private static readonly string[] SupportedAssignmentFields =
    [
        "id",
        "title",
        "description",
        "dueDate",
        "isOpen",
        "submissionCount"
    ];
    private readonly List<Assignment> _assignments;
    public SimpleGraphqlExecutor(List<Assignment> assignments)
    {
        _assignments = assignments;
    }
    public GraphqlResponse Execute(string? query)
    {
        if (string.IsNullOrWhiteSpace(query))
            return GraphqlResponse.FromError(
                "Truy van GraphQL khong duoc rong.");

        var requestedFields = ParseAssignmentFields(query);

        if (requestedFields.Count == 0)
            return GraphqlResponse.FromError(
                "Truy van can co dang: query { assignments { id title } }.");

        var unsupportedFields = requestedFields
            .Except(SupportedAssignmentFields, StringComparer.Ordinal)
            .ToArray();

        if (unsupportedFields.Length > 0)
            return GraphqlResponse.FromError(
                $"Truong khong ho tro: {string.Join(", ", unsupportedFields)}.");

        var result = _assignments
    .Select(assignment => ShapeAssignment(assignment, requestedFields))
    .ToList();
        return new GraphqlResponse(new { assignments = result },null);
    }
    private static List<string> ParseAssignmentFields(string query)
    {
        var match = Regex.Match(
            query,
            @"assignments\s*\{([^{}]*)\}");

        if (!match.Success)
            return new List<string>();

        return Regex.Matches(
                match.Groups[1].Value,
                @"\b[A-Za-z_][A-Za-z0-9_]*\b")
            .Select(m => m.Value)
            .Distinct(StringComparer.Ordinal)
            .ToList();
    }
    private static Dictionary<string, object?> ShapeAssignment(
    Assignment assignment,
    IReadOnlyList<string> requestedFields)
{
    var shaped = new Dictionary<string, object?>();

    foreach (var field in requestedFields)
    {
        shaped[field] = field switch
        {
            "id" => assignment.Id,
            "title" => assignment.Title,
            "description" => assignment.Description,
            "dueDate" => assignment.DueDate.ToString("yyyy-MM-dd"),
            "isOpen" => assignment.IsOpen,
            "submissionCount" => assignment.Submissions.Count,
            _ => null
        };
    }

    return shaped;
}
}
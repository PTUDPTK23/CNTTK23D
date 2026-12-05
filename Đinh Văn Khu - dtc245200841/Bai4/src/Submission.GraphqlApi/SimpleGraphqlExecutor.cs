using System.Text.Json.Serialization;
using System.Text.RegularExpressions;

sealed class SimpleGraphqlExecutor(List<Assignment> assignments)
{
    private static readonly string[] SupportedAssignmentFields =
    ["id", "title", "description", "dueDate", "isOpen", "submissionCount", "maxPoints"];

    private static readonly Regex AssignmentSelection = new(
        @"\bassignments\s*\{(?<fields>[^{}]*)\}",
        RegexOptions.CultureInvariant | RegexOptions.Compiled);

    public GraphqlResponse Execute(string? query)
    {
        if (string.IsNullOrWhiteSpace(query))
        {
            return GraphqlResponse.FromError("Truy van GraphQL khong duoc rong.");
        }

        var match = AssignmentSelection.Match(query);
        if (!match.Success)
        {
            return GraphqlResponse.FromError(
                "Truy van can co dang: query { assignments { id title } }.");
        }

        var requestedFields = match.Groups["fields"].Value
            .Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Distinct(StringComparer.Ordinal)
            .ToArray();

        if (requestedFields.Length == 0)
        {
            return GraphqlResponse.FromError("Truy van assignments can co it nhat mot truong.");
        }

        var unsupportedFields = requestedFields
            .Except(SupportedAssignmentFields, StringComparer.Ordinal)
            .ToArray();

        if (unsupportedFields.Length > 0)
        {
            return GraphqlResponse.FromError(
                $"Truong khong ho tro: {string.Join(", ", unsupportedFields)}.");
        }

        var shapedAssignments = assignments
            .Select(assignment => ShapeAssignment(assignment, requestedFields))
            .ToArray();

        return GraphqlResponse.FromData(new Dictionary<string, object?>
        {
            ["assignments"] = shapedAssignments
        });
    }

    private static Dictionary<string, object?> ShapeAssignment(
        Assignment assignment,
        IReadOnlyList<string> requestedFields)
    {
        var shaped = new Dictionary<string, object?>(StringComparer.Ordinal);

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
                "maxPoints" => assignment.MaxPoints,
                _ => null
            };
        }

        return shaped;
    }
}

sealed record GraphqlResponse(
    Dictionary<string, object?>? Data,
    string[]? Errors,
    [property: JsonIgnore] bool HasErrors)
{
    public static GraphqlResponse FromData(Dictionary<string, object?> data) => new(data, null, false);

    public static GraphqlResponse FromError(string message) => new(null, [message], true);
}

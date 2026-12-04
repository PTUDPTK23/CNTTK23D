using System.Text.RegularExpressions;

sealed class SimpleGraphqlExecutor(IReadOnlyList<Assignment> assignments)
{
    private static readonly string[] SupportedAssignmentFields =
        ["id", "title", "description", "dueDate", "isOpen", "maxPoints", "submissionCount"];

    public GraphqlResponse Execute(string? query)
    {
        if (string.IsNullOrWhiteSpace(query))
            return GraphqlResponse.FromError("Truy van GraphQL khong duoc rong.");

        var match = Regex.Match(query, @"\bassignments\s*\{(?<fields>[^{}]*)\}", RegexOptions.Singleline);
        if (!match.Success)
            return GraphqlResponse.FromError("Truy van can co dang: query { assignments { id title } }.");

        var requestedFields = Regex.Matches(match.Groups["fields"].Value, @"[A-Za-z_][A-Za-z0-9_]*")
            .Select(m => m.Value)
            .Distinct(StringComparer.Ordinal)
            .ToArray();
        if (requestedFields.Length == 0)
            return GraphqlResponse.FromError("Assignments phai yeu cau it nhat mot truong.");

        var unsupported = requestedFields.Except(SupportedAssignmentFields, StringComparer.Ordinal).ToArray();
        if (unsupported.Length > 0)
            return GraphqlResponse.FromError($"Truong khong ho tro: {string.Join(", ", unsupported)}.");

        var shaped = assignments.Select(assignment => ShapeAssignment(assignment, requestedFields)).ToArray();
        return GraphqlResponse.FromData(new Dictionary<string, object?> { ["assignments"] = shaped });
    }

    private static Dictionary<string, object?> ShapeAssignment(Assignment assignment,
        IReadOnlyList<string> requestedFields)
    {
        var result = new Dictionary<string, object?>();
        foreach (var field in requestedFields)
        {
            result[field] = field switch
            {
                "id" => assignment.Id,
                "title" => assignment.Title,
                "description" => assignment.Description,
                "dueDate" => assignment.DueDate.ToString("yyyy-MM-dd"),
                "isOpen" => assignment.IsOpen,
                "maxPoints" => assignment.MaxPoints,
                "submissionCount" => assignment.Submissions.Count,
                _ => null
            };
        }
        return result;
    }
}

using System.Text.RegularExpressions;

sealed class SimpleGraphqlExecutor
{
    private static readonly string[] SupportedAssignmentFields =
        ["id", "title", "description", "dueDate", "isOpen", "submissionCount", "maxPoints"];
    private readonly List<Assignment> assignments;
    public SimpleGraphqlExecutor(List<Assignment> assignments) => this.assignments = assignments;
    public GraphqlResponse Execute(string? query)
    {
        if (string.IsNullOrWhiteSpace(query))
            return GraphqlResponse.FromError("Truy van GraphQL khong duoc rong.");
        var fields = ParseAssignmentFields(query);
        if (fields.Count == 0)
            return GraphqlResponse.FromError("Truy van can co dang: query { assignments { id title } }.");
        var unsupported = fields.Except(SupportedAssignmentFields, StringComparer.Ordinal).ToArray();
        if (unsupported.Length > 0)
            return GraphqlResponse.FromError($"Truong khong ho tro: {string.Join(", ", unsupported)}. Cac truong ho tro: {string.Join(", ", SupportedAssignmentFields)}.");
        return GraphqlResponse.FromData(new()
        {
            ["assignments"] = assignments.Select(a => ShapeAssignment(a, fields)).ToArray()
        });
    }

    private static List<string> ParseAssignmentFields(string query)
    {
        var normalized = Regex.Replace(query, @"\s+", " ");
        var match = Regex.Match(normalized, @"assignments\s*\{\s*(?<fields>[A-Za-z\s]+?)\s*\}",
            RegexOptions.IgnoreCase, TimeSpan.FromSeconds(1));
        return !match.Success ? [] : match.Groups["fields"].Value
            .Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Distinct(StringComparer.Ordinal).ToList();
    }

    private static Dictionary<string, object?> ShapeAssignment(Assignment assignment, IReadOnlyList<string> fields)
    {
        var shaped = new Dictionary<string, object?>();
        foreach (var field in fields)
            shaped[field] = field switch
            {
                "id" => assignment.Id,
                "title" => assignment.Title,
                "description" => assignment.Description,
                "dueDate" => assignment.DueDate.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture),
                "isOpen" => assignment.IsOpen,
                "submissionCount" => assignment.Submissions.Count,
                "maxPoints" => assignment.MaxPoints,
                _ => throw new InvalidOperationException("Truong chua duoc kiem tra.")
            };
        return shaped;
    }
}

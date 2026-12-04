using System.Globalization;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;

internal sealed class SimpleGraphqlExecutor(
    IReadOnlyList<Assignment> assignments,
    bool nestedSelectionsEnabled = false)
{
    private static readonly string[] SupportedFields =
        ["id", "title", "description", "dueDate", "isOpen", "submissionCount", "maxPoints"];

    public GraphqlResponse Execute(string? query)
    {
        if (string.IsNullOrWhiteSpace(query))
        {
            return GraphqlResponse.FromError("Truy van GraphQL khong duoc rong.");
        }

        if (nestedSelectionsEnabled)
        {
            return ExecuteNested(query);
        }

        var fields = ParseAssignmentFields(query);
        if (fields.Count == 0)
        {
            return GraphqlResponse.FromError(
                "Truy van can co dang: query { assignments { id title } }.");
        }

        var unsupported = fields.Except(SupportedFields, StringComparer.Ordinal).ToArray();
        if (unsupported.Length > 0)
        {
            return GraphqlResponse.FromError($"Truong khong ho tro: {string.Join(", ", unsupported)}.");
        }

        var shaped = assignments.Select(assignment => ShapeAssignment(assignment, fields)).ToArray();
        return GraphqlResponse.FromData(new() { ["assignments"] = shaped });
    }

    private static Dictionary<string, object?> ShapeAssignment(
        Assignment assignment,
        IReadOnlyList<string> fields)
    {
        var shaped = new Dictionary<string, object?>(StringComparer.Ordinal);
        foreach (var field in fields)
        {
            shaped[field] = ResolveAssignmentField(assignment, field);
        }

        return shaped;
    }

    private static object ResolveAssignmentField(Assignment assignment, string field) => field switch
    {
        "id" => assignment.Id,
        "title" => assignment.Title,
        "description" => assignment.Description,
        "dueDate" => assignment.DueDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
        "isOpen" => assignment.IsOpen,
        "submissionCount" => assignment.Submissions.Count,
        "maxPoints" => assignment.MaxPoints,
        _ => throw new InvalidOperationException($"Truong chua duoc xu ly: {field}.")
    };

    private GraphqlResponse ExecuteNested(string query)
    {
        try
        {
            var fields = NestedSelectionParser.Parse(query);
            foreach (var field in fields)
            {
                if (field.Name == "submissions")
                {
                    if (field.Children is null)
                    {
                        return GraphqlResponse.FromError("Truong submissions can tap chon.");
                    }

                    foreach (var child in field.Children)
                    {
                        if (child.Name is not ("studentCode" or "status") || child.Children is not null)
                        {
                            return GraphqlResponse.FromError($"Truong Submission khong ho tro: {child.Name}.");
                        }
                    }
                }
                else if (!SupportedFields.Contains(field.Name, StringComparer.Ordinal) ||
                    field.Children is not null)
                {
                    return GraphqlResponse.FromError($"Truong khong ho tro: {field.Name}.");
                }
            }

            var shaped = assignments.Select(assignment => fields.ToDictionary(
                field => field.Name,
                field => field.Children is { } children
                    ? (object)assignment.Submissions.Select(submission => children.ToDictionary(
                        child => child.Name,
                        child => child.Name == "studentCode" ? submission.StudentCode : submission.Status,
                        StringComparer.Ordinal)).ToArray()
                    : ResolveAssignmentField(assignment, field.Name),
                StringComparer.Ordinal)).ToArray();

            return GraphqlResponse.FromData(new() { ["assignments"] = shaped });
        }
        catch (FormatException ex)
        {
            return GraphqlResponse.FromError(ex.Message);
        }
    }

    private static List<string> ParseAssignmentFields(string query)
    {
        var normalized = Regex.Replace(query, @"\s+", " ");
        var match = Regex.Match(
            normalized,
            @"\bassignments\s*\{\s*(?<fields>[A-Za-z\s]+?)\s*\}",
            RegexOptions.CultureInvariant);

        return match.Success
            ? match.Groups["fields"].Value
                .Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Distinct(StringComparer.Ordinal)
                .ToList()
            : [];
    }
}

internal sealed record GraphqlResponse(
    Dictionary<string, object?>? Data,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string[]? Errors)
{
    [JsonIgnore]
    public bool HasErrors => Errors is { Length: > 0 };

    public static GraphqlResponse FromData(Dictionary<string, object?> data) =>
        new(data, null);

    public static GraphqlResponse FromError(string message) =>
        new(null, [message]);
}

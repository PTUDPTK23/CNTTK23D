using System.Globalization;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;

internal sealed class SimpleGraphqlExecutor(IReadOnlyList<Assignment> assignments)
{
    private static readonly string[] SupportedFields =
        ["id", "title", "description", "dueDate", "isOpen", "submissionCount"];

    public GraphqlResponse Execute(string? query)
    {
        if (string.IsNullOrWhiteSpace(query))
        {
            return GraphqlResponse.FromError("Truy van GraphQL khong duoc rong.");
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
            shaped[field] = field switch
            {
                "id" => assignment.Id,
                "title" => assignment.Title,
                "description" => assignment.Description,
                "dueDate" => assignment.DueDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
                "isOpen" => assignment.IsOpen,
                "submissionCount" => assignment.Submissions.Count,
                _ => throw new InvalidOperationException($"Truong chua duoc xu ly: {field}.")
            };
        }

        return shaped;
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

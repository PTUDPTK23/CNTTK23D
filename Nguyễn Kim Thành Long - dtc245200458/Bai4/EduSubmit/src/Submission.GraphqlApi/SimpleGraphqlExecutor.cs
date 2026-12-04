using System.Text.Json.Serialization;
using System.Text.RegularExpressions;

namespace Submission.GraphqlApi;

public sealed class SimpleGraphqlExecutor
{
    private static readonly HashSet<string> SupportedFields = new(StringComparer.Ordinal)
    {
        "id",
        "title",
        "description",
        "dueDate",
        "isOpen",
        "maxPoints",
        "submissionCount"
    };

    private readonly IReadOnlyList<Assignment> _assignments;

    public SimpleGraphqlExecutor(IReadOnlyList<Assignment> assignments)
    {
        _assignments = assignments;
    }

    public GraphqlResponse Execute(string? query)
    {
        if (string.IsNullOrWhiteSpace(query))
        {
            return new GraphqlResponse(null, ["Truy van GraphQL khong duoc rong."]);
        }

        var fields = ParseAssignmentFields(query);
        if (fields is null || fields.Count == 0)
        {
            return new GraphqlResponse(
                null,
                ["Truy van can co dang: query { assignments { id title } }."]);
        }

        var unsupported = fields.Where(f => !SupportedFields.Contains(f)).ToList();
        if (unsupported.Count > 0)
        {
            return new GraphqlResponse(
                null,
                [$"Truong khong ho tro: {string.Join(", ", unsupported)}. Cac truong ho tro: id, title, description, dueDate, isOpen, maxPoints, submissionCount"]);
        }

        var shapedAssignments = _assignments
            .Select(assignment => ShapeAssignment(assignment, fields))
            .ToList();

        var data = new Dictionary<string, object?>
        {
            ["assignments"] = shapedAssignments
        };

        return new GraphqlResponse(data, null);
    }

    private static List<string>? ParseAssignmentFields(string query)
    {
        var normalized = Regex.Replace(query, @"\s+", " ").Trim();
        var match = Regex.Match(
            normalized,
            @"^(?:query\s*\{\s*)?assignments\s*\{\s*(?<fields>[A-Za-z\s]+?)\s*\}(?:\s*\})?$",
            RegexOptions.CultureInvariant);

        if (!match.Success)
        {
            return null;
        }

        return match.Groups["fields"].Value
            .Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Distinct(StringComparer.Ordinal)
            .ToList();
    }

    private static Dictionary<string, object?> ShapeAssignment(Assignment assignment, List<string> fields)
    {
        var result = new Dictionary<string, object?>(StringComparer.Ordinal);
        foreach (var field in fields)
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

public record Assignment(
    int Id,
    string Title,
    string Description,
    DateOnly DueDate,
    bool IsOpen,
    int MaxPoints,
    List<Submission> Submissions);

public record Submission(string StudentCode, string Status);

public record GraphqlRequest(string? Query);

public sealed record GraphqlResponse(Dictionary<string, object?>? Data, string[]? Errors)
{
    [JsonIgnore]
    public bool HasErrors => Errors is { Length: > 0 };
}

using System.Text.Json.Serialization;
using System.Text.RegularExpressions;

namespace EduSubmit.GraphqlApi;

sealed class SimpleGraphqlExecutor
{
    private readonly List<Assignment> _assignments;

    // Lược đồ thu nhỏ (Slide 56 + BT1 maxPoints ở Slide 61)
    private static readonly string[] SupportedAssignmentFields =
        ["id", "title", "description", "dueDate", "isOpen", "submissionCount", "maxPoints"];

    public SimpleGraphqlExecutor(List<Assignment> assignments)
    {
        _assignments = assignments;
    }

    public GraphqlResponse Execute(string? query)
    {
        // Nấc 1: Kiểm tra rỗng
        if (string.IsNullOrWhiteSpace(query))
            return GraphqlResponse.FromError("Truy van GraphQL khong duoc rong.");

        // Nấc 2: Phân tích trường được hỏi
        var requestedFields = ParseAssignmentFields(query);
        if (requestedFields.Count == 0)
            return GraphqlResponse.FromError("Truy van can co dang: query { assignments { id title } }.");

        // Nấc 3: Kiểm tra trường có trong lược đồ không
        var unsupportedFields = requestedFields
            .Except(SupportedAssignmentFields, StringComparer.Ordinal)
            .ToArray();

        if (unsupportedFields.Length > 0)
            return GraphqlResponse.FromError(
                $"Truong khong ho tro: {string.Join(", ", unsupportedFields)}. Cac truong ho tro: {string.Join(", ", SupportedAssignmentFields)}");

        // Nấc 4: Định hình dữ liệu trả về
        var shaped = _assignments.Select(a => ShapeAssignment(a, requestedFields)).ToArray();
        return GraphqlResponse.FromData(new() { ["assignments"] = shaped });
    }

    private static List<string> ParseAssignmentFields(string query)
    {
        var normalized = Regex.Replace(query, @"\s+", " ");
        var match = Regex.Match(normalized,
            @"assignments\s*\{\s*(?<fields>[A-Za-z\s]+?)\s*\}",
            RegexOptions.IgnoreCase);

        if (!match.Success)
            return [];

        return match.Groups["fields"].Value
            .Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Distinct(StringComparer.Ordinal)
            .ToList();
    }

    // Slide 57: Resolver mức đối tượng (có trường tính ra submissionCount và maxPoints)
    private static Dictionary<string, object?> ShapeAssignment(
        Assignment assignment, IReadOnlyList<string> requestedFields)
    {
        var shaped = new Dictionary<string, object?>();
        foreach (var field in requestedFields)
        {
            shaped[field] = field switch
            {
                "id"              => assignment.Id,
                "title"           => assignment.Title,
                "description"     => assignment.Description,
                "dueDate"         => assignment.DueDate.ToString("yyyy-MM-dd"),
                "isOpen"          => assignment.IsOpen,
                "submissionCount" => assignment.Submissions.Count,
                "maxPoints"       => assignment.MaxPoints,
                _                 => null
            };
        }
        return shaped;
    }
}

record Assignment(
    int Id,
    string Title,
    string Description,
    DateOnly DueDate,
    bool IsOpen,
    int MaxPoints,
    List<Submission> Submissions);

record Submission(string StudentCode, string Status);

record GraphqlRequest(string Query);

sealed record GraphqlResponse(Dictionary<string, object?>? Data, string[]? Errors)
{
    [JsonIgnore]
    public bool HasErrors => Errors is { Length: > 0 };

    public static GraphqlResponse FromData(Dictionary<string, object?> data) => new(data, null);
    public static GraphqlResponse FromError(string message) => new(null, [message]);
}
using System.Text.RegularExpressions;

sealed class SimpleGraphqlExecutor
{
    // Danh sách trường hỗ trợ đóng vai lược đồ thu nhỏ (có thêm maxPoints của BT1)
    private static readonly string[] SupportedAssignmentFields =
    [
        "id",
        "title",
        "description",
        "dueDate",
        "isOpen",
        "maxPoints",
        "submissionCount"
    ];

    private readonly IReadOnlyList<Assignment> _assignments;

    public SimpleGraphqlExecutor(IReadOnlyList<Assignment> assignments)
    {
        _assignments = assignments;
    }

    public GraphqlResponse Execute(string? query)
    {
        // Nấc 1: Kiểm tra truy vấn rỗng
        if (string.IsNullOrWhiteSpace(query))
        {
            return GraphqlResponse.FromError("Truy van GraphQL khong duoc rong.");
        }

        // Nấc 2: Phân tích danh sách trường trong assignments { ... }
        var requestedFields = ParseAssignmentFields(query);
        if (requestedFields.Count == 0)
        {
            return GraphqlResponse.FromError(
                "Truy van can co dang: query { assignments { id title } }.");
        }

        // Nấc 3: Đối chiếu lược đồ thu nhỏ (phân biệt chữ hoa – chữ thường)
        var unsupportedFields = requestedFields
            .Except(SupportedAssignmentFields, StringComparer.Ordinal)
            .ToArray();

        if (unsupportedFields.Length > 0)
        {
            return GraphqlResponse.FromError(
                $"Truong khong ho tro: {string.Join(", ", unsupportedFields)}.");
        }

        // Nấc 4: Định hình từng bài tập theo đúng danh sách trường được hỏi
        var shaped = _assignments
            .Select(assignment => ShapeAssignment(assignment, requestedFields))
            .ToArray();

        return GraphqlResponse.FromData(new Dictionary<string, object?>
        {
            ["assignments"] = shaped
        });
    }

    private static List<string> ParseAssignmentFields(string query)
    {
        var normalized = Regex.Replace(query, @"\s+", " ").Trim();

        var match = Regex.Match(
            normalized,
            @"assignments\s*\{\s*(?<fields>[A-Za-z\s]+?)\s*\}",
            RegexOptions.IgnoreCase);

        if (!match.Success)
        {
            return [];
        }

        return match.Groups["fields"].Value
            .Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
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
                "maxPoints" => assignment.MaxPoints,
                "submissionCount" => assignment.Submissions.Count,
                _ => null
            };
        }

        return shaped;
    }
}

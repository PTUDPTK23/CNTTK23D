using System.Text.Json.Serialization;
using System.Text.RegularExpressions;

// Bo thuc thi GraphQL toi gian cho EduSubmit: tao mot lan, dung lai cho moi yeu cau; du lieu nam trong executor.
sealed class SimpleGraphqlExecutor
{
    // "Luoc do" thu nho: may khach duoc chon truong, nhung chi trong cac ten nay
    private static readonly string[] SupportedAssignmentFields =
    [
        "id", "title", "description", "dueDate",
        "isOpen", "submissionCount", "maxPoints"   // BT1: them maxPoints
    ];

    private readonly IReadOnlyList<Assignment> _assignments;

    public SimpleGraphqlExecutor(IReadOnlyList<Assignment> assignments)
    {
        _assignments = assignments;
    }

    public GraphqlResponse Execute(string? query)
    {
        // Nac 1: rong?
        if (string.IsNullOrWhiteSpace(query))
            return GraphqlResponse.FromError("Truy van GraphQL khong duoc rong.");

        // Nac 2: dung dang assignments { ... }?
        var requestedFields = ParseAssignmentFields(query);
        if (requestedFields.Count == 0)
            return GraphqlResponse.FromError(
                "Truy van can co dang: query { assignments { id title } }.");

        // Nac 3: truong co trong luoc do? Except = phep tru tap hop (duoc hoi ma KHONG co trong danh sach ho tro)
        var unsupportedFields = requestedFields
            .Except(SupportedAssignmentFields, StringComparer.Ordinal)
            .ToArray();
        if (unsupportedFields.Length > 0)
            return GraphqlResponse.FromError(
                $"Truong khong ho tro: {string.Join(", ", unsupportedFields)}.");

        // Thuc thi: goi bo phan giai cho tung bai tap, chi giu truong duoc hoi
        var shaped = _assignments
            .Select(a => ShapeAssignment(a, requestedFields))
            .ToArray();
        return GraphqlResponse.FromData(new() { ["assignments"] = shaped });
    }

    // Bo phan giai muc doi tuong: moi truong mot nhanh switch
    private static Dictionary<string, object?> ShapeAssignment(
        Assignment assignment, IReadOnlyList<string> requestedFields)
    {
        var shaped = new Dictionary<string, object?>();
        foreach (var field in requestedFields)
        {
            shaped[field] = field switch
            {
                "id" => assignment.Id,                                     // doc thang
                "title" => assignment.Title,
                "description" => assignment.Description,
                "dueDate" => assignment.DueDate.ToString("yyyy-MM-dd"),    // dinh dang: DateOnly -> String
                "isOpen" => assignment.IsOpen,
                "submissionCount" => assignment.Submissions.Count,         // tinh ra: dem danh sach
                "maxPoints" => assignment.MaxPoints,                       // BT1: doc thang
                _ => null
            };
        }
        return shaped;
    }

    // Giong het ParseBookFields cua BookGraphql, chi doi "books" thanh "assignments"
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
}

// Than yeu cau: { "query": "..." }
record GraphqlRequest(string? Query);

// Phan hoi GraphQL: co data khi thanh cong hoac errors khi that bai
sealed record GraphqlResponse(Dictionary<string, object?>? Data, string[]? Errors)
{
    // Chi dung trong may chu de chon 200/400, khong dua vao JSON (khong thuoc chuan GraphQL)
    [JsonIgnore]
    public bool HasErrors => Errors is { Length: > 0 };

    public static GraphqlResponse FromData(Dictionary<string, object?> data) => new(data, null);

    public static GraphqlResponse FromError(string message) => new(null, [message]);
}

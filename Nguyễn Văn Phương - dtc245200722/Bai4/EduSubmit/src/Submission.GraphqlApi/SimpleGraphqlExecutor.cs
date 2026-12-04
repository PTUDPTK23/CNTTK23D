using System.Text.Json.Serialization;
using System.Text.RegularExpressions;

// Bo thuc thi GraphQL toi gian cho danh sach bai tap
sealed class SimpleGraphqlExecutor
{
    // "Luoc do" thu nho: may khach chi duoc chon trong cac ten nay
    private static readonly string[] SupportedAssignmentFields =
        ["id", "title", "description", "dueDate", "isOpen", "submissionCount", "maxPoints"];

    private readonly List<Assignment> _assignments;

    public SimpleGraphqlExecutor(List<Assignment> assignments)
    {
        _assignments = assignments;
    }

    public GraphqlResponse Execute(string? query)
    {
        // Nac 1: truy van rong
        if (string.IsNullOrWhiteSpace(query))
        {
            return GraphqlResponse.FromError("Truy van GraphQL khong duoc rong.");
        }

        // Nac 2: phai co dang assignments { ... }
        var requestedFields = ParseAssignmentFields(query);
        if (requestedFields.Count == 0)
        {
            return GraphqlResponse.FromError("Truy van can co dang: query { assignments { id title } }.");
        }

        // Nac 3: phep tru tap hop - truong duoc hoi nhung khong co trong luoc do
        var unsupportedFields = requestedFields
            .Except(SupportedAssignmentFields, StringComparer.Ordinal)
            .ToArray();
        if (unsupportedFields.Length > 0)
        {
            return GraphqlResponse.FromError(
                $"Truong khong ho tro: {string.Join(", ", unsupportedFields)}. " +
                $"Cac truong ho tro: {string.Join(", ", SupportedAssignmentFields)}.");
        }

        // Thuc thi: goi resolver cho tung bai tap
        var shaped = _assignments
            .Select(a => ShapeAssignment(a, requestedFields))
            .ToArray();
        return GraphqlResponse.FromData(new() { ["assignments"] = shaped });
    }

    // Bo phan giai: chi giu lai khoa duoc hoi
    private static Dictionary<string, object?> ShapeAssignment(
        Assignment assignment, IReadOnlyList<string> requestedFields)
    {
        var shaped = new Dictionary<string, object?>();
        foreach (var field in requestedFields)
        {
            shaped[field] = field switch
            {
                "id" => assignment.Id,
                "title" => assignment.Title,
                "description" => assignment.Description,
                // Truong dinh dang: DateOnly -> chuoi yyyy-MM-dd (kieu String trong luoc do)
                "dueDate" => assignment.DueDate.ToString("yyyy-MM-dd"),
                "isOpen" => assignment.IsOpen,
                // Truong tinh ra: dem danh sach luot nop, khong luu san
                "submissionCount" => assignment.Submissions.Count,
                // BT1: diem toi da, doc thang thuoc tinh
                "maxPoints" => assignment.MaxPoints,
                _ => null
            };
        }
        return shaped;
    }

    // Doc danh sach truong trong "assignments { ... }" (giong ParseBookFields)
    private static List<string> ParseAssignmentFields(string query)
    {
        var normalized = Regex.Replace(query, @"\s+", " ");
        var match = Regex.Match(normalized,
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
}

// Phan hoi GraphQL: data khi thanh cong, errors khi that bai
sealed record GraphqlResponse(Dictionary<string, object?>? Data, string[]? Errors)
{
    // Chi dung noi bo de chon 200/400, khong dua vao JSON
    [JsonIgnore]
    public bool HasErrors => Errors is { Length: > 0 };

    public static GraphqlResponse FromData(Dictionary<string, object?> data) => new(data, null);

    public static GraphqlResponse FromError(string message) => new(null, [message]);
}

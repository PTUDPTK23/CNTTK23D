using System.Text.Json.Serialization;
using System.Text.RegularExpressions;

// Bo thuc thi GraphQL toi gian cho danh sach bai tap
sealed class SimpleGraphqlExecutor
{
    // "Luoc do" thu nho: may khach chi duoc chon trong cac ten nay
    private static readonly string[] SupportedAssignmentFields =
        ["id", "title", "description", "dueDate", "isOpen", "submissionCount"];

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

        // Tam thoi: buoc 5 se goi resolver ShapeAssignment
        return GraphqlResponse.FromData(new() { ["assignments"] = Array.Empty<object>() });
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

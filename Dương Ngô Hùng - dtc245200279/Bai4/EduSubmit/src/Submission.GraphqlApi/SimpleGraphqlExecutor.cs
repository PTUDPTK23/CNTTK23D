using System.Text.Json.Serialization;
using System.Text.RegularExpressions;

sealed class SimpleGraphqlExecutor
{
    // "Luoc do" thu nho: may khach duoc chon truong, nhung chi trong cac ten nay.
    private static readonly string[] SupportedAssignmentFields =
        ["id", "title", "description", "dueDate", "isOpen", "submissionCount"];

    private readonly IReadOnlyList<Assignment> _assignments;

    public SimpleGraphqlExecutor(IReadOnlyList<Assignment> assignments) => _assignments = assignments;

    public GraphqlResponse Execute(string? query)
    {
        if (string.IsNullOrWhiteSpace(query))
            return GraphqlResponse.FromError("Truy van GraphQL khong duoc rong.");

        var requestedFields = ParseAssignmentFields(query);
        if (requestedFields.Count == 0)
            return GraphqlResponse.FromError("Truy van can co dang: query { assignments { id title } }.");

        // Except = phep tru tap hop: truong duoc hoi ma khong co trong luoc do.
        var unsupportedFields = requestedFields.Except(SupportedAssignmentFields, StringComparer.Ordinal).ToArray();
        if (unsupportedFields.Length > 0)
            return GraphqlResponse.FromError($"Truong khong ho tro: {string.Join(", ", unsupportedFields)}.");

        // Tam tra danh sach truong hop le; buoc 5 se dinh hinh tung bai tap.
        return GraphqlResponse.FromData(new() { ["fields"] = requestedFields });
    }

    // Giong ParseBookFields cua BookGraphql, chi doi "books" thanh "assignments".
    private static List<string> ParseAssignmentFields(string query)
    {
        var normalized = Regex.Replace(query, @"\s+", " ");
        var match = Regex.Match(normalized, @"assignments\s*\{\s*(?<fields>[A-Za-z\s]+?)\s*\}", RegexOptions.IgnoreCase);
        if (!match.Success)
            return [];
        return match.Groups["fields"].Value
            .Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Distinct(StringComparer.Ordinal)
            .ToList();
    }
}

// Phan hoi chi co "data" (thanh cong) hoac "errors" (that bai).
sealed record GraphqlResponse(
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] Dictionary<string, object?>? Data,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string[]? Errors)
{
    [JsonIgnore] public bool HasErrors => Errors is { Length: > 0 };
    public static GraphqlResponse FromData(Dictionary<string, object?> data) => new(data, null);
    public static GraphqlResponse FromError(string message) => new(null, [message]);
}

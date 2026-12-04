using System.Text.Json.Serialization;

sealed class SimpleGraphqlExecutor
{
    private readonly IReadOnlyList<Assignment> _assignments;

    public SimpleGraphqlExecutor(IReadOnlyList<Assignment> assignments) => _assignments = assignments;

    // Tam thoi: buoc 4 moi cai dat kiem tra va thuc thi.
    public GraphqlResponse Execute(string? query) => GraphqlResponse.FromError("Chua cai dat.");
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

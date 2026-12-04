using System.Text.Json.Serialization;

internal sealed class SimpleGraphqlExecutor(IReadOnlyList<Assignment> assignments)
{
    public GraphqlResponse Execute(string? query) =>
        GraphqlResponse.FromError("Bo thuc thi chua xu ly truy van.");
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

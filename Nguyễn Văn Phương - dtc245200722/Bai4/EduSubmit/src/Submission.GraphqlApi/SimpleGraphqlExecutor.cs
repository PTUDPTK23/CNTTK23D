using System.Text.Json.Serialization;

// Bo thuc thi GraphQL toi gian cho danh sach bai tap
sealed class SimpleGraphqlExecutor
{
    private readonly List<Assignment> _assignments;

    public SimpleGraphqlExecutor(List<Assignment> assignments)
    {
        _assignments = assignments;
    }

    public GraphqlResponse Execute(string? query)
    {
        // Tam thoi: buoc 4 se cai dat kiem tra va thuc thi
        return GraphqlResponse.FromError("Chua cai dat.");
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

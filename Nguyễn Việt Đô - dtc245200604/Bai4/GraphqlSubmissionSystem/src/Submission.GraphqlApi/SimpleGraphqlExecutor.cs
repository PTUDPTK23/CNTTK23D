sealed class SimpleGraphqlExecutor
{
    public IResult Execute(string? query)
    {
        if (string.IsNullOrWhiteSpace(query))
            return Error("Truy van GraphQL khong duoc rong.");

        return Error("Truy van can co dang: query { assignments { id title } }.");
    }

    public static IResult Error(string message, int statusCode = StatusCodes.Status400BadRequest) =>
        Results.Json(new { errors = new[] { new { message } } }, statusCode: statusCode);
}

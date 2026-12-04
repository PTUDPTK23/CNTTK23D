public sealed class SimpleGraphqlExecutor
{
    private readonly IReadOnlyList<Assignment> _assignments;

    public SimpleGraphqlExecutor(IReadOnlyList<Assignment> assignments)
    {
        _assignments = assignments;
    }

    public GraphqlResponse Execute(string? query)
    {
        return GraphqlResponse.FromError(
            "Truy van can co dang: query { assignments { id title } }.");
    }
}

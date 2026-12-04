public sealed class SimpleGraphqlExecutor
{
    public SimpleGraphqlExecutor(IReadOnlyList<Assignment> assignments)
    {
        _ = assignments;
    }

    public GraphqlResponse Execute(string? query)
    {
        _ = query;
        return GraphqlResponse.FromError("SimpleGraphqlExecutor chua duoc cai dat.");
    }
}

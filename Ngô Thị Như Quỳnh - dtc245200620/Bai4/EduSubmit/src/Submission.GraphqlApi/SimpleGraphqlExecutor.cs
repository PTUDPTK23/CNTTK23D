sealed class SimpleGraphqlExecutor
{
    private readonly List<Assignment> assignments;
    public SimpleGraphqlExecutor(List<Assignment> assignments) => this.assignments = assignments;
    public GraphqlResponse Execute(string? query) =>
        GraphqlResponse.FromError("Buoc 3: chua cai dat bo thuc thi.");
}

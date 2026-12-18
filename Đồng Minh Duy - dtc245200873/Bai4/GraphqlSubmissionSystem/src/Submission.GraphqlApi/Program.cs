var builder = WebApplication.CreateBuilder(args);
var app = builder.Build();

app.MapGet("/", () => Results.Ok(new
{
    service = "Submission.GraphqlApi",
    graphqlEndpoint = "/graphql"
}));

app.MapGet("/api/assignments", () => Results.Ok(Assignment.SampleData));
app.MapGet("/api/assignments/{id:int}", (int id) =>
    Assignment.SampleData.FirstOrDefault(assignment => assignment.Id == id) is { } assignment
        ? Results.Ok(assignment)
        : Results.NotFound());

var executor = new SimpleGraphqlExecutor(Assignment.SampleData);
app.MapPost("/graphql", (GraphqlRequest request) =>
{
    var response = executor.Execute(request.Query);
    return response.Errors is null ? Results.Ok(response) : Results.BadRequest(response);
});

app.Run();

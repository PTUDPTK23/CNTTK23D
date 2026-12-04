var builder = WebApplication.CreateBuilder(args);

builder.Services.AddSingleton<BookRepository>();
builder
    .AddGraphQL()
    .AddQueryType<Query>();

var app = builder.Build();

app.MapGet("/", () => Results.Redirect("/graphql"));
app.MapGraphQL("/graphql");

app.Run();


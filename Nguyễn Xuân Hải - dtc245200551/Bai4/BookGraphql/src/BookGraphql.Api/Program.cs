using System.Text.RegularExpressions;
using System.Text.Json.Serialization;
var builder = WebApplication.CreateBuilder(args); var app = builder.Build();
var books = new List<Book> { new(1,"C# in Depth","Jon Skeet",2019,"Programming"), new(2,"Designing Data-Intensive Applications","Martin Kleppmann",2017,"Architecture"), new(3,"Clean Code","Robert C. Martin",2008,"Programming"), new(4,"The Pragmatic Programmer","Andrew Hunt and David Thomas",2019,"Programming"), new(5,"Domain-Driven Design","Eric Evans",2003,"Architecture") };
app.MapGet("/", () => Results.Ok(new { service = "BookGraphqlApi", graphqlEndpoint = "/graphql" }));
app.MapPost("/graphql", (GraphqlRequest request) => { var r = ExecuteQuery(request.Query, books); return r.HasErrors ? Results.BadRequest(r) : Results.Ok(r); });
app.Run();
static List<string> ParseBookFields(string query) { var m = Regex.Match(query, @"^\s*(?:query\s*)?\{\s*books\s*\{\s*(?<fields>[A-Za-z\s]+)\}\s*\}\s*$"); return m.Success ? m.Groups["fields"].Value.Split((char[]?)null,StringSplitOptions.RemoveEmptyEntries).Distinct(StringComparer.Ordinal).ToList() : []; }
static GraphqlResponse ExecuteQuery(string? query, List<Book> books) {
 if (string.IsNullOrWhiteSpace(query)) return GraphqlResponse.FromError("Truy van GraphQL khong duoc rong.");
 var fields = ParseBookFields(query); if (fields.Count == 0) return GraphqlResponse.FromError("Truy van can co dang: query { books { id title } }.");
 var unsupported = fields.Except(new[]{"id","title","author","year","genre"}).ToArray(); if (unsupported.Length > 0) return GraphqlResponse.FromError("Truong khong ho tro: " + string.Join(", ",unsupported)+".");
 return new(new(){["books"] = books.Select(b => ShapeBook(b,fields)).ToArray()},null);
}
static Dictionary<string,object?> ShapeBook(Book b,List<string> fields) => fields.ToDictionary(f=>f,f=>(object?)(f switch { "id" => (object)b.Id,"title"=>b.Title,"author"=>b.Author,"year"=>b.Year,"genre"=>b.Genre,_=>null }));
record Book(int Id,string Title,string Author,int Year,string Genre);
record GraphqlRequest(string? Query);
record GraphqlResponse(Dictionary<string,object?>? Data,string[]? Errors) { [JsonIgnore] public bool HasErrors => Errors is { Length: > 0 }; public static GraphqlResponse FromError(string message)=>new(null,[message]); }

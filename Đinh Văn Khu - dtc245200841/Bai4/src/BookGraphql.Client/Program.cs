using System.Net.Http.Json;
using System.Text.Json;

using var http = new HttpClient { BaseAddress = new Uri(args.FirstOrDefault() ?? "http://localhost:5200") };
var queries = new (string Label, string Query)[]
{
    ("Danh sach gon", "query { books { id title } }"),
    ("Danh sach day du", "query { books { id title author year genre } }"),
    ("Truy van loi", "query { books { id price } }")
};
foreach (var (label, query) in queries)
{
    Console.WriteLine($"\n{label}");
    using var response = await http.PostAsJsonAsync("/graphql", new GraphqlRequest(query));
    var body = await response.Content.ReadFromJsonAsync<GraphqlResponse>();
    if (!response.IsSuccessStatusCode) Console.WriteLine($"Loi {(int)response.StatusCode}: {string.Join("; ", body?.Errors ?? [])}");
    else Console.WriteLine(JsonSerializer.Serialize(body?.Data, new JsonSerializerOptions { WriteIndented = true }));
}
sealed record GraphqlRequest(string Query);
sealed record GraphqlResponse(JsonElement? Data, string[]? Errors);

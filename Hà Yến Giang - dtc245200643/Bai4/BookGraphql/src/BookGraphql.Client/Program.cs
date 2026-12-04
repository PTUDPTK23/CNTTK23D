using System.Net.Http.Json;
using System.Text.Json;
var baseUrl = args.Length > 0
    ? args[0]
    : "http://localhost:5200";
using var http = new HttpClient
{
    BaseAddress = new Uri(baseUrl)
};
var queries = new[]
{
    ("Truy van gon", "query { books { id title } }"),
    ("Truy van day du", "query { books { id title author year genre } }"),
    ("Truy van loi", "query { books { id title price } }")
};
foreach (var (name, query) in queries)
{
    Console.WriteLine($"\n=== {name} ===");
    var response = await http.PostAsJsonAsync(
        "/graphql",
        new { query }
    );
    Console.WriteLine($"HTTP: {(int)response.StatusCode}");
    var json = await response.Content.ReadFromJsonAsync<JsonElement>();
    if (json.TryGetProperty("data", out var data))
    {
        Console.WriteLine("DATA:");

        if (data.TryGetProperty("books", out var books))
        {
            foreach (var book in books.EnumerateArray())
                Console.WriteLine(book);
        }
    }
    if (json.TryGetProperty("errors", out var errors))
    {
        Console.WriteLine("ERRORS:");
        Console.WriteLine(errors);
    }
}

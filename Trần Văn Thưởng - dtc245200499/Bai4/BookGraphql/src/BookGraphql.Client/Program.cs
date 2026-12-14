using System.Net.Http.Json;
using System.Text;
using System.Text.Json;

using var http = new HttpClient { BaseAddress = new Uri("http://localhost:5200") };
var queries = new[]
{
    ("Compact", "{ books { id title } }"),
    ("Full", "{ books { id title author year genre maxPoints } }"),
    ("Invalid field", "{ books { id price } }")
};
foreach (var (name, query) in queries)
{
    using var response = await http.PostAsJsonAsync("/graphql", new { query });
    var body = await response.Content.ReadAsStringAsync();
    Console.WriteLine($"[{name}] HTTP {(int)response.StatusCode}; {Encoding.UTF8.GetByteCount(body)} bytes");
    try { using var json = JsonDocument.Parse(body); Console.WriteLine(JsonSerializer.Serialize(json.RootElement, new JsonSerializerOptions { WriteIndented = true })); }
    catch (JsonException) { Console.WriteLine(body); }
}

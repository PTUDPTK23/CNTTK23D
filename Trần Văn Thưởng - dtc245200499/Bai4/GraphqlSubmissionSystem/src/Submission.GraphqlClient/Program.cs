using System.Net.Http.Json;
using System.Text;
using System.Text.Json;

using var http = new HttpClient { BaseAddress = new Uri("http://localhost:5000") };
var queries = new[]
{
    ("Student list", "{ assignments(isOpen: true) { id title isOpen } }"),
    ("Instructor dashboard", "{ instructorAssignments { id title dueDate submissionCount } }"),
    ("Invalid field", "{ assignments { id title score } }")
};
foreach (var (name, query) in queries)
{
    using var response = await http.PostAsJsonAsync("/graphql", new { query });
    var body = await response.Content.ReadAsStringAsync();
    Console.WriteLine($"[{name}] HTTP {(int)response.StatusCode}; {Encoding.UTF8.GetByteCount(body)} bytes");
    try { using var json = JsonDocument.Parse(body); Console.WriteLine(JsonSerializer.Serialize(json.RootElement, new JsonSerializerOptions { WriteIndented = true })); }
    catch (JsonException) { Console.WriteLine(body); }
}
using (var rest = await http.GetAsync("/api/assignments"))
{
    var body = await rest.Content.ReadAsByteArrayAsync();
    Console.WriteLine($"[REST assignments] HTTP {(int)rest.StatusCode}; {body.Length} bytes");
}

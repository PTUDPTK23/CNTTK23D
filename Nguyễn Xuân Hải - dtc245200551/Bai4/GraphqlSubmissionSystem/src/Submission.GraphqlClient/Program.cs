using System.Net.Http.Json;
using System.Text.Json;
using System.Diagnostics;
using var http = new HttpClient { BaseAddress = new Uri(args.FirstOrDefault() ?? "http://localhost:5000"), Timeout = TimeSpan.FromSeconds(10) };
try {
    await SendQueryAsync("Sinh vien", "{ assignments { id title isOpen } }");
    await SendQueryAsync("Giang vien", "{ assignments { id title dueDate submissionCount } }");
    await SendQueryAsync("Loi", "{ assignments { id score } }");
    await SendQueryAsync("BT1", "{ assignments { id title maxPoints } }");
    await SendQueryAsync("BT2", "{ assignments { title submissions { studentCode status } } }");
    var rest = await http.GetByteArrayAsync("/api/assignments");
    using var compact = await http.PostAsJsonAsync("/graphql", new { query = "{ assignments { id title isOpen } }" });
    compact.EnsureSuccessStatusCode(); var gql = await compact.Content.ReadAsByteArrayAsync();
    Console.WriteLine($"REST: {rest.Length} byte; GraphQL: {gql.Length} byte");
    foreach (bool graph in new[] { false, true }) {
        long total = 0; var sw = Stopwatch.StartNew();
        for (int i = 0; i < 10; i++) {
            using var response = graph ? await http.PostAsJsonAsync("/graphql", new { query = "{ assignments { id title } }" }) : await http.GetAsync("/api/assignments");
            response.EnsureSuccessStatusCode(); total += (await response.Content.ReadAsByteArrayAsync()).Length;
        }
        Console.WriteLine($"BT3 {(graph ? "GraphQL" : "REST")}: {total} byte / 10 lan; {sw.Elapsed.TotalMilliseconds:F2} ms");
    }
} catch (HttpRequestException e) { Console.WriteLine("Loi ket noi: " + e.Message); } catch (TaskCanceledException) { Console.WriteLine("Het thoi gian cho."); } catch (JsonException e) { Console.WriteLine("JSON khong hop le: " + e.Message); }
async Task SendQueryAsync(string label, string query) {
 Console.WriteLine("\n" + label);
 using var response = await http.PostAsJsonAsync("/graphql", new { query });
 var body = await response.Content.ReadFromJsonAsync<GraphqlResponse>();
 if (!response.IsSuccessStatusCode || body?.Errors is { Length: > 0 }) { Console.WriteLine($"Loi {(int)response.StatusCode}: {string.Join("; ",body?.Errors ?? [])}"); return; }
 Console.WriteLine(JsonSerializer.Serialize(body?.Data,new JsonSerializerOptions{WriteIndented=true}));
}
record GraphqlResponse(JsonElement? Data,string[]? Errors);

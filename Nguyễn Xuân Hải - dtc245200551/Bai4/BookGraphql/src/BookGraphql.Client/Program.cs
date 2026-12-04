using System.Net.Http.Json;
using System.Text.Json;
using System.Diagnostics;
using var http = new HttpClient { BaseAddress = new Uri(args.FirstOrDefault() ?? "http://localhost:5200"), Timeout = TimeSpan.FromSeconds(10) };
try {
    await SendQueryAsync("Rut gon", "{ books { id title } }");
    await SendQueryAsync("Day du", "{ books { id title author year genre } }");
    await SendQueryAsync("Loi", "{ books { price } }");
} catch (HttpRequestException e) { Console.WriteLine("Loi ket noi: " + e.Message); } catch (TaskCanceledException) { Console.WriteLine("Het thoi gian cho."); } catch (JsonException e) { Console.WriteLine("JSON khong hop le: " + e.Message); }
async Task SendQueryAsync(string label, string query) {
 Console.WriteLine("\n" + label);
 using var response = await http.PostAsJsonAsync("/graphql", new { query });
 var body = await response.Content.ReadFromJsonAsync<GraphqlResponse>();
 if (!response.IsSuccessStatusCode || body?.Errors is { Length: > 0 }) { Console.WriteLine($"Loi {(int)response.StatusCode}: {string.Join("; ",body?.Errors ?? [])}"); return; }
 Console.WriteLine(JsonSerializer.Serialize(body?.Data,new JsonSerializerOptions{WriteIndented=true}));
}
record GraphqlResponse(JsonElement? Data,string[]? Errors);

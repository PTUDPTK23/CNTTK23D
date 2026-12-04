using System.Net.Http.Json;
using System.Text;
using System.Text.Json;

Console.OutputEncoding = Encoding.UTF8;
var serverUrl = args.Length > 0 ? args[0] : "http://localhost:5200";
using var http = new HttpClient { BaseAddress = new Uri(serverUrl) };
var compactQuery = "query { books { id title } }";
var fullQuery = "query { books { id title author year genre } }";
var invalidQuery = "query { books { id price } }";

await SendQueryAsync(http, "Truy van rut gon", compactQuery);
await SendQueryAsync(http, "Truy van day du", fullQuery);
await SendQueryAsync(http, "Truy van loi - truong khong ho tro", invalidQuery);

static async Task SendQueryAsync(HttpClient http, string title, string query)
{
    Console.WriteLine($"\n{title}");
    try
    {
        using var response = await http.PostAsJsonAsync("/graphql", new GraphqlRequest(query));
        Console.WriteLine($"HTTP {(int)response.StatusCode}");
        var text = await response.Content.ReadAsStringAsync();
        GraphqlResponse? body;
        try
        {
            body = JsonSerializer.Deserialize<GraphqlResponse>(text,
                new JsonSerializerOptions(JsonSerializerDefaults.Web));
        }
        catch (JsonException)
        {
            Console.WriteLine($"Phan hoi khong phai JSON GraphQL: {text}");
            return;
        }
        if (!response.IsSuccessStatusCode || body?.Errors is { Length: > 0 })
        {
            Console.WriteLine($"Loi {(int)response.StatusCode}: " +
                (body?.Errors is { Length: > 0 } errors ? string.Join("; ", errors) : text));
            return;
        }
        if (body?.Data is not JsonElement data || data.ValueKind == JsonValueKind.Null)
        {
            Console.WriteLine("Phan hoi khong co data.");
            return;
        }
        Console.WriteLine(JsonSerializer.Serialize(data, new JsonSerializerOptions { WriteIndented = true }));
    }
    catch (HttpRequestException ex)
    {
        Console.WriteLine($"Khong gui duoc yeu cau: {ex.Message}");
    }
    catch (TaskCanceledException)
    {
        Console.WriteLine("Yeu cau qua thoi gian cho.");
    }
}

record GraphqlRequest(string Query);
record GraphqlResponse(JsonElement? Data, string[]? Errors);

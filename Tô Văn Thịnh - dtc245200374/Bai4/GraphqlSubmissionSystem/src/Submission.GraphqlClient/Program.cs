using System.Net.Http.Json;
using System.Text;
using System.Text.Json;

Console.OutputEncoding = Encoding.UTF8;
var serverUrl = args.Length > 0 ? args[0] : "http://localhost:5000";
using var http = new HttpClient { BaseAddress = new Uri(serverUrl) };
var compactQuery = "query { assignments { id title isOpen } }";
var fullQuery = "query { assignments { id title dueDate submissionCount } }";
var invalidQuery = "query { assignments { id score } }";

await SendQueryAsync(http, "Truy van rut gon", compactQuery);
await SendQueryAsync(http, "Truy van cho bang dieu khien giang vien", fullQuery);
await SendQueryAsync(http, "Truy van loi - truong khong ho tro", invalidQuery);
await CompareResponseSizesAsync(http, compactQuery);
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
static async Task CompareResponseSizesAsync(HttpClient http, string query)
{
    try
    {
        using var rest = await http.GetAsync("/api/assignments");
        using var graphql = await http.PostAsJsonAsync("/graphql", new GraphqlRequest(query));
        var restBytes = await rest.Content.ReadAsByteArrayAsync();
        var graphqlBytes = await graphql.Content.ReadAsByteArrayAsync();
        if (!rest.IsSuccessStatusCode || !graphql.IsSuccessStatusCode)
        {
            Console.WriteLine($"Khong do duoc: REST {(int)rest.StatusCode}, GraphQL {(int)graphql.StatusCode}");
            return;
        }
        var body = JsonSerializer.Deserialize<GraphqlResponse>(graphqlBytes,
            new JsonSerializerOptions(JsonSerializerDefaults.Web));
        if (body?.Errors is { Length: > 0 } errors)
        {
            Console.WriteLine(string.Join("; ", errors));
            return;
        }
        Console.WriteLine("\nSo sanh kich thuoc than phan hoi cho man hinh danh sach");
        Console.WriteLine($"REST GET /api/assignments: {restBytes.Length} byte");
        Console.WriteLine($"GraphQL POST /graphql: {graphqlBytes.Length} byte");
        Console.WriteLine($"Giam: {(1.0 - (double)graphqlBytes.Length / restBytes.Length) * 100:F2}%");
    }
    catch (HttpRequestException ex)
    {
        Console.WriteLine($"Khong do duoc: {ex.Message}");
    }
    catch (TaskCanceledException)
    {
        Console.WriteLine("Phep do qua thoi gian cho.");
    }
}

record GraphqlRequest(string Query);
record GraphqlResponse(JsonElement? Data, string[]? Errors);

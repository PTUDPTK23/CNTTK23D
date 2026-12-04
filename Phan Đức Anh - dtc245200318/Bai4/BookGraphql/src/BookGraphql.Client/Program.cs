using System.Net.Http.Json;
using System.Text;
using System.Text.Json;

Console.OutputEncoding = Encoding.UTF8;
var endpoint = args.Length > 0 ? args[0].TrimEnd('/') : "http://localhost:5200";
using var http = new HttpClient { BaseAddress = new Uri(endpoint), Timeout = TimeSpan.FromSeconds(10) };

string[] queries =
[
    "query { books { id title } }",
    "query { books { id title author year genre } }",
    "query { books { id title price } }"
];
string[] labels = ["Truy van gon", "Truy van day du", "Truy van loi"];

foreach (var (label, query) in labels.Zip(queries))
    await SendQueryAsync(http, label, query);

static async Task SendQueryAsync(HttpClient http, string label, string query)
{
    Console.WriteLine($"\n{label}");
    try
    {
        using var response = await http.PostAsJsonAsync("/graphql", new GraphqlRequest(query));
        var payload = await response.Content.ReadFromJsonAsync<GraphqlResponse>();
        if (!response.IsSuccessStatusCode || payload?.Errors is { Length: > 0 })
        {
            Console.WriteLine($"Loi {(int)response.StatusCode}: {string.Join("; ", payload?.Errors ?? ["Phan hoi khong hop le."])}");
            return;
        }

        Console.WriteLine(JsonSerializer.Serialize(payload?.Data, new JsonSerializerOptions { WriteIndented = true }));
    }
    catch (HttpRequestException ex)
    {
        Console.WriteLine($"Khong ket noi duoc API: {ex.Message}");
    }
    catch (TaskCanceledException)
    {
        Console.WriteLine("Qua thoi gian cho API (10 giay).");
    }
}

sealed record GraphqlRequest(string Query);
sealed record GraphqlResponse(JsonElement? Data, string[]? Errors);

using System.Net.Http.Json;
using System.Text;
using System.Text.Json;

Console.OutputEncoding = Encoding.UTF8;
var root = args.Length > 0 ? args[0].TrimEnd('/') : "http://localhost:5000";
using var http = new HttpClient { BaseAddress = new Uri(root), Timeout = TimeSpan.FromSeconds(10) };

string compactQuery = "query { assignments { id title isOpen } }";
string dashboardQuery = "query { assignments { id title dueDate submissionCount } }";
string invalidQuery = "query { assignments { id score } }";

try
{
    await ShowComparisonAsync(http, compactQuery);
    await SendGraphqlQueryAsync(http, "Bang dieu khien giang vien", dashboardQuery);
    await SendGraphqlQueryAsync(http, "Truy van loi - truong khong ho tro", invalidQuery);
}
catch (HttpRequestException ex)
{
    Console.WriteLine($"Khong ket noi duoc API: {ex.Message}");
}
catch (TaskCanceledException)
{
    Console.WriteLine("Qua thoi gian cho API (10 giay).");
}

static async Task ShowComparisonAsync(HttpClient http, string query)
{
    using var restResponse = await http.GetAsync("/api/assignments");
    var restBody = await restResponse.Content.ReadAsStringAsync();
    if (!restResponse.IsSuccessStatusCode)
    {
        Console.WriteLine($"REST loi {(int)restResponse.StatusCode}: {restBody}");
        return;
    }

    var graphResponse = await http.PostAsJsonAsync("/graphql", new GraphqlRequest(query));
    using (graphResponse)
    {
        var graphBody = await graphResponse.Content.ReadAsStringAsync();
        var payload = JsonSerializer.Deserialize<GraphqlResponse>(graphBody,
            new JsonSerializerOptions(JsonSerializerDefaults.Web));
        if (!graphResponse.IsSuccessStatusCode || payload?.Errors is { Length: > 0 })
        {
            Console.WriteLine($"GraphQL loi {(int)graphResponse.StatusCode}: {string.Join("; ", payload?.Errors ?? [graphBody])}");
            return;
        }

        Console.WriteLine("Danh sach gon (GraphQL):");
        Console.WriteLine(JsonSerializer.Serialize(payload?.Data, new JsonSerializerOptions { WriteIndented = true }));
        Console.WriteLine($"So byte REST: {Encoding.UTF8.GetByteCount(restBody)}");
        Console.WriteLine($"So byte GraphQL: {Encoding.UTF8.GetByteCount(graphBody)}");
    }
}

static async Task SendGraphqlQueryAsync(HttpClient http, string label, string query)
{
    Console.WriteLine($"\n{label}");
    using var response = await http.PostAsJsonAsync("/graphql", new GraphqlRequest(query));
    var body = await response.Content.ReadFromJsonAsync<GraphqlResponse>();
    if (!response.IsSuccessStatusCode || body?.Errors is { Length: > 0 })
    {
        Console.WriteLine($"Loi {(int)response.StatusCode}: {string.Join("; ", body?.Errors ?? ["Phan hoi khong hop le."])}");
        return;
    }
    Console.WriteLine(JsonSerializer.Serialize(body?.Data, new JsonSerializerOptions { WriteIndented = true }));
}

sealed record GraphqlRequest(string Query);
sealed record GraphqlResponse(JsonElement? Data, string[]? Errors);

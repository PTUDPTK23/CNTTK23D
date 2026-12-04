using System.Net.Http.Json;
using System.Text.Json;

var serverUrl = args.Length > 0 ? args[0] : "http://localhost:5200";

using var http = new HttpClient
{
    BaseAddress = new Uri(serverUrl)
};

await SendQueryAsync(
    http,
    "Truy vấn rút gọn: id và title",
    "query { books { id title } }");

await SendQueryAsync(
    http,
    "Truy vấn đầy đủ: năm trường",
    "query { books { id title author year genre } }");

await SendQueryAsync(
    http,
    "Truy vấn lỗi: trường price không hỗ trợ",
    "query { books { id title price } }");

static async Task SendQueryAsync(HttpClient http, string heading, string query)
{
    Console.WriteLine();
    Console.WriteLine(heading);

    using var response = await http.PostAsJsonAsync(
        "/graphql",
        new GraphqlRequest(query));

    var result = await response.Content.ReadFromJsonAsync<GraphqlResponse>();

    if (!response.IsSuccessStatusCode)
    {
        Console.WriteLine($"Lỗi {(int)response.StatusCode}: " +
            string.Join("; ", result?.Errors ?? []));
        return;
    }

    if (result?.Data is JsonElement data)
    {
        Console.WriteLine(JsonSerializer.Serialize(
            data,
            new JsonSerializerOptions { WriteIndented = true }));
    }
}

record GraphqlRequest(string Query);
record GraphqlResponse(JsonElement? Data, string[]? Errors);
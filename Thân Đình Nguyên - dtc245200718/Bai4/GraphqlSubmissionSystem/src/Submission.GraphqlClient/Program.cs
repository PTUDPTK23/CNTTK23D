using System.Net.Http.Json;
using System.Text.Json;

var serverUrl = args.Length > 0
    ? args[0]
    : "http://localhost:5000";

using var http = new HttpClient
{
    BaseAddress = new Uri(serverUrl)
};

try
{
    await SendQueryAsync(
        http,
        "Danh sach bai tap cho sinh vien",
        "query { assignments { id title isOpen } }");

    await SendQueryAsync(
        http,
        "Bang dieu khien giang vien",
        "query { assignments { id title dueDate submissionCount } }");

    await SendQueryAsync(
        http,
        "Truy van loi: truong score",
        "query { assignments { id score } }");
            var restBytes = (await http.GetByteArrayAsync("/api/assignments")).Length;

    using var graphqlResponse = await http.PostAsJsonAsync(
        "/graphql",
        new GraphqlRequest("query { assignments { id title isOpen } }"));

    var graphqlBytes =
        (await graphqlResponse.Content.ReadAsByteArrayAsync()).Length;

    Console.WriteLine();
    Console.WriteLine("So sanh kich thuoc phan hoi:");
    Console.WriteLine($"REST GET /api/assignments: {restBytes} byte");
    Console.WriteLine($"GraphQL POST /graphql: {graphqlBytes} byte");
}
catch (HttpRequestException ex)
{
    Console.WriteLine($"Khong ket noi duoc API: {ex.Message}");
}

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
        Console.WriteLine($"Loi {(int)response.StatusCode}: " +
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
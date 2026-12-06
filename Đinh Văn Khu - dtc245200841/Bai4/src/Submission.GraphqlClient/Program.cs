using System.Net.Http.Json;
using System.Text;
using System.Text.Json;

var baseUrl = args.FirstOrDefault() ?? "http://localhost:5000";
using var http = new HttpClient { BaseAddress = new Uri(baseUrl) };

const string compactQuery = "query { assignments { id title isOpen } }";
const string dashboardQuery = "query { assignments { id title dueDate submissionCount maxPoints } }";
const string invalidQuery = "query { assignments { id score } }";

Console.WriteLine($"API: {baseUrl}");
await SendGraphqlQueryAsync(http, "Truy van gon cho danh sach bai tap", compactQuery);
await SendGraphqlQueryAsync(http, "Truy van cho bang dieu khien giang vien", dashboardQuery);
await SendGraphqlQueryAsync(http, "Truy van loi - truong khong ho tro", invalidQuery);

using var restResponse = await http.GetAsync("/api/assignments");
var restBody = await restResponse.Content.ReadAsStringAsync();
restResponse.EnsureSuccessStatusCode();

using var graphqlResponse = await http.PostAsJsonAsync(
    "/graphql", new GraphqlRequest(compactQuery));
var graphqlBody = await graphqlResponse.Content.ReadAsStringAsync();
graphqlResponse.EnsureSuccessStatusCode();

Console.WriteLine();
Console.WriteLine("So sanh kich thuoc than phan hoi (byte)");
Console.WriteLine($"REST GET /api/assignments : {Encoding.UTF8.GetByteCount(restBody)}");
Console.WriteLine($"GraphQL POST /graphql    : {Encoding.UTF8.GetByteCount(graphqlBody)}");
Console.WriteLine("Ket qua phu thuoc dung luong du lieu va JSON serializer hien tai.");

static async Task SendGraphqlQueryAsync(HttpClient http, string title, string query)
{
    Console.WriteLine();
    Console.WriteLine(title);

    try
    {
        using var response = await http.PostAsJsonAsync("/graphql", new GraphqlRequest(query));
        var result = await response.Content.ReadFromJsonAsync<GraphqlResponse>();

        if (!response.IsSuccessStatusCode)
        {
            Console.WriteLine($"Loi {(int)response.StatusCode}: {string.Join("; ", result?.Errors ?? [])}");
            return;
        }

        Console.WriteLine(JsonSerializer.Serialize(result?.Data, new JsonSerializerOptions
        {
            WriteIndented = true
        }));
    }
    catch (HttpRequestException exception)
    {
        Console.WriteLine($"Khong ket noi duoc toi API: {exception.Message}");
    }
}

sealed record GraphqlRequest(string Query);

sealed record GraphqlResponse(JsonElement? Data, string[]? Errors);

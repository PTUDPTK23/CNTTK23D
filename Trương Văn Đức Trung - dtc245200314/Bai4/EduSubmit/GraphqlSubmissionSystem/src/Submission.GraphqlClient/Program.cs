using System.Net.Http.Json;
using System.Text;
using System.Text.Json;

Console.OutputEncoding = Encoding.UTF8;
var baseUrl = args.FirstOrDefault() ?? "http://localhost:5000";
using var http = new HttpClient { BaseAddress = new Uri(baseUrl), Timeout = TimeSpan.FromSeconds(10) };

var compactQuery = """
    query {
      assignments {
        id
        title
        isOpen
      }
    }
    """;

var dashboardQuery = """
    query {
      assignments {
        id
        title
        dueDate
        submissionCount
      }
    }
    """;

var invalidQuery = """
    query {
      assignments {
        id
        score
      }
    }
    """;

try
{
    var compactResponseBytes = await SendGraphqlQueryAsync(
        http, "Truy van gon cho danh sach bai tap", compactQuery);
    await SendGraphqlQueryAsync(http, "Truy van cho bang dieu khien giang vien", dashboardQuery);
    await SendGraphqlQueryAsync(http, "Truy van loi - truong khong ho tro", invalidQuery);

    var restResponseBytes = await http.GetByteArrayAsync("/api/assignments");
    Console.WriteLine();
    Console.WriteLine("So sanh kich thuoc phan hoi cho man hinh danh sach");
    Console.WriteLine($"REST GET /api/assignments: {restResponseBytes.Length} byte");
    Console.WriteLine($"GraphQL POST /graphql: {compactResponseBytes.Length} byte (id, title, isOpen)");
    return 0;
}
catch (HttpRequestException exception)
{
    Console.Error.WriteLine($"Khong ket noi duoc API GraphQL: {exception.Message}");
    return 2;
}

static async Task<byte[]> SendGraphqlQueryAsync(HttpClient http, string title, string query)
{
    Console.WriteLine();
    Console.WriteLine(title);
    Console.WriteLine(new string('-', title.Length));
    using var response = await http.PostAsJsonAsync("/graphql", new GraphqlRequest(query));
    var responseBytes = await response.Content.ReadAsByteArrayAsync();
    var body = JsonSerializer.Deserialize<GraphqlResponse>(responseBytes, new JsonSerializerOptions(JsonSerializerDefaults.Web));

    if (!response.IsSuccessStatusCode)
    {
        var errors = body?.Errors ?? ["May chu khong tra ve errors."];
        Console.WriteLine($"Loi {(int)response.StatusCode}: {string.Join("; ", errors)}");
        return responseBytes;
    }

    Console.WriteLine(JsonSerializer.Serialize(body?.Data, new JsonSerializerOptions
    {
        WriteIndented = true
    }));
    return responseBytes;
}

record GraphqlRequest(string Query);
record GraphqlResponse(JsonElement? Data, string[]? Errors);




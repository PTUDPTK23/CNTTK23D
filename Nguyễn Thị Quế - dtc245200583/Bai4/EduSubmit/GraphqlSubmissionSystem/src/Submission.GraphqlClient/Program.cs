using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

var baseAddress = args.Length > 0 ? args[0] : "http://localhost:5000";
using var httpClient = new HttpClient
{
    BaseAddress = new Uri(baseAddress)
};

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

var compactResult = await SendGraphqlQueryAsync(
    httpClient,
    "Truy van gon cho danh sach bai tap",
    compactQuery);
await SendGraphqlQueryAsync(
    httpClient,
    "Truy van cho bang dieu khien giang vien",
    dashboardQuery);
await SendGraphqlQueryAsync(
    httpClient,
    "Truy van loi - truong khong ho tro",
    invalidQuery);

using var restResponse = await httpClient.GetAsync("/api/assignments");
var restBody = await restResponse.Content.ReadAsByteArrayAsync();
if (!restResponse.IsSuccessStatusCode)
{
    throw new HttpRequestException(
        $"REST request failed with HTTP {(int)restResponse.StatusCode}.");
}

Console.WriteLine("So sanh kich thuoc phan hoi cho man hinh danh sach");
Console.WriteLine($"REST    GET  /api/assignments : {restBody.Length} byte (du moi truong)");
Console.WriteLine(
    $"GraphQL POST /graphql         : {compactResult.Body.Length} byte (id, title, isOpen)");

static async Task<GraphqlCallResult> SendGraphqlQueryAsync(
    HttpClient http,
    string title,
    string query)
{
    Console.WriteLine(title);
    Console.WriteLine(new string('-', title.Length));

    using var response = await http.PostAsJsonAsync("/graphql", new GraphqlRequest(query));
    var body = await response.Content.ReadAsByteArrayAsync();

    using var document = JsonDocument.Parse(body);
    if (response.StatusCode == HttpStatusCode.BadRequest)
    {
        var errors = document.RootElement.GetProperty("errors")
            .EnumerateArray()
            .Select(error => error.GetString() ?? "Unknown GraphQL error");
        Console.WriteLine($"Loi {(int)response.StatusCode}: {string.Join("; ", errors)}");
        Console.WriteLine();
        return new(body);
    }

    if (!response.IsSuccessStatusCode)
    {
        throw new HttpRequestException(
            $"GraphQL request failed with HTTP {(int)response.StatusCode}.");
    }

    if (!document.RootElement.TryGetProperty("data", out _))
    {
        throw new InvalidOperationException("The GraphQL response did not contain data.");
    }

    Console.WriteLine(JsonSerializer.Serialize(document.RootElement, new JsonSerializerOptions
    {
        WriteIndented = true
    }));
    Console.WriteLine();
    return new(body);
}

sealed record GraphqlRequest(string Query);

sealed record GraphqlCallResult(byte[] Body);

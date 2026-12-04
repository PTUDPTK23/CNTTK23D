using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using var http = new HttpClient
{
    BaseAddress = new Uri("http://localhost:5000")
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
await SendGraphqlQueryAsync(
    http, "Truy van gon cho danh sach bai tap", compactQuery);

await SendGraphqlQueryAsync(
    http, "Truy van cho bang dieu khien giang vien", dashboardQuery);

await SendGraphqlQueryAsync(
    http, "Truy van loi - truong khong ho tro", invalidQuery);

static async Task SendGraphqlQueryAsync(
    HttpClient http, string title, string query)
{
    Console.WriteLine($"\n===== {title} =====");

    var response = await http.PostAsJsonAsync(
        "/graphql", new { query });

    var content = await response.Content.ReadAsStringAsync();

    using var document = JsonDocument.Parse(content);

    Console.WriteLine($"HTTP: {(int)response.StatusCode}");

    if (document.RootElement.TryGetProperty("data", out var data)
        && data.ValueKind != JsonValueKind.Null)
    {
        Console.WriteLine("Data:");
        Console.WriteLine(JsonSerializer.Serialize(
            data, new JsonSerializerOptions { WriteIndented = true }));
    }

    if (document.RootElement.TryGetProperty("errors", out var errors)
        && errors.ValueKind != JsonValueKind.Null)
    {
        Console.WriteLine("Errors:");
        Console.WriteLine(JsonSerializer.Serialize(
            errors, new JsonSerializerOptions { WriteIndented = true }));
    }
}
var restResponse = await http.GetAsync("/api/assignments");
var restBody = await restResponse.Content.ReadAsStringAsync();

var graphqlQuery = """
{
    assignments {
        id
        title
        isOpen
    }
}
""";
var graphqlResponse = await http.PostAsJsonAsync(
    "/graphql", new { query = graphqlQuery });
var graphqlBody = await graphqlResponse.Content.ReadAsStringAsync();
var restBytes = Encoding.UTF8.GetByteCount(restBody);
var graphqlBytes = Encoding.UTF8.GetByteCount(graphqlBody);
var reduction = (1.0 - (double)graphqlBytes / restBytes) * 100;
Console.WriteLine("\n===== SO SANH KICH THUOC PHAN HOI =====");
Console.WriteLine($"REST GET /api/assignments: {restBytes} byte");
Console.WriteLine($"GraphQL POST /graphql: {graphqlBytes} byte");
Console.WriteLine($"GraphQL nhe hon: {reduction:F2}%");
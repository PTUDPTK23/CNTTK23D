using System.Net.Http.Json;
using System.Text.Json;

const string DefaultUrl = "http://localhost:5200";
if (args.Length > 1 || !Uri.TryCreate(args.FirstOrDefault() ?? DefaultUrl, UriKind.Absolute, out var baseUrl)
    || baseUrl.Scheme is not ("http" or "https"))
{
    Console.WriteLine("Hay truyen mot URL HTTP/HTTPS hop le cho may chu.");
    return 1;
}

const string compactQuery = """
    query {
      books { id title }
    }
    """;
const string fullQuery = """
    query {
      books { id title author year genre }
    }
    """;
const string invalidQuery = "{ books { id price } }";

using var http = new HttpClient { BaseAddress = baseUrl, Timeout = TimeSpan.FromSeconds(5) };
var jsonOptions = new JsonSerializerOptions { WriteIndented = true };
var demos = new[]
{
    (Title: "Truy van rut gon - id va title", Query: compactQuery, ExpectedStatus: 200),
    (Title: "Truy van day du - nam truong", Query: fullQuery, ExpectedStatus: 200),
    (Title: "Truy van loi - truong price", Query: invalidQuery, ExpectedStatus: 400)
};

try
{
    var asExpected = true;
    foreach (var demo in demos)
    {
        Console.WriteLine(demo.Title);
        asExpected &= await SendQueryAsync(demo.Query, demo.ExpectedStatus);
        Console.WriteLine();
    }
    return asExpected ? 0 : 1;
}
catch (HttpRequestException)
{
    Console.WriteLine($"Loi ket noi: Kiem tra may chu tai {baseUrl}.");
    return 1;
}
catch (OperationCanceledException)
{
    Console.WriteLine($"Loi ket noi: Het thoi gian cho may chu tai {baseUrl}.");
    return 1;
}

async Task<bool> SendQueryAsync(string query, int expectedStatus)
{
    using var response = await http.PostAsJsonAsync("/graphql", new { query });
    var status = (int)response.StatusCode;
    var success = response.IsSuccessStatusCode;

    JsonElement body;
    try
    {
        body = await response.Content.ReadFromJsonAsync<JsonElement>();
    }
    catch (JsonException)
    {
        Console.WriteLine($"Loi {status}: Phan hoi rong hoac khong phai JSON hop le.");
        return false;
    }

    var errors = ReadErrors(body);
    if (!success || errors.Length > 0)
    {
        var message = errors.Length > 0 ? string.Join(" | ", errors) : "May chu khong tra chi tiet loi.";
        Console.WriteLine($"Loi {status}: {message}");
        return !success && status == expectedStatus && errors.Length > 0;
    }

    if (body.ValueKind != JsonValueKind.Object || !body.TryGetProperty("data", out var data)
        || data.ValueKind != JsonValueKind.Object)
    {
        Console.WriteLine($"Loi {status}: Phan hoi khong co data.");
        return false;
    }

    Console.WriteLine(JsonSerializer.Serialize(data, jsonOptions));
    return status == expectedStatus;
}

static string[] ReadErrors(JsonElement body)
{
    if (body.ValueKind != JsonValueKind.Object || !body.TryGetProperty("errors", out var errors)
        || errors.ValueKind != JsonValueKind.Array)
        return [];

    return errors.EnumerateArray()
        .Where(error => error.ValueKind == JsonValueKind.String)
        .Select(error => error.GetString()!)
        .Where(error => !string.IsNullOrWhiteSpace(error))
        .ToArray();
}

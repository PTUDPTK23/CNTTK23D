using System.Net.Http.Json;
using System.Text;
using System.Text.Json;

var baseUrl = args.Length > 0 ? args[0].TrimEnd('/') : "http://localhost:5000";
using var http = new HttpClient { BaseAddress = new Uri(baseUrl) };

Console.WriteLine($"Ket noi toi Submission.GraphqlApi tai: {baseUrl}");
Console.WriteLine(new string('=', 65));

var studentListQuery = """
    query {
      assignments {
        id
        title
        isOpen
      }
    }
    """;

var lecturerDashboardQuery = """
    query {
      assignments {
        id
        title
        dueDate
        submissionCount
      }
    }
    """;

var bt1MaxPointsQuery = """
    query {
      assignments {
        id
        title
        maxPoints
      }
    }
    """;

var errorQuery = """
    query {
      assignments {
        id
        score
      }
    }
    """;

var graphqlListBytes = await SendQueryAsync(http, "1. Danh sach gon cho sinh vien (id, title, isOpen)", studentListQuery);
await SendQueryAsync(http, "2. Bang dieu khien giang vien (id, title, dueDate, submissionCount)", lecturerDashboardQuery);
await SendQueryAsync(http, "3. Kiem thu BT1 (id, title, maxPoints)", bt1MaxPointsQuery);
await SendQueryAsync(http, "4. Truy van loi (id, score)", errorQuery);

Console.WriteLine("\n[5. So sanh kich thuoc UTF-8: REST GET /api/assignments vs GraphQL (id, title, isOpen)]");
var restResponse = await http.GetAsync("/api/assignments");
var restRaw = await restResponse.Content.ReadAsStringAsync();
var restBytes = Encoding.UTF8.GetByteCount(restRaw);

if (graphqlListBytes > 0 && restBytes > 0)
{
    var savedBytes = restBytes - graphqlListBytes;
    var reductionPercent = (double)savedBytes / restBytes * 100.0;
    Console.WriteLine($"REST (/api/assignments):           {restBytes} bytes");
    Console.WriteLine($"GraphQL (id, title, isOpen):       {graphqlListBytes} bytes");
    Console.WriteLine($"Tiet kiem duoc:                    {savedBytes} bytes ({reductionPercent:F2}%)");
}

static async Task<int> SendQueryAsync(HttpClient http, string label, string query)
{
    Console.WriteLine($"\n[{label}]");
    try
    {
        var response = await http.PostAsJsonAsync("/graphql", new { query });
        var rawJson = await response.Content.ReadAsStringAsync();
        var byteCount = Encoding.UTF8.GetByteCount(rawJson);

        Console.WriteLine($"HTTP Status: {(int)response.StatusCode} {response.StatusCode} ({byteCount} bytes)");

        if (!response.IsSuccessStatusCode)
        {
            var errorResult = JsonSerializer.Deserialize<GraphqlClientResponse>(
                rawJson,
                new JsonSerializerOptions { PropertyNameCaseInsensitive = true });

            if (errorResult?.Errors is { Length: > 0 })
            {
                Console.WriteLine($"Errors: {string.Join(" | ", errorResult.Errors)}");
            }
            else
            {
                Console.WriteLine($"Raw error body: {rawJson}");
            }

            return 0;
        }

        var result = JsonSerializer.Deserialize<GraphqlClientResponse>(
            rawJson,
            new JsonSerializerOptions { PropertyNameCaseInsensitive = true });

        if (result?.Data is JsonElement dataElement)
        {
            var pretty = JsonSerializer.Serialize(
                dataElement,
                new JsonSerializerOptions { WriteIndented = true });
            Console.WriteLine(pretty);
        }

        return byteCount;
    }
    catch (HttpRequestException ex)
    {
        Console.WriteLine($"Loi ket noi (HttpRequestException): {ex.Message}");
        return 0;
    }
}

sealed record GraphqlClientResponse(JsonElement? Data, string[]? Errors);

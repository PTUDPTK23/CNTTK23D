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

await SendQueryAsync(http, "1. Danh sach gon cho sinh vien (id, title, isOpen)", studentListQuery);
await SendQueryAsync(http, "2. Bang dieu khien giang vien (id, title, dueDate, submissionCount, maxPoints)", lecturerDashboardQuery);
await SendQueryAsync(http, "3. Truy van loi (id, score)", errorQuery);

Console.WriteLine("\n[4. So sanh song song kich thuoc UTF-8: REST GET /api/assignments vs GraphQL (id, title, isOpen)]");
var restTask = http.GetAsync("/api/assignments");
var gqlTask = http.PostAsJsonAsync("/graphql", new { query = studentListQuery });
await Task.WhenAll(restTask, gqlTask);

var restRaw = await restTask.Result.Content.ReadAsStringAsync();
var gqlRaw = await gqlTask.Result.Content.ReadAsStringAsync();
var restBytes = Encoding.UTF8.GetByteCount(restRaw);
var gqlBytes = Encoding.UTF8.GetByteCount(gqlRaw);

if (restBytes > 0 && gqlBytes > 0)
{
    var savedBytes = restBytes - gqlBytes;
    var reductionPercent = (double)savedBytes / restBytes * 100.0;
    Console.WriteLine($"| Phuong thuc                              | Kich thuoc (bytes) |");
    Console.WriteLine($"|------------------------------------------|--------------------|");
    Console.WriteLine($"| REST (GET /api/assignments)              | {restBytes,18} |");
    Console.WriteLine($"| GraphQL (POST /graphql: id,title,isOpen) | {gqlBytes,18} |");
    Console.WriteLine($"| Tiet kiem duoc                           | {savedBytes,10} ({reductionPercent:F2}%) |");
}

static async Task SendQueryAsync(HttpClient http, string label, string query)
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

            return;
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
    }
    catch (HttpRequestException ex)
    {
        Console.WriteLine($"Loi ket noi (HttpRequestException): {ex.Message}");
    }
}

sealed record GraphqlClientResponse(JsonElement? Data, string[]? Errors);

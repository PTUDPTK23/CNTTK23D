using System.Diagnostics;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

const string CompactQuery = "query { assignments { id title isOpen } }";
const string DashboardQuery = "query { assignments { id title dueDate submissionCount } }";
const string InvalidQuery = "query { assignments { id score } }";
var address = args.FirstOrDefault() ?? "http://localhost:5000";
if (!Uri.TryCreate(address, UriKind.Absolute, out var uri) || uri.Scheme is not ("http" or "https"))
{
    Console.Error.WriteLine("Dia chi API phai la URL HTTP hoac HTTPS.");
    return 1;
}

using var http = new HttpClient { BaseAddress = uri, Timeout = TimeSpan.FromSeconds(5) };
try
{
    bool compact = await ShowQueryAsync(http, "Danh sach cho sinh vien", CompactQuery);
    bool dashboard = await ShowQueryAsync(http, "Bang dieu khien giang vien", DashboardQuery);
    bool rejected = await ShowQueryAsync(http, "Truy van loi: truong score", InvalidQuery, expectedError: true);
    if (!compact || !dashboard || !rejected) return 1;
    await CompareAsync(http);
    return 0;
}
catch (HttpRequestException ex)
{
    Console.Error.WriteLine($"Loi ket noi: {ex.Message}");
    return 1;
}
catch (TaskCanceledException)
{
    Console.Error.WriteLine("Loi ket noi: qua thoi gian cho API.");
    return 1;
}
catch (Exception ex) when (ex is InvalidDataException or JsonException)
{
    Console.Error.WriteLine($"Khong the do: {ex.Message}");
    return 1;
}

static async Task<bool> ShowQueryAsync(HttpClient http, string title, string query, bool expectedError = false)
{
    Console.WriteLine($"\n{title}");
    using var response = await http.PostAsJsonAsync("/graphql", new { query });
    bool success = response.IsSuccessStatusCode;
    int status = (int)response.StatusCode;
    Console.WriteLine($"HTTP {status}");

    try
    {
        using var document = await JsonDocument.ParseAsync(await response.Content.ReadAsStreamAsync());
        var root = document.RootElement;
        if (root.ValueKind == JsonValueKind.Object)
        {
            // Kiểm tra errors trước data, kể cả khi HTTP là 200.
            if (root.TryGetProperty("errors", out var errors) && errors.ValueKind == JsonValueKind.Array && errors.GetArrayLength() > 0)
            {
                foreach (var error in errors.EnumerateArray())
                {
                    string message = error.ValueKind == JsonValueKind.Object && error.TryGetProperty("message", out var value)
                        && value.ValueKind == JsonValueKind.String ? value.GetString()! : error.ToString();
                    Console.WriteLine($"Loi {status}: {message}");
                }
                return expectedError && response.StatusCode == HttpStatusCode.BadRequest;
            }
            if (success && root.TryGetProperty("data", out var data) && data.ValueKind == JsonValueKind.Object)
            {
                Console.WriteLine(JsonSerializer.Serialize(data, new JsonSerializerOptions { WriteIndented = true }));
                return !expectedError;
            }
        }
    }
    catch (JsonException)
    {
        Console.WriteLine($"Loi {status}: Phan hoi khong phai JSON hop le.");
        return false;
    }

    Console.WriteLine($"Loi {status}: Phan hoi khong co data/errors hop le.");
    return false;
}

static async Task CompareAsync(HttpClient http)
{
    const int Calls = 10;
    const string ByteQuery = "query { assignments { id title } }";

    Console.WriteLine("\nKich thuoc phan hoi cho man hinh danh sach (id, title, isOpen)");
    Console.WriteLine($"REST GET /api/assignments: {await RestBytesAsync(http)} byte");
    Console.WriteLine($"GraphQL POST /graphql: {await GraphqlBytesAsync(http, CompactQuery)} byte");

    // Mỗi đường gọi đã được khởi động trước khi bắt đầu đo.
    await GraphqlBytesAsync(http, ByteQuery);
    Console.WriteLine("\nBT3 - So sanh khi man hinh chi can id, title");
    var rest = await MeasureAsync(Calls, () => RestBytesAsync(http));
    var graphql = await MeasureAsync(Calls, () => GraphqlBytesAsync(http, ByteQuery));
    Console.WriteLine(FormattableString.Invariant($"REST GET /api/assignments - {Calls} lan: {rest.Bytes} byte, {rest.Ms:F3} ms"));
    Console.WriteLine(FormattableString.Invariant($"GraphQL POST /graphql - {Calls} lan: {graphql.Bytes} byte, {graphql.Ms:F3} ms"));
}

static async Task<(long Bytes, double Ms)> MeasureAsync(int calls, Func<Task<int>> fetch)
{
    long bytes = 0;
    var timer = Stopwatch.StartNew();
    for (int i = 0; i < calls; i++) bytes += await fetch();
    return (bytes, timer.Elapsed.TotalMilliseconds);
}

static async Task<int> RestBytesAsync(HttpClient http)
{
    using var response = await http.GetAsync("/api/assignments");
    response.EnsureSuccessStatusCode();
    byte[] body = await response.Content.ReadAsByteArrayAsync();
    using var document = JsonDocument.Parse(body);
    if (document.RootElement.ValueKind != JsonValueKind.Array)
        throw new InvalidDataException("Phan hoi REST khong phai danh sach.");
    return body.Length;
}

static async Task<int> GraphqlBytesAsync(HttpClient http, string query)
{
    using var response = await http.PostAsJsonAsync("/graphql", new { query });
    response.EnsureSuccessStatusCode();
    byte[] body = await response.Content.ReadAsByteArrayAsync();
    using var document = JsonDocument.Parse(body);
    var root = document.RootElement;
    if (root.ValueKind != JsonValueKind.Object || root.TryGetProperty("errors", out _) ||
        !root.TryGetProperty("data", out var data) || data.ValueKind != JsonValueKind.Object)
        throw new InvalidDataException("Phan hoi GraphQL khong co data hop le.");
    return body.Length;
}

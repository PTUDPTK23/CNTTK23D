using System.Diagnostics;
using System.Net.Http.Json;
using System.Text.Json;

var url = args.FirstOrDefault(arg => arg != "--benchmark") ?? "http://localhost:5000";
if (!Uri.TryCreate(url, UriKind.Absolute, out var address) ||
    address.Scheme is not ("http" or "https"))
{
    Console.WriteLine("Dia chi may chu phai la URL HTTP hoac HTTPS.");
    return;
}

using var http = new HttpClient { BaseAddress = address, Timeout = TimeSpan.FromSeconds(8) };
var jsonOptions = new JsonSerializerOptions(JsonSerializerDefaults.Web) { WriteIndented = true };

const string compactQuery = """
    query { assignments { id title isOpen } }
    """;
const string dashboardQuery = """
    query { assignments { id title dueDate submissionCount } }
    """;
const string invalidQuery = """
    query { assignments { id score } }
    """;

if (args.Contains("--benchmark", StringComparer.Ordinal))
{
    await RunBenchmarkAsync();
    return;
}

await SendQueryAsync("Truy van gon cho danh sach bai tap", compactQuery);
await SendQueryAsync("Truy van cho bang dieu khien giang vien", dashboardQuery);
await SendQueryAsync("Truy van loi - truong khong ho tro", invalidQuery);
await ComparePayloadSizesAsync();

async Task ComparePayloadSizesAsync()
{
    try
    {
        var restBytes = (await http.GetByteArrayAsync("/api/assignments")).Length;
        var graphqlBytes = await ReadGraphqlByteCountAsync(compactQuery);

        Console.WriteLine("So sanh kich thuoc phan hoi");
        Console.WriteLine($"REST GET /api/assignments: {restBytes} byte");
        Console.WriteLine($"GraphQL POST /graphql: {graphqlBytes} byte");
        Console.WriteLine(FormattableString.Invariant(
            $"GraphQL giam {(1.0 - (double)graphqlBytes / restBytes):P1} so byte."));
    }
    catch (HttpRequestException ex)
    {
        Console.WriteLine($"Khong do duoc phan hoi: {ex.Message}");
    }
    catch (TaskCanceledException)
    {
        Console.WriteLine("Het thoi gian khi do kich thuoc phan hoi.");
    }
}

async Task<int> ReadGraphqlByteCountAsync(string query)
{
    using var response = await http.PostAsJsonAsync("/graphql", new GraphqlRequest(query));
    response.EnsureSuccessStatusCode();
    return (await response.Content.ReadAsByteArrayAsync()).Length;
}

async Task RunBenchmarkAsync()
{
    const int repetitions = 10;
    const string query = "query { assignments { id title } }";
    try
    {
        await http.GetByteArrayAsync("/api/assignments");
        await ReadGraphqlByteCountAsync(query);

        var rest = await MeasureAsync(async () => (await http.GetByteArrayAsync("/api/assignments")).Length);
        var graphql = await MeasureAsync(() => ReadGraphqlByteCountAsync(query));
        Console.WriteLine("BT3: 10 lan goi tung API (GraphQL: id, title)");
        Console.WriteLine(FormattableString.Invariant($"REST: {rest.Bytes} byte, {rest.Milliseconds:F2} ms"));
        Console.WriteLine(FormattableString.Invariant($"GraphQL: {graphql.Bytes} byte, {graphql.Milliseconds:F2} ms"));
    }
    catch (HttpRequestException ex)
    {
        Console.WriteLine($"Khong do duoc phan hoi: {ex.Message}");
    }
    catch (TaskCanceledException)
    {
        Console.WriteLine("Het thoi gian khi do hieu nang.");
    }

    static async Task<(long Bytes, double Milliseconds)> MeasureAsync(Func<Task<int>> readByteCount)
    {
        var watch = Stopwatch.StartNew();
        long bytes = 0;
        for (var i = 0; i < repetitions; i++)
        {
            bytes += await readByteCount();
        }

        return (bytes, watch.Elapsed.TotalMilliseconds);
    }
}

async Task SendQueryAsync(string title, string query)
{
    Console.WriteLine(title);
    Console.WriteLine(new string('-', 40));
    try
    {
        using var response = await http.PostAsJsonAsync("/graphql", new GraphqlRequest(query));
        var mediaType = response.Content.Headers.ContentType?.MediaType;
        var payload = mediaType == "application/json" ||
            mediaType?.EndsWith("+json", StringComparison.OrdinalIgnoreCase) == true
            ? await response.Content.ReadFromJsonAsync<GraphqlResponse>()
            : null;

        if (!response.IsSuccessStatusCode)
        {
            var message = payload?.Errors is { Length: > 0 } errors
                ? string.Join(" | ", errors)
                : response.ReasonPhrase;
            Console.WriteLine($"Loi {(int)response.StatusCode}: {message}");
            return;
        }

        if (payload?.Errors is { Length: > 0 } graphqlErrors)
        {
            Console.WriteLine($"Loi GraphQL: {string.Join(" | ", graphqlErrors)}");
        }

        if (payload?.Data is { } data)
        {
            Console.WriteLine(JsonSerializer.Serialize(data, jsonOptions));
        }
        else if (payload?.Errors is not { Length: > 0 })
        {
            Console.WriteLine("Phan hoi khong co data.");
        }
    }
    catch (HttpRequestException ex)
    {
        Console.WriteLine($"Khong ket noi duoc may chu: {ex.Message}");
    }
    catch (TaskCanceledException)
    {
        Console.WriteLine("Het thoi gian cho may chu phan hoi.");
    }
    catch (JsonException)
    {
        Console.WriteLine("Phan hoi JSON khong hop le.");
    }
    finally
    {
        Console.WriteLine();
    }
}

internal sealed record GraphqlRequest(string Query);
internal sealed record GraphqlResponse(JsonElement? Data, string[]? Errors);

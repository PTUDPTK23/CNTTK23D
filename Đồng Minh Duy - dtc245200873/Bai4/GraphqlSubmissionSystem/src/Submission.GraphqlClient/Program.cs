using System.Diagnostics;
using System.Net.Http.Json;
using System.Text.Json;

const string compact = "query { assignments { id title isOpen } }";
const string forBenchmark = "query { assignments { id title } }";
const string dashboard = "query { assignments { id title dueDate submissionCount } }";
const string invalid = "query { assignments { id score } }";
const string extended = "query { assignments { id title maxPoints submissions { studentCode status } } }";
const string restPath = "/api/assignments";
const string graphqlPath = "/graphql";

var url = args.Length > 0 ? args[0] : "http://localhost:5000";
using var http = new HttpClient { BaseAddress = new Uri(url), Timeout = TimeSpan.FromSeconds(10) };
var pretty = new JsonSerializerOptions { WriteIndented = true };

try
{
    var compactBytes = await ShowAsync("Danh sach sinh vien", compact);
    await ShowAsync("Bang dieu khien giang vien", dashboard);
    await ShowAsync("Truy van loi", invalid);
    await ShowAsync("Diem toi da va cac luot nop", extended);

    using var rest = await http.GetAsync(restPath);
    rest.EnsureSuccessStatusCode();
    var restBytes = (await rest.Content.ReadAsByteArrayAsync()).Length;
    if (compactBytes is { } length)
    {
        Console.WriteLine($"So sanh phan hoi: REST {restBytes} byte, GraphQL {length} byte.");
        Console.WriteLine($"GraphQL giam {100.0 * (restBytes - length) / restBytes:F1}% kich thuoc phan hoi.");
    }

    await MeasureAsync();
    return 0;
}
catch (Exception error) when (error is HttpRequestException or JsonException or OperationCanceledException)
{
    Console.Error.WriteLine($"{error.GetType().Name}: {error.Message}");
    return 1;
}

async Task<int?> ShowAsync(string label, string query)
{
    Console.WriteLine();
    Console.WriteLine(label);
    using var response = await http.PostAsJsonAsync(graphqlPath, new { query });
    var bytes = await response.Content.ReadAsByteArrayAsync();
    var result = JsonSerializer.Deserialize<GraphqlResponse>(bytes, JsonSerializerOptions.Web);
    if (!response.IsSuccessStatusCode || result?.Errors is { Length: > 0 } || result?.Data is null)
    {
        Console.WriteLine($"Loi {(int)response.StatusCode}: {string.Join(" ", result?.Errors ?? ["Khong co du lieu."])}");
        return null;
    }

    Console.WriteLine(JsonSerializer.Serialize(result.Data.Value, pretty));
    return bytes.Length;
}

async Task MeasureAsync()
{
    const int repetitions = 10;
    // Lam nong rieng truy van hai truong, sau do xen ke thu tu REST va GraphQL.
    await MeasureResponseAsync(graphql: true);
    var restTotal = 0;
    var graphTotal = 0;
    var restTime = TimeSpan.Zero;
    var graphTime = TimeSpan.Zero;

    for (var index = 0; index < repetitions; index++)
    {
        var graphFirst = index % 2 != 0;
        var first = await MeasureResponseAsync(graphFirst);
        var second = await MeasureResponseAsync(!graphFirst);
        var rest = graphFirst ? second : first;
        var graph = graphFirst ? first : second;
        restTotal += rest.Bytes;
        graphTotal += graph.Bytes;
        restTime += rest.Elapsed;
        graphTime += graph.Elapsed;
    }

    Console.WriteLine($"Do {repetitions} lan tren cung may, GraphQL chi lay id va title:");
    Console.WriteLine($"REST: {restTotal} byte, {restTime.TotalMilliseconds:F1} ms.");
    Console.WriteLine($"GraphQL: {graphTotal} byte, {graphTime.TotalMilliseconds:F1} ms.");
}

async Task<(int Bytes, TimeSpan Elapsed)> MeasureResponseAsync(bool graphql)
{
    var watch = Stopwatch.StartNew();
    using var response = graphql
        ? await http.PostAsJsonAsync(graphqlPath, new { query = forBenchmark })
        : await http.GetAsync(restPath);
    response.EnsureSuccessStatusCode();
    return ((await response.Content.ReadAsByteArrayAsync()).Length, watch.Elapsed);
}

sealed record GraphqlResponse(JsonElement? Data, string[]? Errors);

using System.Net.Http.Json;
using System.Text.Json;

Console.OutputEncoding = System.Text.Encoding.UTF8;

if (!Uri.TryCreate(args.FirstOrDefault() ?? "http://localhost:5104", UriKind.Absolute, out var address)
    || address.Scheme is not ("http" or "https"))
{
    Console.Error.WriteLine("Hãy nhập địa chỉ máy chủ HTTP hoặc HTTPS.");
    return 1;
}

using var client = new HttpClient { BaseAddress = address, Timeout = TimeSpan.FromSeconds(10) };
client.DefaultRequestHeaders.AcceptEncoding.ParseAdd("identity");

try
{
    var rest = await client.GetByteArrayAsync("/api/assignments");
    var listBytes = await RunQueryAsync("DanhSach", "query DanhSach { assignments { id title } }");
    await RunQueryAsync("SoLuotNop", "query SoLuotNop { assignments { id title submissionCount } }");
    await RunQueryAsync("TruongSai", "query TruongSai { assignments { id deadline } }", expectErrors: true);

    int difference = rest.Length - listBytes;
    Console.WriteLine($"\nMàn hình danh sách (id, title): REST = {rest.Length} byte, GraphQL = {listBytes} byte.");
    Console.WriteLine($"Chênh lệch (REST − GraphQL): {difference} byte.");
    return 0;
}
catch (Exception error) when (error is HttpRequestException or TaskCanceledException or JsonException or InvalidOperationException)
{
    Console.Error.WriteLine(error.Message);
    return 1;
}

async Task<int> RunQueryAsync(string label, string query, bool expectErrors = false)
{
    using var response = await client.PostAsJsonAsync("/graphql", new { query });
    var bytes = await response.Content.ReadAsByteArrayAsync();

    Console.WriteLine($"\n{label}: HTTP {(int)response.StatusCode}, {bytes.Length} byte");
    Console.WriteLine(query);
    using var document = JsonDocument.Parse(bytes);
    var root = document.RootElement;

    if (root.TryGetProperty("errors", out var errors)
        && errors.ValueKind == JsonValueKind.Array
        && errors.GetArrayLength() > 0)
    {
        foreach (var error in errors.EnumerateArray())
        {
            Console.WriteLine($"GraphQL errors: {error.GetProperty("message").GetString()}");
        }

        if (!expectErrors)
        {
            throw new InvalidOperationException($"Truy vấn {label} trả về lỗi.");
        }

        return bytes.Length;
    }

    response.EnsureSuccessStatusCode();
    if (expectErrors || !root.TryGetProperty("data", out var data)
        || data.ValueKind != JsonValueKind.Object)
    {
        throw new InvalidOperationException($"Phản hồi {label} không đúng dự kiến.");
    }

    Console.WriteLine(JsonSerializer.Serialize(data, new JsonSerializerOptions { WriteIndented = true }));
    return bytes.Length;
}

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
    return compact && dashboard && rejected ? 0 : 1;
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

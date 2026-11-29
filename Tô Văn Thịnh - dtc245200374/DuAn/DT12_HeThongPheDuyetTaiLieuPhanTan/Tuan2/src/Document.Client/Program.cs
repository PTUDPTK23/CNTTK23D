using System.Net;
using System.Net.Http.Json;

var api = args.Length > 0 ? args[0] : "http://localhost:5200";
var creator = "dtc245200374";
var approver = "duyet.dtc245200374";
using var http = new HttpClient { BaseAddress = new Uri(api), Timeout = TimeSpan.FromSeconds(10) };
try
{

    var request = new CreateDocumentRequest("Quy trình tiếp nhận hồ sơ", "Nội dung đề nghị xử lý tài liệu phục vụ thực hành môn phân tán.",
        creator, approver, "QuyTrinh", DateTimeOffset.UtcNow.AddDays(3));
    using var createdResponse = await http.PostAsJsonAsync("/documents", request);
    if (createdResponse.StatusCode != HttpStatusCode.Created) { await PrintError(createdResponse); return; }
    var created = await createdResponse.Content.ReadFromJsonAsync<DocumentDto>() ?? throw new InvalidOperationException("Thiếu tài liệu trong phản hồi.");
    Console.WriteLine($"Created {created.Id}: {created.Status}; Location: {createdResponse.Headers.Location}");
    foreach (var action in new[] { "submit", "approve" })
    {
        using var response = await http.PostAsJsonAsync($"/documents/{created.Id}/{action}", new ActionRequest(action == "submit" ? creator : approver, null));
        if (!response.IsSuccessStatusCode) { await PrintError(response); return; }
        var d = await response.Content.ReadFromJsonAsync<DocumentDto>();
        Console.WriteLine($"REST {action}: {(int)response.StatusCode} {d?.Status}");
    }
    using var get = await http.GetAsync(createdResponse.Headers.Location);
    if (!get.IsSuccessStatusCode) { await PrintError(get); return; }
    var latest = await get.Content.ReadFromJsonAsync<DocumentDto>();
    Console.WriteLine($"Đọc lại: {latest?.Status}; lịch sử: {latest?.History.Length} bước.");
    using var invalid = await http.PostAsJsonAsync("/documents", request with { Title = "" });
    await PrintError(invalid);

}
catch (HttpRequestException ex) { Console.WriteLine($"Lỗi kết nối HTTP: {ex.Message}"); Environment.ExitCode = 1; }
catch (OperationCanceledException) { Console.WriteLine("Hết thời gian chờ dịch vụ."); Environment.ExitCode = 1; }
static async Task PrintError(HttpResponseMessage response)
{
    Console.WriteLine($"HTTP {(int)response.StatusCode}: {await response.Content.ReadAsStringAsync()}");
}

using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.SignalR.Client;
var api = args.Length > 0 ? args[0] : "http://localhost:5200";
var creator = "dtc245200374";
var approver = "duyet.dtc245200374";
using var http = new HttpClient { BaseAddress = new Uri(api), Timeout = TimeSpan.FromSeconds(10) };
try
{

    var notificationUrl = args.Length > 1 ? args[1].TrimEnd('/') : "http://localhost:5201";
    await using var connection = new HubConnectionBuilder().WithUrl(notificationUrl + "/hubs/notifications")
        .WithAutomaticReconnect().Build();
    var seen = new System.Collections.Concurrent.ConcurrentDictionary<Guid, bool>();
    var approved = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
    connection.On<NotificationDto>("DocumentStatusChanged", n =>
    {
        if (!seen.TryAdd(n.EventId, true)) return;
        Console.WriteLine($"SignalR {n.DocumentId}: {n.Status}; event={n.EventId}");
        if (n.Status == "Approved") approved.TrySetResult();
    });
    connection.Reconnected += async _ =>
    {
        await connection.InvokeAsync("WatchUser", creator);
        using var recovery = new HttpClient();
        Console.WriteLine("Đã nối lại. Hộp thông báo: " + await recovery.GetStringAsync(notificationUrl + "/notifications?recipient=" + Uri.EscapeDataString(creator)));
    };
    await connection.StartAsync();
    await connection.InvokeAsync("WatchUser", creator);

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

    var done = await Task.WhenAny(approved.Task, Task.Delay(TimeSpan.FromSeconds(15)));
    if (done != approved.Task) Console.WriteLine("Chưa nhận push Approved; kiểm tra broker/worker. REST vẫn lưu trạng thái.");
    using var inbox = new HttpClient { BaseAddress = new Uri(notificationUrl) };
    Console.WriteLine("Hộp thông báo: " + await inbox.GetStringAsync("/notifications?recipient=" + Uri.EscapeDataString(creator)));

}
catch (HttpRequestException ex) { Console.WriteLine($"Lỗi kết nối HTTP: {ex.Message}"); Environment.ExitCode = 1; }
catch (OperationCanceledException) { Console.WriteLine("Hết thời gian chờ dịch vụ."); Environment.ExitCode = 1; }
static async Task PrintError(HttpResponseMessage response)
{
    Console.WriteLine($"HTTP {(int)response.StatusCode}: {await response.Content.ReadAsStringAsync()}");
}

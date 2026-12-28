using System.Net.Http.Json;
using Microsoft.AspNetCore.SignalR.Client;
using EduSubmit.Contracts;
using static EduSubmit.Contracts.StudentInfo;

var api = args.ElementAtOrDefault(0) ?? "http://localhost:5200";
var noti = (args.ElementAtOrDefault(1) ?? "http://localhost:5300").TrimEnd('/');
using var http = new HttpClient { BaseAddress = new Uri(api), Timeout = TimeSpan.FromSeconds(15) };
await using var connection = new HubConnectionBuilder().WithUrl($"{noti}/hubs/submissions").Build();
var done = new TaskCompletionSource<SubmissionNotification>(TaskCreationOptions.RunContinuationsAsynchronously);
int watching = 0;
connection.On<SubmissionNotification>("SubmissionGraded", item =>
{
    if (item.SubmissionId == watching && item.StudentId == Mssv) done.TrySetResult(item);
});
try
{
    await connection.StartAsync();
    Log($"Da ket noi SignalR: {noti}/hubs/submissions");
    var input = new SubmitAssignmentRequest(1, Mssv,
        "Pub/sub giup worker phat su kien ma khong can biet dich vu nao se nhan.");
    using var response = await http.PostAsJsonAsync("/api/submissions", input);
    response.EnsureSuccessStatusCode();
    var accepted = await response.Content.ReadFromJsonAsync<SubmissionAcceptedResponse>()
        ?? throw new InvalidOperationException("Khong doc duoc ma bai.");
    watching = accepted.SubmissionId;
    Log($"Da nop submission {watching}, status={accepted.Status}");
    await connection.InvokeAsync("WatchSubmission", watching);
    Log($"Dang theo doi submission:{watching}, cho toi da 15 giay...");
    var result = await done.Task.WaitAsync(TimeSpan.FromSeconds(15));
    Log($"SignalR: submission {result.SubmissionId} da cham xong, score={result.Score}");
    return 0;
}
catch (TimeoutException)
{
    Log($"Qua thoi gian cho thong bao SubmissionGraded ({watching}).");
    return 2;
}
catch (HttpRequestException ex)
{
    Log($"Loi ket noi dich vu: {ex.Message}");
    return 1;
}

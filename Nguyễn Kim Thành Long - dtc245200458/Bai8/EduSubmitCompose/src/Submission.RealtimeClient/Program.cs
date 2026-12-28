using System.Collections.Concurrent;
using System.Net.Http.Json;
using EduSubmit.Contracts;
using Microsoft.AspNetCore.SignalR.Client;

var apiUrl = args.ElementAtOrDefault(0) ?? "http://localhost:5200";
var notificationUrl = args.ElementAtOrDefault(1) ?? "http://localhost:5300";
var hubUrl = notificationUrl.TrimEnd('/') + "/hubs/submissions";
var notifications = new ConcurrentDictionary<int, TaskCompletionSource<SubmissionNotification>>();
TaskCompletionSource<SubmissionNotification> Waiter(int id) => notifications.GetOrAdd(id,
    _ => new(TaskCreationOptions.RunContinuationsAsynchronously));

await using var connection = new HubConnectionBuilder().WithUrl(hubUrl).WithAutomaticReconnect().Build();
connection.On<SubmissionNotification>("SubmissionGraded", notification => Waiter(notification.SubmissionId).TrySetResult(notification));
await connection.StartAsync();
Console.WriteLine($"{StudentInfo.Tag} Da ket noi SignalR: {hubUrl}");
using var http = new HttpClient { BaseAddress = new Uri(apiUrl), Timeout = TimeSpan.FromSeconds(15) };
using var response = await http.PostAsJsonAsync("/api/submissions", new SubmitAssignmentRequest(
    1, StudentInfo.Mssv, "Docker Compose khoi dong he thong phan tan bang mot lenh."));
response.EnsureSuccessStatusCode();
var accepted = await response.Content.ReadFromJsonAsync<SubmissionAcceptedResponse>()
    ?? throw new InvalidOperationException("Khong co phan hoi nop bai.");
Console.WriteLine($"{StudentInfo.Tag} [{DateTime.Now:HH:mm:ss}] Da nop submission {accepted.SubmissionId}, status={accepted.Status}");
Console.WriteLine($"{StudentInfo.Tag} Dang theo doi submission:{accepted.SubmissionId}, cho toi da 15 giay...");
try
{
    var result = await Waiter(accepted.SubmissionId).Task.WaitAsync(TimeSpan.FromSeconds(15));
    Console.WriteLine($"{StudentInfo.Tag} [{DateTime.Now:HH:mm:ss}] SignalR: submission {result.SubmissionId} da cham xong, score={result.Score}");
}
catch (TimeoutException)
{
    Console.WriteLine($"{StudentInfo.Tag} Qua thoi gian cho thong bao SubmissionGraded.");
}

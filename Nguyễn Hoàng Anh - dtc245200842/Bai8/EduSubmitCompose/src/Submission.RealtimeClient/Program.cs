using System.Net.Http.Json;
using EduSubmit.Contracts;
using Microsoft.AspNetCore.SignalR.Client;

var submissionApiUrl = args.Length > 0 ? args[0].TrimEnd('/') : "http://localhost:5200";
var notificationApiUrl = args.Length > 1 ? args[1].TrimEnd('/') : "http://localhost:5300";
var hubUrl = $"{notificationApiUrl}/hubs/submissions";

var receivedTcs = new TaskCompletionSource<SubmissionGradedEvent>(TaskCreationOptions.RunContinuationsAsynchronously);

await using var hub = new HubConnectionBuilder()
    .WithUrl(hubUrl)
    .WithAutomaticReconnect()
    .Build();

hub.On<SubmissionGradedEvent>("SubmissionGraded", evt =>
{
    receivedTcs.TrySetResult(evt);
});

await hub.StartAsync();
Console.WriteLine($"{StudentInfo.Tag} Da ket noi SignalR: {hubUrl}");

using var http = new HttpClient { BaseAddress = new Uri(submissionApiUrl), Timeout = TimeSpan.FromSeconds(10) };
var payload = new CreateSubmissionRequest(
    AssignmentId: 1,
    StudentId: StudentInfo.Mssv,
    AnswerText: "Docker Compose chay toan bo he thong EduSubmit bang mot lenh duy nhat.");

var response = await http.PostAsJsonAsync("/api/submissions", payload);
if (!response.IsSuccessStatusCode)
{
    var err = await response.Content.ReadAsStringAsync();
    Console.WriteLine($"{StudentInfo.Tag} Nop bai that bai: HTTP {(int)response.StatusCode} - {err}");
    return 1;
}

var created = await response.Content.ReadFromJsonAsync<SubmissionRecord>();
if (created is null)
{
    Console.WriteLine($"{StudentInfo.Tag} Khong doc duoc phan hoi submission.");
    return 1;
}

Console.WriteLine($"{StudentInfo.Tag} [{DateTime.Now:HH:mm:ss}] Da nop submission {created.SubmissionId}, status={created.Status}");
await hub.InvokeAsync("JoinSubmissionGroup", created.SubmissionId);
Console.WriteLine($"{StudentInfo.Tag} Dang theo doi submission:{created.SubmissionId}, cho toi da 15 giay...");

var completed = await Task.WhenAny(receivedTcs.Task, Task.Delay(TimeSpan.FromSeconds(15)));
if (completed == receivedTcs.Task)
{
    var evt = await receivedTcs.Task;
    Console.WriteLine($"{StudentInfo.Tag} [{DateTime.Now:HH:mm:ss}] SignalR: submission {evt.SubmissionId} da cham xong, score={evt.Score}");
    return 0;
}

Console.WriteLine($"{StudentInfo.Tag} Qua thoi gian cho thong bao SubmissionGraded.");
return 0;

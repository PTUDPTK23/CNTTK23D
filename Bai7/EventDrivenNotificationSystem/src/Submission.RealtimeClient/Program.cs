using System.Net;
using System.Net.Http.Json;
using EduSubmit.Contracts;
using Microsoft.AspNetCore.SignalR.Client;

var submissionApi = args.Length > 0 ? args[0].TrimEnd('/') : "http://localhost:5200";
var notificationApi = args.Length > 1 ? args[1].TrimEnd('/') : "http://localhost:5300";
using var http = new HttpClient { BaseAddress = new Uri(submissionApi) };
await using var connection = new HubConnectionBuilder().WithUrl($"{notificationApi}/hubs/submissions").WithAutomaticReconnect().Build();
var completed = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
var graded = connection.On<SubmissionNotification>("SubmissionGraded", value =>
{
    Console.WriteLine($"{StudentInfo.Tag} [{DateTime.Now:HH:mm:ss}] SignalR: submission {value.SubmissionId} da cham xong, score={value.Score}");
    completed.TrySetResult();
});
await connection.StartAsync();
Console.WriteLine($"{StudentInfo.Tag} Da ket noi SignalR: {notificationApi}/hubs/submissions");
var request = new SubmitAssignmentRequest(1, StudentInfo.Mssv, "Pub/sub giup worker phat su kien ma khong can biet dich vu nao se nhan.");
using var response = await http.PostAsJsonAsync("/api/submissions", request);
if (response.StatusCode != HttpStatusCode.Accepted)
{
    Console.WriteLine($"{StudentInfo.Tag} Nop bai that bai: {(int)response.StatusCode} {response.StatusCode}");
    return;
}
var accepted = await response.Content.ReadFromJsonAsync<SubmissionAcceptedResponse>();
if (accepted is null) throw new InvalidOperationException("API tra ve body rong.");
Console.WriteLine($"{StudentInfo.Tag} [{DateTime.Now:HH:mm:ss}] Da nop submission {accepted.SubmissionId}, status={accepted.Status}");
await connection.InvokeAsync("WatchSubmission", accepted.SubmissionId);
Console.WriteLine($"{StudentInfo.Tag} Dang theo doi submission: {accepted.SubmissionId}, cho toi da 15 giay.");
var finished = await Task.WhenAny(completed.Task, Task.Delay(TimeSpan.FromSeconds(15)));
if (finished != completed.Task) Console.WriteLine($"{StudentInfo.Tag} Qua thoi gian cho thong bao SubmissionGraded.");

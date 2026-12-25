using System.Net.Http.Json;
using EduSubmit.Contracts;
using Microsoft.AspNetCore.SignalR.Client;

const string submissionApi = "http://localhost:5200";
const string notificationApi = "http://localhost:5300";
using var http = new HttpClient { BaseAddress = new Uri(submissionApi) };
await using var connection = new HubConnectionBuilder()
    .WithUrl($"{notificationApi}/hubs/submissions")
    .WithAutomaticReconnect()
    .Build();

var graded = new TaskCompletionSource<SubmissionNotification>(
    TaskCreationOptions.RunContinuationsAsynchronously);
connection.On<SubmissionNotification>("SubmissionGraded", notification =>
{
    Console.WriteLine(
        $"[{StudentInfo.Mssv}] SignalR: submission {notification.SubmissionId} da cham xong, score={notification.Score}");
    graded.TrySetResult(notification);
});

await connection.StartAsync();
Console.WriteLine($"[{StudentInfo.Mssv}] Da ket noi SignalR: {notificationApi}/hubs/submissions");

var request = new SubmitAssignmentRequest(
    AssignmentId: 1,
    StudentId: StudentInfo.Mssv,
    AnswerText: new string('A', 50));
var response = await http.PostAsJsonAsync("/api/submissions", request);
if (!response.IsSuccessStatusCode)
{
    Console.WriteLine($"POST submission loi: {(int)response.StatusCode} {await response.Content.ReadAsStringAsync()}");
    return;
}

var accepted = await response.Content.ReadFromJsonAsync<SubmissionAcceptedResponse>();
if (accepted is null)
{
    Console.WriteLine("Khong doc duoc phan hoi SubmissionAcceptedResponse.");
    return;
}

Console.WriteLine($"[{StudentInfo.Mssv}] Da nop submission {accepted.SubmissionId}, status={accepted.Status}.");
await connection.InvokeAsync("WatchSubmission", accepted.SubmissionId);
Console.WriteLine($"[{StudentInfo.Mssv}] Dang theo doi submission:{accepted.SubmissionId}, cho toi da 15 giay...");

var completed = await Task.WhenAny(graded.Task, Task.Delay(TimeSpan.FromSeconds(15)));
if (completed != graded.Task)
{
    Console.WriteLine($"[{StudentInfo.Mssv}] Qua thoi gian cho thong bao SubmissionGraded.");
}

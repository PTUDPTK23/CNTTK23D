using System.Net.Http.Json;
using EduSubmit.Contracts;
using Microsoft.AspNetCore.SignalR.Client;

var submissionUrl = args.Length > 0 ? args[0].TrimEnd('/') : "http://localhost:5200";
var notificationUrl = args.Length > 1 ? args[1].TrimEnd('/') : "http://localhost:5300";
var completed = new TaskCompletionSource<SubmissionNotification>(TaskCreationOptions.RunContinuationsAsynchronously);
await using var hub = new HubConnectionBuilder()
    .WithUrl(notificationUrl + "/hubs/submissions")
    .WithAutomaticReconnect()
    .Build();
hub.On<SubmissionNotification>("SubmissionGraded", notification =>
{
    Console.WriteLine($"{StudentInfo.Tag} SignalR: submission {notification.SubmissionId} da cham xong, score={notification.Score}");
    completed.TrySetResult(notification);
});
await hub.StartAsync();
Console.WriteLine($"{StudentInfo.Tag} Da ket noi SignalR: {notificationUrl}/hubs/submissions");

using var http = new HttpClient { BaseAddress = new Uri(submissionUrl) };
using var response = await http.PostAsJsonAsync("/api/submissions", new { assignmentId = 1, answerText = "Bai lam mau" });
response.EnsureSuccessStatusCode();
var accepted = await response.Content.ReadFromJsonAsync<SubmissionAcceptedResponse>()
    ?? throw new InvalidOperationException("Submission.Api did not return an accepted submission.");
Console.WriteLine($"{StudentInfo.Tag} Da nop submission {accepted.SubmissionId}, status={accepted.Status}");
await hub.InvokeAsync("WatchSubmission", accepted.SubmissionId);
Console.WriteLine($"{StudentInfo.Tag} Dang theo doi submission:{accepted.SubmissionId}, cho toi da 15 giay...");

var finished = await Task.WhenAny(completed.Task, Task.Delay(TimeSpan.FromSeconds(15)));
if (finished != completed.Task)
    Console.WriteLine($"{StudentInfo.Tag} Qua thoi gian cho thong bao SubmissionGraded.");

public sealed record SubmissionAcceptedResponse(int SubmissionId, int AssignmentId, string StudentId, string Status);

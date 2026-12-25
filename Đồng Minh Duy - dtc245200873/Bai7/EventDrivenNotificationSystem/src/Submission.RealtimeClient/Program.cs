using System.Net.Http.Json;
using EduSubmit.Contracts;
using Microsoft.AspNetCore.SignalR.Client;

var api = "http://localhost:5200";
var hubUrl = "http://localhost:5300/hubs/submissions";
var received = new TaskCompletionSource<SubmissionNotification>(
    TaskCreationOptions.RunContinuationsAsynchronously);

await using var hub = new HubConnectionBuilder().WithUrl(hubUrl).Build();

hub.On<SubmissionNotification>("SubmissionGraded", notification =>
{
    Console.WriteLine(
        $"{StudentInfo.Tag} [{DateTime.Now:HH:mm:ss}] SignalR: submission {notification.SubmissionId} da cham xong, score={notification.Score}");
    received.TrySetResult(notification);
});

await hub.StartAsync();
Console.WriteLine($"{StudentInfo.Tag} Da ket noi SignalR: {hubUrl}");

using var http = new HttpClient();

var response = await http.PostAsJsonAsync(
    $"{api}/api/submissions",
    new CreateSubmissionRequest(
        AssignmentId: 7,
        StudentId: StudentInfo.Mssv,
        AnswerText: "Bai PT3 kiem tra worker publish routing key sai."));

response.EnsureSuccessStatusCode();

var accepted = await response.Content.ReadFromJsonAsync<SubmissionAcceptedResponse>()
    ?? throw new InvalidOperationException("Khong doc duoc submissionId tu API.");

await hub.InvokeAsync("WatchSubmission", accepted.SubmissionId);

Console.WriteLine(
    $"{StudentInfo.Tag} Da nop submission {accepted.SubmissionId}, status={accepted.Status}");
Console.WriteLine(
    $"{StudentInfo.Tag} Dang theo doi submission:{accepted.SubmissionId}, cho toi da 15 giay...");

try
{
    await received.Task.WaitAsync(TimeSpan.FromSeconds(15));
}
catch (TimeoutException)
{
    Console.WriteLine($"{StudentInfo.Tag} Het thoi gian cho SignalR.");
    Environment.ExitCode = 1;
}
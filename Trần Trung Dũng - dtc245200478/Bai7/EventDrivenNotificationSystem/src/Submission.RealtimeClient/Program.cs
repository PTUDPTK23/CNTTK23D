using System.Net;
using System.Net.Http.Json;
using EduSubmit.Contracts;
using Microsoft.AspNetCore.SignalR.Client;

var apiUrl = args.ElementAtOrDefault(0) ?? "http://localhost:5200";
var notificationUrl = args.ElementAtOrDefault(1) ?? "http://localhost:5300";
using var http = new HttpClient { BaseAddress = new Uri(apiUrl) };
await using var connection = new HubConnectionBuilder()
    .WithUrl($"{notificationUrl.TrimEnd('/')}/hubs/submissions")
    .WithAutomaticReconnect()
    .Build();

var result = new TaskCompletionSource<SubmissionNotification>(TaskCreationOptions.RunContinuationsAsynchronously);
int watchedId = 0;
connection.On<SubmissionNotification>("SubmissionGraded", item =>
{
    if (item.SubmissionId == watchedId && item.StudentId == StudentInfo.Mssv)
        result.TrySetResult(item);
});
connection.Reconnected += async _ =>
{
    if (watchedId > 0) await connection.InvokeAsync("WatchSubmission", watchedId);
};
await connection.StartAsync();
StudentInfo.Log($"Da ket noi SignalR: {notificationUrl}");

var request = new SubmitAssignmentRequest(1, StudentInfo.Mssv,
    "Pub/sub giup worker gui ket qua cho nhieu dich vu qua mot exchange.");
using var response = await http.PostAsJsonAsync("/api/submissions", request);
if (response.StatusCode != HttpStatusCode.Accepted)
{
    StudentInfo.Log($"Nop bai that bai: {(int)response.StatusCode}");
    return 1;
}

var accepted = await response.Content.ReadFromJsonAsync<SubmissionAcceptedResponse>()
    ?? throw new InvalidDataException("Thieu ma bai nop");
watchedId = accepted.SubmissionId;
StudentInfo.Log($"Da nop submission {watchedId}, 202 {accepted.Status}");
await connection.InvokeAsync("WatchSubmission", watchedId);
StudentInfo.Log($"Dang theo doi submission:{watchedId}, cho toi da 15 giay");
try
{
    var item = await result.Task.WaitAsync(TimeSpan.FromSeconds(15));
    StudentInfo.Log($"SignalR: submission {item.SubmissionId} da cham xong, score={item.Score}");
    return 0;
}
catch (TimeoutException)
{
    StudentInfo.Log("Qua thoi gian cho thong bao SubmissionGraded.");
    return 2;
}

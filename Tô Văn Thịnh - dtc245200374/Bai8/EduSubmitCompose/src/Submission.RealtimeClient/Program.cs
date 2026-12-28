using System.Net;
using System.Net.Http.Json;
using EduSubmit.Contracts;
using Microsoft.AspNetCore.SignalR.Client;

var api = args.ElementAtOrDefault(0) ?? "http://localhost:5200";
var notification = args.ElementAtOrDefault(1) ?? "http://localhost:5300";
using var http = new HttpClient { BaseAddress = new Uri(api) };
await using var connection = new HubConnectionBuilder()
    .WithUrl($"{notification.TrimEnd('/')}/hubs/submissions").WithAutomaticReconnect().Build();
var result = new TaskCompletionSource<SubmissionNotification>(TaskCreationOptions.RunContinuationsAsynchronously);
connection.On<SubmissionNotification>("SubmissionGraded", item => { result.TrySetResult(item); });
await connection.StartAsync();
Console.WriteLine($"{StudentInfo.Tag} Da ket noi SignalR");
var request = new SubmitAssignmentRequest(1, StudentInfo.Mssv, "Pub/sub giup worker phat su kien ma khong can biet dich vu nao se nhan.");
using var response = await http.PostAsJsonAsync("/api/submissions", request);
if (response.StatusCode != HttpStatusCode.Accepted)
{
    Console.WriteLine($"{StudentInfo.Tag} Nop bai that bai: {(int)response.StatusCode}");
    return;
}
var accepted = await response.Content.ReadFromJsonAsync<SubmissionAcceptedResponse>() ?? throw new InvalidDataException();
Console.WriteLine($"{StudentInfo.Tag} [{DateTime.Now:HH:mm:ss}] Da nop submission {accepted.SubmissionId}, status={accepted.Status}");
await connection.InvokeAsync("WatchSubmission", accepted.SubmissionId);
try
{
    var grade = await result.Task.WaitAsync(TimeSpan.FromSeconds(15));
    Console.WriteLine($"{StudentInfo.Tag} [{DateTime.Now:HH:mm:ss}] SignalR: submission {grade.SubmissionId} da cham xong, score={grade.Score}");
}
catch (TimeoutException)
{
    Console.WriteLine($"{StudentInfo.Tag} Qua thoi gian cho thong bao SubmissionGraded (15 giay).");
}
